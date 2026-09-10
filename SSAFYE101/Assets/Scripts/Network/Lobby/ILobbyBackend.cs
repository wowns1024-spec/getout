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
    /// 나가는 피어가 <c>LobbyRequestKind.LeaveLobby</c> 를 먼저 보내기는 하지만,
    /// 곧바로 연결을 닫으므로 그 요청이 도착한다는 보장이 없다.
    /// 창을 강제로 닫거나 네트워크가 끊긴 경우에는 아예 오지 않는다.
    /// <b>끊김 감지는 요청과 별개로 반드시 있어야 한다.</b>
    /// 빠뜨리면 나간 사람이 목록에 영원히 남고, 인원이 5명으로 보여 시작 판정까지 잘못된다.
    /// 두 경로가 겹쳐 두 번 불려도 코어가 무시하므로 중복은 걱정하지 않아도 된다.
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
    /// <item>
    /// <c>Publish</c> 로 시작하는 메서드는 <b>다른 피어에게만</b> 보낸다.
    /// Host 자신의 상태와 이벤트는 코어가 이미 처리했으므로 되돌려 보내면 두 번 처리된다.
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
        /// 카운트다운이 중단된 사유를 전파한다. Host 에서만 호출된다.
        ///
        /// 받은 쪽은 <c>LobbyCoordinator.ApplyCountdownAborted</c> 를 부른다.
        /// 단계 변화만으로는 "왜" 를 알 수 없어 별도 통로를 둔다. 클라이언트가
        /// 단계 전이를 보고 추론하게 하면 사유가 둘 이상이 되는 순간 어긋난다.
        /// </summary>
        void PublishCountdownAborted(CountdownAbortReason reason);

        /// <summary>
        /// 클라이언트의 요청을 Host 로 보낸다.
        /// Host 에서 호출되면 네트워크를 타지 않고 곧바로 처리된다.
        ///
        /// <c>LobbyRequestKind.LeaveLobby</c> 도 이 통로로 온다. 다만 보낸 직후
        /// 연결이 닫히므로 도착이 보장되지 않는다. 도착하면 즉시 반영되고,
        /// 도착하지 않으면 위 1번의 끊김 감지가 대신 처리한다.
        /// </summary>
        void SendRequest(LobbyRequestKind kind, RolePreference preference, bool ready);

        /// <summary>
        /// Host 가 특정 피어에게 거절을 통지한다. Host 에서만 호출된다.
        /// 거절은 요청한 사람만 봐야 하므로 대상을 지정한다.
        /// </summary>
        void SendRejection(PlayerId target, LobbyRequestKind kind, RequestRejectionReason reason);

        // 「세션을 떠난다」는 여기 있었는데 뺐다 (S15P21E101-126).
        //
        // 이 인터페이스의 구현은 로비 씬과 함께 죽는 스폰된 오브젝트다. 경기 씬으로
        // 넘어가면 그 객체의 러너 참조가 null 이 되어 세션을 끄는 통로가 같이 닫혔다 —
        // 예외는 안 나는데 러너가 살아남아 「화면은 메인 메뉴, 실제로는 접속 유지」가
        // 된다. 2026-09-10 2피어 실측에서 원격 스폰이 계속 도착하는 것으로 확인했다.
        //
        // 세션을 끄는 것은 세션 범위다. 코어는 그 통로를 생성자로 받는다
        // (LobbyCoordinator 의 leaveSession).
    }
}
