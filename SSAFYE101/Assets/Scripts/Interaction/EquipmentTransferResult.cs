namespace GetOut.Interaction
{
    // 가위 전달 판정의 결과.
    public readonly struct EquipmentTransferResult
    {
        public readonly bool Allowed;
        public readonly EquipmentTransferDenyReason Reason;

        // 손을 옮긴 가위의 ItemId. 인스턴스는 그대로고 소유자만 바뀐다.
        public readonly int TransferredItemId;

        private EquipmentTransferResult(bool allowed, EquipmentTransferDenyReason reason, int transferredItemId)
        {
            Allowed = allowed;
            Reason = reason;
            TransferredItemId = transferredItemId;
        }

        public static EquipmentTransferResult Allow(int transferredItemId) =>
            new EquipmentTransferResult(true, EquipmentTransferDenyReason.None, transferredItemId);

        public static EquipmentTransferResult Deny(EquipmentTransferDenyReason reason) =>
            new EquipmentTransferResult(false, reason, 0);
    }
}
