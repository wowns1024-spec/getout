namespace GetOut.Interaction
{
    // 금고 조작 권한 요청의 판정 결과. 자동차 탑승(CarBoardingResult)·돈보따리 획득과
    // 같은 모양이다 — 즉시형 기믹은 판정과 결과를 한 번에 돌려준다.
    public readonly struct SafeOperationResult
    {
        public readonly bool Allowed;
        public readonly SafeOperationDenyReason Reason;

        private SafeOperationResult(bool allowed, SafeOperationDenyReason reason)
        {
            Allowed = allowed;
            Reason = reason;
        }

        public static SafeOperationResult Allow() =>
            new SafeOperationResult(true, SafeOperationDenyReason.None);

        public static SafeOperationResult Deny(SafeOperationDenyReason reason) =>
            new SafeOperationResult(false, reason);
    }
}
