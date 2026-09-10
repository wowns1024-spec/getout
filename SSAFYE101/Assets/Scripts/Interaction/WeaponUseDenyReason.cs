namespace GetOut.Interaction
{
    // 무기 사용(공격) 시작 거부 사유. 값이 네트워크로 나가는 UI 전달 계약(InteractionDenial)이라
    // 추가는 맨 뒤 append, 기존 순서 보존.
    public enum WeaponUseDenyReason
    {
        None = 0,
        NoWeapon,           // 손에 무기가 없다 — 기본 무기도 자유 칸 무기도 없음(지급 전·이탈 뒤)
        PreparationLocked,  // "준비 시간에는 양측의 공격과 피해 판정을 비활성화한다"(GAME_RULES 343행)
        NoAmmo,             // 탄약 소진 — 재충전·추가 획득 없음(366·388행)
        ActorIncapacitated, // 수면·테이저 행동 불가·기절 중엔 공격 불가(370·385행)
        ActorRestrained,    // 속박 중 — 상호작용 차단 목록("이동, 공격, 장비 사용, 상호작용")
        Cooldown,           // 재사용 시간 안 — "사거리와 재사용 시간은 설정값으로 분리"
        CarryingMoneyBag,   // "돈보따리를 든 캐릭터는 … 무기로 공격하거나 일반 장비를 사용할 수 없다"(131행)
        AboardCar,          // "탑승한 도둑은 무기로 공격하거나 일반 장비를 사용할 수 없지만"(165행)
    }
}
