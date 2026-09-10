namespace GetOut.Interaction
{
    // 즉시형 장비 획득의 거부 사유. UI가 이 값을 그대로 받아 문구로 바꾼다.
    public enum EquipmentPickupDenyReason
    {
        None = 0,
        ItemNotOnGround,    // 바닥에 없는 아이템 — 동시 요청에서 선점당했거나 잘못된 id
        ActorIncapacitated, // 수면·테이저 행동 불가·기절 중
        ActorRestrained,    // 케이블타이 속박 중
        AboardCar,          // 자동차 탑승 중
        CarryingMoneyBag,   // 돈보따리 운반 중
        WrongRole,          // 역할 전용 장비를 상대 역할이 요청
        TooFar,             // 유효 거리 초과
        NoLineOfSight,      // 환경 장애물에 막힘 (플레이어 몸으로 막기는 무효)
        RepickupBlocked,    // 자동 교환으로 떨어뜨린 본인의 0.5초 재획득 금지
        CableTieStackFull,  // 케이블타이 묶음이 한도(4)에 도달 — 자동 교환 없이 거부
        NoExchangeableItem, // 빈 칸도 없고 교환 가능한(기본 무기 아닌) 장비도 없음
        NoDropSurface,      // 기존 장비를 떨어뜨릴 유효 표면이 없어 자동 교환 불가
    }
}
