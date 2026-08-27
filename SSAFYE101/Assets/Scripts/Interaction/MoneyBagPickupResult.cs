namespace GetOut.Interaction
{
    // 돈보따리 획득 요청의 판정 결과. 자동차 탑승(CarBoardingResult)과 같은 모양이다 —
    // 즉시형 기믹은 판정과 결과를 한 번에 돌려준다.
    public readonly struct MoneyBagPickupResult
    {
        public readonly bool Allowed;
        public readonly MoneyBagPickupDenyReason Reason;

        private MoneyBagPickupResult(bool allowed, MoneyBagPickupDenyReason reason)
        {
            Allowed = allowed;
            Reason = reason;
        }

        public static MoneyBagPickupResult Allow() =>
            new MoneyBagPickupResult(true, MoneyBagPickupDenyReason.None);

        public static MoneyBagPickupResult Deny(MoneyBagPickupDenyReason reason) =>
            new MoneyBagPickupResult(false, reason);
    }
}
