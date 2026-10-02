namespace GetOut.Network
{
    /// <summary>
    /// 세션 시작 시도의 결과. Fusion 의 ShutdownReason 을 계약이 이해할 수 있는 형태로 좁힌 값이다.
    /// 이 enum 을 두는 이유는 세션 흐름 로직이 Fusion 타입을 직접 참조하지 않게 하기 위해서다.
    /// 덕분에 흐름 로직을 Unity·Fusion 없이 EditMode 로 테스트할 수 있다.
    /// </summary>
    public enum SessionStartOutcome
    {
        /// <summary>시작 성공.</summary>
        Success = 0,

        /// <summary>방이 없다. Fusion 의 GameNotFound.</summary>
        RoomNotFound,

        /// <summary>정원이 찼다. Fusion 의 GameIsFull.</summary>
        RoomFull,

        /// <summary>방이 닫혔다. 경기가 이미 시작된 경우다. Fusion 의 GameClosed.</summary>
        MatchInProgress,

        /// <summary>
        /// 같은 이름의 방이 이미 있다. Fusion 의 GameIdAlreadyExists.
        /// Host 생성 경로에서만 의미가 있으며, 방 코드를 다시 뽑아 재시도하는 신호다.
        /// </summary>
        RoomCodeTaken,

        /// <summary>그 밖의 연결·인증·타임아웃 실패.</summary>
        NetworkError,

        /// <summary>
        /// 서비스 전체의 동시 접속 수용량 초과 (계약 v1.1).
        /// Fusion 의 ShutdownReason.MaxCcuReached 가 여기로 온다.
        /// 기존 값의 숫자를 보존하기 위해 맨 뒤에 둔다.
        /// </summary>
        ServiceCapacityReached,

        /// <summary>
        /// <b>같은 식별자가 이 방에 아직 남아 있어 참가가 거부됐다.</b>
        ///
        /// <para>
        /// Photon 은 한 방에 같은 UserID 를 둘 두지 않는다. 그래서 두 경우가 여기로 온다 —
        /// <b>다른 창이 실제로 접속 중이거나</b>, <b>직전 접속의 자리가 아직 정리되지
        /// 않았거나</b>. 뒤쪽은 정상 종료 뒤에도 생긴다.
        /// </para>
        ///
        /// <para>
        /// ★ <b>오류 코드가 둘이고 한 값으로 모은다</b>(2026-10-02 UI 합의).
        /// <c>32746</c> 은 활성 참가자가 남은 경우, <c>32749</c> 는 비활성 자리가
        /// 남은 경우다. <b>화면은 두 경우를 한 문구로 덮는다.</b>
        /// </para>
        ///
        /// <para>
        /// ★ <b>잠시 뒤 같은 방으로 다시 들어갈 수 있다.</b> 실측에서 정상 종료
        /// 뒤 +9초는 막혔고 +18초는 들어갔다(두 회차). <b>다만 경계는 재지 않았고
        /// 다른 환경에서 같다는 보장도 없다</b> — 그래서 안내에 초를 적지 않는다.
        /// </para>
        ///
        /// <para>
        /// 기존 값의 숫자를 보존하기 위해 맨 뒤에 둔다 (<c>ServiceCapacityReached</c> 선례).
        /// </para>
        /// </summary>
        IdentityAlreadyInRoom
    }
}
