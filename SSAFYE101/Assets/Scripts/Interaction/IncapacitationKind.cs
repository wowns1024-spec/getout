namespace GetOut.Interaction
{
    // 행동 불가 상태의 종류.
    //
    // 홀드 취소 판정에서는 셋을 구분할 필요가 없지만(전부 취소 사유),
    // 자동차 조수석 승계는 종류를 구분해 요구한다 — 체력 소진 기절은 강제 하차로
    // 이어져 출발 권한이 넘어가고, 마취총 수면과 테이저건 행동 불가는 좌석을
    // 유지한 채 회복을 기다린다. 그래서 통합 플래그 하나로는 표현할 수 없다.
    public enum IncapacitationKind
    {
        None = 0,
        Asleep,     // 마취총 수면
        Disabled,   // 테이저건 행동 불가
        KnockedOut, // 체력 소진 기절
    }
}
