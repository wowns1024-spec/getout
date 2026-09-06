using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 함정 설치(배치 모드) 어댑터 — 플레이어 아바타 프리팹에 붙는다.
    //
    // 배치 모드는 릴레이의 "가장 가까운 대상" 라우팅 밖이다 — 대상이 오브젝트가 아니라
    // 조준 지점이고, 입력도 E가 아니라 배치 전용이다: 손에 함정을 들면(숫자키·함정 휠 → 릴레이의
    // HeldSlot) 그 순간이 설치 미리보기이고, 좌클릭이 설치 확정(배치 시작), 진행 중 우클릭이 취소,
    // 진행 중이 아닐 때 우클릭·숫자키는 집어넣기다(A안 확정 2026-09-06 — E 진입 단계를 두지 않는다).
    // 어떤 종류를 들었는지는 릴레이가 복제하고(HeldTrapKind), 여기는 배치 판정과 2초 타이머만 맡는다.
    // 지점 실측(ITrapSiteSource)은 아직 스텁이라 배선 전에는 시작이 전부 거부된다.
    //
    // 홀드 엔진 대신 자체 2초 타이머를 쓴다 — 원문의 "좌클릭 1회 → 2초 자동 진행"은
    // 키를 누르고 있는 홀드가 아니라 확정 후 자동 진행이고, 취소 입력이 기믹별이라
    // 뗌=취소 문법도 맞지 않는다(안건: 취소 입력은 기믹별로 정의).
    public sealed class NetworkTrapPlacementAuthority : NetworkBehaviour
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

        // 복제 상태 — 설치 진행 게이지 표시용.
        [Networked] public NetworkBool IsPlacing { get; private set; }
        [Networked] public float PlacementElapsed { get; private set; }

        private readonly Dictionary<TrapKind, TrapPlacementRule> _rules = new Dictionary<TrapKind, TrapPlacementRule>();
        private TrapPlacementRule _activeRule;
        private TrapKind _activeKind;
        private float _elapsed;
        private Vector3 _lockedPosition;
        private Quaternion _lockedRotation;

        private int PlacerActorId => ActorIds.From(Object.InputAuthority);

        public override void Spawned()
        {
            if (!HasStateAuthority)
            {
                return;
            }
            if (_context == null)
            {
                _context = InteractionLedgerContext.FindInScene(gameObject.scene);
            }
        }

        // 설치 확정(좌클릭) — 좌표는 이 순간 잠긴다(ITrapSiteSource.TryLockSite). 실물이
        // 놓일 월드 포즈는 실측자(배치 입력 해석)가 함께 전달한다 — 코어 지점(TrapPlacementSite)은
        // 판정 사실만 담고 좌표를 모르기 때문이다.
        public bool HostBeginPlacement(TrapKind kind, Vector3 worldPosition, Quaternion worldRotation)
        {
            if (!HasStateAuthority || _context == null)
            {
                return false;
            }
            if (_activeRule != null)
            {
                // 확정 뒤 2초 안의 재클릭 — 무응답이면 "눌렀는데 아무 일도 없다"라 사유를 돌려준다(게이지가 이미 돈다).
                _context.NotifyDenied(Object.InputAuthority, InteractionDenial.TrapPlacement(HoldDenyReason.AlreadyInProgress));
                return false;
            }
            TrapPlacementRule rule = GetRule(kind);
            if (rule == null)
            {
                return false;
            }
            if (!TryBuildSnapshot(worldPosition, out ActorSnapshot snapshot))
            {
                return false;
            }
            HoldRuleVerdict verdict = rule.TryBeginPlacement(in snapshot);
            if (!verdict.Allowed)
            {
                _context.NotifyDenied(Object.InputAuthority, InteractionDenial.TrapPlacement(verdict.Reason));
                return false;
            }
            _activeRule = rule;
            _activeKind = kind;
            _elapsed = 0f;
            _lockedPosition = worldPosition;
            _lockedRotation = worldRotation;
            IsPlacing = true;
            PlacementElapsed = 0f;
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
            ClearPlacement();
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || _activeRule == null)
            {
                return;
            }
            // 진행 중 매 틱 재검증 — 거리 이탈·피격·지점 사실 변화(다가온 플레이어 등)가 취소를 만든다.
            // 스냅샷 실패(역할 소실·명부 부재)는 홀드 베이스와 같은 자격 상실 취소다 — 통지 없이 게이지만 사라지지 않게.
            if (!TryBuildSnapshot(_lockedPosition, out ActorSnapshot snapshot))
            {
                HostAbandonPlacement(HoldCancelReason.EligibilityLost);
                return;
            }
            HoldRuleVerdict verdict = _activeRule.CanContinue(in snapshot);
            if (!verdict.Allowed)
            {
                _activeRule.AbandonPlacement(in snapshot);
                _context.NotifyDenied(Object.InputAuthority,
                    InteractionDenial.TrapPlacementCanceled(HoldReasonMapping.ToCancelReason(verdict.Reason, snapshot.Incapacitation)));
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
            if (_activeRule.TryCompletePlacement(in snapshot, out int placementId))
            {
                SpawnPlacedTrap(_activeKind, placementId);
            }
            ClearPlacement();
        }

        private void SpawnPlacedTrap(TrapKind kind, int placementId)
        {
            NetworkPlacedTrapAuthority prefab = FindPrefab(kind);
            if (prefab == null)
            {
                Debug.LogWarning($"[NetworkTrapPlacementAuthority] {kind} 실물 프리팹이 비어 있다 — 장부에만 기록됐다(배선 필요)");
                return;
            }
            NetworkObject spawned = Runner.Spawn(prefab.GetComponent<NetworkObject>(), _lockedPosition, _lockedRotation);
            spawned.GetComponent<NetworkPlacedTrapAuthority>().HostInitialize(placementId);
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
            _elapsed = 0f;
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
                InteractionLayers.Resolve(_sightBlockingLayers), _sightProbeHeight, _context.MatchElapsedSeconds, out snapshot);
        }
    }
}
