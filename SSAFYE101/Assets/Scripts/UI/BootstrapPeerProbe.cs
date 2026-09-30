#if GETOUT_BOOTSTRAP_PEER_SMOKE && DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using GetOut.Core;
using GetOut.Network;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GetOut.UI
{
    /// <summary>명시적인 로비 검증 빌드와 실행 인자에서만 살아 있는 독립 프로세스 시험 도구.</summary>
    public sealed class BootstrapPeerProbe : MonoBehaviour
    {
        [Serializable] private sealed class Command { public int sequence; public string action; }
        [Serializable] private sealed class Player
        {
            public int id;
            public int order;
            public bool host;
            public bool self;
            public string role;
            public string ready;
        }
        [Serializable] private sealed class State
        {
            public int peer;
            public int pid;
            public int sequence;
            public bool inLobby;
            public int count;
            public int max;
            public bool allReady;
            public bool canStart;
            public string blocked;
            public string phase;
            public string roomHash;
            public string rosterHash;
            public Player[] players;
            public int uiControllers;
            public bool localPreview;
            public bool uiMainMenu;
            public bool uiCreateEnabled;
            public bool uiJoinEnabled;
            public string uiExitToastReason;
            public bool uiRoomMatches;
            public bool uiCountMatches;
            public int uiMarkers;
            public bool uiStartEnabled;
            public bool uiRoleEnabled;
            public int avatarCount;
            public int localAvatarCount;
            public int uiSceneHandle;
            public int[] avatarSceneHandles;
            public Vector3[] avatarPositions;
            public bool avatarPositionsDistinct;
            public bool avatarAboveGround;
            public bool localAvatarCameraReady;
            public int enabledCameraCount;
            public int enabledAudioListenerCount;
            public bool environmentCameraEnabled;
            public string createState;
            public string joinState;
            public bool sessionReady;
            public string error;
            public string exitReason;
        }

        private string _directory;
        private int _peer;
        private bool _host;
        private bool _requested;
        private int _sequence;
        private double _deadline;
        private double _nextPoll;
        private double _quitAfter;
        private string _error = "";
        private string _exitReason = "";
        private ILobbyService _observedLobby;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            if (Application.isEditor || !Debug.isDebugBuild) return;
            var args = Environment.GetCommandLineArgs();
            int pathIndex = Array.IndexOf(args, "-getoutPeerRun");
            int peerIndex = Array.IndexOf(args, "-getoutPeerId");
            if (pathIndex < 0 || pathIndex + 1 >= args.Length || peerIndex < 0 || peerIndex + 1 >= args.Length) return;
            if (!int.TryParse(args[peerIndex + 1], out int peer) || peer < 0 || peer > 4) return;
            string directory = Path.GetFullPath(args[pathIndex + 1]);
            if (!Directory.Exists(directory)) return;
            var root = new GameObject("DevelopmentOnly_BootstrapPeerProbe");
            DontDestroyOnLoad(root);
            var probe = root.AddComponent<BootstrapPeerProbe>();
            probe._directory = directory;
            probe._peer = peer;
            probe._host = peer == 0;
            probe._deadline = Time.realtimeSinceStartupAsDouble + 240;
            Application.runInBackground = true;
            Application.targetFrameRate = 30;
            Application.logMessageReceived += probe.OnLog;
        }

        private void Update()
        {
            if (Time.realtimeSinceStartupAsDouble < _nextPoll) return;
            _nextPoll = Time.realtimeSinceStartupAsDouble + 0.2;
            try
            {
                if (Time.realtimeSinceStartupAsDouble > _deadline && _quitAfter == 0)
                {
                    _error = "검증 제한 시간 초과";
                    ExitSession();
                }
                var service = NetworkServices.Instance;
                if (service == null) return;
                if (!_requested && _quitAfter == 0) RequestEntry(service);
                if (service.Lobby != null && _observedLobby != service.Lobby)
                {
                    _observedLobby = service.Lobby;
                    _exitReason = "";
                    _observedLobby.LobbyExited += reason => _exitReason = reason.ToString();
                }
                if (_host && service.Lobby != null && !File.Exists(Path.Combine(_directory, "session.secret")))
                {
                    // 자기 임시 방만 참가하도록 로컬 프로세스끼리 전달한다. 일반 로그/상태 JSON에는 코드 대신 해시만 기록한다.
                    File.WriteAllText(Path.Combine(_directory, "session.secret"), service.Lobby.Room.RoomCode);
                }
                ReadCommand(service);
                WriteState(service);
                if (_quitAfter != 0 && Time.realtimeSinceStartupAsDouble > _quitAfter)
                    Application.Quit(string.IsNullOrEmpty(_error) ? 0 : 1);
            }
            catch (Exception exception)
            {
                _error = $"검증 도구 예외: {exception.GetType().Name}: {exception.Message}";
                Debug.LogError("[PeerProbe] " + _error);
                ExitSession();
            }
        }

        private LobbyUiController FindUi() => FindObjectsByType<LobbyUiController>(FindObjectsSortMode.None).SingleOrDefault();
        private static Button FindButton(LobbyUiController ui, string name) => ui.GetComponentsInChildren<Button>(false)
            .SingleOrDefault(button => button.name == name);

        private void RequestEntry(NetworkServices service)
        {
            if (service.Session == null || !service.Session.CanCreateRoom || !service.Session.CanRequestJoin) return;
            var ui = FindUi();
            if (ui == null || ui.LocalPreviewEnabled) return;
            if (_host)
            {
                var button = FindButton(ui, "Button_CreateRoom");
                if (button == null || !button.IsInteractable()) return;
                _requested = true;
                button.onClick.Invoke();
            }
            else
            {
                string secretPath = Path.Combine(_directory, "session.secret");
                if (!File.Exists(secretPath)) return;
                string code = File.ReadAllText(secretPath).Trim();
                if (!RoomCode.TryNormalize(code, out string normalized)) return;
                var button = FindButton(ui, "Button_JoinRoom");
                if (button == null || !button.IsInteractable()) return;
                button.onClick.Invoke();
                ui.GetComponentsInChildren<TMP_InputField>(false).Single().text = normalized;
                var submit = FindButton(ui, "Button_Join");
                if (submit == null || !submit.IsInteractable()) throw new InvalidOperationException("참가 버튼 비활성");
                _requested = true;
                submit.onClick.Invoke();
            }
        }

        private void ReadCommand(NetworkServices service)
        {
            string path = Path.Combine(_directory, $"peer-{_peer}.command.json");
            if (!File.Exists(path)) return;
            Command command;
            try { command = JsonUtility.FromJson<Command>(File.ReadAllText(path)); }
            catch (ArgumentException) { return; }
            if (command == null || command.sequence <= _sequence) return;
            if (command.action == "quit") { _sequence = command.sequence; ExitSession(); return; }
            var lobby = service.Lobby;
            var ui = FindUi();
            if (ui == null) return;
            if (command.action == "create")
            {
                if (lobby != null) return;
                Click(ui, "Button_CreateRoom");
                _sequence = command.sequence;
                return;
            }
            if (lobby == null) return;
            EnsureLobbyUiMode(ui);
            var self = lobby.Players.Single(player => player.IsSelf);
            if (command.action == "roles")
            {
                var target = _host ? RolePreference.Homeowner : RolePreference.Thief;
                if (self.PreferredRole != target) Click(ui, "Button_Role");
            }
            else if (command.action == "ready" && self.Ready != ReadyState.Ready) Click(ui, "Button_Ready");
            else if (command.action == "unready" && self.Ready != ReadyState.Waiting) Click(ui, "Button_Ready");
            else if (command.action == "leave") Click(ui, "Button_Leave");
            _sequence = command.sequence;
        }

        private static void Click(LobbyUiController ui, string name)
        {
            var button = FindButton(ui, name);
            if (button == null || !button.IsInteractable()) throw new InvalidOperationException("요청 버튼 비활성: " + name);
            button.onClick.Invoke();
        }

        private static void EnsureLobbyUiMode(LobbyUiController ui)
        {
            if (!LocalAvatarCamera.IsReady(ui.gameObject.scene.handle)) return;
            FieldInfo uiMode = typeof(LobbyUiController).GetField(
                "_lobbyUiMode", BindingFlags.Instance | BindingFlags.NonPublic);
            if (uiMode == null) throw new MissingFieldException(nameof(LobbyUiController), "_lobbyUiMode");
            if (uiMode.GetValue(ui) is true) return;
            MethodInfo back = typeof(LobbyUiController).GetMethod(
                "HandleBackInput", BindingFlags.Instance | BindingFlags.NonPublic);
            if (back == null) throw new MissingMethodException(nameof(LobbyUiController), "HandleBackInput");
            back.Invoke(ui, null);
            if (uiMode.GetValue(ui) is not true)
                throw new InvalidOperationException("로비 UI 모드 전환 실패");
        }

        private void WriteState(NetworkServices service)
        {
            var lobby = service.Lobby;
            var controllers = FindObjectsByType<LobbyUiController>(FindObjectsSortMode.None);
            var ui = controllers.Length == 1 ? controllers[0] : null;
            var createButton = ui == null ? null : FindButton(ui, "Button_CreateRoom");
            var joinButton = ui == null ? null : FindButton(ui, "Button_JoinRoom");
            Transform[] avatars = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(component => component.GetType().FullName == "GetOut.Player.PlayerInputAdapter")
                .Select(component => component.transform)
                .ToArray();
            int uiSceneHandle = ui != null ? ui.gameObject.scene.handle : int.MinValue;
            Camera environmentCamera = ui != null
                ? (Camera)typeof(LobbyUiController).GetField("sceneEnvironmentCamera",
                    BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(ui)
                : null;
            var state = new State
            {
                peer = _peer, pid = System.Diagnostics.Process.GetCurrentProcess().Id, sequence = _sequence,
                inLobby = lobby != null, uiControllers = controllers.Length, localPreview = ui != null && ui.LocalPreviewEnabled,
                uiMainMenu = createButton != null && createButton.gameObject.activeInHierarchy &&
                    joinButton != null && joinButton.gameObject.activeInHierarchy,
                uiCreateEnabled = createButton != null && createButton.IsInteractable(),
                uiJoinEnabled = joinButton != null && joinButton.IsInteractable(),
                uiExitToastReason = DetectExitToast(ui),
                avatarCount = avatars.Length,
                localAvatarCount = avatars.Count(HasInputAuthority),
                uiSceneHandle = uiSceneHandle,
                avatarSceneHandles = avatars.Select(avatar => avatar.gameObject.scene.handle.GetHashCode()).ToArray(),
                avatarPositions = avatars.Select(avatar => avatar.position).ToArray(),
                avatarPositionsDistinct = AreAvatarPositionsDistinct(avatars),
                avatarAboveGround = avatars.Length > 0 && avatars.All(avatar =>
                    avatar.position.y > 0.5f && avatar.position.y < 10f),
                localAvatarCameraReady = ui != null && LocalAvatarCamera.IsReady(uiSceneHandle),
                enabledCameraCount = ui == null ? 0 : FindObjectsByType<Camera>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None).Count(camera =>
                    camera.gameObject.scene.handle == uiSceneHandle && camera.enabled && camera.gameObject.activeInHierarchy),
                enabledAudioListenerCount = ui == null ? 0 : FindObjectsByType<AudioListener>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None).Count(listener =>
                    listener.gameObject.scene.handle == uiSceneHandle && listener.enabled && listener.gameObject.activeInHierarchy),
                environmentCameraEnabled = environmentCamera != null && environmentCamera.enabled,
                createState = service.Session.CreateRoomState.ToString(), joinState = service.Session.JoinRoomState.ToString(),
                sessionReady = service.Session.CanCreateRoom && service.Session.CanRequestJoin,
                error = _error, exitReason = _exitReason
            };
            if (lobby != null)
            {
                state.count = lobby.Room.CurrentPlayerCount;
                state.max = lobby.Room.MaxPlayerCount;
                state.allReady = lobby.Room.AllPlayersReady;
                state.canStart = lobby.Permissions.CanStartGame;
                state.blocked = lobby.Permissions.StartBlockedReason.ToString();
                state.phase = lobby.Room.Phase.ToString();
                state.roomHash = Hash(lobby.Room.RoomCode);
                state.players = lobby.Players.Select(player => new Player
                {
                    id = player.Id.Value, order = player.StableOrder, host = player.IsHost, self = player.IsSelf,
                    role = player.PreferredRole.ToString(), ready = player.Ready.ToString()
                }).ToArray();
                state.rosterHash = Hash(string.Join("|", state.players.Select(player => $"{player.id}:{player.order}:{player.host}:{player.role}:{player.ready}")));
                if (ui != null)
                {
                    var texts = ui.GetComponentsInChildren<TMP_Text>(false);
                    state.uiRoomMatches = texts.Any(text => text.name == "RoomCode" && text.text == lobby.Room.RoomCode);
                    state.uiCountMatches = texts.Any(text => text.name == "PlayerCount" &&
                        text.text.Replace(" ", "") == $"{state.count}/{state.max}");
                    state.uiMarkers = ui.GetComponentsInChildren<Transform>(false).Count(item => item.name.StartsWith("Marker_Player", StringComparison.Ordinal));
                    state.uiStartEnabled = FindButton(ui, "Button_Start")?.IsInteractable() == true;
                    state.uiRoleEnabled = FindButton(ui, "Button_Role")?.IsInteractable() == true;
                }
            }
            File.WriteAllText(Path.Combine(_directory, $"peer-{_peer}.state.json"), JsonUtility.ToJson(state, true));
        }

        private static bool HasInputAuthority(Transform avatar)
        {
            Component networkObject = avatar.GetComponents<Component>()
                .SingleOrDefault(component => component.GetType().FullName == "Fusion.NetworkObject");
            PropertyInfo property = networkObject?.GetType().GetProperty(
                "HasInputAuthority", BindingFlags.Instance | BindingFlags.Public);
            return property != null && property.GetValue(networkObject) is bool hasInputAuthority && hasInputAuthority;
        }

        private static bool AreAvatarPositionsDistinct(Transform[] avatars)
        {
            if (avatars.Length == 0) return false;
            for (int i = 0; i < avatars.Length; i++)
            for (int j = i + 1; j < avatars.Length; j++)
            {
                Vector2 first = new Vector2(avatars[i].position.x, avatars[i].position.z);
                Vector2 second = new Vector2(avatars[j].position.x, avatars[j].position.z);
                if (Vector2.Distance(first, second) < 1.5f) return false;
            }
            return true;
        }

        private static string DetectExitToast(LobbyUiController ui)
        {
            if (ui == null) return "";

            var label = ui.GetComponentsInChildren<TMP_Text>(true)
                .SingleOrDefault(text => text.name == "ToastLabel");

            if (label == null || label.transform.parent == null ||
                label.transform.parent.gameObject.activeInHierarchy == false) return "";

            return label.text switch
            {
                "파티에서 나와 메인 화면으로 돌아왔습니다." or "You left the party and returned to the main menu." => "SelfLeft",
                "방장이 나가서 파티가 종료되었습니다.\n메인 화면으로 돌아왔습니다." or
                    "The host left, so the party has ended.\nReturned to the main menu." => "HostLeft",
                "연결이 끊겨 메인 화면으로 돌아왔습니다.\n연결 상태를 확인해 주세요." or
                    "Connection lost. Returned to the main menu.\nPlease check your connection." => "NetworkError",
                _ => ""
            };
        }

        private static string Hash(string value)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "");
        }

        private void ExitSession()
        {
            if (_quitAfter != 0) return;
            _quitAfter = Time.realtimeSinceStartupAsDouble + 6;
            NetworkServices.Instance?.Lobby?.RequestLeaveLobby();
        }

        private void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                _error = "플레이어 로그의 " + type + " 확인 필요";
        }
    }
}
#endif
