namespace GetOut.Interaction
{
    // 문 여닫기의 거부 사유.
    public enum DoorOperationDenyReason
    {
        None = 0,
        AlreadyOpen,        // 이미 열려 있다 — 동시 요청의 두 번째가 여기로 떨어진다
        AlreadyClosed,      // 이미 닫혀 있다 — 위와 같은 선점 문법
        ActorIncapacitated, // 수면·테이저 행동 불가·기절 중
        ActorRestrained,    // 속박 중 — 상호작용 차단 목록("이동, 공격, 장비 사용, 상호작용")
        AboardCar,          // 자동차 탑승 중
        TooFar,             // 유효 거리 밖
        NoLineOfSight,      // 환경 장애물에 시야가 막혔다 (시작 조건 공통 기준)
        PreparationLocked,  // 준비 시간(본게임 시작 전 60초)에는 도둑이 문을 여닫을 수 없다 — 침입은 본게임부터
    }
}
