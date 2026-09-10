namespace GetOut.Interaction
{
    // 문 여닫기 판정의 결과.
    public readonly struct DoorOperationResult
    {
        public readonly bool Allowed;
        public readonly DoorOperationDenyReason Reason;

        // 승인 시 문이 도달한 상태. 거부 시에는 의미 없다 — 현재 상태는 장부(IsOpen)가 답한다.
        public readonly bool IsOpenNow;

        private DoorOperationResult(bool allowed, DoorOperationDenyReason reason, bool isOpenNow)
        {
            Allowed = allowed;
            Reason = reason;
            IsOpenNow = isOpenNow;
        }

        public static DoorOperationResult Allow(bool isOpenNow) =>
            new DoorOperationResult(true, DoorOperationDenyReason.None, isOpenNow);

        public static DoorOperationResult Deny(DoorOperationDenyReason reason) =>
            new DoorOperationResult(false, reason, false);
    }
}
