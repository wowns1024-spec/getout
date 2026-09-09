namespace GetOut.Interaction
{
    // 자발적 내려놓기 요청의 판정 결과.
    public readonly struct MoneyBagDropResult
    {
        public readonly bool Allowed;
        public readonly MoneyBagDropDenyReason Reason;

        private MoneyBagDropResult(bool allowed, MoneyBagDropDenyReason reason)
        {
            Allowed = allowed;
            Reason = reason;
        }

        public static MoneyBagDropResult Allow() =>
            new MoneyBagDropResult(true, MoneyBagDropDenyReason.None);

        public static MoneyBagDropResult Deny(MoneyBagDropDenyReason reason) =>
            new MoneyBagDropResult(false, reason);
    }
}
