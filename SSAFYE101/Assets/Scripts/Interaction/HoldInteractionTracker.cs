using System;

namespace GetOut.Interaction
{
    // "정확히 N초 홀드" 상호작용의 공통 상태 기계.
    // 대기 → 진행(경과 누적) → 완료 / 취소(사유·진행도 초기화) 전이만 담당하고,
    // 취소 사유 감지(입력·거리·상태이상)와 시간 공급(Tick)은 호출 측이 담당한다.
    // MonoBehaviour·Fusion에 의존하지 않아 EditMode 테스트로 전 규칙을 검증한다.
    public sealed class HoldInteractionTracker
    {
        private readonly IHoldAuthority _authority;

        public HoldState State { get; private set; } = HoldState.Idle;
        public HoldCancelReason LastCancelReason { get; private set; } = HoldCancelReason.None;
        public float RequiredSeconds { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public HoldRequest CurrentRequest { get; private set; }

        public float Progress01 =>
            State == HoldState.Holding && RequiredSeconds > 0f
                ? Math.Min(ElapsedSeconds / RequiredSeconds, 1f)
                : (State == HoldState.Completed ? 1f : 0f);

        public HoldInteractionTracker(IHoldAuthority authority)
        {
            _authority = authority ?? throw new ArgumentNullException(nameof(authority));
        }

        // 홀드 시작. 진행 중이 아닐 때만 시작할 수 있고, 예약 실패 시 ReservationLost로 즉시 취소 상태가 된다.
        public bool TryStart(HoldRequest request, float requiredSeconds)
        {
            if (requiredSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(requiredSeconds), "홀드 시간은 0보다 커야 한다.");
            }

            if (State == HoldState.Holding)
            {
                return false;
            }

            if (!_authority.TryBeginHold(request))
            {
                State = HoldState.Canceled;
                LastCancelReason = HoldCancelReason.ReservationLost;
                ElapsedSeconds = 0f;
                return false;
            }

            CurrentRequest = request;
            RequiredSeconds = requiredSeconds;
            ElapsedSeconds = 0f;
            LastCancelReason = HoldCancelReason.None;
            State = HoldState.Holding;
            return true;
        }

        // 경과 시간을 누적한다. N초 도달 시 완료 재검증을 거쳐 Completed 또는 CompletionRejected로 확정한다.
        public HoldState Tick(float deltaSeconds)
        {
            if (deltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), "경과 시간은 음수일 수 없다.");
            }

            if (State != HoldState.Holding)
            {
                return State;
            }

            ElapsedSeconds += deltaSeconds;
            if (ElapsedSeconds < RequiredSeconds)
            {
                return State;
            }

            if (_authority.ValidateCompletion(CurrentRequest))
            {
                State = HoldState.Completed;
                _authority.ReleaseHold(CurrentRequest);
            }
            else
            {
                State = HoldState.Canceled;
                LastCancelReason = HoldCancelReason.CompletionRejected;
                ElapsedSeconds = 0f;
            }
            return State;
        }

        // 공통 취소 규칙: 어떤 사유든 진행도를 초기화하고 예약을 즉시 해제한다 (하수구 규칙).
        public void Cancel(HoldCancelReason reason)
        {
            if (State != HoldState.Holding)
            {
                return;
            }

            State = HoldState.Canceled;
            LastCancelReason = reason;
            ElapsedSeconds = 0f;
            _authority.ReleaseHold(CurrentRequest);
        }
    }
}
