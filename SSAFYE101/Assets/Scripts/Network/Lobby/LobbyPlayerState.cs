namespace GetOut.Network
{
    /// <summary>
    /// 로비 참가자 한 명의 내부 상태.
    ///
    /// 계약의 <see cref="LobbyPlayerInfo"/> 와 필드가 비슷하지만 다른 타입으로 둔다.
    /// LobbyPlayerInfo 의 IsHost·IsSelf 는 보는 사람에 따라 달라지는 값이라
    /// 방의 사실을 담는 이 타입에는 있을 자리가 없다. 두 값은 화면에 넘길 때
    /// 방장 ID·시청자 ID 와 비교해 채운다.
    ///
    /// 값 타입으로 둔 이유는 목록 갱신이 잦아 힙 할당을 피하기 위한 것이다
    /// (GIT_RULES 3장). 갱신은 With 계열 메서드로 새 값을 만든다.
    /// </summary>
    public readonly struct LobbyPlayerState
    {
        public PlayerId Id { get; }

        /// <summary>
        /// Host 가 정한 표시 이름. 보장하는 것과 보장하지 않는 것은
        /// <see cref="LobbyPlayerInfo.DisplayName"/> 에 적어 두었다.
        /// </summary>
        public string DisplayName { get; }

        public RolePreference PreferredRole { get; }

        public ReadyState Ready { get; }

        /// <summary>카운트다운 전에는 Unassigned.</summary>
        public FinalRole FinalRole { get; }

        /// <summary>희망자가 여러 명이거나 없어서 무작위로 배정된 경우 true.</summary>
        public bool WasRandomlyAssigned { get; }

        /// <summary>
        /// 모든 클라이언트에서 같은 정렬 순서를 만드는 키.
        /// 입장 순서로 부여하며 로비 생명주기 동안 바뀌지 않는다.
        /// </summary>
        public int StableOrder { get; }

        public LobbyPlayerState(
            PlayerId id,
            string displayName,
            RolePreference preferredRole,
            ReadyState ready,
            FinalRole finalRole,
            bool wasRandomlyAssigned,
            int stableOrder)
        {
            Id = id;
            DisplayName = displayName;
            PreferredRole = preferredRole;
            Ready = ready;
            FinalRole = finalRole;
            WasRandomlyAssigned = wasRandomlyAssigned;
            StableOrder = stableOrder;
        }

        /// <summary>
        /// 입장 직후 상태. 희망 역할 기본값은 도둑이다.
        /// 집주인을 기본값으로 두면 아무도 고르지 않았을 때 전원이 희망자가 되어
        /// "희망자 없음" 규칙(GAME_RULES 54행)이 영영 발동하지 않는다.
        /// </summary>
        public static LobbyPlayerState Joined(PlayerId id, string displayName, int stableOrder)
            => new LobbyPlayerState(
                id,
                displayName,
                RolePreference.Thief,
                ReadyState.Waiting,
                FinalRole.Unassigned,
                wasRandomlyAssigned: false,
                stableOrder);

        public LobbyPlayerState WithPreferredRole(RolePreference preference)
            => new LobbyPlayerState(Id, DisplayName, preference, Ready, FinalRole, WasRandomlyAssigned, StableOrder);

        public LobbyPlayerState WithReady(ReadyState ready)
            => new LobbyPlayerState(Id, DisplayName, PreferredRole, ready, FinalRole, WasRandomlyAssigned, StableOrder);

        public LobbyPlayerState WithFinalRole(FinalRole finalRole, bool wasRandomlyAssigned)
            => new LobbyPlayerState(Id, DisplayName, PreferredRole, Ready, finalRole, wasRandomlyAssigned, StableOrder);
    }
}
