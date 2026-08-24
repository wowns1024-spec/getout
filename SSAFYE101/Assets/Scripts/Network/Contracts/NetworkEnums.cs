namespace GetOut.Network
{
    /// <summary>
    /// 비동기 작업 상태. UI 데이터 연동 요구사항 20행이 요구하는 4단계 구분이다.
    /// </summary>
    public enum AsyncOperationState
    {
        Idle = 0,
        Loading,
        Success,
        Error
    }

    /// <summary>플레이어가 선택한 희망 역할. 최종 확정 역할이 아니다.</summary>
    public enum RolePreference
    {
        Homeowner = 0,
        Thief
    }

    /// <summary>
    /// Host가 확정한 최종 역할. 카운트다운 시작 전에는 Unassigned이며,
    /// UI는 Unassigned를 확정 역할처럼 표시하지 않는다.
    /// </summary>
    public enum FinalRole
    {
        Unassigned = 0,
        Homeowner,
        Thief
    }

    public enum ReadyState
    {
        Waiting = 0,
        Ready
    }

    public enum LobbyPhase
    {
        Waiting = 0,
        Countdown,
        TransitionToGame
    }

    /// <summary>
    /// 방 참가 결과.
    ///
    /// None이 성공을 뜻한다. bool 성공 플래그와 실패 사유를 함께 두면
    /// "성공인데 사유가 NetworkError" 같은 불가능한 조합이 표현될 수 있으므로
    /// 단일 열거형으로 표현한다.
    ///
    /// UI는 이 값을 Localization 키로 변환해 표시한다. Network는 문구를 보내지 않는다.
    /// </summary>
    public enum JoinRoomFailure
    {
        None = 0,
        InvalidCode,
        NotFound,
        RoomFull,
        MatchInProgress,
        NetworkError
    }

    /// <summary>
    /// 로비를 벗어난 이유.
    ///
    /// Photon Fusion의 Host 방식에서 Host는 서버이므로, Host가 이탈하면 방장이
    /// 교체되지 않고 세션이 종료된다. 이때 남은 인원은 HostLeft를 받는다.
    /// Host Migration은 GIT_RULES 4장에서 후속 티켓 대상이다.
    /// </summary>
    public enum LobbyExitReason
    {
        SelfLeft = 0,
        HostLeft,
        NetworkError
    }

    /// <summary>
    /// 게임 시작 버튼이 비활성인 이유.
    /// 요구사항 문서 3.3의 startDisabledReason을 문자열 대신 이 열거형으로 대체한다.
    /// UI가 Localization 키로 변환한다.
    /// </summary>
    public enum StartBlockedReason
    {
        None = 0,
        NotEnoughPlayers,
        PlayersNotReady,
        NotHost,
        PhaseNotAllowed
    }

    /// <summary>
    /// Host가 거절한 요청의 종류.
    /// 사유만 전달하면 여러 요청을 연달아 보낸 경우 어느 것이 거절됐는지 알 수 없어
    /// 요청 종류를 함께 전달한다.
    /// </summary>
    public enum LobbyRequestKind
    {
        ChangePreferredRole = 0,
        SetReady,
        UnsetReady,
        StartGame,
        LeaveLobby
    }

    /// <summary>
    /// Host가 요청을 거절한 사유.
    /// GIT_RULES 7장이 요구하는 "거절 경로"를 UI가 표현할 수 있게 하기 위한 것이다.
    /// </summary>
    public enum RequestRejectionReason
    {
        NotInLobby = 0,
        PhaseNotAllowed,
        AlreadyReady,
        NotReady,
        NotHost,
        ConditionNotMet
    }
}
