namespace GetOut.Interaction
{
    // 기믹 규칙이 홀드 시작/지속을 거부하는 사유.
    // HoldCancelReason(진행 중이던 홀드가 끊긴 사유)과 구분된다 — 이쪽은 "애초에 안 되는 이유".
    // 값이 네트워크로 나간다(InteractionDenial.Code) — 추가는 맨 뒤 append, 기존 순서 보존.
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
        NoPlacementSite,         // 설치 후보 지점이 없음 (아무 표면도 조준하지 않음)
        InvalidTrapSurface,      // 이 함정이 붙을 수 없는 표면 분류 (분류 없는 표면 포함)
        NoSpaceBelowTrap,        // 아래에 떨어질 공간이 없다 — 바닥이 꺼지는 종류를 최하층·야외에 깔 수 없다
        TrapZoneBlocked,         // 설치 금지 영역 (하수구 사용 위치 등)
        TrapTooClose,            // 다른 함정의 트리거 경계와 최소 간격 미만
        PlayerTooClose,          // 다른 플레이어와 최소 설치 거리 이내이거나 충돌 영역 겹침
        TrapDetectionObstructed, // 감지 범위가 통과할 수 없는 고정 지형을 관통
        OutOfTraps,              // 설치할 함정 보유 수량 0
        TrapLimitReached,        // 맵 동시 설치 한도 도달
        TrapSlotFull,            // 함정 슬롯이 가득 차 회수분을 받을 수 없음
        NotTrapOwner,            // 설치자가 아닌 배우의 회수 시도
        NotSafeOperator,         // 현재 금고 조작 권한자가 아님 (권한자만 빠루를 쓸 수 있다)
        SafeAlreadyOpened,       // 금고가 이미 열려 생략할 단계가 없음
        TargetBusy,              // 다른 배우가 이미 이 대상을 잡고 있음 (대상당 홀드 하나)
        CarryingMoneyBag,        // 돈보따리 운반 중 — 함정 설치 불가(일반 장비와 같이 함정 슬롯도 잠긴다, 사용자 확정 2026-09-06)
        AlreadyInProgress,       // 같은 배우의 진행 중 홀드에 다시 시작 요청 (설치 확정 뒤 2초 안의 재클릭 — 게이지가 이미 돌고 있다)
        TrapOverhangsSurface,    // 부착면이 함정 발자국을 못 받친다 — 가장자리에 걸쳐 몸체가 허공으로 나간다
        TrapWouldUndermineWall,  // 없앨 면 위에 벽이 서 있다 — 받치던 바닥이 사라지면 벽 밑이 뚫린다
    }
}
