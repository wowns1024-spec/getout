namespace GetOut.Network
{
    /// <summary>
    /// 로비 참가자 한 명의 표시 정보.
    ///
    /// 값 타입으로 둔 이유는 목록 갱신이 잦아 불필요한 힙 할당을 피하기 위한 것이다
    /// (GIT_RULES 3장).
    /// </summary>
    public readonly struct LobbyPlayerInfo
    {
        public PlayerId Id { get; }

        /// <summary>
        /// 화면 표시용 이름. <b>Host 가 정한 값이고, 비어 있지 않다.</b>
        ///
        /// <para>
        /// ★ <b>Host 가 보장하는 것은 셋이다.</b>
        /// <list type="bullet">
        /// <item><b>비어 있지 않다</b> — 이름을 못 구한 피어에는 대체 이름이 붙는다
        /// (<c>NetworkServices.ResolveDisplayName</c>)</item>
        /// <item><b>32 코드포인트 이하이고, 서로게이트 쌍을 가르지 않으며, 짝 없는
        /// 서로게이트가 없다</b> (<see cref="DisplayNameRules"/>)
        /// <para>★ 머리말을 「글자가 성하다」로 적었다가 2026-10-02 리뷰에서 거짓임이
        /// 나왔다 — 쌍을 안 가르는 것과 들어온 반쪽을 치우는 것은 다른 일이고,
        /// 그때는 뒤쪽을 아무도 하지 않았다. <b>보장은 하는 일만큼만 적는다.</b></para>
        /// <para>★ 결합 문자는 보장하지 않는다. ZWJ 로 묶인 복합 이모지는 32번째
        /// 코드포인트에서 묶음이 갈릴 수 있다 — 깨진 글자는 아니고 다른 그림이 된다.</para></item>
        /// <item><b>제어문자가 없다</b> — 같은 자리에서 버린다</item>
        /// </list>
        /// </para>
        ///
        /// <para>
        /// ★★ <b>Rich Text 태그는 Host 가 보지 않는다.</b> 값이 사용자가 정하는 임의
        /// 문자열이라 <c>&lt;color=…&gt;</c> 같은 것이 그대로 들어 있을 수 있다.
        /// <b>그리는 쪽이 <c>richText = false</c> 로 막아야 한다</b> — 로비 이름 라벨은
        /// <c>LobbyUiViewFactory</c> 가 그렇게 하고 있다. 칸 너비로 줄이는 것도 그린 쪽 몫이다.
        /// </para>
        ///
        /// <para>
        /// 공급자에 결합되지 않도록 필드명에 Steam 을 넣지 않는다.
        /// </para>
        /// </summary>
        public string DisplayName { get; }

        public bool IsHost { get; }

        public bool IsSelf { get; }

        public RolePreference PreferredRole { get; }

        public ReadyState Ready { get; }

        /// <summary>카운트다운 전에는 Unassigned.</summary>
        public FinalRole FinalRole { get; }

        /// <summary>희망자가 여러 명이거나 없어서 무작위로 배정된 경우 true.</summary>
        public bool WasRandomlyAssigned { get; }

        /// <summary>
        /// 모든 클라이언트에서 동일한 정렬 순서를 보장하는 키.
        /// Network가 이 값으로 정렬해 전달하므로 UI는 다시 정렬하지 않는다.
        /// </summary>
        public int StableOrder { get; }

        public LobbyPlayerInfo(
            PlayerId id,
            string displayName,
            bool isHost,
            bool isSelf,
            RolePreference preferredRole,
            ReadyState ready,
            FinalRole finalRole,
            bool wasRandomlyAssigned,
            int stableOrder)
        {
            Id = id;
            DisplayName = displayName;
            IsHost = isHost;
            IsSelf = isSelf;
            PreferredRole = preferredRole;
            Ready = ready;
            FinalRole = finalRole;
            WasRandomlyAssigned = wasRandomlyAssigned;
            StableOrder = stableOrder;
        }
    }

    /// <summary>
    /// 로비 방 자체의 사실.
    ///
    /// 모든 클라이언트가 동일한 값을 본다. 클라이언트별로 달라지는 판정은
    /// LobbyPermissions에 있다. 게임 시작 가능 여부와 그 사유는 방장 여부에 따라
    /// 달라지므로 이 구조체에 두지 않는다.
    /// </summary>
    public readonly struct LobbyRoomInfo
    {
        public string RoomCode { get; }

        /// <summary>로비 상단 정보에 표시된다.</summary>
        public string RoomName { get; }

        /// <summary>
        /// 방장. 로비 생명주기 동안 변경되지 않는다.
        /// Host 이탈은 방장 교체가 아니라 세션 종료이므로 LobbyExitReason으로 통지된다.
        /// </summary>
        public PlayerId HostPlayerId { get; }

        public int CurrentPlayerCount { get; }

        public int MaxPlayerCount { get; }

        public LobbyPhase Phase { get; }

        public bool AllPlayersReady { get; }

        /// <summary>집주인 희망자가 2명 이상인지. 중복 경고 표시용.</summary>
        public bool HasDuplicatedHomeownerPreference { get; }

        public LobbyRoomInfo(
            string roomCode,
            string roomName,
            PlayerId hostPlayerId,
            int currentPlayerCount,
            int maxPlayerCount,
            LobbyPhase phase,
            bool allPlayersReady,
            bool hasDuplicatedHomeownerPreference)
        {
            RoomCode = roomCode;
            RoomName = roomName;
            HostPlayerId = hostPlayerId;
            CurrentPlayerCount = currentPlayerCount;
            MaxPlayerCount = maxPlayerCount;
            Phase = phase;
            AllPlayersReady = allPlayersReady;
            HasDuplicatedHomeownerPreference = hasDuplicatedHomeownerPreference;
        }
    }

    /// <summary>
    /// 현재 클라이언트가 지금 할 수 있는 행동과, 할 수 없는 경우의 사유.
    ///
    /// UI가 LobbyPhase를 보고 권한을 추론하지 않도록 묶어서 전달한다
    /// (요구사항 문서 3.5). 값은 클라이언트마다 다를 수 있다.
    ///
    /// 게임 시작 가능 여부는 이 구조체가 유일한 기준이다. 같은 값을 방 정보에도
    /// 두면 두 값이 어긋날 수 있으므로 여기에만 둔다.
    ///
    /// 주의: 이 값은 UI 표현용이다. 실제 입력 차단은 게임 입력 시스템에서도
    /// 적용되어야 하며, 클라이언트가 우회해 요청하면 Host가 거절한다.
    /// </summary>
    public readonly struct LobbyPermissions
    {
        public bool CanChangePreferredRole { get; }
        public bool CanSetReady { get; }
        public bool CanUnsetReady { get; }

        /// <summary>
        /// 게임 시작 요청 가능 여부. Host가 판정한 값이며 방장에게만 true가 될 수 있다.
        /// UI는 이 값을 그대로 사용하고 조건을 재계산하지 않는다.
        /// 개발 빌드에서는 최소 인원 override가 적용될 수 있으나 판정 경로는 동일하다.
        /// </summary>
        public bool CanStartGame { get; }

        /// <summary>
        /// CanStartGame이 false인 이유. UI가 Localization 키로 변환한다.
        ///
        /// 사유 우선순위 (앞이 우선):
        ///   PhaseNotAllowed > NotEnoughPlayers > PlayersNotReady > NotHost > None
        ///
        /// 방 전체에 걸린 사유를 방장 여부보다 먼저 전달한다. 그래서 인원이 부족한
        /// 동안에는 방장이 아닌 플레이어도 NotHost가 아니라 NotEnoughPlayers를 받고,
        /// <b>인원 안내를 동일하게 볼 수 있다.</b>
        /// NotHost는 방이 시작 조건을 모두 충족한 상태에서만 나타난다.
        ///
        /// ★ 전에는 "5명이 모여야 시작할 수 있습니다" 를 예시로 적어 두었다.
        /// 최소 인원이 2로 바뀌어 그 문구가 거짓이 됐다 (S15P21E101-459).
        /// <b>안내 문구는 UI 소유라 이 계약 주석에 숫자를 적지 않는다.</b>
        /// </summary>
        public StartBlockedReason StartBlockedReason { get; }

        public bool CanMove { get; }
        public bool CanShoot { get; }
        public bool CanPlaceTrap { get; }

        /// <summary>카운트다운 중 전체 조작 잠금.</summary>
        public bool IsInputLocked { get; }

        public LobbyPermissions(
            bool canChangePreferredRole,
            bool canSetReady,
            bool canUnsetReady,
            bool canStartGame,
            StartBlockedReason startBlockedReason,
            bool canMove,
            bool canShoot,
            bool canPlaceTrap,
            bool isInputLocked)
        {
            CanChangePreferredRole = canChangePreferredRole;
            CanSetReady = canSetReady;
            CanUnsetReady = canUnsetReady;
            CanStartGame = canStartGame;
            StartBlockedReason = startBlockedReason;
            CanMove = canMove;
            CanShoot = canShoot;
            CanPlaceTrap = canPlaceTrap;
            IsInputLocked = isInputLocked;
        }
    }

    /// <summary>방 참가 요청의 결과.</summary>
    public readonly struct JoinRoomResult
    {
        /// <summary>None이면 성공이다.</summary>
        public JoinRoomFailure Failure { get; }

        /// <summary>실패 후 입력한 방 코드를 유지할지. 서버·네트워크 오류에서 true.</summary>
        public bool PreserveRoomCode { get; }

        /// <summary>같은 코드로 재시도가 의미 있는지.</summary>
        public bool CanRetry { get; }

        public bool IsSuccess => Failure == JoinRoomFailure.None;

        public JoinRoomResult(JoinRoomFailure failure, bool preserveRoomCode, bool canRetry)
        {
            Failure = failure;
            PreserveRoomCode = preserveRoomCode;
            CanRetry = canRetry;
        }

        public static JoinRoomResult Success()
            => new JoinRoomResult(JoinRoomFailure.None, false, false);
    }

    /// <summary>
    /// Host가 요청을 거절했을 때 전달되는 정보.
    /// 어떤 요청이(Kind) 왜(Reason) 거절됐는지를 함께 담는다.
    /// </summary>
    public readonly struct LobbyRequestRejection
    {
        public LobbyRequestKind Kind { get; }

        public RequestRejectionReason Reason { get; }

        public LobbyRequestRejection(LobbyRequestKind kind, RequestRejectionReason reason)
        {
            Kind = kind;
            Reason = reason;
        }
    }
}
