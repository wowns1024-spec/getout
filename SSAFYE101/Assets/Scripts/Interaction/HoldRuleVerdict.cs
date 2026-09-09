namespace GetOut.Interaction
{
    // 기믹 규칙의 판정 결과. 허용/거부와 거부 사유를 함께 담는다.
    public readonly struct HoldRuleVerdict
    {
        public readonly bool Allowed;
        public readonly HoldDenyReason Reason;

        private HoldRuleVerdict(bool allowed, HoldDenyReason reason)
        {
            Allowed = allowed;
            Reason = reason;
        }

        public static HoldRuleVerdict Allow() => new HoldRuleVerdict(true, HoldDenyReason.None);
        public static HoldRuleVerdict Deny(HoldDenyReason reason) => new HoldRuleVerdict(false, reason);
    }
}
