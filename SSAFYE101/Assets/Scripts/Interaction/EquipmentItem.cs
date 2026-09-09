namespace GetOut.Interaction
{
    // 장비 인스턴스 — 종류가 같아도 서로 다른 실물이다.
    //
    // "자동 교환으로 떨어뜨린 장비의 남은 쿨다운은 장비 인스턴스에 그대로 유지한다" /
    // "맵에서 별도로 획득한 마취총과 테이저건은 드롭, 전달, 자동 교환 후에도 해당 무기
    //  인스턴스의 남은 탄약을 그대로 유지한다" — 쿨다운·탄약 값 자체는 무기 사용을 맡는
    // 층(Player)의 것이고, 인벤토리는 드롭·재획득을 지나도 같은 ItemId로 이어지게 해서
    // 그 유지를 성립시킨다.
    public readonly struct EquipmentItem
    {
        public readonly int ItemId; // 장부가 1부터 발급하는 번호. 0 = 없음
        public readonly EquipmentKind Kind;

        // 기본 지급 무기인가. 같은 마취총이라도 기본 지급이면 드롭·전달·자동 교환이 전부
        // 막히고("기본 무기는 자발적으로 바닥에 내려놓거나 다른 플레이어에게 전달할 수
        // 없으며 자동 교환 대상에서도 제외한다"), 맵 획득이면 역할 제한 없는 일반 장비다.
        public readonly bool IsBasicIssue;

        public EquipmentItem(int itemId, EquipmentKind kind, bool isBasicIssue)
        {
            ItemId = itemId;
            Kind = kind;
            IsBasicIssue = isBasicIssue;
        }
    }
}
