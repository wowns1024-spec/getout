namespace GetOut.Interaction
{
    // 홀드 하나가 어떻게 끝났나. Host 가 정한다.
    public enum HoldOutcome : byte
    {
        Completed = 0, // 끝까지 채웠고 커밋까지 됐다(탈출 확정·속박 확정·회수 확정 …)
        Canceled,      // 시작은 됐는데 끊겼다 — 키 뗌·거리 이탈·피격·넉백·상태이상·자격 상실
        Denied,        // 시작조차 안 됐다 — 자격·거리·대상 상태
    }

    // 홀드 시도 하나의 결과.
    //
    // <b>왜 따로 내나.</b> 진행률(InteractionHold)이 사라지는 것으로는 성공을 알 수 없다 — 성공·취소·
    // 대상 소멸·플레이어 정리가 전부 같은 모양으로 보인다(UI 지적 2026-09-16). 끝난 이유는 Host 만 안다.
    //
    // <b>시도 번호(AttemptId)가 진행률과 결과를 잇는다.</b> 번호는 <b>요청을 받은 순간</b> 발급된다 —
    // 시작에 성공하면 그 번호가 진행률에 실려 나가고, 시작이 거부되면 진행률은 한 번도 안 뜨고 결과만
    // 그 번호로 온다. 그래서 「지금 차오르는 그것」과 「방금 온 결과」가 같은 것인지 번호로 가릴 수 있고,
    // 같은 대상에 연달아 시도해도 섞이지 않는다.
    //
    // 번호는 <b>경기(러너) 안에서 1부터 단조 증가</b>한다. 0 은 「결과 없음」이다.
    public readonly struct InteractionHoldResult
    {
        public readonly int AttemptId;

        // 무엇을 대상으로 한 시도였나 — 진행률과 같은 어휘다(InteractableKind + 식별값).
        public readonly InteractableKind Target;
        public readonly int TargetId;

        public readonly HoldOutcome Outcome;

        public readonly HoldDenyReason DenyReason;     // Outcome == Denied 일 때만 의미가 있다
        public readonly HoldCancelReason CancelReason; // Outcome == Canceled 일 때만 의미가 있다

        public InteractionHoldResult(int attemptId, InteractableKind target, int targetId, HoldOutcome outcome,
            HoldDenyReason denyReason, HoldCancelReason cancelReason)
        {
            AttemptId = attemptId;
            Target = target;
            TargetId = targetId;
            Outcome = outcome;
            DenyReason = denyReason;
            CancelReason = cancelReason;
        }

        public bool HasValue => AttemptId > 0;

        public static InteractionHoldResult None => default;
    }
}
