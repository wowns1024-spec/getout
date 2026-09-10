namespace GetOut.Interaction
{
    // 자동차 탑승·자발 하차 요청이 거부된 사유.
    // 탑승은 홀드가 아니라 즉시 처리라 HoldDenyReason과 별도로 둔다 —
    // "탑승은 별도 대기시간 없이 상호작용 키를 한 번 눌러 요청한다".
    // 값이 네트워크로 나간다(InteractionDenial.Code) — 추가는 맨 뒤 append, 기존 순서 보존.
    public enum CarBoardingDenyReason
    {
        None = 0,
        WrongRole,          // 도둑이 아닌 역할
        AlreadyAboard,      // 이미 탑승한 도둑의 중복 요청
        SeatsFull,          // 정원이 찼음
        TooFar,             // 유효 거리 밖
        ActorIncapacitated, // 수면·행동불가·기절 상태
        AlreadyDeparted,    // 이미 출발한 자동차
        NotAboard,          // 탑승하지 않은 도둑의 하차 요청
    }
}
