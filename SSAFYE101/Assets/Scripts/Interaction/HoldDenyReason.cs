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
        TargetAlreadyUsed, // 이미 소모된 대상 (예: 사용된 하수구, 이미 출발한 자동차)
        NotAboard,         // 대상에 탑승하지 않은 상태의 요청 (예: 자동차 밖에서 출발 시도)
        NoDepartureAuthority, // 출발 권한이 없는 좌석 (자동차는 조수석 탑승자만 출발시킨다)
        EscapeNotOpen,     // 탈출 개방 전 (본게임 5분 이전에는 어떤 방법으로도 탈출 불가)
        EscapeClosed,      // 탈출 마감 후 (6분 경찰 도착 — 동시각 완료까지만 성공)
        MissingEquipment,  // 필요 장비 미보유 (예: 가위 없는 도둑의 구조 시도)
        ActorRestrained,   // 요청자 본인이 속박됨 (속박된 도둑은 상호작용 불가)
        TargetNotRestrained, // 대상이 속박 상태가 아님 (이미 구조됐거나 애초에 안 묶임)
        TargetNotKnockedOut, // 대상이 기절 상태가 아님 (케이블타이는 기절 중에만 적용, 기절 종료 시 취소)
        TargetAlreadyRestrained, // 대상이 이미 속박됨 (재적용 무의미 — 소모 방지)
        TargetKnockoutTooShort,  // 대상 기절 잔여가 적용 시간 미만 (시작 불가 — 완주 불가능한 홀드)
    }
}
