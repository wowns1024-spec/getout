using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 함정 설치(배치 모드) 어댑터 — 플레이어 아바타 프리팹에 붙는다.
    //
    // 배치 모드는 릴레이의 "가장 가까운 대상" 라우팅 밖이다 — 대상이 오브젝트가 아니라
    // 조준 지점이고, 입력도 E가 아니라 배치 전용이다: 우클릭이 설치 모드를 켜고 종류를 돌리고
    // 끈다, 좌클릭이 설치 확정(배치 시작), 진행 중 우클릭이 취소(2026-09-06 확정). 설치 모드가
    // 따로 있는 이유: 기본 무기가 전원에게 지급되는 판에서 "든 것이 무기면 공격"만으로는 집주인의
    // 좌클릭이 언제나 마취총 발사가 되어 설치에 닿을 길이 없었다. 지점 실측(ITrapSiteSource)은
    // 아직 스텁이라 배선 전에는 시작이 전부 거부된다.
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
        // 설치 모드와 선택 종류 — HUD가 읽는다("선택된 함정" 표시). 확정은 Host가 한다.
        [Networked] public NetworkBool IsTrapModeActive { get; private set; }
        [Networked] public byte SelectedKindState { get; private set; }

        public TrapKind SelectedKind => (TrapKind)SelectedKindState;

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
            if (!HasStateAuthority || _context == null || _activeRule != null)
            {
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

        // 배치 취소(우클릭)·피격 사건 공용 입구. "유효하지 않으면 설치를 취소하고 수량을
        // 소모하지 않는다" — 취소 경로는 소모가 없다. 사유는 호출자가 안다(우클릭=InputReleased,
        // 피격=Damaged 등) — 통지에 그대로 실린다.
        public void HostAbandonPlacement(HoldCancelReason reason = HoldCancelReason.InputReleased)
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

        // 우클릭 한 번의 뜻(순서가 문법이다): 설치 진행 중이면 취소 → 모드 꺼짐이면 첫 보유 종류로 켜기 →
        // 켜져 있으면 다음 보유 종류 → 마지막 종류 다음은 모드 끄기. 보유 종류가 없으면 켜지지 않는다
        // (도둑·빈손 집주인 — NoTrapCarried 통지). 종류 선택 UI 없이 버튼 하나로 3종을 고르는 길이다.
        public void HostCycleTrapMode()
        {
            if (!HasStateAuthority || _context == null)
            {
                return;
            }
            if (_activeRule != null)
            {
                HostAbandonPlacement();
                return;
            }
            int actorId = PlacerActorId;
            TrapKind next = TrapSelection.NextCarriedKind(
                _context.TrapInventory, actorId, IsTrapModeActive ? SelectedKind : TrapKind.None);
            if (next == TrapKind.None)
            {
                if (!IsTrapModeActive)
                {
                    _context.NotifyDenied(Object.InputAuthority, InteractionDenial.Input(InputDenyReason.NoTrapCarried));
                }
                ExitTrapMode();
                return;
            }
            IsTrapModeActive = true;
            SelectedKindState = (byte)next;
        }

        // 좌클릭이 놓을 종류. 모드가 꺼져 있으면 거짓(좌클릭은 공격). 선택 종류가 다 떨어졌으면 다음 보유
        // 종류로 넘어가고, 어느 종류도 없으면 모드를 끄고 거짓 — 호출자가 NoTrapCarried를 알린다.
        public bool TryGetKindToPlace(out TrapKind kind)
        {
            kind = TrapKind.None;
            if (!HasStateAuthority || _context == null || !IsTrapModeActive)
            {
                return false;
            }
            int actorId = PlacerActorId;
            if (_context.TrapInventory.CountOf(actorId, SelectedKind) > 0)
            {
                kind = SelectedKind;
                return true;
            }
            kind = TrapSelection.NextCarriedKind(_context.TrapInventory, actorId, SelectedKind);
            if (kind == TrapKind.None)
            {
                kind = TrapSelection.NextCarriedKind(_context.TrapInventory, actorId, TrapKind.None);
            }
            if (kind == TrapKind.None)
            {
                ExitTrapMode();
                return false;
            }
            SelectedKindState = (byte)kind;
            return true;
        }

        private void ExitTrapMode()
        {
            IsTrapModeActive = false;
            SelectedKindState = (byte)TrapKind.None;
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || _activeRule == null)
            {
                return;
            }
            // 진행 중 매 틱 재검증 — 거리 이탈·피격·지점 사실 변화(다가온 플레이어 등)가 취소를 만든다.
            if (!TryBuildSnapshot(_lockedPosition, out ActorSnapshot snapshot))
            {
                _context.TrapSiteSource.ReleaseSite(PlacerActorId);
                ClearPlacement();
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
                return null; // 미등록 종류의 설치 요청 — 무응답 거부
            }
            rule = new TrapPlacementRule(
                _context.TrapPlacements, _context.TrapInventory, _context.TrapSiteSource,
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
