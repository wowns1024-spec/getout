using System;
using System.Collections.Generic;
using Fusion;
using GetOut.Core;
using UnityEngine;

namespace GetOut.Interaction.Network
{

    // 함정 설치(배치 모드) 어댑터 — 플레이어 아바타 프리팹에 붙는다.
    //
    // 배치 모드는 릴레이의 "조준한 대상" 라우팅 밖이다 — 대상이 오브젝트가 아니라
    // 조준 지점이고, 입력도 E가 아니라 배치 전용이다: 손에 함정을 들면(숫자키·함정 휠 → 릴레이의
    // HeldSlot) 그 순간이 설치 미리보기이고, 좌클릭이 설치 확정(배치 시작), 진행 중 우클릭이 취소,
    // 진행 중이 아닐 때 우클릭·숫자키는 집어넣기다(A안 확정 2026-09-06 — E 진입 단계를 두지 않는다).
    // 어떤 종류를 들었는지는 릴레이가 복제하고(HeldTrapKind), 여기는 지점 실측·배치 판정·2초 타이머를 맡는다.
    //
    // 지점 실측(ITrapSiteSource 실물)도 여기다 — 눈(AimProbe)과 물리 씬이 아바타에 있으니 자기 배우의 지점은
    // 자기가 잰다. 컨텍스트에 배우별로 등록하고, 규칙은 컨텍스트의 전달자를 통해 여기로 온다. 잠기는 것은
    // 자리(좌표·표면)이고 사실(플레이어·함정 거리·관통·금지 영역)은 매 틱 다시 잰다.
    //
    // 클라이언트 몫도 하나 있다: 입력 권한자 피어가 같은 측정·같은 판정(TrapPlacementRule.JudgeSite 정적)을
    // 매 프레임 돌려 미리보기 상태(Preview)를 낸다 — "설치 미리보기와 Host의 최종 검증은 동일한 판정 로직".
    //
    // 홀드 엔진 대신 자체 2초 타이머를 쓴다 — 원문의 "좌클릭 1회 → 2초 자동 진행"은
    // 키를 누르고 있는 홀드가 아니라 확정 후 자동 진행이고, 취소 입력이 기믹별이라
    // 뗌=취소 문법도 맞지 않는다(안건: 취소 입력은 기믹별로 정의).
    public sealed class NetworkTrapPlacementAuthority : NetworkBehaviour, ITrapSiteSource
    {
        [SerializeField] private InteractionLedgerContext _context;
        [SerializeField] private LayerMask _sightBlockingLayers;
        [SerializeField] private float _sightProbeHeight = 1f;
        // 설치 완료 시 스폰할 종류별 함정 실물 프리팹 — 배선 대장 항목.
        // 종류가 늘어도 여기 한 줄만 추가하면 되도록 배열로 둔다(바닥 장비 외형 뷰와 같은 문법).
        [Serializable]
        private struct KindPrefab
        {
            public TrapKind Kind;
            public NetworkPlacedTrapAuthority Prefab;
        }

        [SerializeField] private KindPrefab[] _placedTrapPrefabs;
        // 임시 고스트(원반) — UI의 실물 고스트가 착륙하기 전 미리보기를 눈으로 보기 위한 자리표시.
        // 입력 권한자 피어에서 뷰가 없으면 붙인다. UI가 자기 뷰를 붙이면 이 값을 끈다.
        [SerializeField] private bool _attachPlaceholderPreview = true;

        // 복제 상태 — 설치 진행 게이지·잠긴 자리 표시용.
        [Networked] public NetworkBool IsPlacing { get; private set; }
        [Networked] public float PlacementElapsed { get; private set; }
        [Networked] public Vector3 LockedPosition { get; private set; }
        [Networked] public Quaternion LockedRotation { get; private set; }

        // 미리보기 상태 — 입력 권한자 피어에서만 채워진다(다른 피어에서는 Hidden).
        public TrapPlacementPreview Preview { get; private set; }

        private readonly Dictionary<TrapKind, TrapPlacementRule> _rules = new Dictionary<TrapKind, TrapPlacementRule>();
        private TrapPlacementRule _activeRule;
        private TrapKind _activeKind;
        private float _elapsed;
        private InteractionInputRelay _relay;
        private AimProbe _aim;

        // 지점 측정 캐시 — 같은 틱 안의 여러 질문(스냅샷 거리·규칙 판정·잠금)이 한 측정을 본다("두 측정이 되지 않게").
        private TrapSiteMeasurement _aimed;
        private int _aimedTick = -1;
        private TrapKind _aimedKind;
        // 잠긴 자리 — 확정 순간의 측정. 좌표·표면은 여기 고정, 사실은 매 틱 MeasureFacts로 다시 잰다.
        private bool _locked;
        private TrapSiteMeasurement _lockedSite;
        private TrapKind _lockedKind;

        private int PlacerActorId => ActorIds.From(Object.InputAuthority);

        // 감지 반경의 진실은 실물 프리팹의 감지 트리거다(사용자 결정 2026-09-07: 정의값 안 씀, 프리팹값으로 간다).
        // 미리보기 원반·다른 함정과의 간격·관통 검사가 이 값을 쓴다. 프리팹이나 트리거가 없으면 정의값으로 물러나고
        // 한 번 경고한다 — 그 종류는 어차피 스폰도 안 된다(배선 필요).
        // 트리거의 중심도 같이 읽는다(실물 루트 기준 로컬, 자식 오프셋·스케일 반영) — 미리보기가 UI 에 실제 감지 구의
        // 월드 중심을 주기 위해서다(UI 362 요청: 링을 자리 위에 그리면 프리팹 center 0.3 만큼 어긋난다).
        private readonly Dictionary<TrapKind, float> _triggerRadii = new Dictionary<TrapKind, float>();
        private readonly Dictionary<TrapKind, Vector3> _triggerCenters = new Dictionary<TrapKind, Vector3>();

        // --- 감지 형상 목록(422) ---
        //
        // 루트의 구 하나로는 주먹·밀가루가 설명이 안 된다. 그 둘은 뒤에 감지 콜라이더를 하나 더 달고
        // 있고(주먹은 박스, 밀가루는 캡슐), UI 는 그것을 못 그려 「잘못된 구」를 숨기고 있었다.
        //
        // 가르는 기준은 <b>TrapTriggerRelay 가 붙었느냐</b>다. 그것이 붙은 자식 콜라이더만 겹침을
        // 루트 판정으로 넘긴다 — 그러니까 그것만 감지 부피다. 외형용 콜라이더가 섞이면 없는 범위를 그린다.
        private struct LocalShape
        {
            public TrapDetectionShapeKind Kind;
            public Vector3 Center;        // 실물 루트 기준 로컬
            public Quaternion Rotation;   // 실물 루트 기준 로컬
            public Vector3 Size;
        }

        private readonly Dictionary<TrapKind, LocalShape[]> _extraShapes = new Dictionary<TrapKind, LocalShape[]>();
        // 길이가 설치 자리에서 정해지는 기둥을 달고 있는 종류(밀가루). 없으면 null.
        private readonly Dictionary<TrapKind, FlourFallColumn> _dynamicColumns = new Dictionary<TrapKind, FlourFallColumn>();

        // 값이 그대로면 지난번 배열을 다시 낸다 — 서 있을 때 프레임마다 쓰레기를 만들지 않는다.
        // 발행한 배열은 고치지 않는다(바뀌면 새로 만든다) — 읽는 쪽이 한 프레임 뒤에 봐도 거짓말이 아니다.
        private TrapDetectionShape[] _lastShapes;
        private readonly List<TrapDetectionShape> _shapeScratch = new List<TrapDetectionShape>(4);

        private void EnsureExtraShapes(TrapKind kind)
        {
            if (_extraShapes.ContainsKey(kind))
            {
                return;
            }
            NetworkPlacedTrapAuthority prefab = FindPrefab(kind);
            if (prefab == null)
            {
                _extraShapes[kind] = System.Array.Empty<LocalShape>();
                _dynamicColumns[kind] = null;
                return;
            }
            _dynamicColumns[kind] = prefab.GetComponent<FlourFallColumn>();
            Transform root = prefab.transform;
            List<LocalShape> found = new List<LocalShape>(2);
            foreach (Collider c in prefab.GetComponentsInChildren<Collider>(true))
            {
                if (!c.isTrigger || c.GetComponent<TrapTriggerRelay>() == null)
                {
                    continue;
                }
                Vector3 scale = c.transform.lossyScale;
                Quaternion localRotation = Quaternion.Inverse(root.rotation) * c.transform.rotation;
                BoxCollider box = c as BoxCollider;
                CapsuleCollider capsule = c as CapsuleCollider;
                SphereCollider sphere = c as SphereCollider;
                if (box != null)
                {
                    found.Add(new LocalShape
                    {
                        Kind = TrapDetectionShapeKind.Box,
                        Center = root.InverseTransformPoint(box.transform.TransformPoint(box.center)),
                        Rotation = localRotation,
                        Size = Vector3.Scale(box.size, scale),
                    });
                }
                else if (capsule != null)
                {
                    float capsuleRadius = capsule.radius * Mathf.Max(scale.x, scale.z);
                    found.Add(new LocalShape
                    {
                        Kind = TrapDetectionShapeKind.Capsule,
                        Center = root.InverseTransformPoint(capsule.transform.TransformPoint(capsule.center)),
                        Rotation = localRotation,
                        Size = new Vector3(capsuleRadius, capsule.height * scale.y, 0f),
                    });
                }
                else if (sphere != null)
                {
                    float sphereRadius = sphere.radius * Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z));
                    found.Add(new LocalShape
                    {
                        Kind = TrapDetectionShapeKind.Sphere,
                        Center = root.InverseTransformPoint(sphere.transform.TransformPoint(sphere.center)),
                        Rotation = Quaternion.identity,
                        Size = new Vector3(sphereRadius, sphereRadius, sphereRadius),
                    });
                }
            }
            _extraShapes[kind] = found.ToArray();
        }

        // 이 자리에 놓았을 때의 감지 부피 전부 — 첫 칸이 루트의 구다.
        //
        // 밀가루 기둥은 프리팹 값을 그대로 쓰면 틀린다 — 길이가 설치 순간의 내려가는 거리로 정해지고
        // 그 기둥은 함정 자세가 아니라 <b>월드 아래</b>로 선다. 실물이 쓰는 것과 같은 계산을 불러 맞춘다.
        private TrapDetectionShape[] ShapesFor(TrapKind kind, Vector3 position, Quaternion rotation, float radius,
            Vector3 detectionCenter)
        {
            EnsureExtraShapes(kind);
            _shapeScratch.Clear();
            _shapeScratch.Add(TrapDetectionShape.Sphere(detectionCenter, radius));

            FlourFallColumn column = _dynamicColumns.TryGetValue(kind, out FlourFallColumn found) ? found : null;
            LocalShape[] locals = _extraShapes[kind];
            for (int i = 0; i < locals.Length; i++)
            {
                LocalShape local = locals[i];
                if (column != null && local.Kind == TrapDetectionShapeKind.Capsule)
                {
                    continue;   // 아래에서 재서 넣는다
                }
                _shapeScratch.Add(new TrapDetectionShape(local.Kind, position + rotation * local.Center,
                    rotation * local.Rotation, local.Size));
            }
            if (column != null && _aim != null && _aim.TryGetPhysicsScene(out PhysicsScene physics))
            {
                float drop = FlourFallColumn.MeasureDropFrom(physics, position, column.FloorProbeRange, column.FallbackLength);
                float length = FlourFallColumn.ColumnLengthOf(drop, column.FloorClearance);
                _shapeScratch.Add(TrapDetectionShape.Capsule(
                    FlourFallColumn.ColumnCenterOf(position, length), Quaternion.identity,
                    column.ColumnRadius, FlourFallColumn.ColumnHeightOf(length, column.ColumnRadius)));
            }
            return SameAsLastShapes() ? _lastShapes : (_lastShapes = _shapeScratch.ToArray());
        }

        private bool SameAsLastShapes()
        {
            if (_lastShapes == null || _lastShapes.Length != _shapeScratch.Count)
            {
                return false;
            }
            for (int i = 0; i < _lastShapes.Length; i++)
            {
                TrapDetectionShape a = _lastShapes[i];
                TrapDetectionShape b = _shapeScratch[i];
                if (a.Kind != b.Kind || a.Center != b.Center || a.Rotation != b.Rotation || a.Size != b.Size)
                {
                    return false;
                }
            }
            return true;
        }

        private float DetectionRadiusFor(TrapKind kind, in TrapDefinition definition)
        {
            if (_triggerRadii.TryGetValue(kind, out float cached))
            {
                return cached;
            }
            float radius = definition.DetectionRadius;
            Vector3 localCenter = Vector3.zero;
            NetworkPlacedTrapAuthority prefab = FindPrefab(kind);
            SphereCollider trigger = null;
            if (prefab != null)
            {
                foreach (SphereCollider candidate in prefab.GetComponentsInChildren<SphereCollider>(true))
                {
                    if (candidate.isTrigger)
                    {
                        trigger = candidate;
                        break;
                    }
                }
            }
            if (trigger != null)
            {
                Vector3 scale = trigger.transform.lossyScale;
                radius = trigger.radius * Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z));
                // 실물이 설치 자세(Position·Rotation)로 스폰되므로 루트 기준 로컬 중심을 그 자세로 돌리면 월드 중심이다.
                localCenter = prefab.transform.InverseTransformPoint(trigger.transform.TransformPoint(trigger.center));
            }
            // <b>밀가루는 감지 구가 아니라 낙하 기둥 반경으로 잰다</b>(사용자 결정 2026-09-28 "기둥이 구보단 낫다").
            // 감지 구(1.145)는 지름 2.3m 라 좁은 복도에서 양쪽 벽에 닿아 어디에도 못 깔렸다(실기 지하 복도 전부
            // TrapDetectionObstructed). 실제로 걸리는 것은 기둥(0.645, 실효는 그 절반)이라 관통 검사·간격·원반이 기둥을 따른다.
            // 프리팹 구 반경을 진실로 쓰던 2026-09-07 결정을 밀가루에 한해 바꾼다.
            FlourFallColumn column = prefab != null ? prefab.GetComponentInChildren<FlourFallColumn>(true) : null;
            if (column != null)
            {
                Vector3 scale = prefab.transform.lossyScale;
                radius = column.ColumnRadius * Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z));
            }
            else
            {
                Debug.LogWarning($"[NetworkTrapPlacementAuthority] {kind} 실물 프리팹의 감지 트리거(SphereCollider)를 못 찾았다 — 정의값 {radius}로 잰다(배선 필요)", this);
            }
            _triggerRadii[kind] = radius;
            _triggerCenters[kind] = localCenter;
            return radius;
        }

        public override void Spawned()
        {
            // 컨텍스트는 모든 피어가 필요하다 — Host는 판정, 입력 권한자는 미리보기(카탈로그·설정·역할).
            if (_context == null)
            {
                _context = InteractionLedgerContext.FindInScene(gameObject.scene);
            }
            _relay = GetComponent<InteractionInputRelay>();
            _aim = AimProbe.GetOrAttach(gameObject);
            if (Object.HasInputAuthority && _attachPlaceholderPreview && GetComponent<TrapPlacementPreviewView>() == null)
            {
                gameObject.AddComponent<TrapPlacementPreviewView>();
            }
            if (!HasStateAuthority || _context == null)
            {
                return;
            }
            _context.RegisterTrapSiteSource(PlacerActorId, this);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (_context != null && Object != null)
            {
                _context.UnregisterTrapSiteSource(PlacerActorId, this);
            }
            // 아바타가 내려가면 미리보기도 내린다 — 안 지우면 죽은 고스트가 화면에 남는다.
            TrapPreviewFeed.Clear(gameObject.scene.handle);
        }

        // 설치 확정(좌클릭) — 지점은 시선 광선으로 지금 재고(ITrapSiteSource 실물 = 이 컴포넌트), 판정을 통과하면
        // 이 순간의 좌표가 잠긴다(TryLockSite). 실물이 놓일 월드 포즈도 같은 측정에서 나온다.
        public bool HostBeginPlacement(TrapKind kind)
        {
            if (!HasStateAuthority || _context == null)
            {
                return false;
            }
            if (_activeRule != null)
            {
                // 확정 뒤 2초 안의 재클릭 — 무응답이면 "눌렀는데 아무 일도 없다"라 사유를 돌려준다(게이지가 이미 돈다).
                _context.NotifyDenied(Object.InputAuthority, InteractionDenial.TrapPlacement(HoldDenyReason.AlreadyInProgress));
                NotifyWork(kind, 0, TrapWorkOutcome.Denied, HoldDenyReason.AlreadyInProgress, HoldCancelReason.None);
                return false;
            }
            TrapPlacementRule rule = GetRule(kind);
            if (rule == null)
            {
                return false;
            }
            // 지점이 없으면(허공·플레이어 몸) 스냅샷을 만들 대상점이 없다 — 규칙과 같은 사유로 여기서 거부한다.
            if (!TryMeasureAimed(kind, out TrapSiteMeasurement measurement) || !measurement.HasSite)
            {
                Debug.Log(string.Format("[TrapPlace] host deny {0} NoPlacementSite placer={1} point={2} hintAge={3}", kind,
                    transform.position.ToString("F2"), measurement.Point.ToString("F2"), Runner.Tick - _hintTick));
                _context.NotifyDenied(Object.InputAuthority, InteractionDenial.TrapPlacement(HoldDenyReason.NoPlacementSite));
                NotifyWork(kind, 0, TrapWorkOutcome.Denied, HoldDenyReason.NoPlacementSite, HoldCancelReason.None);
                return false;
            }
            if (!TryBuildSnapshot(measurement.Point, out ActorSnapshot snapshot))
            {
                return false;
            }
            // 규칙이 TryGetPlacementSite·TryLockSite로 되물으면 같은 틱의 캐시(위 측정)를 그대로 본다.
            _lockedKind = kind;
            HoldRuleVerdict verdict = rule.TryBeginPlacement(in snapshot);
            if (!verdict.Allowed)
            {
                _lockedKind = TrapKind.None;
                Debug.Log(string.Format("[TrapPlace] host deny {0} {1} placer={2} point={3} surface={4} hintAge={5} hole={6}/{7} trapGap={8:F2}", kind, verdict.Reason,
                    transform.position.ToString("F2"), measurement.Point.ToString("F2"), measurement.Facts.Surface, Runner.Tick - _hintTick,
                    measurement.HasTile ? measurement.TileBounds.center.ToString("F2") : "-", measurement.HasTile ? measurement.TileBounds.size.ToString("F2") : "-",
                    measurement.Facts.DistanceToNearestTrapBoundary));
                _context.NotifyDenied(Object.InputAuthority, InteractionDenial.TrapPlacement(verdict.Reason));
                NotifyWork(kind, 0, TrapWorkOutcome.Denied, verdict.Reason, HoldCancelReason.None);
                return false;
            }
            _activeRule = rule;
            _activeKind = kind;
            _elapsed = 0f;
            IsPlacing = true;
            PlacementElapsed = 0f;
            Debug.Log(string.Format("[TrapPlace] host begin {0} point={1} surface={2} hintAge={3}", kind,
                measurement.Point.ToString("F2"), measurement.Facts.Surface, Runner.Tick - _hintTick));
            return true;
        }

        // 배치 취소(우클릭·손 바꿈)·피격 사건·자격 상실 공용 입구. "유효하지 않으면 설치를 취소하고 수량을
        // 소모하지 않는다" — 취소 경로는 소모가 없다. 사유는 호출자가 안다(우클릭·손 바꿈=Abandoned,
        // 피격=Damaged, 스냅샷 실패=EligibilityLost 등) — 통지에 그대로 실린다. 기본값을 두지 않는 이유:
        // 사유를 빠뜨리면 "키를 뗐다"로 통지되던 구멍이 다시 생긴다.
        public void HostAbandonPlacement(HoldCancelReason reason)
        {
            if (!HasStateAuthority || _activeRule == null)
            {
                return;
            }
            // 잠금 해제가 목적이라 스냅샷 구성 실패와 무관하게 반드시 푼다.
            _context.TrapSiteSource.ReleaseSite(PlacerActorId);
            _context.NotifyDenied(Object.InputAuthority, InteractionDenial.TrapPlacementCanceled(reason));
            NotifyWork(_activeKind, 0, TrapWorkOutcome.Canceled, HoldDenyReason.None, reason);
            ClearPlacement();
        }

        // 함정 UI 가 받는 결과 한 줄(TrapWorkFeed). 공통 거부 통지와 별개로 "어느 작업이 어떻게 끝났나"를 알린다.
        private void NotifyWork(TrapKind kind, int placementId, TrapWorkOutcome outcome, HoldDenyReason deny, HoldCancelReason cancel)
        {
            _context?.NotifyTrapWork(Object.InputAuthority, TrapWorkKind.Placing, kind, placementId, outcome, deny, cancel);
        }

        // 컨텍스트 재탐색 — 중계기(InteractionInputRelay.ProbeContextIfMissing)와 같은 이유. 여기서 못 잡으면
        // 설치 지점 소스가 등록되지 않아 이 사람의 함정 설치는 전부 NoPlacementSite 로 거부된다.
        private const float ContextProbeSeconds = 0.5f;
        private float _nextContextProbe;

        private void ProbeContextIfMissing()
        {
            if (_context != null || Time.unscaledTime < _nextContextProbe)
            {
                return;
            }
            _nextContextProbe = Time.unscaledTime + ContextProbeSeconds;
            _context = InteractionLedgerContext.FindInScene(gameObject.scene);
            if (_context == null || !HasStateAuthority)
            {
                return;
            }
            _context.RegisterTrapSiteSource(PlacerActorId, this);
        }

        public override void FixedUpdateNetwork()
        {
            ProbeContextIfMissing();
            if (!HasStateAuthority || _activeRule == null)
            {
                return;
            }
            // 진행 중 매 틱 재검증 — 거리 이탈·피격·지점 사실 변화(다가온 플레이어 등)가 취소를 만든다.
            // 스냅샷 실패(역할 소실·명부 부재)는 홀드 베이스와 같은 자격 상실 취소다 — 통지 없이 게이지만 사라지지 않게.
            if (!TryBuildSnapshot(LockedPosition, out ActorSnapshot snapshot))
            {
                HostAbandonPlacement(HoldCancelReason.EligibilityLost);
                return;
            }
            HoldRuleVerdict verdict = _activeRule.CanContinue(in snapshot);
            if (!verdict.Allowed)
            {
                _activeRule.AbandonPlacement(in snapshot);
                HoldCancelReason cancel = HoldReasonMapping.ToCancelReason(verdict.Reason, snapshot.Incapacitation);
                _context.NotifyDenied(Object.InputAuthority, InteractionDenial.TrapPlacementCanceled(cancel));
                NotifyWork(_activeKind, 0, TrapWorkOutcome.Canceled, HoldDenyReason.None, cancel);
                ClearPlacement();
                return;
            }

            _elapsed += Runner.DeltaTime;
            PlacementElapsed = _elapsed;
            if (_elapsed < _activeRule.HoldSeconds)
            {
                return;
            }

            // "Host는 2초 설치 완료 시점에 ... 다시 검증한다" — 완료 재검증·수량 소모·장부
            // 등록·잠금 해제까지 코어가 한다. 성공하면 실물을 잠긴 포즈에 스폰한다.
            Vector3 position = LockedPosition;
            Quaternion rotation = LockedRotation;
            if (_activeRule.TryCompletePlacement(in snapshot, out int placementId))
            {
                SpawnPlacedTrap(_activeKind, placementId, position, rotation);
                // 설치 성공의 기준 = 완료 재검증 통과·수량 소모·장부 등록(코어) + 실물 스폰(위) 까지 끝난 시점.
                NotifyWork(_activeKind, placementId, TrapWorkOutcome.Completed, HoldDenyReason.None, HoldCancelReason.None);
            }
            else
            {
                // 2초 뒤 재검증에서 떨어졌다 — 시작은 됐으니 거부가 아니라 취소다.
                NotifyWork(_activeKind, 0, TrapWorkOutcome.Canceled, HoldDenyReason.None, HoldCancelReason.EligibilityLost);
            }
            ClearPlacement();
        }

        // --- 미리보기 (입력 권한자 피어, 매 프레임) ---

        public override void Render()
        {
            ProbeContextIfMissing();
            if (Object == null || !Object.HasInputAuthority)
            {
                return;
            }
            Preview = ComputePreview();
            LogPreviewChange();
            // UI가 읽는 자리로 흘린다 — UI는 Fusion을 물지 않는 GetOut.Interaction만 참조한다.
            TrapPreviewFeed.Publish(gameObject.scene.handle, Preview);
            SendTileHint();
        }

        // <b>고스트가 고른 타일을 Host 에 알린다</b>(TrapSiteProbe.MeasureOnTileAt 주석 — 클라이언트만의 병).
        //
        // 타일이 바뀌었을 때, 그리고 같은 타일이라도 4분의 1초마다 다시 보낸다 — Host 는 신선한 것만 믿는다
        // (TileHintFreshTicks). 신뢰 채널이 필요 없는 값이라 비신뢰로 보낸다. Host 본인은 제 카메라로 재므로
        // 보낼 것이 없다.
        private const int TileHintResendTicks = 16;
        private const int TileHintFreshTicks = 64;
        private const float TileHintMaxOffsetMeters = 3.5f;
        private Vector3 _lastPreviewTop;   // 고스트가 고른 타일의 윗면 중심 — 힌트로 보내는 값
        private float _lastPreviewTrapGap;  // 로그용 — 가장 가까운 다른 함정 경계까지의 거리
        private Vector3 _sentHintTop;
        private int _sentHintTick = int.MinValue;
        private Vector3 _hintTop;
        private int _hintTick = int.MinValue;

        // <b>보내는 지점은 고스트가 고른 타일 한 장의 윗면 중심이다</b>(measurement.Point) — 구멍 묶음(TileBounds)의 중심이 아니다.
        // 묶음은 2×2 네 장이라 그 중심은 네 장이 만나는 모서리다. 예전에는 그 모서리를 보내서 Host 가 네 장 중 아무 타일이나
        // 골랐고, 고스트와 2m 어긋난 자리에 깔리거나 벽 쪽 타일이 골라져 초록인데도 거부됐다(클라 집주인 하네스 2026-09-28,
        // 사용자 실기 "고스트랑 안 맞다·설치 가능하다 해놓고 안 된다").
        // <b>실기 추적 로그</b>(2026-09-28 "바닥붕괴가 안 깔리는 곳이 있다"). 미리보기의 빨강 사유가 바뀌는 순간과 그때의 조준
        // 지점·서 있는 자리를 플레이어 로그에 남긴다. 초록↔빨강 깜빡임도 같은 줄로 드러난다. 사유가 같으면 안 찍는다.
        private HoldDenyReason _loggedPreviewReason = HoldDenyReason.None;
        private bool _loggedPreviewShown;
        private TrapKind _loggedPreviewKind;

        private void LogPreviewChange()
        {
            if (Preview.IsShown == _loggedPreviewShown && Preview.Reason == _loggedPreviewReason && Preview.Kind == _loggedPreviewKind)
            {
                return;
            }
            _loggedPreviewShown = Preview.IsShown; _loggedPreviewReason = Preview.Reason; _loggedPreviewKind = Preview.Kind;
            if (!Preview.IsShown)
            {
                return;
            }
            Debug.Log(string.Format("[TrapPreview] {0} {1} reason={2} ghost={3} me={4} eye={5} dir={6} tick={7} hole={8}/{9} trapGap={10:F2}",
                HasStateAuthority ? "host" : "client", Preview.Kind, Preview.IsValid ? "OK" : Preview.Reason.ToString(),
                Preview.Position.ToString("F2"), transform.position.ToString("F2"),
                _aim != null ? _aim.Origin.ToString("F2") : "-", _aim != null ? _aim.Direction.ToString("F2") : "-", Runner != null ? Runner.Tick.Raw : 0,
                _lastPreviewHasTile ? _lastPreviewTile.center.ToString("F2") : "-", _lastPreviewHasTile ? _lastPreviewTile.size.ToString("F2") : "-",
                _lastPreviewTrapGap));
        }

        private void SendTileHint()
        {
            if (HasStateAuthority || Runner == null || _context == null || _relay == null || !Preview.IsShown || IsPlacing
                || !_lastPreviewHasTile || !_context.TrapCatalog.TryGet(_relay.HeldTrapKind, out TrapDefinition definition)
                || !definition.RemovesSurface)
            {
                return;
            }
            Vector3 top = _lastPreviewTop;
            bool moved = (top - _sentHintTop).sqrMagnitude > 0.01f * 0.01f;
            if (!moved && Runner.Tick - _sentHintTick < TileHintResendTicks)
            {
                return;
            }
            _sentHintTop = top;
            _sentHintTick = Runner.Tick;
            RpcTileHint(top);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority, Channel = RpcChannel.Unreliable)]
        private void RpcTileHint(Vector3 tileTop)
        {
            _hintTop = tileTop;
            _hintTick = Runner.Tick;
        }

        // Host 측정 뒤에 클라이언트의 고스트 타일을 덧씌운다. 신선하고(1초 안), Host 가 겨눈 지점에서 너무 멀지
        // 않고(다른 방을 가리키는 값은 안 받는다), 실제로 놓을 수 있는 타일 위일 때만이다. 아니면 Host 측정 그대로.
        private TrapSiteMeasurement ApplyTileHint(in TrapDefinition definition, in TrapSiteMeasurement own, float radius,
            in TrapSiteProbeSettings settings)
        {
            if (!definition.RemovesSurface || Object.HasInputAuthority || _aim == null
                || Runner.Tick - _hintTick > TileHintFreshTicks || !_aim.TryGetPhysicsScene(out PhysicsScene physics))
            {
                return own;
            }
            Vector3 anchor = own.HasSite ? own.Point : DistanceOrigin;
            float allowed = own.HasSite ? TileHintMaxOffsetMeters : settings.AimRange;
            if (Vector3.Distance(anchor, _hintTop) > allowed)
            {
                return own;
            }
            TrapSiteMeasurement hinted = TrapSiteProbe.MeasureOnTileAt(_hintTop, transform, radius, in settings,
                _context != null ? _context.CollapseFootprintMeters : 0f, physics);
            return hinted.HasSite ? hinted : own;
        }

        // Host와 같은 측정(TrapSiteProbe)·같은 지점 판정(JudgeSite 정적)을 클라이언트 물리로 돌린다.
        // 배우 쪽 조건(재고·한도·운반)은 장부가 Host에만 있어 여기 없다 — 손에 함정이 있다는 사실(릴레이 복제,
        // Host가 매 틱 재검증)이 재고·운반은 이미 답한다. 진행 중이면 잠긴 자리(복제)를 그리고 사실만 다시 잰다.
        private TrapPlacementPreview ComputePreview()
        {
            if (_context == null || _relay == null || _aim == null || _relay.HeldSlot != HandSlot.Trap)
            {
                return TrapPlacementPreview.Hidden;
            }
            TrapKind kind = _relay.HeldTrapKind;
            if (!_context.TrapCatalog.TryGet(kind, out TrapDefinition definition))
            {
                return TrapPlacementPreview.Hidden;
            }
            TrapSiteProbeSettings probeSettings = _context.TrapSiteProbeSettings;
            float radius = DetectionRadiusFor(kind, in definition);
            Vector3 triggerCenter = _triggerCenters.TryGetValue(kind, out Vector3 cachedCenter) ? cachedCenter : Vector3.zero;
            bool locked = IsPlacing;
            Vector3 position;
            Quaternion rotation;
            TrapPlacementSite facts;
            if (locked)
            {
                position = LockedPosition;
                rotation = LockedRotation;
                if (!_aim.TryGetPhysicsScene(out PhysicsScene physics))
                {
                    return new TrapPlacementPreview(true, true, true, HoldDenyReason.None, kind, position, rotation, radius,
                        TrapPlacementPreview.DetectionCenterOf(position, rotation, triggerCenter), true);
                }
                // 잠긴 표면(콜라이더·분류)은 복제되지 않는다 — 잠기기 직전 프레임에 이 피어가 조준하던 표면을 쓴다.
                // 잠긴 뒤 표면 분류가 바뀌는 일은 없고(고정 지형), 지연으로 한 프레임 어긋나도 같은 바닥이다.
                facts = TrapSiteProbe.MeasureFacts(position, rotation * Vector3.up, _lastPreviewSurface, transform, radius, in probeSettings, physics);
                facts = new TrapPlacementSite(_lastPreviewSurfaceKind, facts.IsInBlockedZone, facts.DistanceToNearestTrapBoundary,
                    facts.DistanceToNearestOtherPlayer, facts.DetectionIntersectsBlockingGeometry, facts.ParentObjectId,
                    facts.HasSpaceBelow, facts.SurfaceSupportsFootprint, facts.SurfaceCarriesWall);
            }
            else
            {
                TrapSiteMeasurement measurement = MeasureFor(in definition, _aim, radius, in probeSettings, _lastPreviewSurface);
                position = measurement.Point;
                rotation = measurement.Rotation;
                if (!measurement.HasSite)
                {
                    return new TrapPlacementPreview(true, false, false, HoldDenyReason.NoPlacementSite, kind, position, rotation, radius,
                        TrapPlacementPreview.DetectionCenterOf(position, rotation, triggerCenter), true);
                }
                facts = measurement.Facts;
                _lastPreviewSurface = measurement.Surface;
                _lastPreviewSurfaceKind = facts.Surface;
                _lastPreviewHasTile = measurement.HasTile;
                _lastPreviewTile = measurement.TileBounds;
                _lastPreviewTop = measurement.Point;
                _lastPreviewTrapGap = facts.DistanceToNearestTrapBoundary;
            }
            int actorId = ActorIds.From(Object.InputAuthority);
            if (!_context.TryGetRole(actorId, out PlayerRole role))
            {
                role = PlayerRole.Homeowner;
            }
            _context.IncapacitationSource.TryGetIncapacitation(actorId, out IncapacitationKind incapacitation);
            ActorSnapshot actor = new ActorSnapshot(actorId, role, Vector3.Distance(DistanceOrigin, position), true,
                incapacitation, _context.MatchElapsedSeconds);
            HoldRuleVerdict verdict = TrapPlacementRule.JudgeSite(in definition, _context.TrapPlacementSettings, in actor, in facts);
            // 감지 형상: 중심은 실물 트리거의 월드 중심, 부착면 뒤쪽은 발동 제외(TrapSurfaceSide) — UI 가 그대로 그린다.
            // 구 밖의 부피까지 포함한 목록을 같이 싣는다(422) — 주먹의 박스·밀가루의 기둥.
            Vector3 detectionCenter = TrapPlacementPreview.DetectionCenterOf(position, rotation, triggerCenter);
            // 꺼질 타일의 발자국 — 타일 스냅 측정이 고른 타일. 잠긴 동안은 잠금 직전 프레임의 타일이다(표면과 같은 이유).
            return new TrapPlacementPreview(true, verdict.Allowed, locked, verdict.Reason, kind, position, rotation, radius,
                detectionCenter, true, ShapesFor(kind, position, rotation, radius, detectionCenter),
                _lastPreviewHasTile, _lastPreviewHasTile ? new Vector3(_lastPreviewTile.center.x, _lastPreviewTile.max.y, _lastPreviewTile.center.z) : default,
                _lastPreviewHasTile ? _lastPreviewTile.size : default);
        }

        // 잠금 직전 프레임의 표면(콜라이더·분류) — 잠긴 동안의 미리보기가 쓴다(위 주석).
        private Collider _lastPreviewSurface;
        private TrapSurfaceKind _lastPreviewSurfaceKind;
        // 잠금 직전 프레임에 스냅된 타일 — 붕괴만 참이다.
        private bool _lastPreviewHasTile;
        private Bounds _lastPreviewTile;

        // 종류에 맞는 측정 — 면을 없애는 종류(붕괴)는 자리를 꺼질 타일로 스냅한다(TrapSiteProbe.MeasureOnTile).
        // Host 의 사이트 소스(TryMeasureAimed)와 미리보기가 같은 갈래를 타야 잠긴 자리와 그려진 자리가 같다.
        // 발자국은 붕괴가 읽는 값 그대로 넘긴다 — 미리보기가 그릴 네모와 실제로 꺼질 묶음이
        // 같은 숫자에서 나와야 한다(FloorCollapseView.FootprintMeters 와 같은 자리).
        // stickTile — 직전 프레임의 고스트 타일. 조준점이 그 타일 언저리(20cm)에 머무는 동안은 옆 칸으로 안 넘어간다.
        // 경계에 조준점이 걸치면 카메라·예측 보정의 몇 cm 흔들림에 고스트가 2m 씩 왔다 갔다 했다(사용자 실기 2026-09-28
        // "가만있는데 고스트가 떨린다"). Host 의 확정 측정(TryMeasureAimed)은 붙임 없이 잰다 — 클라 힌트가 그 타일을 준다.
        private TrapSiteMeasurement MeasureFor(in TrapDefinition definition, AimProbe aim, float radius, in TrapSiteProbeSettings settings,
            Collider stickTile = null) =>
            definition.RemovesSurface
                ? TrapSiteProbe.MeasureOnTile(aim, transform, radius, in settings,
                    _context != null ? _context.CollapseFootprintMeters : 0f, stickTile)
                : TrapSiteProbe.Measure(aim, transform, radius, in settings);

        // --- ITrapSiteSource (Host, 자기 배우 전용) ---

        bool ITrapSiteSource.TryGetPlacementSite(int actorId, out TrapPlacementSite site)
        {
            if (!IsMine(actorId))
            {
                site = default;
                return false;
            }
            if (_locked)
            {
                // 자리는 잠겼고 사실만 다시 잰다 — 다가온 플레이어, 새로 깔린 함정이 완료 재검증에 보여야 한다.
                if (!_context.TrapCatalog.TryGet(_lockedKind, out TrapDefinition definition)
                    || !_aim.TryGetPhysicsScene(out PhysicsScene physics))
                {
                    site = default;
                    return false;
                }
                TrapPlacementSite facts = TrapSiteProbe.MeasureFacts(_lockedSite.Point, _lockedSite.Normal, _lockedSite.Surface,
                    transform, DetectionRadiusFor(_lockedKind, in definition), _context.TrapSiteProbeSettings, physics);
                // 표면 분류는 잠금 시점 값 — 잠긴 뒤 콜라이더가 사라졌어도(디스폰) 분류는 그대로다.
                // 아래 공간은 다시 잰 값을 그대로 실어야 한다 — 빠뜨리면 생성자 기본값 false 가 들어가
                // "아래 공간을 요구하는 종류"(붕괴)가 잠긴 뒤 매 틱 NoSpaceBelowTrap 으로 취소된다.
                // 시작은 되는데 완료가 안 되는 모양이라 화면에서는 게이지만 헛돈다(2026-09-13 실측).
                site = new TrapPlacementSite(_lockedSite.Facts.Surface, facts.IsInBlockedZone, facts.DistanceToNearestTrapBoundary,
                    facts.DistanceToNearestOtherPlayer, facts.DetectionIntersectsBlockingGeometry, facts.ParentObjectId,
                    facts.HasSpaceBelow, facts.SurfaceSupportsFootprint, facts.SurfaceCarriesWall);
                return true;
            }
            if (!TryMeasureAimed(CurrentKind, out TrapSiteMeasurement measurement) || !measurement.HasSite)
            {
                site = default;
                return false;
            }
            site = measurement.Facts;
            return true;
        }

        bool ITrapSiteSource.TryLockSite(int actorId)
        {
            if (!IsMine(actorId) || !TryMeasureAimed(CurrentKind, out TrapSiteMeasurement measurement) || !measurement.HasSite)
            {
                return false;
            }
            _locked = true;
            _lockedSite = measurement;
            _lockedKind = CurrentKind;
            LockedPosition = measurement.Point;
            LockedRotation = measurement.Rotation;
            return true;
        }

        void ITrapSiteSource.ReleaseSite(int actorId)
        {
            if (IsMine(actorId))
            {
                _locked = false;
            }
        }

        private bool IsMine(int actorId) => Object != null && actorId == PlacerActorId;

        // 지금 재야 할 종류 — 확정 요청 중이면 그 종류, 아니면 손에 든 종류.
        private TrapKind CurrentKind => _lockedKind != TrapKind.None ? _lockedKind : (_relay != null ? _relay.HeldTrapKind : TrapKind.None);

        // 같은 틱·같은 종류의 측정은 한 번만 — 스냅샷 대상점, 규칙의 지점 질문, 잠금이 전부 이 하나를 본다.
        private bool TryMeasureAimed(TrapKind kind, out TrapSiteMeasurement measurement)
        {
            if (_aimedTick == Runner.Tick && _aimedKind == kind)
            {
                measurement = _aimed;
                return true;
            }
            if (_aim == null || _context == null || !_context.TrapCatalog.TryGet(kind, out TrapDefinition definition))
            {
                measurement = default;
                return false;
            }
            float aimedRadius = DetectionRadiusFor(kind, in definition);
            _aimed = MeasureFor(in definition, _aim, aimedRadius, _context.TrapSiteProbeSettings);
            if (HasStateAuthority)
            {
                _aimed = ApplyTileHint(in definition, in _aimed, aimedRadius, _context.TrapSiteProbeSettings);
            }
            _aimedTick = Runner.Tick;
            _aimedKind = kind;
            measurement = _aimed;
            return true;
        }

        private void SpawnPlacedTrap(TrapKind kind, int placementId, Vector3 position, Quaternion rotation)
        {
            NetworkPlacedTrapAuthority prefab = FindPrefab(kind);
            if (prefab == null)
            {
                Debug.LogWarning($"[NetworkTrapPlacementAuthority] {kind} 실물 프리팹이 비어 있다 — 장부에만 기록됐다(배선 필요)");
                return;
            }
            NetworkObject spawned = Runner.Spawn(prefab.GetComponent<NetworkObject>(), position, rotation);
            spawned.GetComponent<NetworkPlacedTrapAuthority>().HostInitialize(placementId);
        }

        // 손에 들 외형을 빌려 주는 입구 — 설치된 실물 프리팹을 그대로 쓴다.
        //
        // 새 에셋을 만들지 않는 이유는 바닥 장비 외형을 빌리는 것과 같다: <b>같은 물건이라서다.</b>
        // 손에 든 레고와 바닥에 놓인 레고가 다르게 생기면 그게 버그다.
        //
        // 모든 피어에서 읽힌다 — 남이 든 함정도 내 화면에 보여야 하고, 이 표는 인스펙터에 박혀 있어
        // Host 전용 등록과 달리 어느 피어에서나 차 있다.
        public GameObject PlacedTrapVisual(TrapKind kind)
        {
            NetworkPlacedTrapAuthority prefab = FindPrefab(kind);
            return prefab != null ? prefab.gameObject : null;
        }

        private NetworkPlacedTrapAuthority FindPrefab(TrapKind kind)
        {
            if (_placedTrapPrefabs == null)
            {
                return null;
            }
            for (int i = 0; i < _placedTrapPrefabs.Length; i++)
            {
                if (_placedTrapPrefabs[i].Kind == kind)
                {
                    return _placedTrapPrefabs[i].Prefab;
                }
            }
            return null;
        }

        private void ClearPlacement()
        {
            _activeRule = null;
            _activeKind = TrapKind.None;
            _lockedKind = TrapKind.None;
            _elapsed = 0f;
            // 잠금은 규칙·취소 경로가 이미 풀었다(ReleaseSite). 여기서 한 번 더 내리는 것은 낡은 자리를 다음
            // 미리보기가 가리키는 사고를 막는 안전판이다.
            _locked = false;
            IsPlacing = false;
            PlacementElapsed = 0f;
        }

        private TrapPlacementRule GetRule(TrapKind kind)
        {
            if (_rules.TryGetValue(kind, out TrapPlacementRule rule))
            {
                return rule;
            }
            if (!_context.TrapCatalog.TryGet(kind, out TrapDefinition definition))
            {
                // 손에 든 종류가 카탈로그에 없다 — 정의 데이터 배선이 어긋난 것이라 조용히 무시하지 않는다.
                Debug.LogWarning($"[NetworkTrapPlacementAuthority] 카탈로그에 없는 함정 종류 {kind} — 설치 요청을 버린다(정의 등록 필요)", this);
                return null;
            }
            // 컨텍스트의 TrapSiteSource는 실물이 나중에 꽂혀도 같은 객체가 그때의 실물로 넘겨주는 전달자라,
            // 여기서 규칙에 붙잡아 둬도 낡은 스텁에 묶이지 않는다.
            rule = new TrapPlacementRule(
                _context.TrapPlacements, _context.TrapInventory, _context.TrapSiteSource, _context.MoneyBag,
                definition, _context.TrapPlacementSettings);
            _rules[kind] = rule;
            return rule;
        }

        private bool TryBuildSnapshot(Vector3 targetPosition, out ActorSnapshot snapshot)
        {
            return ActorSnapshotProbe.TryBuild(Runner, _context, Object.InputAuthority, targetPosition, null,
                InteractionLayers.Resolve(_sightBlockingLayers), _sightProbeHeight, _context.MatchElapsedSeconds, out snapshot,
                distanceOrigin: DistanceOrigin);
        }

        /// <summary>
        /// 설치 유효 거리를 재는 원점 — <b>조준이 나가는 자리와 같은 눈</b>이다.
        ///
        /// <para>
        /// <b>아바타 원점(발밑)으로 재면 천장에 못 단다.</b> 조준은 눈에서 나가는데 판정만 발밑에서
        /// 재면, 천장까지의 거리에 눈높이가 통째로 얹혀 「조준선에는 잡히는데 설치는 거부」인
        /// 구간이 생긴다. Game Main 실측(2026-09-18) 천장 454곳의 중앙값이 바닥에서 4.35m 이고
        /// 눈높이는 1.2m 라, 발밑 기준으로는 천장의 98.7%가 거리 미달이었다.
        /// </para>
        ///
        /// <para>
        /// 미리보기와 Host 판정이 <b>같은 원점</b>을 써야 한다 — 색과 판정이 갈리면 초록을 보고
        /// 누른 설치가 거부된다.
        /// </para>
        /// </summary>
        private Vector3 DistanceOrigin => _aim != null ? _aim.Origin : transform.position;
    }
}
