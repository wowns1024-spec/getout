#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

namespace GetOut.Network
{
    /// <summary>
    /// 로비 서비스 수동 검증용 임시 GUI. UI 가 붙기 전까지만 사용한다.
    /// 릴리스 빌드에는 포함되지 않는다 (GIT_RULES 156·157행).
    ///
    /// 확인 대상
    /// - 방을 만들면 로비가 열리고 Host 자신이 목록에 들어가는가
    /// - 둘째 피어가 들어오면 양쪽 목록이 같아지는가
    /// - 한 명이 끊기면 목록에서 사라지는가 (러너 콜백 OnPlayerLeft)
    /// - 5명이 모두 준비하면 카운트다운이 5에서 0까지 내려가는가
    ///
    /// <see cref="SessionServiceDebugGUI"/> 와 화면을 나눠 쓴다. 이쪽은 오른쪽이다.
    /// </summary>
    [RequireComponent(typeof(NetworkServices))]
    public sealed class LobbyServiceDebugGUI : MonoBehaviour
    {
        private NetworkServices _services;
        private ILobbyService _lobby;


        /// <summary>
        /// 켜면 권한과 무관하게 모든 버튼이 눌린다.
        ///
        /// 평소에는 코어가 "지금 할 수 없는 것" 을 미리 회색으로 만들어 거절이 생기지 않는다.
        /// 그래서 <c>RpcRejection</c> 경로가 한 번도 실행되지 않는다.
        /// 거절은 <c>[RpcTarget]</c> 을 쓰는 유일한 RPC 라 다른 둘과 전달 방식이 달라,
        /// 실제로 한 번은 밟아봐야 한다.
        ///
        /// 예: Client 가 이것을 켜고 "게임 시작" 을 누르면 NotHost 로 거절된다.
        /// </summary>
        private bool _ignoreGuards;

        /// <summary>권한 대신 <see cref="_ignoreGuards"/> 를 반영해 버튼 활성을 정한다.</summary>
        private void SetEnabled(bool allowed) => GUI.enabled = _ignoreGuards || allowed;
        private string _lastEvent = "-";

        private void Awake() => _services = GetComponent<NetworkServices>();

        /// <summary>
        /// 로비는 방이 열려야 생긴다. 세션과 달리 시작 시점에 없으므로
        /// 생길 때까지 매 프레임 확인하고, 사라지면 구독을 놓는다.
        /// </summary>
        private void Update()
        {
            var current = _services == null ? null : _services.Lobby;

            if (ReferenceEquals(current, _lobby)) { return; }

            Unsubscribe();

            _lobby = current;

            Subscribe();
        }

        private void Subscribe()
        {
            if (_lobby == null) { return; }

            _lobby.RoomChanged += OnRoomChanged;
            _lobby.PlayerListChanged += OnPlayerListChanged;
            _lobby.CountdownTicked += OnCountdownTicked;
            _lobby.CountdownAborted += OnCountdownAborted;
            _lobby.FinalRoleAssigned += OnFinalRoleAssigned;
            _lobby.GameSceneTransitionRequested += OnGameSceneTransitionRequested;
            _lobby.LobbyExited += OnLobbyExited;
            _lobby.RequestRejected += OnRequestRejected;

            Record("로비 열림");
        }

        private void Unsubscribe()
        {
            if (_lobby == null) { return; }

            _lobby.RoomChanged -= OnRoomChanged;
            _lobby.PlayerListChanged -= OnPlayerListChanged;
            _lobby.CountdownTicked -= OnCountdownTicked;
            _lobby.CountdownAborted -= OnCountdownAborted;
            _lobby.FinalRoleAssigned -= OnFinalRoleAssigned;
            _lobby.GameSceneTransitionRequested -= OnGameSceneTransitionRequested;
            _lobby.LobbyExited -= OnLobbyExited;
            _lobby.RequestRejected -= OnRequestRejected;

            _lobby = null;
        }

        private void OnDisable() => Unsubscribe();

        private void OnRoomChanged(LobbyRoomInfo room) => Record($"RoomChanged 인원={room.CurrentPlayerCount} 단계={room.Phase}");

        private void OnPlayerListChanged() => Record($"PlayerListChanged 인원={_lobby.Players.Count}");

        private void OnCountdownTicked(int remaining) => Record($"CountdownTicked {remaining}");

        private void OnCountdownAborted(CountdownAbortReason reason) => Record($"CountdownAborted 사유={reason}");

        private void OnFinalRoleAssigned(FinalRole role, bool wasRandom)
            => Record($"FinalRoleAssigned 역할={role} 무작위={wasRandom}");

        private void OnGameSceneTransitionRequested() => Record("GameSceneTransitionRequested");

        private void OnLobbyExited(LobbyExitReason reason) => Record($"LobbyExited 사유={reason}");

        private void OnRequestRejected(LobbyRequestRejection rejection)
            => Record($"거절됨 요청={rejection.Kind} 사유={rejection.Reason}");

        private void Record(string message)
        {
            _lastEvent = message;
            Debug.Log($"[Lobby] {message}");
        }

        private void OnGUI()
        {
            if (_lobby == null) { return; }

            GUILayout.BeginArea(new Rect(480f, 10f, 420f, 520f), GUI.skin.box);

            var room = _lobby.Room;
            var permissions = _lobby.Permissions;

            GUILayout.Label($"방 코드  {room.RoomCode}");
            GUILayout.Label($"방장 ID  {room.HostPlayerId}");
            GUILayout.Label($"단계  {room.Phase}    인원  {room.CurrentPlayerCount} / {room.MaxPlayerCount}");
            GUILayout.Label($"전원 준비  {room.AllPlayersReady}    집주인 희망 중복  {room.HasDuplicatedHomeownerPreference}");
            GUILayout.Label($"카운트다운  {(_lobby.IsCountdownActive ? _lobby.CountdownRemainingSeconds.ToString() : "-")}");
            GUILayout.Label($"시작 막힘 사유  {permissions.StartBlockedReason}");
            GUILayout.Label($"최근 이벤트  {_lastEvent}");

            GUILayout.Space(6f);
            GUILayout.Label("── 참가자 ──");

            var players = _lobby.Players;

            for (var i = 0; i < players.Count; i++)
            {
                var p = players[i];

                var marks = $"{(p.IsHost ? "[방장]" : "     ")}{(p.IsSelf ? "[나]" : "    ")}";

                GUILayout.Label($"{marks} {p.DisplayName}  희망={p.PreferredRole}  {p.Ready}  확정={p.FinalRole}");
            }

            // 거절 경로를 밟아보기 위한 잠금 해제. 평소에는 꺼둔다.
            _ignoreGuards = GUILayout.Toggle(_ignoreGuards, " 잠금 해제 (거절 시험용)");

            GUILayout.Space(4f);

            SetEnabled(permissions.CanChangePreferredRole);
            if (GUILayout.Button("희망 역할: 집주인")) { _lobby.RequestChangePreferredRole(RolePreference.Homeowner); }
            if (GUILayout.Button("희망 역할: 도둑")) { _lobby.RequestChangePreferredRole(RolePreference.Thief); }

            GUILayout.Space(4f);

            SetEnabled(permissions.CanSetReady);
            if (GUILayout.Button("준비")) { _lobby.RequestSetReady(true); }

            SetEnabled(permissions.CanUnsetReady);
            if (GUILayout.Button("준비 해제")) { _lobby.RequestSetReady(false); }

            GUILayout.Space(4f);

            SetEnabled(permissions.CanStartGame);
            if (GUILayout.Button("게임 시작")) { _lobby.RequestStartGame(); }

            GUILayout.Space(4f);

            GUI.enabled = true;
            if (GUILayout.Button("로비 나가기")) { _lobby.RequestLeaveLobby(); }

            GUILayout.EndArea();
        }
    }
}
#endif
