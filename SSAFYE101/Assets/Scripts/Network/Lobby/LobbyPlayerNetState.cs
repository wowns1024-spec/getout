using Fusion;

namespace GetOut.Network
{
    /// <summary>
    /// <see cref="LobbyPlayerState"/> 를 네트워크로 실어 나르기 위한 사본.
    ///
    /// 원본을 그대로 못 보내는 이유는 <c>string DisplayName</c> 때문이다.
    /// Fusion 은 복제 상태에 참조 타입을 담지 못한다. 길이가 정해진
    /// <see cref="NetworkString{_32}"/> 로 바꿔야 한다.
    ///
    /// 두 타입을 따로 두는 대신 원본을 고칠 수도 있었지만 그러지 않았다.
    /// <see cref="LobbyPlayerState"/> 는 <see cref="LobbyRules"/> 와 테스트가 쓰는 타입이라
    /// Fusion 타입이 섞이면 EditMode 테스트가 Fusion 없이 돌지 못한다.
    /// 지금 194건이 그렇게 돌고 있다.
    ///
    /// 변환은 이 파일 안에서만 한다. 바깥은 원본만 안다.
    /// </summary>
    public struct LobbyPlayerNetState : INetworkStruct
    {
        /// <summary>PlayerId 의 속값. 0 은 없음을 뜻한다.</summary>
        public int Id;

        /// <summary>
        /// Host 에서 sanitize 를 마친 표시 이름.
        ///
        /// 32 자로 제한한다. Fusion 은 길이가 고정된 문자열만 복제할 수 있고,
        /// 크기가 곧 매 틱 나가는 양이라 무작정 키우지 않는다.
        /// 넘치면 Fusion 이 잘라낸다. 이름 길이 제한은 Host 가 sanitize 할 때 이미 건다.
        /// </summary>
        public NetworkString<_32> DisplayName;

        /// <summary>enum 은 그대로 실을 수 있다. 값 타입이고 크기가 정해져 있다.</summary>
        public RolePreference PreferredRole;

        public ReadyState Ready;

        public FinalRole FinalRole;

        /// <summary>
        /// bool 대신 NetworkBool 을 쓴다.
        /// C# 의 bool 은 크기가 보장되지 않아 Fusion 이 복제 상태에 담지 못한다.
        /// </summary>
        public NetworkBool WasRandomlyAssigned;

        public int StableOrder;

        /// <summary>원본 -> 네트워크 사본. Host 가 보낼 때 쓴다.</summary>
        public static LobbyPlayerNetState From(LobbyPlayerState source)
            => new LobbyPlayerNetState
            {
                Id = source.Id.Value,
                DisplayName = source.DisplayName ?? string.Empty,
                PreferredRole = source.PreferredRole,
                Ready = source.Ready,
                FinalRole = source.FinalRole,
                WasRandomlyAssigned = source.WasRandomlyAssigned,
                StableOrder = source.StableOrder
            };

        /// <summary>네트워크 사본 -> 원본. 클라이언트가 받을 때 쓴다.</summary>
        public LobbyPlayerState ToState()
            => new LobbyPlayerState(
                new PlayerId(Id),
                DisplayName.Value,
                PreferredRole,
                Ready,
                FinalRole,
                WasRandomlyAssigned,
                StableOrder);
    }
}
