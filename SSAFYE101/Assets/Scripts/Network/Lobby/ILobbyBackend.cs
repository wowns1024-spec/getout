using System.Collections.Generic;

namespace GetOut.Network
{
    /// <summary>
    /// 로비 상태를 다른 피어로 옮기는 통로.
    ///
    /// 판정은 하지 않는다. Host 가 <see cref="LobbyRules"/> 로 결정한 결과만 전파하고,
    /// 클라이언트의 요청을 Host 로 전달한다. 이 인터페이스를 경계로 두는 이유는
    /// 로비 흐름을 Fusion 없이 EditMode 로 검증하기 위한 것이다.
    ///
    /// 구현은 후속 Task 의 FusionLobbyBackend 가 맡는다.
    /// </summary>
    public interface ILobbyBackend
    {
        /// <summary>이 피어가 Host 인가. Host 만 판정과 상태 확정을 한다.</summary>
        bool IsHost { get; }

        /// <summary>이 피어의 플레이어 ID. 아직 정해지지 않았으면 PlayerId.None 이다.</summary>
        PlayerId LocalPlayerId { get; }

        /// <summary>Host 가 확정한 참가자 목록을 전파한다. Host 에서만 호출된다.</summary>
        void PublishPlayers(IReadOnlyList<LobbyPlayerState> players);

        /// <summary>Host 가 확정한 단계를 전파한다. Host 에서만 호출된다.</summary>
        void PublishPhase(LobbyPhase phase, int countdownRemainingSeconds);

        /// <summary>
        /// 클라이언트의 요청을 Host 로 보낸다.
        /// Host 에서 호출되면 네트워크를 타지 않고 곧바로 처리된다.
        /// </summary>
        void SendRequest(LobbyRequestKind kind, RolePreference preference, bool ready);

        /// <summary>
        /// Host 가 특정 피어에게 거절을 통지한다. Host 에서만 호출된다.
        /// 거절은 요청한 사람만 봐야 하므로 대상을 지정한다.
        /// </summary>
        void SendRejection(PlayerId target, LobbyRequestKind kind, RequestRejectionReason reason);

        /// <summary>세션을 떠난다. 이 피어가 Host 면 방이 종료된다.</summary>
        void LeaveSession();
    }
}
