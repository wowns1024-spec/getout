using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // IHoldAuthority 요청-승인 구조의 네트워크 어댑터 (수직 관통 1호: 하수구 탈출).
    //
    // 판정과 상태 확정은 전부 Host(StateAuthority)에서 일어난다. 클라이언트는
    // 입력으로 시작/취소 의사를 전달만 하고, 결과는 [Networked] 상태 복제로 받아본다.
    // (입력을 이 메서드 호출로 해석하는 어댑터는 후속 작업 — 아래 진입점 주석 참고.)
    // 규칙·시간 전이·선점 예약은 오프라인 코어(SewerEscapeRule / HoldInteractionTracker /
    // LocalHoldAuthority)를 그대로 재사용한다 — 이 클래스는 운반과 시간 공급만 담당한다.
    public sealed class NetworkHoldAuthority : NetworkBehaviour
    {
        // [테스트전용] 실값 미정. GAME_RULES: "정확히 2초" / 유효 거리.
        // 규칙 코드가 아니라 설정 공급 지점이므로 인스펙터 기본값으로 둔다.
        [SerializeField] private float _holdSeconds = 2f;
        [SerializeField] private float _maxInteractDistance = 3f;
        // GAME_RULES: 본게임 5분(300초) 개방 · 6분(360초) 경찰 도착.
        [SerializeField] private float _escapeOpensAtSeconds = 300f;
        [SerializeField] private float _escapeClosesAtSeconds = 360f;
        // [테스트전용] 경기 타이머의 주인이 아직 없다 — 창 안의 고정값으로 대체 공급.
        // 타이머 소유자가 정해지면 실측 경과 시간으로 교체한다.
        [SerializeField] private float _matchElapsedSecondsStub = 330f;

        // 공유 장부·역할 공급의 합성 지점. 비워두면 Spawned가 씬에서 찾고, 그래도 없으면
        // [테스트전용] 통과값 경로로 동작한다(기존 단독 검증 씬 보존).
        [SerializeField] private InteractionLedgerContext _context;
        // 시야를 막는 환경 장애물 레이어. "플레이어 충돌체 제외" 기준은 마스크로 표현한다 —
        // 플레이어 레이어를 여기 넣지 않는 것이 그 해석이다. [테스트전용] 초기값 0(빈 마스크)은
        // 아무것도 막지 않아 기존 통과값과 같다 — 씬 배선 때 환경 레이어를 지정한다.
        [SerializeField] private LayerMask _sightBlockingLayers;
        // [테스트전용] 시야 탐침의 눈높이(아바타 발 기준). 실값은 아바타 실물에 맞춘다.
        [SerializeField] private float _sightProbeHeight = 1f;

        // 복제 상태 — 클라이언트 표시용. 확정은 Host만 한다.
        [Networked] public PlayerRef Holder { get; private set; }
        [Networked] public float ReplicatedElapsedSeconds { get; private set; }
        [Networked] public NetworkBool IsUsed { get; private set; }

        public float RequiredSeconds => _holdSeconds;
        public bool HasHolder => Holder != PlayerRef.None;

        // Host 전용 코어. 클라이언트에서는 만들지 않는다 — 판정 코드가 두 곳에서 도는 것을 막는다.
        private LocalHoldAuthority _reservations;
        private HoldInteractionTracker _tracker;
        private SewerEscapeRule _rule;

        private int TargetId => unchecked((int)Object.Id.Raw);

        public override void Spawned()
        {
            if (!HasStateAuthority)
            {
                return;
            }
            if (_context == null)
            {
                _context = FindFirstObjectByType<InteractionLedgerContext>();
            }
            _reservations = new LocalHoldAuthority();
            _tracker = new HoldInteractionTracker(_reservations);
            _rule = new SewerEscapeRule(
                new SewerEscapeSettings(_holdSeconds, _maxInteractDistance),
                new EscapeTimeWindow(_escapeOpensAtSeconds, _escapeClosesAtSeconds));
        }

        // Host 전용 진입점. 클라이언트의 홀드 의사는 RPC가 아니라 Fusion 입력으로 전달되고,
        // Host 측에서 입력 틱마다 이 메서드를 부르는 구조다. 그 입력 해석 어댑터가
        // InteractionInputRelay다 — 아바타의 PlayerInputData에서 상호작용 버튼을 읽어
        // 이 메서드를 부른다. 입력 수집(클라이언트) 자체는 Player 담당 몫.
        // (현재 이 프로젝트에서는 위빙된 RPC 호출이 즉시 MethodAccessException으로 죽는다 —
        //  프로젝트 전체에서 재현되는 관측 사실이고, 원인은 Network 파트가 확인 중.
        //  정리 전까지 RPC 금지.)
        // 거부는 무응답이다 — 거부 사유 전달(UI 문구)은 UI 계약과 함께 후속으로 정한다.
        public void HostRequestBeginHold(PlayerRef requester)
        {
            // 선점 규칙: 먼저 유효하게 시작한 한 명만 예약을 가진다.
            if (!HasStateAuthority || _tracker == null || _tracker.State == HoldState.Holding)
            {
                return;
            }

            // 스냅샷 구성 실패 = 역할 미확정(Unassigned)·명부 부재 — 요청 거부(무응답).
            if (!TryBuildSnapshot(requester, out ActorSnapshot snapshot))
            {
                return;
            }
            if (!_rule.CanBegin(in snapshot).Allowed)
            {
                return;
            }

            if (!_tracker.TryStart(new HoldRequest(requester.PlayerId, TargetId), _rule.HoldSeconds))
            {
                return;
            }

            Holder = requester;
            ReplicatedElapsedSeconds = 0f;
        }

        // 상호작용 키 해제에 의한 취소. 예약자가 아닌 요청은 무시한다 (멱등).
        public void HostRequestCancelHold(PlayerRef requester)
        {
            if (!HasStateAuthority || _tracker == null || requester != Holder)
            {
                return;
            }
            CancelHold(HoldCancelReason.InputReleased);
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || _tracker == null || _tracker.State != HoldState.Holding)
            {
                return;
            }

            // GAME_RULES: 시작 후에도 거리 이탈·상태이상이면 취소 — 매 틱 재검증.
            // 역할은 세션 중 불변 전제라 여기서 실패할 일이 없지만, 생기면 자격 상실로 끊는다.
            if (!TryBuildSnapshot(Holder, out ActorSnapshot snapshot))
            {
                CancelHold(HoldCancelReason.EligibilityLost);
                return;
            }
            HoldRuleVerdict verdict = _rule.CanContinue(in snapshot);
            if (!verdict.Allowed)
            {
                CancelHold(HoldReasonMapping.ToCancelReason(verdict.Reason, snapshot.Incapacitation));
                return;
            }

            HoldState state = _tracker.Tick(Runner.DeltaTime);
            ReplicatedElapsedSeconds = _tracker.ElapsedSeconds;

            if (state == HoldState.Completed)
            {
                // "예약자의 상호작용이 취소되면 하수구를 소모하지 않고" — 소모 확정은 완료 경로뿐.
                _rule.MarkUsed();
                IsUsed = true;
                ClearHolder();
            }
            else if (state == HoldState.Canceled)
            {
                ClearHolder();
            }
        }

        private void CancelHold(HoldCancelReason reason)
        {
            _tracker.Cancel(reason);
            ClearHolder();
        }

        private void ClearHolder()
        {
            Holder = PlayerRef.None;
            ReplicatedElapsedSeconds = 0f;
        }

        // 거짓 반환 = 역할 미확정·명부 부재 — 호출자가 요청 거부(시작)나 자격 상실 취소(지속)로 처리.
        private bool TryBuildSnapshot(PlayerRef player, out ActorSnapshot snapshot)
        {
            // 거리 실측. 아바타가 없으면(접속 종료 등) 거리 무한대 → 거리 이탈 취소로 수렴.
            float distance = float.MaxValue;
            bool hasLineOfSight = true;
            if (Runner.TryGetPlayerObject(player, out NetworkObject avatar) && avatar != null)
            {
                Vector3 eye = avatar.transform.position + Vector3.up * _sightProbeHeight;
                distance = Vector3.Distance(avatar.transform.position, transform.position);
                // 시야 실측 — 눈높이에서 대상까지 환경 장애물 라인캐스트. 빈 마스크면 통과값.
                hasLineOfSight = !Physics.Linecast(eye, transform.position, _sightBlockingLayers);
            }

            // 역할·장비는 컨텍스트가 공급한다. 컨텍스트 미배선이면 [테스트전용] 통과값 경로
            // (역할 Thief·장비 None — 단독 검증 씬 보존. None은 장비 조건 기믹에선 전부-거부값).
            PlayerRole role = PlayerRole.Thief;
            EquipmentFlags equipment = EquipmentFlags.None;
            if (_context != null)
            {
                if (!_context.TryGetRole(player.PlayerId, out role))
                {
                    snapshot = default;
                    return false;
                }
                equipment = _context.Equipment.GetEquipmentFlags(player.PlayerId);
            }

            // [테스트전용] 상태이상은 Player 파트 공급(IncapacitationKind 종류 구분) 대기 — 통과값.
            snapshot = new ActorSnapshot(
                player.PlayerId,
                role,
                distance,
                hasLineOfSight,
                IncapacitationKind.None,
                _matchElapsedSecondsStub,
                equipment);
            return true;
        }

    }
}
