using System;
using System.Collections.Generic;

namespace GetOut.Network
{
    /// <summary>
    /// 파티 로비의 상태와 행동을 담당한다.
    ///
    /// 모든 상태는 Host가 확정한 값이다. UI는 표시만 하고 상태를 추론하거나
    /// 확정하지 않는다. 특히 최종 역할은 Host가 한 번만 결정해 모든 클라이언트에
    /// 같은 결과를 전달하므로, UI가 클라이언트별로 무작위 선택하지 않는다.
    ///
    /// 구독은 UI가 서비스 주입을 받은 뒤 시작하고 OnDisable에서 반드시 해제한다.
    /// </summary>
    public interface ILobbyService
    {
        LobbyRoomInfo Room { get; }

        /// <summary>
        /// StableOrder 기준으로 정렬된 목록. 모든 클라이언트에서 동일한 순서를 보장한다.
        /// UI는 다시 정렬하지 않는다.
        /// </summary>
        IReadOnlyList<LobbyPlayerInfo> Players { get; }

        LobbyPermissions Permissions { get; }

        bool IsCountdownActive { get; }

        /// <summary>남은 초. UI는 5, 4, 3, 2, 1 로 표시한다.</summary>
        int CountdownRemainingSeconds { get; }

        event Action<LobbyRoomInfo> RoomChanged;

        /// <summary>입장·퇴장·준비·역할 변경 등으로 목록이 갱신됐을 때.</summary>
        event Action PlayerListChanged;

        event Action<LobbyPermissions> PermissionsChanged;

        event Action<int> CountdownTicked;

        /// <summary>
        /// 카운트다운이 완주하지 못하고 대기 상태로 되돌아갔을 때.
        ///
        /// UI는 이 이벤트를 받아 사유에 맞는 안내를 표시한다. 표시하지 않으면
        /// 카운트다운이 이유 없이 사라진 것으로 보여 버그로 오해받는다.
        /// 문구는 UI가 정한다. 여기서는 사유만 전달한다.
        ///
        /// 카운트다운이 정상적으로 0까지 내려가 경기가 시작되는 경우에는 발생하지 않는다.
        /// 그때는 GameSceneTransitionRequested가 대신 발생한다.
        /// </summary>
        event Action<CountdownAbortReason> CountdownAborted;

        /// <summary>
        /// 최종 역할이 확정됐을 때. 인자는 현재 클라이언트의 역할과 무작위 배정 여부다.
        /// 카운트다운 시작 직후 한 번 발생한다.
        /// </summary>
        event Action<FinalRole, bool> FinalRoleAssigned;

        /// <summary>본게임 Scene으로 전환해야 할 때.</summary>
        event Action GameSceneTransitionRequested;

        /// <summary>
        /// 로비를 벗어났을 때. HostLeft인 경우 UI는 방 종료 안내 화면을 표시한다.
        /// </summary>
        event Action<LobbyExitReason> LobbyExited;

        /// <summary>
        /// Host가 요청을 거절했을 때. 어떤 요청이 왜 거절됐는지 함께 전달한다.
        /// GIT_RULES 7장이 요구하는 거절 경로에 해당한다.
        /// </summary>
        event Action<LobbyRequestRejection> RequestRejected;

        /// <summary>희망 역할 변경을 요청한다. 준비 완료 상태에서는 거절된다.</summary>
        void RequestChangePreferredRole(RolePreference preference);

        /// <summary>준비 또는 준비 해제를 요청한다.</summary>
        void RequestSetReady(bool ready);

        /// <summary>
        /// 경기 시작을 요청한다. Host가 인원·준비·권한·단계를 검증한 뒤
        /// 최종 역할을 결정하고 카운트다운을 시작한다.
        /// </summary>
        void RequestStartGame();

        /// <summary>로비 이탈을 요청한다.</summary>
        void RequestLeaveLobby();
    }
}
