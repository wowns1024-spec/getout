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
            _reservations = new LocalHoldAuthority();
            _tracker = new HoldInteractionTracker(_reservations);
            _rule = new SewerEscapeRule(
                new SewerEscapeSettings(_holdSeconds, _maxInteractDistance),
                new EscapeTimeWindow(_escapeOpensAtSeconds, _escapeClosesAtSeconds));
        }

        // Host 전용 진입점. 클라이언트의 홀드 의사는 RPC가 아니라 Fusion 입력으로 전달되고,
        // Host 측에서 입력 틱마다 이 메서드를 부르는 구조다. 그 입력 해석 어댑터는 아직 없다 —
        // 관통 검증 때 쓴 코드(TestNetworkInput·TestPlayerAvatar)는 일회용이라 삭제했고
        // (MR !34의 f7a48165에 보존), 정식 어댑터는 Network 파트 입력 구조체 착륙 후 붙인다.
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

            ActorSnapshot snapshot = BuildSnapshot(requester);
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
            ActorSnapshot snapshot = BuildSnapshot(Holder);
            HoldRuleVerdict verdict = _rule.CanContinue(in snapshot);
            if (!verdict.Allowed)
            {
                CancelHold(MapDenyToCancel(verdict.Reason, snapshot.Incapacitation));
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

        private ActorSnapshot BuildSnapshot(PlayerRef player)
        {
            // 거리만 실측한다. 아바타가 없으면(접속 종료 등) 거리 무한대 → 거리 이탈 취소로 수렴.
            float distance = float.MaxValue;
            if (Runner.TryGetPlayerObject(player, out NetworkObject avatar) && avatar != null)
            {
                distance = Vector3.Distance(avatar.transform.position, transform.position);
            }

            // [테스트전용] 역할·시야·상태이상은 담당 파트 어댑터가 아직 없어 통과값으로 둔다.
            // 역할은 Network FinalRole 매핑, 시야·상태이상은 Player 어댑터가 붙으면 실측으로 교체.
            return new ActorSnapshot(
                player.PlayerId,
                PlayerRole.Thief,
                distance,
                hasLineOfSight: true,
                IncapacitationKind.None,
                _matchElapsedSecondsStub);
        }

        // 거부 사유(왜 안 되나) → 취소 사유(왜 끊겼나) 변환. 홀드형 기믹 공통의 유일한 변환 지점.
        // 상태이상은 HoldDenyReason이 종류를 싣지 않으므로 스냅샷의 종류로 복원한다 —
        // 수면(좌석 유지)과 기절(강제 하차)을 구분해야 하는 소비자가 있기 때문 (자동차 승계).
        private static HoldCancelReason MapDenyToCancel(HoldDenyReason reason, IncapacitationKind incapacitation)
        {
            switch (reason)
            {
                case HoldDenyReason.TooFar:
                    return HoldCancelReason.OutOfRange;
                case HoldDenyReason.ActorIncapacitated:
                    switch (incapacitation)
                    {
                        case IncapacitationKind.Asleep:
                            return HoldCancelReason.Sleep;
                        case IncapacitationKind.KnockedOut:
                            return HoldCancelReason.Stunned;
                        default:
                            return HoldCancelReason.Incapacitated;
                    }
                case HoldDenyReason.TargetAlreadyUsed:
                case HoldDenyReason.TargetNotRestrained:
                    // 대상 쪽 사정으로 무의미해진 홀드 — "대상이 더 이상 유효하지 않음"
                    return HoldCancelReason.TargetInvalid;
                case HoldDenyReason.EscapeNotOpen:
                case HoldDenyReason.EscapeClosed:
                    // 진행 중 취소는 사실상 마감뿐이다 (개방 전에는 시작 자체가 거부되고
                    //  경과 시간은 되돌아가지 않는다) — "6분 시점 미완료 상호작용 즉시 취소".
                    return HoldCancelReason.EscapeClosed;
                case HoldDenyReason.NotAboard:
                case HoldDenyReason.NoDepartureAuthority:
                case HoldDenyReason.MissingEquipment:
                case HoldDenyReason.ActorRestrained:
                    // 대상은 멀쩡한데 배우의 자격이 사라진 경우 — TargetInvalid로 뭉개면
                    // "탑승 유지·재시도 가능"(GAME_RULES)과 반대 안내가 나간다.
                    return HoldCancelReason.EligibilityLost;
                default:
                    return HoldCancelReason.TargetInvalid;
            }
        }
    }
}
