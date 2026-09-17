namespace GetOut.Core
{
    // 손에 든 것 — 표시 전용 어휘.
    //
    // Player가 아바타 손(1인칭 소켓·3인칭 손 뼈)에 어떤 모델을 붙일지 고르는 데 쓴다. Interaction의
    // EquipmentKind·TrapKind·HandSlot을 그대로 내지 않는 이유가 둘이다.
    //
    // 하나, GetOut.Core는 아무것도 참조하지 않는다(의도). IInteractionStateQuery가 여기 있으므로
    // 게터가 돌려줄 타입도 여기 있어야 한다. Interaction의 enum을 Core로 옮기는 길도 있었지만
    // EquipmentKind는 Interaction의 핵심 어휘라 이동 비용이 크고, HandSlot(기본 무기 칸·자유 칸·함정 칸)은
    // 우리가 만들어 우리만 쓰는 값이라 넘길 이유가 없다.
    //
    // 둘, Player가 알아야 할 것은 "어떤 모델을 붙일까" 하나다. 슬롯 개념도 인벤토리 어휘도 필요 없다.
    // 그래서 셋(HeldSlot·무기 종류·함정 종류)을 하나로 접어 낸다.
    //
    // 종류가 늘면 Interaction 쪽 변환표와 이 목록이 어긋날 수 있다 — 정합 테스트가 잡는다.
    public enum HeldItemKind : byte
    {
        None = 0, // 맨손 — 기본 무기 미지급, 자유 칸 비었음, 이탈 뒤 등

        TranquilizerGun,
        TaserGun,
        Scissors,
        Crowbar,
        Lockpick,
        FryingPan,
        BaseballBat,
        CableTie,

        TrapLego,
        TrapBanana,
        TrapSlime,
        TrapPunch,
        TrapCollapse,
        TrapFlour,
        TrapBounce,
    }
}
