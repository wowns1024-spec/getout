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
        NetworkError,

        /// <summary>
        /// 서비스 전체의 동시 접속 수용량 초과. 특정 방의 정원이 찬 RoomFull 과 다르다.
        /// 기존 값의 숫자를 보존하기 위해 맨 뒤에 둔다 (계약 v1.1).
        /// </summary>
        ServiceCapacityReached,

        /// <summary>
        /// <b>같은 계정의 접속 정보가 이 방에 남아 있어 참가가 거부됐다.</b>
        ///
        /// <para>
        /// 두 경우를 한 값으로 덮는다 — <b>다른 실행 창이 실제로 접속 중</b>이거나,
        /// <b>직전 접속의 자리가 아직 정리되지 않았거나</b>.
        /// <b>정상적으로 방을 나간 직후에도 생긴다</b>(끊긴 경우만이 아니다).
        /// </para>
        ///
        /// <para>
        /// ★ <b>방 코드는 유지하고 재시도도 의미가 있다</b> — 잠시 뒤 같은 방으로
        /// 들어갈 수 있다. <b>다만 안내에 「몇 초」를 적지 않는다</b>: 실측에서 정상
        /// 종료 뒤 +9초는 막히고 +18초는 들어갔지만 <b>경계를 재지 않았고 다른
        /// 환경에서 같다는 보장이 없다</b>.
        /// </para>
        ///
        /// <para>
        /// <c>RoomFull</c> 과 다르다 — 그쪽은 <b>남이 꽉 채운 것</b>이고 이쪽은
        /// <b>내 자리가 남아 있는 것</b>이다.
        /// 기존 값의 숫자를 보존하기 위해 맨 뒤에 둔다 (2026-10-02 UI 합의).
        /// </para>
        /// </summary>
        IdentityAlreadyInRoom
    }

    /// <summary>
    /// 방 생성 실패 사유 (계약 v1.1).
    ///
    /// 참가와 달리 생성은 완료 이벤트가 없어 실패 사유를 담을 자리가 없었다.
    /// 새 이벤트를 만드는 대신 <c>ISessionService.LastCreateRoomFailure</c> 로 노출한다.
    /// 공통 실패 이벤트를 두면 참가 경로의 JoinRoomCompleted 와 겹쳐 알림이 두 번 간다.
    ///
    /// 참가 경로의 NotFound·RoomFull·MatchInProgress 는 생성에서 발생하지 않으므로 두지 않는다.
    /// 방 코드 충돌이 재시도 상한까지 이어지는 경로는 NetworkError 로 처리한다.
    /// </summary>
    public enum CreateRoomFailure
    {
        None = 0,

        /// <summary>서비스 전체의 동시 접속 수용량 초과.</summary>
        ServiceCapacityReached,

        /// <summary>연결·인증·타임아웃을 포함한 그 밖의 생성 실패.</summary>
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
    /// 카운트다운이 끝까지 가지 못하고 대기 화면으로 되돌아간 사유.
    ///
    /// UI는 이 값으로 안내 문구를 고른다. 사유 없이 카운트다운이 사라지면
    /// 사용자에게는 버그로 보인다 (팀장 지시, 2026-08-26).
    /// 네트워크는 사유만 보내고 문구는 UI가 정한다.
    ///
    /// 값이 하나뿐인데 열거형으로 둔 이유는 "방장이 시작을 취소함"이 뒤따를
    /// 가능성이 높기 때문이다. 그때 이벤트 모양을 바꾸면 UI가 다시 고쳐야 한다.
    /// 추가할 때는 반드시 맨 뒤에 붙여 기존 숫자를 보존한다.
    /// </summary>
    public enum CountdownAbortReason
    {
        /// <summary>
        /// 이탈로 시작 조건이 깨졌다.
        ///
        /// <para>
        /// <b>★ 이름보다 뜻이 넓다 (S15P21E101-459).</b> 머릿수가 모자란 경우만이
        /// 아니라 <b>구성이 깨진 경우</b>가 포함된다 — 집주인으로 배정된 사람이
        /// 나가면 남은 인원이 최소치를 넘어도 중단된다.
        /// </para>
        ///
        /// <para>
        /// <b>이름을 안 바꾼 이유.</b> 이 값으로 UI 가 분기하므로 바꾸면 계약 변경이
        /// 된다. 값이 하나뿐이라 분기가 갈리지도 않는다 — 뜻을 여기 적어 둔다.
        /// 사유를 늘릴 일이 생기면 그때 나눈다.
        /// </para>
        /// </summary>
        NotEnoughPlayers = 0,

        /// <summary>
        /// 카운트다운은 끝났는데 <b>경기 씬 전환이 실패했다</b> (S15P21E101-459).
        ///
        /// <para>
        /// <b>왜 사유를 나눴나.</b> 이 경우를 <see cref="NotEnoughPlayers"/> 로 보내면
        /// UI 가 「플레이어가 나가서 취소되었습니다」를 띄운다 — <b>아무도 안 나갔는데
        /// 나갔다고 알린다.</b> 값을 더하는 쪽이 계약에 안전하다: 받는 쪽 분기에
        /// 기본 갈래가 있어 모르는 사유는 일반 문구로 나간다.
        /// </para>
        ///
        /// <para>
        /// <b>★ 받는 쪽은 안내 문구만으로 끝내면 안 된다 — 전환 오버레이도 내려야 한다</b>
        /// (S15P21E101-470). 이 사유는 <b>전환을 이미 시작한 뒤</b>에만 나가므로,
        /// 그 시점에는 「이동 중」 화면이 떠 있거나 곧 뜬다. 문구만 바꾸면 그 화면이
        /// 덮인 채 남는다.
        /// </para>
        ///
        /// <para>
        /// <b>⚠️ 위의 「기본 갈래가 있어 안전하다」는 문구에 대해서만 맞는 말이다.</b>
        /// 화면 상태는 기본 갈래가 없다 — 켠 것을 끄는 쪽이 따로 있어야 한다.
        /// </para>
        ///
        /// <para>
        /// 원인은 <b>씬 번호가 빌드 목록 밖이거나 러너가 없는 것 둘</b>이다.
        /// 설정 문제라 사람이 고쳐야 한다 — 로그가 그 번호를 남긴다.
        /// </para>
        ///
        /// <para>
        /// <b>Host 가 아닌 것은 원인이 아니다.</b> 그 경로는 전환을 시작하지 않고
        /// 그냥 돌아가며 이 사유를 내보내지 않는다 — 전에 원인 셋으로 적혀 있던 것을
        /// 코드와 대조해 지웠다 (S15P21E101-470).
        /// </para>
        /// </summary>
        SceneTransitionFailed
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

    /// <summary>
    /// 경기 국면. GAME_RULES 82행이 MVP 우선순위 3번으로 요구하는 네 단계다.
    ///
    /// <para>
    /// <b>전이 순서의 정본은 이 숫자가 아니라 <c>MatchPhaseRules.NextOf</c> 다.</b>
    /// 값끼리 크기를 비교해 국면을 판정하지 않는다 — 여기 순서는 읽기 쉬우라고
    /// 진행 순서대로 둔 것뿐이다. 국면을 늘리면 <c>MatchPhaseRules</c> 를 같이 고쳐야
    /// 하고, 안 고치면 그쪽이 던진다.
    /// </para>
    ///
    /// <para>
    /// <b>탈출은 플래그가 아니라 국면이다.</b> "5분 탈출 단계가 시작되면 자동차와
    /// 하수구를 사용할 수 있다는 사실을 자막과 시스템 공지로 모든 플레이어에게
    /// 알린다"(GAME_RULES 154행) — 진입 순간에 방송할 것이 있으므로 관측 가능한
    /// 상태여야 한다.
    /// </para>
    /// </summary>
    public enum MatchPhase
    {
        /// <summary>준비 60초. 이 동안의 시간은 본게임 경과에 들어가지 않는다.</summary>
        Preparation = 0,

        /// <summary>침입. <b>여기 진입이 본게임 경과 시간 0 이다.</b></summary>
        Intrusion,

        /// <summary>탈출. 본게임 5분부터. 자동차와 하수구가 열린다.</summary>
        Escape,

        /// <summary>종료. 경찰 도착 또는 조기 종료. 여기서 나가는 전이는 없다.</summary>
        Ended
    }
}
