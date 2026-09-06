namespace GetOut.Interaction
{
    // 심판에게 가기 전, 입력 해석 단계에서 끝나는 무응답의 사유. 심판 사유와 달리 규칙
    // 위반이 아니라 "보낼 곳이 없다"에 가깝지만, 플레이어 입장에서는 똑같이 "눌렀는데
    // 아무 일도 없다"라서 같은 통로로 알린다.
    public enum InputDenyReason
    {
        None = 0,
        NoTarget,       // 탐색 반경 안에 상호작용 대상이 없음
        NothingToDrop,  // 내려놓을 것이 없음(탑승도 운반도 아니고 자유 칸 장비도 없음)
        NoTrapCarried,  // 설치할 함정을 보유하지 않음
        NoValidGround,  // 전방·발밑 어디에도 바닥이 없음
        EmptySlot,      // 숫자키가 가리키는 칸이 비어 있음(자유 칸 비었거나 예약 칸 3·4, 기본 무기 지급 전)
    }
}
