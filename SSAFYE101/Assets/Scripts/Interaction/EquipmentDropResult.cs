namespace GetOut.Interaction
{
    // 일반 장비 자발적 드롭 판정의 결과.
    public readonly struct EquipmentDropResult
    {
        public readonly bool Allowed;
        public readonly EquipmentDropDenyReason Reason;

        // 바닥으로 옮겨진 장비의 ItemId. 어댑터는 이 인스턴스를 유효 바닥에 생성한다.
        public readonly int DroppedItemId;

        private EquipmentDropResult(bool allowed, EquipmentDropDenyReason reason, int droppedItemId)
        {
            Allowed = allowed;
            Reason = reason;
            DroppedItemId = droppedItemId;
        }

        public static EquipmentDropResult Allow(int droppedItemId) =>
            new EquipmentDropResult(true, EquipmentDropDenyReason.None, droppedItemId);

        public static EquipmentDropResult Deny(EquipmentDropDenyReason reason) =>
            new EquipmentDropResult(false, reason, 0);
    }
}
