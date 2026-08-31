namespace GetOut.Interaction
{
    // 즉시형 장비 획득 판정의 결과.
    public readonly struct EquipmentPickupResult
    {
        public readonly bool Allowed;
        public readonly EquipmentPickupDenyReason Reason;

        // 자동 교환으로 함께 바닥에 떨어진 기존 장비의 ItemId. 0이면 교환 없이 빈 칸에
        // 들어갔다. 0이 아니면 어댑터는 해당 인스턴스를 획득 지점의 유효 표면에 생성해야
        // 한다 — 장부는 이미 바닥으로 옮겨 두었고 위치는 맵 층의 일이다.
        public readonly int ExchangedItemId;

        private EquipmentPickupResult(bool allowed, EquipmentPickupDenyReason reason, int exchangedItemId)
        {
            Allowed = allowed;
            Reason = reason;
            ExchangedItemId = exchangedItemId;
        }

        public static EquipmentPickupResult Allow(int exchangedItemId = 0) =>
            new EquipmentPickupResult(true, EquipmentPickupDenyReason.None, exchangedItemId);

        public static EquipmentPickupResult Deny(EquipmentPickupDenyReason reason) =>
            new EquipmentPickupResult(false, reason, 0);
    }
}
