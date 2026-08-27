using System.Collections.Generic;
using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.Network
{
    /// <summary>
    /// 세션과 로비 서비스를 조립하고 씬을 넘어 살려두는 얇은 래퍼.
    /// 실제 로직은 <see cref="SessionCoordinator"/> 와 <see cref="LobbyCoordinator"/> 에 있고
    /// 여기서는 Unity 수명주기와 배선만 담당한다.
    ///
    /// <see cref="NetworkRunner"/> 를 이 오브젝트에 두지 않는다.
    /// Fusion 은 러너를 종료할 때 기본적으로 그 GameObject 를 파괴하므로,
    /// 같은 오브젝트에 두면 참가 실패 한 번에 서비스까지 사라진다.
    /// 러너는 시도할 때마다 새로 만들어 넘긴다.
    ///
    /// Bootstrap 씬이 생기면 이 Prefab 을 루트에 얹으면 된다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NetworkServices : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("로비 상태를 실어 나르는 네트워크 오브젝트. Host 가 로비에 들어갈 때 스폰한다.")]
        private NetworkObject lobbyBackendPrefab;

        /// <summary>백엔드를 기다리는 한도. 넘으면 포기하고 이유를 남긴다.</summary>
        private const double LobbyBackendTimeoutSeconds = 10d;

        private static NetworkServices _instance;

        private FusionSessionBackend _sessionBackend;
        private SessionCoordinator _session;
        private LobbyCoordinator _lobby;

        private RunnerCallbackRelay _relay;

        /// <summary>스폰된 백엔드를 찾을 때 재사용하는 버퍼. 매 프레임 새 리스트를 만들지 않기 위한 것이다.</summary>
        private readonly List<FusionLobbyBackend> _foundBackends = new List<FusionLobbyBackend>(1);

        /// <summary>로비에 들어왔지만 아직 백엔드를 찾지 못한 상태.</summary>
        private bool _awaitingLobbyBackend;

        /// <summary>이번 로비에서 스폰을 이미 요청했는가. 두 번 스폰하면 오브젝트가 둘이 된다.</summary>
        private bool _lobbyBackendSpawnRequested;

        /// <summary>이번 로비에서 러너 콜백을 이미 등록했는가.</summary>
        private bool _relayRegistered;

        /// <summary>
        /// 백엔드를 기다리다 포기할 시각.
        ///
        /// 비동기 스폰이 실패하면 예외가 아니라 "영영 안 나타남" 으로 나타난다.
        /// 그대로 두면 로비가 안 열린 채 아무 표시도 없다.
        /// </summary>
        private double _lobbyBackendDeadline;

        /// <summary>UI 가 참조하는 세션 서비스. 초기화 전에는 null 이다.</summary>
        public ISessionService Session => _session;

        /// <summary>
        /// UI 가 참조하는 로비 서비스. <b>로비에 들어가기 전에는 null 이다.</b>
        ///
        /// 세션과 달리 로비는 방이 열려야 존재한다. UI 는 <c>ISessionService.LobbyEntered</c>
        /// 를 받은 뒤에 이 값을 읽어야 한다.
        /// </summary>
        public ILobbyService Lobby => _lobby;

        private void Awake()
        {
            // 씬을 넘어 살아남는 객체라 중복 생성이 조용한 버그가 된다 (GIT_RULES 164행).
            if (_instance != null && _instance != this)
            {
                Debug.LogWarning($"{nameof(NetworkServices)} 가 이미 있습니다. 이 인스턴스를 제거합니다.", this);
                Destroy(gameObject);
                return;
            }

            if (transform.parent != null)
            {
                Debug.LogError(
                    $"{nameof(NetworkServices)} 는 씬 루트에 있어야 합니다. 자식 오브젝트에는 DontDestroyOnLoad 가 적용되지 않습니다.",
                    this);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            // 씬을 지금 붙잡아 둔다.
            // 세션을 한 번 끊으면 활성 씬이 Fusion 의 임시 씬으로 바뀌어,
            // 그때 읽으면 두 번째 방부터 빌드 목록에 없는 씬을 가리키게 된다.
            _sessionBackend = new FusionSessionBackend(CreateRunner, ResolveSessionScene());

            _session = new SessionCoordinator(
                _sessionBackend,
                RoomCodeGenerator.Generate,
                () => Time.unscaledTimeAsDouble);

            _session.LobbyEntered += HandleLobbyEntered;

            _relay = new RunnerCallbackRelay
            {
                PlayerJoined = HandlePlayerJoined,
                PlayerLeft = HandlePlayerLeft,
                HostLost = HandleHostLost,
                Disconnected = HandleDisconnected
            };
        }

        /// <summary>
        /// 지금 열려 있는 씬을 세션이 쓸 네트워크 씬으로 삼는다.
        ///
        /// 빌드 목록에 없는 씬은 인덱스가 -1 이라 쓸 수 없다. 그 경우 무효값을 돌려주고,
        /// 백엔드가 경고를 남긴다. Bootstrap 과 Lobby 씬이 정해지면 이 메서드가 바뀐다.
        /// </summary>
        private static SceneRef ResolveSessionScene()
        {
            var active = SceneManager.GetActiveScene();

            if (active.buildIndex < 0 || active.buildIndex >= SceneManager.sceneCountInBuildSettings)
            {
                Debug.LogWarning(
                    $"현재 씬 '{active.name}' 이 빌드 설정에 없습니다. " +
                    "멀티피어 모드에서는 스폰이 되지 않습니다. Build Profiles 의 Scene List 에 추가하세요.");

                return default;
            }

            return SceneRef.FromIndex(active.buildIndex);
        }

        /// <summary>
        /// 세션 시도용 러너를 새로 만든다.
        /// 시작에 실패하면 Fusion 이 이 오브젝트를 파괴하므로, 매번 새로 만드는 것이 전제다.
        /// </summary>
        private NetworkRunner CreateRunner()
        {
            var runnerObject = new GameObject($"NetworkRunner ({name})");
            DontDestroyOnLoad(runnerObject);

            var runner = runnerObject.AddComponent<NetworkRunner>();

            // 멀티피어는 에디터에서 여러 피어를 한 프로세스에 띄울 때만 쓰인다.
            // 이 경우 피어별로 오브젝트 가시성을 갈라주지 않으면 화면과 입력이 겹친다.
            if (NetworkProjectConfig.Global.PeerMode == NetworkProjectConfig.PeerModes.Multiple)
            {
                runnerObject.AddComponent<RunnerEnableVisibility>();
            }

            return runner;
        }

        // ────────────────────────────────────────────────────────────
        //  로비 배선
        // ────────────────────────────────────────────────────────────

        /// <summary>
        /// 방을 만들었거나 참가했다. 여기서 로비 계층을 세운다.
        ///
        /// Host 만 백엔드를 스폰한다. 클라이언트는 복제로 받으므로 스폰하면 두 개가 된다.
        /// 스폰이 곧바로 끝나지 않으므로, 실제 배선은 <see cref="PumpLobbyBackend"/> 가
        /// 오브젝트를 찾은 프레임에 한다.
        ///
        /// <para><b>여기서는 표시만 남기고 아무 일도 하지 않는다.</b></para>
        /// 이 호출은 <c>SessionCoordinator.CreateRoomAsync</c> 의 <c>try</c> 블록 안에서 일어난다.
        /// 여기서 예외가 나면 방 생성이 성공했는데도 코디네이터가 그것을 삼켜
        /// <c>CreateRoomFailure.NetworkError</c> 로 뒤집는다. 예외 내용은 아무 데도 남지 않는다.
        /// 실제로 그렇게 한 번 걸렸다 (2026-08-27).
        /// </summary>
        private void HandleLobbyEntered()
        {
            _awaitingLobbyBackend = true;
            _lobbyBackendSpawnRequested = false;
            _relayRegistered = false;
            _lobbyBackendDeadline = Time.unscaledTimeAsDouble + LobbyBackendTimeoutSeconds;
        }

        /// <summary>
        /// 러너 콜백 등록 · 백엔드 스폰 · 조회를 안전한 지점에서 한 단계씩 진행한다.
        /// <see cref="Update"/> 에서 부르므로 여기서 난 예외는 방 생성 결과를 뒤집지 않는다.
        ///
        /// Fusion 에는 "오브젝트가 스폰됐다" 는 러너 콜백이 없다. 백엔드가 스스로
        /// 이 클래스를 부르게 하면 로비가 세션을 알게 되어 두 계층이 서로를 참조한다.
        /// 그래서 찾는 쪽을 여기에 두었다.
        /// </summary>
        private void PumpLobbyBackend()
        {
            try
            {
                TryBindLobbyBackend();
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception, this);

                AbandonLobbyBackend("위 예외를 보세요.");
            }
        }

        /// <summary>
        /// 로비를 세우지 못했다. 기다림을 멈추고 <b>세션까지 풀어준다.</b>
        ///
        /// 세션을 안 풀면 사용자가 아무것도 못 하는 상태에 갇힌다.
        /// <c>SessionCoordinator</c> 는 <c>LobbyEntered</c> 직전에 이미 "로비 안" 으로 표시했고,
        /// 거기서 나오는 통로는 <c>ILobbyService.RequestLeaveLobby</c> 뿐인데
        /// 로비를 못 세웠으니 그 객체가 없다. 방 생성도 참가도 이탈도 안 되고,
        /// 앱을 다시 켜는 것 말고 복구가 없어진다.
        ///
        /// 러너도 같이 닫는다. 만들어진 방이 쓸 수 없는 채로 남으면 자리만 차지한다.
        /// </summary>
        private void AbandonLobbyBackend(string reason)
        {
            _awaitingLobbyBackend = false;
            _relayRegistered = false;
            _lobbyBackendSpawnRequested = false;

            var runner = _sessionBackend.ActiveRunner;

            if (runner != null)
            {
                runner.RemoveCallbacks(_relay);
                runner.Shutdown();
            }

            // 세션을 "로비 밖" 으로 되돌린다. 이것이 빠지면 위 설명대로 갇힌다.
            _session.NotifyLobbyExited();

            Debug.LogError($"로비를 세우지 못해 세션을 닫았습니다. {reason}", this);
        }

        /// <summary>
        /// 스폰된 백엔드를 찾아 로비 계층을 세운다. 찾을 때까지 매 프레임 시도한다.
        /// 예외 처리는 부르는 쪽(<see cref="PumpLobbyBackend"/>)이 한다.
        /// </summary>
        private void TryBindLobbyBackend()
        {
            var runner = _sessionBackend.ActiveRunner;

            if (runner == null)
            {
                AbandonLobbyBackend("로비에 들어왔는데 러너가 없습니다.");
                return;
            }

            if (_relayRegistered == false)
            {
                runner.AddCallbacks(_relay);
                _relayRegistered = true;
            }

            if (runner.IsServer && _lobbyBackendSpawnRequested == false)
            {
                if (lobbyBackendPrefab == null)
                {
                    AbandonLobbyBackend(
                        $"{nameof(lobbyBackendPrefab)} 이 비어 있습니다. " +
                        "NetworkServices 의 인스펙터에 LobbyBackend Prefab 을 지정하세요.");

                    return;
                }

                // Spawn 이 아니라 SpawnAsync 를 쓴다.
                // 동기 Spawn 은 프리팹이 아직 메모리에 없으면 NetworkObjectSpawnException 을 던진다.
                // 세션을 한 번 끊었다 다시 열면 실제로 그렇게 된다 (2026-08-27 관측).
                // 어차피 스폰 결과를 쓰지 않고 아래에서 찾으므로 비동기가 구조에도 맞는다.
                runner.SpawnAsync(lobbyBackendPrefab);
                _lobbyBackendSpawnRequested = true;
            }

            // 반드시 먼저 비운다.
            // GetAllBehaviours 는 리스트를 비우지 않고 덧붙인다 (2026-08-27 관측 — 10초 만에 5230개).
            // 안 비우면 [0] 이 지난 세션의 디스폰된 백엔드라 IsReady 가 영원히 false 다.
            _foundBackends.Clear();

            runner.GetAllBehaviours(_foundBackends);

            // 시간 제한은 모든 대기 경로를 덮어야 한다.
            // 안쪽 조건에만 두면 "찾았는데 준비가 안 되는" 경우를 놓쳐 영원히 기다린다.
            if (Time.unscaledTimeAsDouble >= _lobbyBackendDeadline)
            {
                AbandonLobbyBackend(
                    $"{LobbyBackendTimeoutSeconds}초를 넘겼습니다. 찾은 개수={_foundBackends.Count}. " +
                    "0 이면 스폰이 안 된 것이고, 1 이상이면 Spawned() 가 불리지 않은 것입니다.");

                return;
            }

            if (_foundBackends.Count == 0) { return; }

            var backend = _foundBackends[0];

            // 러너는 Spawned() 전에도 컴포넌트를 목록에 넣어준다.
            // 그 사이에 [Networked] 속성이나 HasStateAuthority 를 읽으면 예외가 난다.
            // 준비될 때까지 기다린다. 시간 제한은 위에서 이미 걸려 있다.
            if (backend.IsReady == false) { return; }

            // 여기서부터는 지역 변수로 세운다. _lobby 에는 전부 성공한 뒤에만 대입한다.
            //
            // 예전에는 만들자마자 _lobby 에 넣었는데, 그 뒤 NotifyLobbyOpened 에서 터지면
            // 방 코드도 방장도 안 들어간 로비가 남았다. UI 는 열린 줄 알고, 재시도는 없었다.
            // 2026-08-27 에 실제로 그 상태를 봤다.
            var lobby = new LobbyCoordinator(
                backend,
                new PreferenceRandomRoleAssignment(count => Random.Range(0, count)),
                () => Time.unscaledTimeAsDouble,

                // 로비를 벗어났음을 세션에 알리는 통로.
                // 이것이 없으면 한 번 로비에 들어간 뒤로 방 생성·참가가 영구히 막힌다.
                _session.NotifyLobbyExited);

            // 백엔드에는 먼저 물린다. 아래에서 터지면 백엔드가 버려질 코디네이터를 잠깐 들지만,
            // 구독자가 없어 무해하고 디스폰 때 정리된다.
            backend.Bind(lobby);

            // 방 이름은 아직 따로 없다. 방 코드를 그대로 쓴다.
            // 세션 이름이 곧 방 코드다 (FusionSessionBackend 가 그렇게 시작한다).
            var roomCode = runner.SessionInfo.Name;

            lobby.NotifyLobbyOpened(
                roomCode,
                roomCode,

                // 방장은 백엔드가 복제로 실어 온다.
                // Object.StateAuthority 는 Host 모드에서 PlayerRef.None 을 돌려줘 쓸 수 없다.
                backend.HostId);

            // 백엔드가 스폰되기 전에 들어온 사람들을 채운다.
            // 러너 콜백은 그들에 대해 이미 지나갔거나, 아직 로비가 없어 버려졌다.
            if (backend.IsHost)
            {
                foreach (var player in runner.ActivePlayers) { NotifyPlayerJoined(lobby, player); }
            }

            // 전부 성공했다. 이제 밖에 내놓는다.
            lobby.LobbyExited += HandleLobbyExited;

            _lobby = lobby;
            _awaitingLobbyBackend = false;
        }

        private void HandlePlayerJoined(PlayerRef player) => NotifyPlayerJoined(_lobby, player);

        /// <summary>
        /// 입장을 코어에 알린다. 아직 <see cref="_lobby"/> 에 대입하기 전에도 쓸 수 있도록
        /// 대상을 인자로 받는다.
        /// </summary>
        private static void NotifyPlayerJoined(LobbyCoordinator lobby, PlayerRef player)
        {
            if (lobby == null) { return; }

            var id = FusionLobbyBackend.ToPlayerId(player);

            lobby.NotifyPlayerJoined(id, FusionLobbyBackend.BuildPlaceholderName(id));
        }

        private void HandlePlayerLeft(PlayerRef player)
            => _lobby?.NotifyPlayerLeft(FusionLobbyBackend.ToPlayerId(player));

        private void HandleHostLost() => _lobby?.NotifyHostLeft();

        private void HandleDisconnected() => _lobby?.NotifyDisconnected();

        /// <summary>
        /// 로비가 끝났다. 참조를 버려 다음 방에서 새로 세울 수 있게 한다.
        ///
        /// 들고 있으면 다음 방에서 지난 로비의 코디네이터가 계속 Tick 을 받는다.
        /// </summary>
        private void HandleLobbyExited(LobbyExitReason reason)
        {
            // ?. 를 쓰면 안 된다.
            // 이 시점의 러너는 LeaveSession 이 이미 Shutdown 한 뒤라 파괴돼 있을 수 있다.
            // 유니티는 파괴된 오브젝트를 진짜 null 로 만들지 않고 == 오버로드로만 알려주는데,
            // ?. 는 그 오버로드를 타지 않아 파괴된 러너에 그대로 호출한다.
            var runner = _sessionBackend.ActiveRunner;

            if (runner != null) { runner.RemoveCallbacks(_relay); }

            _lobby.LobbyExited -= HandleLobbyExited;
            _relayRegistered = false;
            _lobbyBackendSpawnRequested = false;
            _lobby = null;
            _awaitingLobbyBackend = false;
        }

        // ────────────────────────────────────────────────────────────
        //  Unity 수명주기
        // ────────────────────────────────────────────────────────────

        /// <summary>
        /// 쿨다운이 끝나는 순간과 카운트다운을 코디네이터에 알린다.
        /// 이 호출이 빠지면 참가 실패 후 UI 버튼이 다시 켜지지 않고,
        /// 카운트다운이 5에서 내려가지 않는다.
        /// 값 자체는 시각으로 계산되지만, 변경 알림은 누군가 확인해줘야 나간다.
        /// </summary>
        private void Update()
        {
            _session?.Tick();
            _lobby?.Tick();

            if (_awaitingLobbyBackend) { PumpLobbyBackend(); }
        }

        private void OnDestroy()
        {
            if (_instance == this) { _instance = null; }
        }
    }
}
