namespace GetOut.Interaction
{
    // 장비 아이템의 종류. 보유 "여부" 비트(EquipmentFlags)와 달리 인벤토리가 실물을
    // 구분하는 이름표다 — 슬롯 배치·역할 제한·소모 방식이 종류마다 갈린다.
    public enum EquipmentKind
    {
        TranquilizerGun = 0, // 마취총 — 집주인 기본 무기. 맵 획득판은 역할 제한 없는 공용
        TaserGun,            // 테이저건 — 도둑 기본 무기. 맵 획득판은 역할 제한 없는 공용
        Scissors,            // 가위 — 도둑 전용, 무소모, 드롭·전달 가능
        Crowbar,             // 빠루 — 도둑 전용, 금고 단계 생략 (소모)
        Lockpick,            // 락픽 — 도둑 전용, 금고 단계 생략 (소모)
        FryingPan,           // 프라이팬 — 공용 근접 무기
        BaseballBat,         // 야구방망이 — 공용 근접 무기
        CableTie,            // 케이블타이 — 집주인 전용, 일반 칸이 아닌 전용 슬롯에 중첩
    }
}
