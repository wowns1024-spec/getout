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
        ServiceCapacityReached
    }
}
