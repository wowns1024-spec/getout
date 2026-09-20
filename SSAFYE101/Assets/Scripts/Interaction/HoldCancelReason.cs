namespace GetOut.Interaction
{
    // GAME_RULES의 홀드 상호작용 공통 취소 사유.
    // 하수구·자동차·함정 설치/회수·케이블타이·가위 구조·금고 조작이 모두 같은 목록을 공유한다.
    // 값이 네트워크로 나간다(InteractionDenial.Code) — 추가는 맨 뒤 append, 기존 순서 보존.
    public enum HoldCancelReason
    {
        None = 0,
        InputReleased,      // 상호작용 키 해제
        OutOfRange,         // 유효 거리 이탈
        Damaged,            // 피해
        Knockback,          // 넉백
        Sleep,              // 마취총 수면
        Incapacitated,      // 테이저건 행동 불가
        Stunned,            // 체력 소진 기절
        TargetInvalid,      // 대상이 더 이상 유효하지 않음 (예: 기절 종료, 함정 위치 무효)
        ReservationLost,    // 선점 예약을 얻지 못했거나 잃음
        CompletionRejected, // 완료 시점 Host 재검증 실패
        EligibilityLost,    // 홀드 자격 상실 (예: 하차·조수석 승계로 출발 권한을 잃음)
        EscapeClosed,       // 탈출 마감 (6분 경찰 도착 시각에 완료되지 않은 상호작용은 즉시 취소)
        Abandoned,          // 사용자 취소 — 우클릭·손 바꿈으로 설치를 스스로 접음(키를 뗀 것과 구분해 UI가 다르게 보여준다)
    }
}
