namespace GetOut.Interaction
{
    // 경기가 끝난 이유. None이면 아직 진행 중이다.
    //
    // 네 가지가 전부인 것은 GAME_RULES가 종료를 넷으로만 정의하기 때문이다.
    // 어느 이유로 끝나든 집주인의 승패는 돈보따리 반출 여부 하나로 갈린다 —
    // "경기 종료 시 자동차와 하수구 모두 돈보따리 반출에 실패했다면 집주인은 승리한다".
    public enum MatchEndReason
    {
        None = 0,               // 진행 중
        EscapeRoutesExhausted,  // "자동차와 하수구가 모두 사용되면 ... 경기를 종료한다"
        AllThievesRestrained,   // "남은 도둑 전원이 속박되어 구조 가능한 자유 도둑이 없다면 ... 즉시 종료한다"
        AllOutcomesSettled,     // "모든 도둑의 탈출·체포 결과가 이미 확정되면 남은 시간을 기다리지 않고 경기를 종료한다"
        PoliceArrived,          // "본게임 제한 시간은 6분이며, 시간이 끝나면 경찰 도착 연출과 함께 경기를 종료한다"
    }
}
