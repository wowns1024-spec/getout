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
    ///
    /// <para>
    /// <b>구현체가 반드시 지켜야 할 것</b>
    /// </para>
    /// <list type="number">
    /// <item>
    /// <b>Host 에서 피어가 끊기면 <c>LobbyCoordinator.NotifyPlayerLeft</c> 를 부른다.</b>
    /// 이탈은 RPC 로 오지 않는다. <c>LobbyRequestKind.LeaveLobby</c> 요청을 기다리지 말 것.
    /// 나가는 피어는 <see cref="LeaveSession"/> 만 부르고 곧바로 연결을 닫으므로
    /// 요청을 보내도 전송이 보장되지 않는다. 이 연결을 빠뜨리면 나간 사람이
    /// 목록에 영원히 남고, 인원이 5명으로 보여 시작 판정까지 잘못된다.
    /// </item>
    /// <item>
    /// Host 가 끊기면 남은 피어에서 <c>NotifyHostLeft</c> 를, 그 밖의 연결 오류에는
    /// <c>NotifyDisconnected</c> 를 부른다. 둘 다 없으면 UI 가 죽은 로비에 갇힌다.
    /// </item>
    /// <item>
    /// 로비에 들어온 직후 <c>NotifyLobbyOpened</c> 를 부른다. 복제된 상태를
    /// <c>ApplyPlayers</c>·<c>ApplyPhase</c> 로 넘기는 순서는 정해져 있지 않아도 된다.
    /// 코어가 어느 쪽이 먼저 와도 견디도록 되어 있다.
    /// </item>
    /// </list>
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
        ///
        /// <c>LobbyRequestKind.LeaveLobby</c> 는 이 통로로 오지 않는다. 이탈은
        /// <see cref="LeaveSession"/> 으로만 처리하며 Host 는 끊김 감지로 반응한다.
        /// Host 쪽 처리는 그 값이 들어와도 견디도록 남겨뒀을 뿐이다.
        /// </summary>
        void SendRequest(LobbyRequestKind kind, RolePreference preference, bool ready);

        /// <summary>
        /// Host 가 특정 피어에게 거절을 통지한다. Host 에서만 호출된다.
        /// 거절은 요청한 사람만 봐야 하므로 대상을 지정한다.
        /// </summary>
        void SendRejection(PlayerId target, LobbyRequestKind kind, RequestRejectionReason reason);

        /// <summary>
        /// 세션을 떠난다. 이 피어가 Host 면 방이 종료된다.
        ///
        /// 이탈의 유일한 통로다. 코어는 이 호출 직후 곧바로 퇴장을 확정하고
        /// Host 의 확인을 기다리지 않는다. 기다리면 Host 가 이미 나갔거나 연결이
        /// 끊긴 경우 영영 로비에 갇힌다.
        /// </summary>
        void LeaveSession();
    }
}
