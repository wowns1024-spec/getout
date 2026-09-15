namespace GetOut.Interaction
{
    // 십자선 아래 E 대상의 종류 — UI 가 「E」 아이콘 옆에 무엇인지(문·장비·회수할 함정…)를 그리기 위한 분류.
    //
    // 판정(후보 자격·거리·시야)은 어댑터가 이미 끝낸 뒤라 여기는 이름표뿐이다. 값은 순수 어셈블리에 두고
    // Network 어댑터마다 자기 종류를 답한다(IHostInteractable.Kind). 새 대상이 생기면 append 한다.
    public enum InteractableKind : byte
    {
        None = 0,
        Door,            // 문 — 즉시형 열기/닫기
        GroundEquipment, // 바닥의 일반 장비 — 즉시형 줍기(InteractableId = ItemId)
        MoneyBag,        // 돈보따리 — 즉시형 획득
        Safe,            // 금고 — 조작 모드 진입(빠루 홀드 포함)
        EscapeCar,       // 탈출 자동차 — 탑승 / 출발 홀드
        Sewer,           // 하수구 — 탈출 홀드
        PlacedTrap,      // 설치된 함정 — 설치자의 회수 홀드(InteractableId = PlacementId)
        RestrainedPlayer, // 다른 플레이어의 속박 어댑터 — 케이블타이(집주인)·가위 구조(도둑) 홀드
    }
}
