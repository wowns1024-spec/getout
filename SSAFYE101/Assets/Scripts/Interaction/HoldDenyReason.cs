namespace GetOut.Interaction
{
    // 기믹 규칙이 홀드 시작/지속을 거부하는 사유.
    // HoldCancelReason(진행 중이던 홀드가 끊긴 사유)과 구분된다 — 이쪽은 "애초에 안 되는 이유".
    public enum HoldDenyReason
    {
        None = 0,
        WrongRole,         // 이 역할이 할 수 없는 상호작용
        TooFar,            // 유효 거리 밖
        NoLineOfSight,     // 환경 장애물에 시야가 막힘 (플레이어 몸은 제외)
        ActorIncapacitated,// 수면·행동불가·기절 등으로 행동 불가
        TargetAlreadyUsed, // 이미 소모된 대상 (예: 사용된 하수구)
    }
}
