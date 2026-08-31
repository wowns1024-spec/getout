namespace GetOut.Interaction
{
    // 금고 조작 권한 요청을 거부하거나, 진행 중이던 조작을 끊은 사유.
    //
    // 홀드형(HoldDenyReason)과 나누는 이유는 금고 조작이 홀드가 아니라 조작 모드이기
    // 때문이다 — 자동차 탑승·돈보따리 획득과 같은 자리의 즉시형 사유 목록이다.
    // 시작 거부와 도중 해제가 같은 목록을 쓴다: 원문이 두 경우를 같은 조건으로 적는다.
    public enum SafeOperationDenyReason
    {
        None = 0,
        WrongRole,          // "집주인은 금고 미니게임을 조작하거나 금고를 직접 열 수 없다"
        AlreadyOpened,      // "금고가 한 번 열리면 ... 해당 경기에서 미니게임을 다시 수행하지 않는다"
        AlreadyReserved,    // 다른 도둑이 조작 중 — "한 번에 한 명의 도둑만 금고를 조작할 수 있다"
        AlreadyOperating,   // 이미 이 도둑이 조작 중 (중복 요청)
        TooFar,             // 유효 거리 밖
        NoLineOfSight,      // 환경 장애물에 시야가 막힘 (플레이어 몸은 제외)
        ActorIncapacitated, // 수면·행동불가·기절
        ActorRestrained,    // 속박된 도둑은 상호작용을 할 수 없다
    }
}
