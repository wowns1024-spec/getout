using System;
using System.Collections;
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

        [SerializeField]
        [Tooltip("경기 국면을 실어 나르는 네트워크 오브젝트. 본게임 씬을 다 읽은 뒤 Host 가 스폰한다.")]
        private NetworkObject matchBackendPrefab;

        [SerializeField]
        [Tooltip("스폰할 플레이어 프리팹. 어떤 프리팹을 쓸지는 Player 담당이 정한다. " +
                 "비워두면 스폰을 건너뛰고 경고만 남긴다.")]
        private NetworkObject playerPrefab;

        /// <summary>백엔드를 기다리는 한도. 넘으면 포기하고 이유를 남긴다.</summary>
        private const double LobbyBackendTimeoutSeconds = 10d;

        /// <summary>
        /// 경기 백엔드를 찾는 한도.
        ///
        /// <para>
        /// 로비 값을 같이 쓰지 않는다. 로비 진입이 느리다고 그 값을 줄이면 경기 국면까지
        /// 같이 줄어드는데, 이름이 로비라 고치는 사람이 연관을 못 찾는다.
        /// </para>
        /// </summary>
        private const double MatchBackendTimeoutSeconds = 10d;

        private static NetworkServices _instance;

        private FusionSessionBackend _sessionBackend;
        private SessionCoordinator _session;
        private LobbyCoordinator _lobby;

        // 로비 연습 장비. Lobby 보다 먼저 죽는다 — 본게임 씬이 열리면 null 이다.
        private LobbyLoadoutCatalog _lobbyLoadout;

        // 로비가 지금 이 화면의 관할인가. 위 _lobbyLoadout 과 수명이 같다 —
        // 세우는 자리도 끊는 자리도 같은 줄에 둔다. 이 값이 거짓이면 Lobby 를 내주지 않는다.
        //
        // 필드 _lobby 자체는 살려 둔다. 그것은 「다시 세울 대상이 있나」의 근거로도 쓰여서
        // (RebuildLobbyForReturn) 비우면 파티 복귀가 시작조차 못 한다.
        // 거짓을 말하는 것은 공개 접근자 쪽이므로 그쪽만 막는다.
        private bool _lobbyIsCurrentContext;

        private RunnerCallbackRelay _relay;

        /// <summary>
        /// 다음 세션이 쓸 네트워크 씬. <see cref="SetNetworkScene"/> 로만 바꾼다.
        ///
        /// <b>활성 씬을 그때그때 읽지 않는 이유가 있다.</b> 세션을 한 번 끊으면 활성 씬이
        /// Fusion 의 임시 씬으로 바뀌어, 두 번째 방부터 빌드 목록에 없는 씬을 가리킨다
        /// (2026-08-27 관측). 그래서 우리가 일부러 넣은 값만 들고 있는다.
        /// </summary>
        private SceneRef _networkScene;

        /// <summary>
        /// 파티 로비 씬. <b>Host·클라이언트가 같은 값을 가진다</b> —
        /// <see cref="SetNetworkScene"/> 가 <c>BootstrapSceneLoader.Start</c> 에서
        /// 피어마다 한 번씩 부르고, 그 뒤로 바뀌지 않는다.
        ///
        /// <para>
        /// <b>왜 <see cref="_networkScene"/> 을 쓰지 못하나.</b> 그 값은 경기로 갈 때
        /// 덮이는데 덮는 자리가 Host 전용이다. 클라이언트의 값은 로비를 가리킨 채
        /// 멈춰 있어서, 「지금 로비 씬인가」를 그 값으로 물으면 <b>피어마다 답이 갈린다</b> —
        /// S15P21E101-238 에서 잡힌 것과 같은 부류다.
        /// </para>
        ///
        /// <para>
        /// <b>⚠️ Task 107 이 거부한 값과 이름이 비슷하지만 쓰임이 다르다.</b>
        /// 그때 거부된 것은 <b>되돌릴 기준</b>으로 로비 값을 기억하는 방식이고,
        /// 근거는 <see cref="SetNetworkScene"/> 이 조기 반환하는 경로가 있어
        /// 값이 안 잡힌다는 것이었다(<see cref="RestorePreGameScene"/> 주석 참고).
        /// <b>여기서는 되돌리는 데 쓰지 않는다</b> — 씬의 정체를 확인하는 데만 쓴다.
        /// 그 조기 반환 경로에서는 로비 씬 자체를 열 수 없어 돌아갈 로비가 없으므로,
        /// 이 값이 무효인 것이 맞는 답이다.
        /// </para>
        /// </summary>
        private SceneRef _partyLobbyScene;

        /// <summary>
        /// 복귀 전파를 보냈고 <b>씬 로드 완료가 아직 안 온 상태</b>인지. Host 에서만 세워진다.
        ///
        /// <para>
        /// <b>판정용이 아니라 중복 방지용이다.</b> 「지금 로비인가」는
        /// <see cref="IsPartyLobbyLoaded"/> 가 복제되는 값으로 답한다 — 그래서 이 값이
        /// Host 전용이어도 클라이언트가 복귀를 놓치지 않는다.
        /// 이 값이 하는 일은 <see cref="ReturnPartyToLobby"/> 를 두 번 부르는 것을 막는 것뿐이다.
        /// </para>
        /// </summary>
        private bool _partyReturnInFlight;

        /// <summary>
        /// 지금 씬에서 플레이어를 세울지 여부.
        ///
        /// <para>
        /// <b>씬 로드 시점만 보는 값이 아니다.</b> 사람이 들어올 때와 로비 백엔드가
        /// 붙을 때도 이 값을 본다. 스폰 경로 세 곳이 모두 여기를 지난다.
        /// </para>
        ///
        /// <para>
        /// <b>Host 와 Client 에서 값이 다르다.</b> <see cref="LoadNetworkScene"/> 은
        /// Host 가 아니면 대입 전에 돌아가므로, 클라이언트 쪽 값은 로비 값에 머문다.
        /// 지금은 <see cref="PlayerSpawner"/> 가 <c>IsServer</c> 로 걸러 무해하지만,
        /// 스폰이 shared 나 client-authority 로 바뀌면 이 차이가 문제가 된다.
        /// 그때는 이 값을 러너 상태에서 끌어오도록 바꿔야 한다.
        /// </para>
        ///
        /// 로비는 아직 바닥이 없어 기본으로 꺼둔다. 켜면 로비에서도 사람이 선다
        /// — 3D 파티 로비의 최종 모습이 그것이다 (2026-08-31 UI 와 확정).
        /// </summary>
        private bool _spawnPlayers = true;

        /// <summary>
        /// 게임 씬으로 가기 직전의 씬. <see cref="RestorePreGameScene"/> 이 이 값으로 되돌린다.
        ///
        /// <para>
        /// <b>"로비 값" 이 아니라 "가기 전 값" 이다.</b> 로비 값을 따로 기억하면
        /// 그 값이 안 잡히는 경로가 생긴다 — 로비 씬 번호가 빌드 목록 범위 밖이면
        /// <see cref="BootstrapSceneLoader"/> 가 <see cref="SetNetworkScene"/> 을 부르기
        /// 전에 반환하는데, 게임 씬 번호는 따로 검증하므로 전환은 성공한다
        /// (Task 107 MR 리뷰 지적, 2026-08-31).
        /// </para>
        ///
        /// <see cref="LoadNetworkScene"/> 이 덮어쓰기 직전에 찍는다.
        /// 정상 흐름에서는 이 값이 곧 로비다.
        /// </summary>
        private SceneRef _preGameScene;

        /// <summary>게임 씬으로 가기 직전의 스폰 여부. <see cref="_preGameScene"/> 과 짝이다.</summary>
        private bool _spawnBeforeGame;

        /// <summary>플레이어 스폰 담당. 프리팹이 비어 있으면 null 이다.</summary>
        private PlayerSpawner _spawner;

        /// <summary>
        /// 게임 씬으로 가기 직전에 찍어둔 확정 역할. <see cref="_preGameScene"/> 과 같은 자리에서 찍는다.
        ///
        /// <para>
        /// <b>역할은 로비 백엔드에만 있고, 그 오브젝트는 로비 씬과 함께 사라진다.</b>
        /// <c>FinalRole</c> 은 <c>LobbyPlayerNetState</c> 에 <c>[Networked]</c> 로 들어 있는데,
        /// 이것을 든 <see cref="FusionLobbyBackend"/> 가 로비 씬 소속이다. 게임 씬이 열리면
        /// 함께 없어져, 정작 스폰할 때는 누가 집주인인지 알 수 없다 (2026-08-31 확인).
        /// </para>
        ///
        /// <para>
        /// 그래서 <b>아직 로비가 살아 있는 동안</b> 여기에 옮겨 담는다.
        /// <see cref="NetworkServices"/> 는 <c>DontDestroyOnLoad</c> 라 씬을 넘어 산다.
        /// </para>
        ///
        /// <para>
        /// Task 126 에서 로비 백엔드를 씬 너머로 살리는 안을 택하면 이 스냅샷은 없어도 된다.
        /// 그래도 이쪽을 먼저 두는 이유는 <b>게임 씬이 로비 백엔드에 의존하지 않는 편이 낫고</b>,
        /// 126 의 큰 결정에 스폰을 묶고 싶지 않기 때문이다.
        /// </para>
        /// </summary>
        private readonly Dictionary<PlayerId, FinalRole> _roleSnapshot = new Dictionary<PlayerId, FinalRole>(ExpectedPlayerCount);

        /// <summary>
        /// 경기로 갈 때 찍어둔 <b>희망</b> 역할. 확정 역할과 달리 복귀할 때 되돌리려고 찍는다.
        ///
        /// <para>
        /// <b>희망 역할은 로비 백엔드의 복제 배열에만 있다.</b> 게임 씬으로 가면 그 백엔드가
        /// 씬과 함께 죽고, 복귀할 때 코디네이터를 새로 세우면
        /// <c>LobbyPlayerState.Joined</c> 가 전원을 <c>RolePreference.Thief</c> 로 넣는다.
        /// enum 의 기본값(<c>Homeowner = 0</c>)이 아니라 그 팩토리가 명시적으로 도둑을 넣는다 —
        /// 그래서 찍어두지 않으면 <b>집주인을 희망했던 사람이 도둑으로 돌아온다.</b>
        /// </para>
        ///
        /// <para>
        /// <b>「유지」의 뜻은 「경기 시작 직전의 값」이다.</b> 경기 중에는 로비 화면이 없어
        /// 바꿀 수 없으므로 그 사이의 변경은 존재하지 않는다 (UI 확정).
        /// </para>
        ///
        /// 확정 역할(<see cref="_roleSnapshot"/>)과 같은 자리에서 같이 찍는다. 둘을 한
        /// 함수에서 찍는 이유는 <b>물어볼 곳이 사라지는 시점이 하나</b>라서다.
        /// </summary>
        private readonly Dictionary<PlayerId, RolePreference> _preferredRoleSnapshot
            = new Dictionary<PlayerId, RolePreference>(ExpectedPlayerCount);

        /// <summary>
        /// 지금 세우는 로비가 <b>경기에서 돌아온 것</b>인지. 방을 새로 연 것과 구분한다.
        ///
        /// <para>
        /// <b>이 값이 알림을 가른다.</b> 방 입장 알림(<see cref="LobbyAvailable"/>)을 복귀에
        /// 내면 UI 가 조용히 지나간다 — 받는 쪽 핸들러가 「이미 로비를 들고 있으면 반환」으로
        /// 시작하고, 복귀하면 코디네이터가 새 객체인데 UI 는 옛 객체를 들고 있다.
        /// 그래서 <see cref="LobbyRebuilt"/> 를 따로 낸다.
        /// </para>
        /// </summary>
        private bool _returningToParty;

        /// <summary>
        /// <b>지금 씬에서 로비를 세웠나.</b> <see cref="RebuildLobbyForReturn"/> 의 가드다.
        ///
        /// <para>
        /// <b>씬이 바뀌면 로비 백엔드는 무조건 죽는다</b> — 스폰된 오브젝트고
        /// <c>DontDestroyOnLoad</c> 가 아니다. Host 든 클라이언트든 같다. 그래서
        /// 「세운 뒤 씬이 한 번 바뀌었나」가 「다시 세워야 하나」와 같은 뜻이 된다.
        /// </para>
        ///
        /// <para>
        /// <b><c>_matchSceneActive</c> 를 쓰지 않는 이유.</b> 그 값은
        /// <see cref="LoadNetworkScene"/> 이 <c>IsServer</c> 검사를 지난 뒤에만 세우므로
        /// <b>클라이언트에서는 영원히 거짓</b>이다. 그것으로 가드하면 클라이언트는 로비를
        /// 다시 세우지 못하고, 죽은 백엔드를 가리키는 코디네이터를 그대로 들고 있게 된다 —
        /// 이 작업이 고치려는 결함이 클라이언트에 그대로 남는다.
        /// </para>
        ///
        /// 내리는 곳은 <see cref="HandleSceneLoadDone"/>(양쪽에서 돈다) 하나,
        /// 올리는 곳은 로비 알림을 내는 두 갈래다.
        /// </summary>
        private bool _lobbyBuiltSinceSceneLoad;

        /// <summary>
        /// 본게임 참가자 명부. <b>씬이 바뀔 때 한 번 찍고 그대로 둔다.</b>
        ///
        /// <para>
        /// 로비 백엔드가 게임 씬 로드에서 디스폰돼 이름을 물어볼 곳이 없어지므로,
        /// 그 전에 <see cref="LobbyCoordinator"/> 의 목록에서 베껴 둔다.
        /// </para>
        ///
        /// <para>
        /// <b>비어 있는 것이 정상인 때가 있다</b> — 로비를 안 지나고 씬을 직접 연
        /// 단독 검증. 그래서 null 이 아니라 빈 목록으로 둔다.
        /// </para>
        /// </summary>
        private IReadOnlyList<MatchParticipant> _participants = System.Array.Empty<MatchParticipant>();

        /// <summary>집주인 1 + 도둑 4. 스냅샷 사전의 초기 크기로만 쓴다.</summary>
        private const int ExpectedPlayerCount = 5;

        /// <summary>스폰된 백엔드를 찾을 때 재사용하는 버퍼. 매 프레임 새 리스트를 만들지 않기 위한 것이다.</summary>
        private readonly List<FusionLobbyBackend> _foundBackends = new List<FusionLobbyBackend>(1);

        /// <summary>경기 백엔드를 찾을 때 쓰는 임시 목록. 로비와 같은 이유로 매번 비운다.</summary>
        private readonly List<FusionMatchBackend> _foundMatchBackends = new List<FusionMatchBackend>(1);

        /// <summary>본게임 씬으로 전환했는가. 경기 백엔드를 스폰할지 가르는 값이다.</summary>
        private bool _matchSceneActive;

        /// <summary>경기 백엔드를 기다리는 중인가.</summary>
        private bool _awaitingMatchBackend;

        /// <summary>Host 가 경기 백엔드 스폰을 이미 요청했는가.</summary>
        private bool _matchBackendSpawnRequested;

        /// <summary>경기 백엔드 대기 시한.</summary>
        private double _matchBackendDeadline;

        /// <summary>찾아서 붙인 경기 백엔드. 아직 없으면 null 이다.</summary>
        private FusionMatchBackend _matchBackend;

        /// <summary>
        /// 마지막으로 읽은 경기 국면. 씬 활동 로그에만 쓴다 (S15P21E101-451).
        ///
        /// <para>
        /// <b>판정에는 쓰지 않는다.</b> 이 값은 백엔드가 사라진 뒤에도 남으므로
        /// 「지금 국면」이 아니다. 지금 국면은 <see cref="CurrentMatchPhase"/> 로 묻고,
        /// 물어볼 수 있는지는 <see cref="IsMatchPhaseReady"/> 가 답한다.
        /// </para>
        ///
        /// <para>
        /// <b>쓰는 곳은 <see cref="HandleMatchPhaseChanged"/> 가 주다.</b> 국면이 바뀔 때마다
        /// 잡아 둔다 — 씬 로그 쪽에서만 잡으면 경기 중에는 씬 사건이 없어 빈 채로 남는다.
        /// <see cref="PhaseForLog"/> 도 읽는 김에 갱신하지만 그건 보조다.
        /// </para>
        ///
        /// <para>
        /// <b>비우는 곳은 둘이다.</b> 둘 다 <b>세션 경계</b>다 — 방이 새로 열리거나
        /// 로비를 나가는 자리이고, 그때 넘어간 국면은 다음 세션에서 거짓이 된다.
        /// </para>
        ///
        /// <code>
        /// HandleLobbyEntered   방을 새로 연다.  끊김·방장 이탈로 나가기를 안 지난 세션을 받는다
        /// HandleLobbyExited    로비를 정상으로 나간다
        /// </code>
        ///
        /// <para>
        /// <b>경기 경계에서는 안 비운다.</b> 파티 복귀로 이어 도는 둘째 경기의 씬 줄에는
        /// 앞 경기의 「Ended(마지막)」 이 붙는 것이 맞다 — 그 판에는 끝난 경기가 실제로
        /// 있었고, 「없음」으로 만들면 <see cref="SceneActivityLog.NoPhase"/> 의 뜻대로
        /// 「경기를 한 번도 본 적이 없다」는 거짓이 된다. 경기 백엔드를 붙이는 자리와
        /// <see cref="ReleaseMatchBackend"/> 에서 비우지 않는 이유가 이것이다.
        /// </para>
        ///
        /// <para>
        /// <b>이 값이 실제로 쓰이는 줄은 파티 복귀의 로비 씬 줄이다.</b> 그 순간 경기
        /// 백엔드가 이미 사라져 <see cref="CurrentMatchPhase"/> 는 기본값
        /// <see cref="MatchPhase.Preparation"/> 을 돌려준다 — 그것을 그대로 찍으면
        /// 끝난 경기가 이제 막 시작한 것처럼 읽힌다.
        /// 2026-09-17 실측에서 프로브가 <c>"phase": "Preparation"</c> 을 찍는 동안
        /// 이 로그는 <c>국면=Ended(마지막)</c> 을 찍었다.
        /// </para>
        /// </summary>
        private MatchPhase? _lastSeenPhase;

        /// <summary>
        /// 등록된 경기 시작 조건 검사. 백엔드가 뜨기 전에 등록될 수 있어 여기서 들고 있다가
        /// 붙는 순간 넘긴다.
        /// </summary>
        private Func<string> _matchStartCheck;

        /// <summary>
        /// 등록된 관전 대상 판정. Interaction 이 개인 결과·속박을 읽어 넣는다.
        ///
        /// <para>
        /// <b>백엔드와 무관하다.</b> <see cref="_matchStartCheck"/> 는 붙는 순간 백엔드로
        /// 넘겨야 하지만 이것은 <see cref="CanSpectate"/> 가 직접 부르므로 들고만 있는다.
        /// </para>
        /// </summary>
        private Func<PlayerId, bool> _spectatorTargetCheck;

        /// <summary>
        /// 차단 사유를 문자열로 만든 것을 담아 둔다. 경기당 한 번만 만든다.
        /// 경기 백엔드를 놓을 때 같이 비운다 — 안 비우면 다음 경기에 지난 사유가 나온다.
        /// </summary>
        private string _cachedBlockReason = string.Empty;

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
        /// <para>
        /// <b><c>ISessionService.LobbyEntered</c> 를 받은 시점에도 아직 null 이다.</b>
        /// 그 알림은 "방에 들어갔다" 는 뜻이고, 로비 계층은 스폰된 백엔드를 찾은 뒤에야 선다.
        /// 몇 프레임이 걸린다. 예전 주석이 이 둘을 같은 시점처럼 적어두어 바로잡는다
        /// (2026-08-28).
        /// </para>
        ///
        /// 읽어도 되는 시점은 <see cref="LobbyAvailable"/> 이다.
        ///
        /// <para>
        /// <b>본게임 씬에서는 다시 null 이다.</b> 로비 백엔드는 씬과 함께 죽는데 코디네이터는
        /// 남고, 그 남은 코디네이터의 국면은 「본게임으로 전환」에 멈춰 있다. 권한 계산이
        /// 「대기 국면인가」로 시작하므로 <b>경기 내내 전부 차단이라고 답한다</b> —
        /// 그 값으로 행동을 막는 소비자는 아무것도 못 한다. 예외도 로그도 나지 않는다.
        /// 그래서 로비가 이 화면의 관할이 아닌 동안에는 내주지 않는다 (S15P21E101-255).
        /// </para>
        ///
        /// <para>
        /// <b><c>null</c> 로 이동 가능 여부를 판정하지 말 것.</b> 이 값은 「방을 열기 전」과
        /// 「본게임 중」에 모두 null 인데, <b>본게임 쪽에만 강제가 있다</b> — 그때는 아바타가
        /// 있고 움직여야 하므로 반드시 허용이다. 방 열기 전에는 막을 아바타가 없어 어느
        /// 쪽이든 무해하다. 그래서 <c>null</c> 에 규칙을 걸면 <b>「차단」을 고르는 순간
        /// 경기가 얼어붙는다</b> — 예외도 로그도 나지 않는다.
        /// 이동을 물으려면 <see cref="LobbyBlocksMovement"/> 를 읽는다.
        /// </para>
        ///
        /// <para>
        /// <b>세션을 떠나려면 <see cref="RequestLeaveSession"/> 을 쓴다.</b> 이탈은 이 값을
        /// 거치지 않는다 — null 을 보고 「나갈 방법이 없다」로 읽으면 안 된다.
        /// </para>
        /// </summary>
        public ILobbyService Lobby => _lobbyIsCurrentContext ? _lobby : null;

        /// <summary>
        /// <b>로비 규칙이 지금 이동을 막고 있나.</b> 로비가 관할이 아니면 <c>false</c> 다.
        ///
        /// <code>
        /// 관할 아님 (방 열기 전 · 나간 뒤 · 본게임)   false   막을 아바타가 아직/이미 없다
        /// 대기 국면 · 명부에 있음                    false
        /// 카운트다운                                true    되돌릴 수 없어 조작을 잠근다
        /// </code>
        ///
        /// <para>
        /// <b>세 경우가 같은 답을 내므로 소비자는 국면도 <c>null</c> 도 보지 않아도 된다.</b>
        /// 「로비가 있나」로 이동을 판정하려 하면 답이 갈리지만, 「로비가 막나」로 물으면
        /// 갈리지 않는다.
        /// </para>
        ///
        /// <para>
        /// <b>이동 가능 여부 전체가 아니다.</b> 기절·속박은 Player 가 들고 있는 복제 상태이고
        /// 이 모듈은 그것을 모른다. 여기서 「움직여도 되나」를 답하면 남의 상태를 남에게
        /// 되돌려주는 모양이 되고 참조 방향과도 반대다. <b>로비 몫까지만 답하고 나머지는
        /// 소비자가 OR 한다.</b> 이름이 그 경계를 말하고 있다.
        /// </para>
        ///
        /// <para>
        /// <b>합치는 연산은 OR 다.</b> 양쪽이 모두 「막나」를 답하므로 하나라도 참이면
        /// 막는다. AND 로 합치면 자기 차단 조건이 참일 때만 로비 차단이 통해서
        /// 「카운트다운이 아무도 못 막는다」가 된다 — 예외도 로그도 나지 않는다.
        ///
        /// <code>
        /// var services = NetworkServices.Instance;
        /// var blocked = 자기_차단_조건 || (services != null &amp;&amp; services.LobbyBlocksMovement);
        /// </code>
        ///
        /// <see cref="Instance"/> 는 <c>Awake</c> 전에 null 이다. 없으면 막지 않는 쪽이
        /// 맞다 — 로비가 아직 없다는 뜻이고, 그때는 막을 아바타도 없다.
        /// </para>
        ///
        /// <para>
        /// 로비에 막 붙은 직후 클라이언트에서는 잠깐 <c>true</c> 다 — 명부가 복제로 나중
        /// 틱에 와서 그 사이에는 「명부에 없는 사람」이기 때문이다. 몇 틱이면 풀린다.
        /// </para>
        /// </summary>
        /// <remarks>
        /// 판정은 <see cref="LobbyRules.BlocksMovement"/> 에 있다 — 순수 함수라 표를
        /// 테스트로 짚을 수 있고, 여기서는 값만 모아 넘긴다.
        /// </remarks>
        public bool LobbyBlocksMovement
            => LobbyRules.BlocksMovement(_lobbyIsCurrentContext, _lobby?.Permissions);

        /// <summary>
        /// <b>세션을 떠난다.</b> 로비에서든 경기 중이든 같은 통로다.
        ///
        /// <para>
        /// <b>왜 여기 있나.</b> 실제 구현은 <c>ILobbyService.RequestLeaveLobby</c> 이고
        /// 그것이 <b>세션을 떠나는 유일한 통로</b>다 — <see cref="ISessionService"/> 에는
        /// 떠나기가 없다. 그런데 <see cref="Lobby"/> 는 로비가 관할이 아닌 동안 null 이라,
        /// 그 통로만 두면 <b>경기 중에는 나갈 방법이 없어진다.</b> 예외도 로그도 나지 않고
        /// 앱을 다시 켜는 것 말고 복구가 없다 — 로비를 못 세운 경우에 대해
        /// <see cref="AbandonLobbyBackend"/> 주석이 적어 둔 그 상태가 정상 경기에서 생긴다.
        /// </para>
        ///
        /// <para>
        /// 이탈은 <b>세션 범위</b>다. 로비 계약에 얹혀 있던 것이 원래 어긋난 것이고
        /// (그래서 「게임 씬에서 던진다」는 주석이 붙어 있다), 관할과 무관한 이 자리가 맞다.
        /// 규칙도 그렇게 갈라 놓았다 — 「경기 나가기」는 관전 중을 포함해 세션을 떠나는
        /// 행동이고, 파티 로비 복귀와 다르다 (GAME_RULES).
        /// </para>
        ///
        /// <para>
        /// 로비를 가진 적이 없으면 아무 일도 하지 않는다. 연타는 코디네이터가 막는다 —
        /// 두 번 부르면 이미 종료된 러너를 다시 건드린다.
        /// </para>
        /// </summary>
        public void RequestLeaveSession() => _lobby?.RequestLeaveLobby();

        /// <summary>
        /// UI 가 참조하는 로비 연습 장비. <b>로비 씬에서만 산다.</b>
        ///
        /// <para>
        /// 읽어도 되는 시점은 <see cref="LobbyAvailable"/> 이고,
        /// <b>본게임 씬이 열리는 순간 null 이 된다.</b> 방이 끝날 때도 null 이 된다.
        /// </para>
        ///
        /// <para>
        /// <b><see cref="Lobby"/> 보다 먼저 죽는다.</b> `Lobby` 는 본게임 중에도 null 이
        /// 아닌데(로비를 끝내는 것은 SelfLeft·HostLeft·NetworkError 뿐이고 정상적인
        /// 경기 시작은 거기 없다), 이 값은 게임 씬 로드에서 끊는다.
        /// </para>
        ///
        /// <para>
        /// <b>본게임 장비가 아니기 때문이다.</b> 본게임 장비는 Scene 진입 시 역할별로
        /// 새로 초기화되며 이 값과 무관하다. 살려두면 UI 가 본게임 HUD 를 여기에 붙여
        /// 로비 연습 수량을 본게임에 표시할 수 있다 — <b>null 로 끊어 그것을 막는다.</b>
        /// </para>
        /// </summary>
        public ILobbyLoadoutService LobbyLoadout => _lobbyLoadout;

        /// <summary>
        /// <see cref="Lobby"/> 를 이제 읽어도 된다.
        ///
        /// <b>UI 는 이 알림을 기다려야 한다.</b> 방마다 한 번씩 나간다.
        /// 로비가 끝나는 것은 <c>ILobbyService.LobbyExited</c> 로 알 수 있다.
        ///
        /// 이 패널이 늦게 켜져 알림을 놓쳤을 수 있으므로,
        /// 구독한 직후에 <see cref="Lobby"/> 가 이미 있는지도 한 번 확인하는 편이 안전하다.
        /// </summary>
        public event System.Action LobbyAvailable;

        /// <summary>
        /// 경기에서 돌아와 <b>로비를 다시 세웠다.</b> <see cref="Lobby"/> 가 <b>새 객체</b>다.
        ///
        /// <para>
        /// <b><see cref="LobbyAvailable"/> 과 구분해서 낸다.</b> 그쪽을 복귀에 쓰면 UI 가
        /// 조용히 지나간다 — 받는 쪽 핸들러가 「이미 로비를 들고 있으면 반환」으로 시작하고,
        /// 복귀하면 코디네이터가 새 객체인데 UI 는 옛 객체를 들고 있다. 가드에 걸려
        /// 새 객체의 목록·권한·카운트다운 알림에 구독하지 않고, <b>예외도 경고도 나지 않는다.</b>
        /// </para>
        ///
        /// <para>
        /// <b>UI 가 할 일은 「옛 로비 구독을 풀고 새 로비에 다시 붙이는 것」이다.</b>
        /// 그래서 이름을 계기(복귀)가 아니라 사실(재생성)로 뒀다.
        /// </para>
        ///
        /// <para>
        /// <b>퇴장 알림을 쓰지 않는 이유도 같다.</b> 그 알림은 UI 에서 항상 메인 메뉴를
        /// 띄우는데, 복귀는 세션이 유지되므로 파티 화면이 떠야 한다.
        /// </para>
        ///
        /// 나가는 시점은 <see cref="LobbyAvailable"/> 과 같은 자리다 — 로비 상태를 다 세운 직후.
        /// 방을 새로 열 때는 이 알림이 나가지 않고, 복귀할 때는 <see cref="LobbyAvailable"/> 이
        /// 나가지 않는다. <b>둘 중 하나만 나간다.</b>
        /// </summary>
        public event System.Action LobbyRebuilt;

        /// <summary>
        /// 네트워크 씬을 다 읽었다. <b>로딩 화면을 지울 시점이다.</b>
        ///
        /// <para>
        /// <c>ILobbyService.GameSceneTransitionRequested</c> 가 "이제 간다" 이고
        /// 이것이 "다 왔다" 이다. 그 짝이 없어 로딩 화면을 언제 지울지 알 수 없었다
        /// (UI 담당과 확인, 2026-08-28).
        /// </para>
        ///
        /// <b>세션이 시작될 때도 한 번 나간다.</b> 게임 씬 전환에만 나가는 것이 아니다.
        /// 전환인지 구분하려면 이 알림을 받기 전에 전환 요청을 봤는지 기억해야 한다.
        ///
        /// <para>
        /// 주의 — 씬이 바뀌면 그 씬에 있던 UI 는 함께 사라진다.
        /// 로딩 화면이 전환 내내 보이려면 씬을 넘어 살아남는 곳에 있어야 한다.
        /// </para>
        /// </summary>
        public event System.Action NetworkSceneLoaded;

        /// <summary>
        /// 누가 세션에서 나갔다. <b>몸을 치우기 전에</b> 발행한다.
        ///
        /// <para>
        /// Interaction 이 이걸 받아 좌석·함정 지점 잠금·장비를 정리하고, 도둑이 전원
        /// 나갔으면 경기를 끝낸다. 판정은 그쪽에 이미 있고 <b>안 불려서 안 돌던 것</b>이다.
        /// </para>
        ///
        /// <para>
        /// <b>경기 밖에서도 불린다.</b> 이 콜백은 세션이 열릴 때 한 번 걸어두므로 로비
        /// 이탈에도 발행된다 — 그래서 이름이 Match 가 아니라 Session 이다. 로비에는
        /// 구독자가 없어 지금은 아무 일도 안 일어나고, 받는 쪽
        /// <c>HostHandlePlayerLeft</c> 도 <c>_context == null</c> 이면 그냥 돌아선다.
        /// 경기 중만 보고 싶은 구독자는 <see cref="CurrentMatchPhase"/> 를 스스로 봐야
        /// 한다. 여기서 국면으로 거르지 않는 이유는 씬 진입 시점을 아는 값이 Host 에만
        /// 있어서다 — 그걸로 거르면 클라이언트가 통째로 빠진다.
        /// </para>
        ///
        /// <para>
        /// <b>위치를 넘기지 않는다.</b> 받는 쪽이 <c>Runner.TryGetPlayerObject</c> 로
        /// 직접 읽는다. 넘기면 못 읽는 경우에 <c>Vector3.zero</c> 를 보내게 되고
        /// 그러면 맵 밖 원점에 장비가 쌓인다 — 읽는 쪽이 갈라 쓰는 편이 그 경로를 없앤다.
        /// 그래서 <b>디스폰 전에 발행하는 순서가 계약이다.</b>
        /// </para>
        ///
        /// <para>
        /// <b>Host 만 발행하지 않는다.</b> Fusion 의 <c>OnPlayerLeft</c> 는 클라이언트에도
        /// 오고, 받는 쪽 <c>HostHandlePlayerLeft</c> 안에 StateAuthority 가드가 있다.
        /// 여기서 한 번 더 거르면 가드가 두 군데가 된다 (J3 확인, 2026-09-02).
        /// </para>
        ///
        /// <para>
        /// 구독자는 씬 오브젝트다. 이 클래스는 <c>DontDestroyOnLoad</c> 라 씬을 넘어 사니
        /// <b>구독을 푸는 것은 구독자 책임</b>이다. 안 풀린 핸들러가 던져도 몸 치우기는
        /// 계속되도록 발행을 감싼다.
        /// </para>
        /// </summary>
        public event System.Action<PlayerRef> PlayerLeftSession;

        /// <summary>
        /// 살아 있는 하나뿐인 인스턴스. 아직 <c>Awake</c> 전이면 null 이다.
        ///
        /// <b>다른 모듈이 러너 수준의 훅을 걸 통로가 필요해서 연다.</b>
        /// 입력은 오브젝트가 아니라 러너 콜백으로 들어오므로
        /// 스폰된 플레이어가 자기 자신을 등록할 자리가 있어야 한다.
        /// 원래도 <c>DontDestroyOnLoad</c> 단일 인스턴스라 새 개념은 아니다.
        /// </summary>
        public static NetworkServices Instance => _instance;

        /// <summary>
        /// 이번 틱 입력을 채워 줄 사람을 등록한다. <b>Player 담당이 부른다.</b>
        ///
        /// <code>
        /// // 스폰된 플레이어에서
        /// if (HasInputAuthority)
        /// {
        ///     NetworkServices.Instance.SetInputProvider(inputAdapter.CollectInput);
        /// }
        /// </code>
        ///
        /// <para>
        /// 자기 캐릭터를 조종하는 피어에서만 부른다.
        /// 남의 캐릭터까지 등록하면 마지막에 등록한 쪽이 이겨 조작이 뒤섞인다.
        /// <c>HasInputAuthority</c> 로 걸러야 한다.
        /// </para>
        ///
        /// 디스폰될 때는 <c>null</c> 로 다시 불러 해제한다.
        /// 안 하면 파괴된 오브젝트의 메서드를 계속 부른다.
        /// </summary>
        public void SetInputProvider(System.Action<NetworkInput> provider)
        {
            if (_relay == null)
            {
                Debug.LogError($"{nameof(SetInputProvider)} 가 {nameof(Awake)} 보다 먼저 불렸습니다.", this);
                return;
            }

            _relay.ProvideInput = provider;
        }

        /// <summary>
        /// 다음 세션이 쓸 네트워크 씬을 지정한다. <b>세션을 열기 전에</b> 불러야 한다.
        ///
        /// <para>
        /// Bootstrap 에서 초기화하고 Lobby 에서 방을 여는 흐름이라, 초기화 시점의 씬을
        /// 그대로 쓰면 Bootstrap 이 네트워크 씬으로 박힌다. 2026-08-29 실측에서
        /// 로비에 있는데도 플레이어가 Bootstrap 에 스폰됐고, 바닥이 없어 Y 가 -1642 까지
        /// 떨어졌다. Bootstrap 카메라도 내려가지 않아 오디오 리스너가 둘이 됐다.
        /// </para>
        ///
        /// <see cref="BootstrapSceneLoader"/> 가 로비를 열면서 부른다.
        /// </summary>
        /// <param name="buildIndex">빌드 목록 번호. 범위 밖이면 아무것도 하지 않는다.</param>
        /// <param name="spawnPlayers">
        /// 이 씬에서 플레이어를 세울지. 로비는 아직 바닥이 없어 <c>false</c> 로 부른다.
        /// 로비 공간이 들어오면 <c>true</c> 로 바꾸면 된다.
        /// </param>
        public void SetNetworkScene(int buildIndex, bool spawnPlayers)
        {
            if (buildIndex < 0 || buildIndex >= SceneManager.sceneCountInBuildSettings)
            {
                Debug.LogError(
                    $"네트워크 씬 번호 {buildIndex} 가 빌드 목록 범위 밖입니다. " +
                    $"지금 목록에 {SceneManager.sceneCountInBuildSettings}개가 있습니다.",
                    this);

                return;
            }

            _networkScene = SceneRef.FromIndex(buildIndex);
            _spawnPlayers = spawnPlayers;

            // 로비 씬을 따로 기억한다. 위 _networkScene 은 경기로 갈 때 덮이고
            // 덮는 자리가 Host 전용이라, 클라이언트에서는 로비를 가리킨 채 멈춘다.
            // 이 줄은 양쪽에서 돌고 이후 바뀌지 않는다 — 씬의 정체를 물을 기준이다.
            _partyLobbyScene = _networkScene;
        }

        /// <summary>
        /// 방이 끝났으니 게임 씬으로 가기 전 상태로 되돌린다.
        ///
        /// <para>
        /// <b>이게 없으면 두 번째 방이 게임 씬에서 열린다.</b>
        /// <see cref="LoadNetworkScene"/> 이 게임 씬으로 바꿔놓은 값을 아무도 되돌리지 않아,
        /// 방 생성 → 게임 씬 → 나가기 → 다시 방 생성 순서에서 로비 시점에 또 스폰된다
        /// (Task 89 MR 리뷰 지적, 2026-08-31).
        /// </para>
        ///
        /// <para>
        /// <b>되돌릴 기준은 "갈 때 찍은 값" 이다.</b> 예전에는 로비 값을 따로 기억했는데
        /// 그 값이 안 잡히는 경로가 있어 결함이 재현됐다 (Task 107 MR 리뷰 지적).
        /// 지금은 <see cref="LoadNetworkScene"/> 이 덮어쓰기 직전에 찍는다.
        /// </para>
        ///
        /// <para>
        /// <b>찍은 값이 없으면 아무것도 하지 않는다.</b> 게임 씬에 간 적이 없거나
        /// 클라이언트로 참가한 피어는 스냅샷이 없다. 그대로 덮으면 씬이 무효가 되고
        /// 스폰이 꺼진 채 굳는다 (Task 116 MR 리뷰 지적). 메서드 안 주석에 자세히 적었다.
        /// </para>
        ///
        /// 2026-08-27 에 잡은 "두 번째 방부터 활성 씬이 Fusion 임시 씬을 가리킨다" 와
        /// 같은 부류다. <b>이 프로젝트에서 두 번째 세션은 반복해서 문제가 난다.</b>
        /// </summary>
        private void RestorePreGameScene()
        {
            // 갈 때 안 찍었으면 되돌릴 것도 없다.
            //
            // <b>이 가드를 지우면 게임 씬에 간 적 없는 경로가 깨진다.</b>
            // 스냅샷은 LoadNetworkScene 안에서, 그것도 IsServer 검사 뒤에만 찍힌다.
            // 그래서 아래 둘은 스냅샷이 없는 상태로 여기 온다.
            //
            //   방 만들기 → 로비 나가기 → 다시 방 만들기   (게임 씬에 간 적 없음)
            //   클라이언트로 참가한 피어                    (IsServer 가 false)
            //
            // 그대로 덮으면 _networkScene 이 무효가 되고 _spawnPlayers 가 false 로
            // 굳는다. SetNetworkScene 은 BootstrapSceneLoader.Start 에서 한 번만
            // 불리는데 그 오브젝트는 DontDestroyOnLoad 라 Start 가 다시 돌지 않는다.
            // 복구 경로가 없다 (Task 116 MR 리뷰 지적, 2026-08-31).
            //
            // 가드와 스냅샷은 배타적이지 않다. 기준을 _lobbyScene 에서 _preGameScene 으로
            // 옮긴 것이 107 의 수정이고, 가드 자체는 그대로 필요하다.
            if (_preGameScene.IsValid == false) { return; }

            _networkScene = _preGameScene;
            _spawnPlayers = _spawnBeforeGame;
            _matchSceneActive = false;
            ReleaseMatchBackend();
        }

        /// <summary>
        /// 경기 씬 전환이 실패했음을 로비에 알려 대기로 되돌린다 (S15P21E101-459).
        ///
        /// <para>
        /// <b>왜 필요한가.</b> 카운트다운 시작에 신규 접수를 닫는데, 전환이 실패하면
        /// 그것을 다시 여는 경로를 아무도 안 탄다 — <b>전원이 로비에 멈춘 채 방만
        /// 닫힌다.</b> 되돌리면 접수 열기·역할 지우기·국면 복귀가 한 번에 따라온다.
        /// </para>
        ///
        /// <para>
        /// <b>로비가 없을 수도 있다.</b> 씬 전환은 로비에서만 시작되지만, 이 함수는
        /// 실패 경로라 그 전제를 다시 세우지 않는다 — 없으면 되돌릴 것도 없다.
        /// </para>
        /// </summary>
        /// <summary>
        /// 경기 씬 전환을 접는다 — <b>이 호출 스택 밖에서 알린다</b> (S15P21E101-470).
        ///
        /// <para>
        /// <b>왜 미루나.</b> 이 메서드는 <c>GameSceneTransitionRequested</c> 를 내보내는
        /// <c>Invoke</c> 안에서 동기로 불린다 — 전환을 실행하는 구독자가 실패하면 그 자리에서
        /// 여기까지 온다. 바로 알리면 <b>중단이 전환보다 먼저 UI 에 닿는다.</b> 그러면 UI 가
        /// 중단을 받아 화면을 정리한 <b>뒤에</b> 전환 알림이 와서 「이동 중」 화면을 켠다 —
        /// 로비는 대기로 돌아갔는데 그 화면이 덮인 채 남는다.
        /// </para>
        ///
        /// <para>
        /// <b>한 프레임 미루면 그 프레임의 구독자가 전부 돈 뒤에 알린다.</b> 그래서 이 고침은
        /// 구독 순서를 바로잡는 것이 아니라 <b>순서에 기대지 않게</b> 만드는 것이다.
        /// 실측으로 확인했다 — 구독 순서를 거꾸로 해 놓고 같은 판을 돌려도 결과가 같았다.
        /// </para>
        ///
        /// <para>
        /// <b>남는 것은 한 프레임이다.</b> 그 사이 「이동 중」 화면이 켜져 있다가 다음 프레임에
        /// 내려간다. 실측에서 그 한 프레임은 화면에 나타나지 않았다.
        /// </para>
        ///
        /// <para>
        /// <b>이 오브젝트가 비활성이면 코루틴이 시작되지 않는다 — 다만 던지지는 않는다.</b>
        /// 공식 문서(6000.3 ScriptReference)에 이 경우가 없어서 PlayMode 로 쟀다
        /// (Unity 6000.3.22f1 · 판 넷 · 4/4).
        ///
        /// <code>
        /// 게임 오브젝트가 비활성          던지지 않는다 · null 반환 · LogType.Error 로그
        /// 컴포넌트만 꺼짐(오브젝트 활성)   정상 시작 · Coroutine 반환 · 로그 없음
        /// 비활성화되는 중(OnDisable 안)  던지지 않는다 · null 반환 · LogType.Error 로그
        /// 정상 활성 (대조군)             정상 시작 · Coroutine 반환 · 로그 없음
        /// </code>
        ///
        /// <b>갈리는 것은 게임 오브젝트이지 컴포넌트가 아니다.</b> 그리고 예외로 멈추지
        /// 않으므로 <b>알림이 조용히 사라질 수 있다</b> — 그 자리에 남는 것은 에러 로그뿐이다.
        /// </para>
        ///
        /// <para>
        /// ⚠️ <b>전환을 아예 시작하지 않는 쪽(먼저 막기)은 고르지 않았다.</b> 실패 사유 둘은
        /// 국면을 바꾸기 전에 알 수 있지만, 그러려면 로비가 씬 상태를 묻는 통로를 새로 내야 한다 —
        /// 생성자 인자가 하나 늘고 그것이 다른 모듈의 호출부까지 문다.
        /// </para>
        /// </summary>
        private void AbandonGameSceneTransition() => StartCoroutine(AbandonGameSceneTransitionNextFrame());

        /// <summary>
        /// 한 프레임 뒤에 전환 실패를 알린다. <b>미루는 폭은 한 프레임이면 충분하다</b> —
        /// 막으려는 것은 「같은 호출 스택 안에서 먼저 닿는 것」이고, 그 스택은 이 프레임에서 끝난다.
        /// </summary>
        private IEnumerator AbandonGameSceneTransitionNextFrame()
        {
            yield return null;

            _lobby?.NotifyGameSceneTransitionFailed();
        }

        /// <summary>
        /// 네트워크 씬을 연다. <b>Host 만 의미가 있고, 나머지 피어는 Fusion 이 따라오게 한다.</b>
        ///
        /// <para>
        /// 각 피어가 <c>SceneManager.LoadScene</c> 을 따로 부르면 안 된다.
        /// 5명이 서로 다른 순간에 서로 다른 씬으로 가서 세션이 깨진다.
        /// </para>
        ///
        /// 러너를 밖으로 내보내지 않고 이 통로만 연다.
        /// 러너를 꺼내 쓰기 시작하면 수명주기를 이 클래스가 더는 책임질 수 없다.
        /// </summary>
        /// <returns>전환을 시작했으면 true. Host 가 아니거나 러너가 없으면 false.</returns>
        public bool LoadNetworkScene(int buildIndex)
        {
            if (buildIndex < 0 || buildIndex >= SceneManager.sceneCountInBuildSettings)
            {
                Debug.LogError(
                    $"씬 번호 {buildIndex} 가 빌드 목록 범위 밖입니다. " +
                    $"지금 목록에 {SceneManager.sceneCountInBuildSettings}개가 있습니다.",
                    this);

                AbandonGameSceneTransition();

                return false;
            }

            var runner = _sessionBackend?.ActiveRunner;

            if (runner == null)
            {
                AbandonGameSceneTransition();

                return false;
            }

            // Host 가 아니면 부를 필요가 없다. 오류는 아니다 — 따라오는 쪽이다.
            //
            // ★ 여기서는 되돌리지 않는다 (S15P21E101-459). 실패가 아니라 「내 차례가
            // 아니다」이고, 클라이언트가 자기 로비를 대기로 되돌릴 이유가 없다.
            if (runner.IsServer == false) { return false; }

            // 덮어쓰기 직전에 지금 값을 찍어둔다. 방을 나가면 여기로 되돌아간다.
            //
            // 로비 값을 따로 기억하는 방식은 쓰지 않는다. 그 값이 안 잡히는 경로가 있다 —
            // 로비 씬 번호가 빌드 목록 범위 밖이면 BootstrapSceneLoader 가
            // SetNetworkScene 을 부르기 전에 반환하는데, 게임 씬 번호는 따로 검증하므로
            // 게임 씬 전환은 성공한다. 그러면 되돌릴 기준이 없어진다
            // (Task 107 MR 리뷰 지적, 2026-08-31).
            //
            // 여기서 찍으면 앞이 로비든 Bootstrap 이든 "가기 전 상태" 로 정확히 돌아간다.
            // 이 메서드를 부르기 전에 SetNetworkScene 이 불려야 한다는 전제도 사라진다.
            _preGameScene = _networkScene;
            _spawnBeforeGame = _spawnPlayers;

            // 씬 상태와 같은 자리에서 역할도 찍는다. 지금은 로비가 아직 살아 있다 —
            // 게임 씬이 열리면 로비 백엔드가 사라져 물어볼 곳이 없어진다.
            CaptureRoles();

            // 본게임 씬에서는 항상 세운다. 스폰은 Host 에서만 일어나므로
            // 이 플래그도 Host 것만 의미가 있다 (PlayerSpawner 가 IsServer 로 거른다).
            _networkScene = SceneRef.FromIndex(buildIndex);
            _spawnPlayers = true;
            _matchSceneActive = true;

            // 신규 접수를 먼저 닫는다. 씬 전파보다 앞이어야 한다.
            // 뒤로 가면 씬을 읽는 동안 창이 열리고, 그 사이에 들어온 사람은
            // 로비를 거치지 않아 역할이 없다 (UI 가 이 순서로 확정, 2026-09-07).
            SetSessionOpen(false);

            // ⚠️ 반환값을 버린다 — 이 줄부터는 실패가 안 보인다 (S15P21E101-459 에서 확인).
            //
            // LoadScene 은 「읽기 시작했다」만 알려주고 곧바로 돌아온다. 그래서 아래 true 는
            // 「전환을 시작했다」이지 「전환됐다」가 아니다. 읽다가 깨지면 AbandonGameSceneTransition
            // 을 타는 길이 없고, 방은 바로 위에서 닫힌 채로 남는다 — 전원이 로비에 멈춘다.
            //
            // Fusion 은 NetworkSceneAsyncOp 로 Error·IsDone·AddOnCompleted 를 준다.
            // 받지 않는 것은 우리 쪽 선택이다.
            //
            // 459 에서 고치지 않은 이유: 같은 모양이 파티 복귀 전파에도 있어(RequestPartyReturn)
            // 실패를 본 뒤 할 일이 두 자리에서 다르다. 「시작 인원 2~5」와 범위가 다르므로
            // 씬 전환 실패 처리로 묶어 후속에서 본다.
            runner.LoadScene(SceneRef.FromIndex(buildIndex));

            return true;
        }

        /// <summary>
        /// 세션의 <b>신규 접수</b>를 열거나 닫는다. <b>Host 에서만 의미가 있다.</b>
        ///
        /// <para>
        /// <b>기존 참가자는 건드리지 않는다.</b> 붙어 있는 연결과 Host 서버 역할에는
        /// 영향이 없다 — 새로 들어오는 것만 막는다. 규칙이 정한 것이 그것이다
        /// (<c>GAME_RULES</c>: "참가 차단은 세션의 신규 접수를 닫는 것이며 기존
        /// 참가자의 접속이나 Host 서버 역할을 종료하는 것이 아니다").
        /// </para>
        ///
        /// <para>
        /// <b>왜 <c>IsOpen</c> 인가.</b> 셋 중에서 골랐다.
        /// </para>
        ///
        /// <code>
        /// IsOpen      신규 접수를 닫는다.  규칙이 말하는 것이 이것이다
        /// IsVisible   목록에서 숨긴다.  방 코드를 아는 사람은 그대로 들어온다 — 부족하다
        /// MaxPlayers  정원을 줄인다.  기존 참가자 수와 얽혀 경계가 지저분하다
        /// </code>
        ///
        /// <para>
        /// <b>★ 부르는 곳이 넷이다.</b> 「여는 쪽은 아직 없다」고 적어 두었던 자리인데
        /// 그 사이에 셋이 늘었다 (S15P21E101-459 까지).
        /// </para>
        ///
        /// <code>
        /// 카운트다운 시작   닫는다   코디네이터가 부른다 (459)
        /// 씬 전파 직전      닫는다   LoadNetworkScene.  위와 겹쳐도 무해하다
        /// 카운트다운 중단   연다     코디네이터가 부른다 (459).  위 닫기의 짝이다
        /// 파티 로비 복귀    연다     경기가 끝나고 명부까지 채운 뒤
        /// </code>
        ///
        /// <para>
        /// <b>그래도 <c>private</c> 다.</b> 이유는 바뀌었다 — 전에는 호출자가 없어서였고,
        /// 지금은 넷이 전부 이 클래스 안이거나 이 클래스가 넘긴 통로이기 때문이다.
        /// 공개 시그니처를 굳히면 멱등성·순서·판정 위치를 밖에 약속하게 된다.
        /// <c>RequestLeaveLobby</c> 가 그렇게 굳어서 게임 씬에서 던진다.
        /// </para>
        ///
        /// <para>
        /// <b>씬 전환 뒤에 만져도 된다 — 파티 복귀에서 확인했다</b> (2026-09-17 실측).
        /// 전에 여기 적어 두었던 「안전한지 아직 모른다」는 부르는 사람이 없던 때의 말이다.
        /// </para>
        /// </summary>
        private void SetSessionOpen(bool open)
        {
            var runner = _sessionBackend?.ActiveRunner;

            if (runner == null) { return; }

            // Host 만 방의 상태를 바꾼다. 클라이언트가 불러도 아무 일도 없어야 한다.
            if (runner.IsServer == false) { return; }

            runner.SessionInfo.IsOpen = open;

            // 실측이 유일한 검증 수단이라 순간을 남긴다. 이 줄이 없으면 거절 사유만
            // 보고 「닫혀서 그런가」를 추측하게 된다.
            //
            // ★ 한 방에서 여러 번 찍힌다. 경기 한 판이 끝까지 가면 최소 셋이다 —
            // 카운트다운 시작에 닫고, 씬 전파 직전에 또 닫고(겹친다), 파티 복귀에 연다.
            // 카운트다운이 접히면 그 자리에 「열었습니다」가 하나 더 낀다.
            //
            // 그래서 이 줄을 셀 때는 개수가 아니라 순서를 본다 — 「닫고 열었나」와
            // 「열고 닫았나」가 뜻이 정반대인데 개수로는 갈리지 않는다.
            Debug.Log($"세션 신규 접수를 {(open ? "열었습니다" : "닫았습니다")}. room={runner.SessionInfo.Name}", this);
        }

        /// <summary>
        /// 로비 참가자의 확정 역할을 <see cref="_roleSnapshot"/> 에 옮겨 담는다.
        /// 반드시 로비가 살아 있을 때 불러야 한다.
        /// </summary>
        /// <remarks>
        /// <b><c>Unassigned</c> 는 담지 않는다.</b> 카운트다운 전에는 전원이 그 값이라,
        /// 담아두면 "역할이 있는데 Unassigned" 와 "아예 못 찍었다" 가 구분되지 않는다.
        /// 없는 사람은 조회에서 <c>Unassigned</c> 로 나오므로 결과는 같고, 뜻만 분명해진다.
        /// </remarks>
        private void CaptureRoles()
        {
            _roleSnapshot.Clear();
            _preferredRoleSnapshot.Clear();

            var players = _lobby?.Players;

            if (players == null) { return; }

            for (var i = 0; i < players.Count; i++)
            {
                var info = players[i];

                // 희망 역할은 전원 찍는다. 아래 continue 보다 앞이어야 한다 —
                // 확정 역할이 없는 사람도 희망은 있고, 복귀할 때 그것을 되돌린다.
                // 「모른다」를 뜻하는 값이 RolePreference 에는 없다.
                _preferredRoleSnapshot[info.Id] = info.PreferredRole;

                if (info.FinalRole == FinalRole.Unassigned) { continue; }

                _roleSnapshot[info.Id] = info.FinalRole;
            }
        }

        /// <summary>
        /// 찍어둔 확정 역할을 돌려준다. 모르면 <see cref="FinalRole.Unassigned"/>.
        /// <see cref="PlayerSpawner"/> 가 자리를 고를 때 쓴다.
        /// </summary>
        /// <remarks>
        /// <b>모른다고 스폰을 막지 않는다.</b> 역할 없이도 사람은 서야 한다.
        /// 스포너가 <c>Unassigned</c> 를 "아무 자리나" 로 다룬다.
        /// </remarks>
        /// <summary>
        /// 그 사람의 확정 역할을 찾는다. 없으면 <c>false</c>.
        ///
        /// <para>
        /// <b>Host 에서만 값이 있다.</b> 스냅샷을 찍는 <see cref="CaptureRoles"/> 가
        /// <see cref="LoadNetworkScene"/> 안, 그것도 <c>IsServer</c> 검사 뒤에 있다.
        /// <b>클라이언트에서 부르면 언제나 <c>false</c> 다</b> — 컴파일도 되고 예외도 안 난다.
        /// </para>
        ///
        /// <code>
        /// 찍힘    LoadNetworkScene   게임 씬으로 넘어가기 직전
        /// 지워짐  ReleaseSpawnState  방이 끝날 때
        /// </code>
        ///
        /// <para>
        /// <b><c>false</c> 는 세 가지를 뭉뚱그린다.</b> Host 가 아니거나, 아직 게임 씬에
        /// 안 들어갔거나, 그 사람이 로비 명부에 없거나(중도 참가).
        ///
        /// <b>나누지 않는 근거는 소비자 쪽에 있다.</b> Interaction 의 처리 문법이
        /// "역할 없음 = 요청 무시" 하나뿐이라, 셋을 갈라 받아도 다르게 행동할 방법이 없다
        /// (2026-09-01 확인). <see cref="FinalRole.Unassigned"/> 까지 네 경우가
        /// 같은 곳으로 수렴한다. <b>지금 없어서가 아니라 앞으로도 필요 없다.</b>
        /// 다르게 행동해야 하는 소비자가 생기면 그때 나눈다.
        /// </para>
        ///
        /// <para>
        /// <b>못 찾으면 <paramref name="role"/> 은 <see cref="FinalRole.Unassigned"/> 다.</b>
        /// 돌려주는 값을 무시하고 <paramref name="role"/> 만 써도 안전하다 —
        /// 우연이 아니라 보장이다.
        /// </para>
        ///
        /// <para>
        /// Interaction 담당 요청으로 열었다 (2026-09-01). 그쪽 어댑터가 경계에서
        /// <see cref="PlayerRef"/> 를 받으므로 이 모양이 맞다.
        /// <see cref="FusionLobbyBackend.ToPlayerId"/> 가 <c>internal</c> 이라
        /// 바깥에서는 직접 변환할 수 없다.
        /// </para>
        /// </summary>
        public bool TryResolveRole(PlayerRef player, out FinalRole role)
            => _roleSnapshot.TryGetValue(FusionLobbyBackend.ToPlayerId(player), out role);

        /// <summary>
        /// 스포너에게 넘길 역할. 모르면 <see cref="FinalRole.Unassigned"/>.
        /// 조회는 <see cref="TryResolveRole"/> 하나만 쓴다 — 두 벌이 되면 갈라진다.
        /// </summary>
        private FinalRole ResolveRole(PlayerRef player)
            => TryResolveRole(player, out var role) ? role : FinalRole.Unassigned;

        private void Awake()
        {
            // ⚠️ 아래 두 가드보다 먼저 만든다.
            //
            // 저 둘은 이 인스턴스를 「쓰지 않는다」로 표시할 뿐, 컴포넌트를 즉시
            // 없애지는 못한다 — 씬 루트 가드는 Destroy 도 안 부르고, Destroy 를
            // 부르는 쪽도 그 프레임의 Update 는 돈다. 그래서 만드는 자리를 가드
            // 뒤에 두면 Update 가 null 을 잡는다 (/code-review 2026-09-16).
            //
            // 가드 뒤에서 만들고 부르는 자리마다 null 검사를 다는 길도 있지만,
            // 부르는 자리가 여덟이고 앞으로 는다. 만드는 자리를 올리는 쪽이 한 번에 끝난다.
            _failureWatch = new MatchResultFailureWatch(_resultStore);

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

            // 씬 활동을 제품 로그에 남긴다 (S15P21E101-451).
            //
            // ⚠️ 이 줄이 없으면 씬 활동 여섯 중 하나만 찍힌다. Fusion 이 주관하는 전환만
            // RunnerCallbackRelay 로 오고(SceneLoadStarting), Bootstrap·로비 해체처럼
            // SceneManager 가 직접 도는 것은 관측할 통로가 없었다.
            //
            // 여기가 자리인 이유 — 위 두 가드를 통과한 인스턴스가 하나뿐이고,
            // 이 오브젝트는 DontDestroyOnLoad 라 씬을 넘어 살아 있다. 그래서
            // 「씬이 바뀌는 동안 구독이 끊기는」 구간이 없다.
            SceneManager.sceneLoaded += HandleSceneLoadedForLog;
            SceneManager.sceneUnloaded += HandleSceneUnloadedForLog;

            // 구간의 시작을 글로 남긴다. 검증에서 분모를 세는 계측 도구는 설치 시점이
            // 여기와 달라, 이 줄이 없으면 「몇 건 차이가 정상인가」를 매번 추정하게 된다.
            Debug.Log(SceneActivityLog.Started(), this);

            // 지금 씬을 기본값으로 잡아둔다. Bootstrap 에서 초기화하면 Bootstrap 이 들어간다.
            // 로비로 넘어갈 때 SetNetworkScene 으로 바뀐다.
            //
            // 활성 씬을 늦게 읽지 않는 이유는 FusionSessionBackend 생성자 주석에 있다.
            // 세션을 한 번 끊으면 활성 씬이 Fusion 의 임시 씬으로 바뀐다.
            _networkScene = ResolveSessionScene();

            _sessionBackend = new FusionSessionBackend(CreateRunner, () => _networkScene);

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
                Disconnected = HandleDisconnected,
                SceneLoadDone = HandleSceneLoadDone,
                SceneLoadStarting = HandleSceneLoadStarting,

                // 카운트다운이 시작된 뒤에는 새 접속을 거절한다 (S15P21E101-459).
                //
                // 신규 접수 닫기와 짝이지만 막는 자리가 다르다 — 그쪽은 Photon 클라우드가
                // 거절하고, 이쪽은 그 문을 이미 지난 접속을 호스트에서 거절한다.
                // 둘 다 있어야 닫힌다 (2026-09-18 간격 사다리).
                //
                // 로비가 없으면 받는다. 로비 밖에서 세션을 쓰는 단독 검증 경로를
                // 막지 않기 위해서다.
                //
                // ★★ _lobby 필드를 읽는다. Lobby 속성으로 바꾸면 안 된다 —
                // 그 속성은 _lobbyIsCurrentContext 가 꺼지면 null 을 돌려주고,
                // HandleSceneLoadDone 이 경기 씬에 들어갈 때 그것을 끈다.
                // 속성으로 바꾸면 경기 중에 이 람다가 true 가 되어 접속을 다시 받는다.
                //
                // 이 파일의 다른 자리는 전부 Lobby 속성을 쓰므로 「일관성 있게」 고치고
                // 싶어지는 자리다. ⚠️ 그렇게 고쳐도 테스트는 전부 통과한다 —
                // 테스트는 코디네이터만 보고 이 배선을 보지 않는다.
                ShouldAcceptConnection = () => _lobby == null || _lobby.AcceptsNewPlayers
            };

            // 프리팹이 없으면 스포너를 만들지 않는다.
            // 여기서 막지 않으면 사람이 들어올 때마다 같은 오류가 반복해서 나온다.
            if (playerPrefab != null)
            {
                // 역할은 함수로 넘긴다. 스냅샷을 통째로 주면 스포너가 사전 수명까지
                // 신경 써야 하고, 여기서 값을 갱신해도 스포너가 옛 사본을 들게 된다.
                // FusionSessionBackend 가 씬을 Func 로 받는 것과 같은 이유다.
                _spawner = new PlayerSpawner(playerPrefab, ResolveRole);
            }
            else
            {
                Debug.LogWarning(
                    $"{nameof(playerPrefab)} 이 비어 있어 플레이어를 스폰하지 않습니다. " +
                    "NetworkServices 의 인스펙터에 플레이어 프리팹을 지정하세요.",
                    this);
            }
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
            // 방을 새로 여는 것은 복귀가 아니다. 앞선 복귀 시도가 실패해
            // 표시가 남아 있을 수 있어 여기서도 내린다. 걸쇠도 같이 내린다 —
            // 전파를 보낸 뒤 씬 로드 완료가 오기 전에 방이 닫혔으면 참으로 남는다.
            // 표시가 남아 있을 수 있어 여기서도 내린다.
            _returningToParty = false;
            _partyReturnInFlight = false;

            // 씬 활동 로그의 옛 국면도 같은 이유로 내린다 (S15P21E101-451).
            //
            // ★ HandleLobbyExited 하나로는 모자란다. 연결이 끊기거나 방장이 사라져
            // 그 경로를 안 지나고 세션이 끝나면, 다음 방의 로비 씬 로드 줄에
            // 지난 세션의 국면이 「(마지막)」 꼬리표를 달고 붙는다.
            //
            // ★ 파티 복귀는 이 자리를 지나지 않는다 (2026-09-17 실측). 방을 새로
            // 만드는 것이 아니라 같은 방의 로비를 다시 세우기 때문이다 — 그래서
            // 복귀의 로비 씬 줄에는 앞 경기의 「Ended(마지막)」 이 그대로 붙는다.
            // 그 줄이 이 값을 만든 이유이므로 잃는 것이 아니라 얻는 것이다.
            _lastSeenPhase = null;

            _awaitingLobbyBackend = true;
            _lobbyBackendSpawnRequested = false;
            _relayRegistered = false;
            _lobbyBackendDeadline = Time.unscaledTimeAsDouble + LobbyBackendTimeoutSeconds;
        }

        /// <summary>
        /// 경기에서 돌아왔다. <b>로비를 다시 세운다.</b>
        ///
        /// <para>
        /// <b>게임 씬으로 갈 때 로비 백엔드가 씬과 함께 죽는다.</b> <c>DontDestroyOnLoad</c> 가
        /// 아니고, 그 뒤로 아무도 되돌리지 않아 다시 세울 길이 꺼진 채 남는다 — 살아 있는
        /// 코디네이터가 죽은 백엔드를 가리키고, 조회는 실패하고, 경기 중 나가기는 예외가 난다.
        /// </para>
        ///
        /// <para>
        /// <b>여기서 하는 일은 「다시 세우게 하는 것」뿐이다.</b> 씬 전파와 세션 재개방은
        /// 하지 않는다 — 전원 복귀 작업이 소유한다. 이 함수는 <b>러너가 살아 있고 세션이
        /// 유지되는 상태</b>를 전제한다.
        /// </para>
        ///
        /// <para>
        /// <b>되돌리는 값은 둘이다. 셋이 아니다.</b>
        /// <c>_relayRegistered</c> 는 되돌리지 않는다 — 러너가 그대로 살아 있어 옛 등록도
        /// 유효하고, 되돌리면 펌프가 <c>AddCallbacks</c> 를 한 번 더 불러 <b>같은 relay 가
        /// 두 번 등록된다.</b> 그 뒤 러너 콜백이 두 번씩 배달된다.
        ///
        /// 지금은 받는 쪽 가드들이 그것을 흡수한다 — 명부는 <c>IndexOf(id) >= 0</c>,
        /// 스폰은 <c>_requested.Contains</c> 와 <c>TryGetPlayerObject</c>, 이탈은
        /// <c>index &lt; 0</c>. <b>그래서 「깨진다」가 아니라 「그 가드들에 기대는 상태가
        /// 된다」가 정확하다.</b> 가드가 하나 사라지는 날 조용히 어긋난다.
        /// (Fusion 이 같은 객체의 중복 등록을 걸러내는지는 확인하지 않았다 — 안 걸러낸다는
        /// 전제로 둔다.)
        /// 방을 처음 열 때(<see cref="HandleLobbyEntered"/>)는 러너도 새것이라 셋을 다 세운다.
        /// </para>
        ///
        /// <para>
        /// 두 값을 되돌리면 <see cref="Update"/> 의 펌프가 처음부터 다시 돌아
        /// <b>스폰 → 조회 → 준비 대기 → 로비 상태 구성</b>까지 기존 코드가 알아서 간다.
        /// 새로 만드는 배선은 <see cref="LobbyRebuilt"/> 하나뿐이다.
        /// </para>
        /// </summary>
        /// <returns>
        /// 다시 세우기를 시작했으면 <c>true</c>.
        /// 경기 씬이 아니거나 러너가 없거나 이미 세우는 중이면 <c>false</c>.
        /// </returns>
        public bool RebuildLobbyForReturn()
        {
            // 로비를 가진 적이 없으면 다시 세울 것도 없다.
            if (_lobby == null) { return false; }

            // 지금 씬에서 이미 세웠으면 백엔드가 살아 있다 — 다시 세울 이유가 없다.
            // 이것이 경기당 한 번을 보장한다: 복귀로 세운 뒤 또 불러도 여기서 막히고,
            // 다음 씬 전환이 HandleSceneLoadDone 에서 내려 준다.
            //
            // _matchSceneActive 로 가드하지 않는다 — 그 값은 클라이언트에서 영원히 거짓이다.
            if (_lobbyBuiltSinceSceneLoad) { return false; }

            var runner = _sessionBackend?.ActiveRunner;

            if (runner == null) { return false; }

            // 이미 세우는 중이면 두 번 켜지 않는다. 데드라인이 뒤로 밀려
            // 「제 시간에 못 세웠다」 판정이 늦어진다.
            if (_awaitingLobbyBackend) { return false; }

            _returningToParty = true;

            _awaitingLobbyBackend = true;
            _lobbyBackendSpawnRequested = false;
            _lobbyBackendDeadline = Time.unscaledTimeAsDouble + LobbyBackendTimeoutSeconds;

            return true;
        }

        /// <summary>
        /// <b>전원을 파티 로비로 데려온다.</b> Host 만 의미가 있다.
        ///
        /// <code>
        /// 1  배정 역할 스냅샷을 비운다      직전 경기 역할을 승계하지 않는다 (GAME_RULES)
        /// 2  씬 상태를 복귀용으로 되돌린다   RestorePreGameScene()
        /// 3  씬 전파                    runner.LoadScene
        /// </code>
        ///
        /// <para>
        /// <b>나머지 셋은 여기서 하지 않는다.</b> 로비 재구성·재스폰 차단 해제·접수 재개는
        /// <b>씬 로드가 끝난 뒤</b>여야 해서 <see cref="HandleSceneLoadDone"/> 과
        /// 로비를 세우는 자리로 넘긴다. 여기서 먼저 부르면 탐색이 본게임 씬에서
        /// 로비 백엔드를 찾다가 시한을 태운다.
        /// </para>
        ///
        /// <para>
        /// <b><see cref="LoadNetworkScene"/> 을 쓰지 않는다.</b> 그 함수는 「경기로 간다」에
        /// 맞춰진 부작용을 다섯 개 단다 — 로비에서 전원 스폰 · 접수 닫기 ·
        /// 경기 씬 표시 · 되돌릴 기준 오염 · 직전 배정 역할 재승계. 방향이 반대면
        /// 그 값들이 전부 반대로 틀린다 (S15P21E101-259 티켓 본문).
        /// </para>
        ///
        /// <para>
        /// <b>1번이 이 함수에서 유일하게 새로 필요한 조각이다.</b> 지금 두 스냅샷을
        /// 비우는 곳은 <see cref="CaptureRoles"/> 뿐이고 <b>확정과 희망을 같이</b> 비운다.
        /// 복귀에서는 확정만 비워야 한다 — 희망은 S15P21E101-238 이 되돌리려고
        /// 들고 있는 값이다.
        /// </para>
        /// <para>
        /// <b>판정은 <see cref="PartyReturnRules"/> 가 한다.</b> 가드가 다섯이라
        /// 여기 흩어 두면 한 곳만 고치고 다 고쳤다고 쓰게 된다.
        /// <b>EditMode 에서 이 함수로 닿을 수 있는 갈래는 러너가 없는 것 하나뿐이다</b> —
        /// <c>AddComponent</c> 가 <c>Awake</c> 를 부르지 않아 세션이 서지 않는다.
        /// 그 한 갈래는 <c>NetworkServicesWiringTests</c> 가 덮고 있고(거짓이면서
        /// 던지지 않는지), 나머지 넷은 순수 함수 쪽 표가 덮는다.
        /// <b>경기 종료 검사가 빠져 있던 것이 리뷰에서 잡혔다</b>(MR !243).
        /// 되돌아갈 씬이 찍혀 있는지는 경기 중에도 참이라 그것만으로는 못 가른다.
        /// </para>
        /// </summary>
        /// <returns>
        /// 전파를 시작했으면 true. 그 밖에는 false — <b>오류가 아니다.</b>
        /// 경기가 끝나지 않았거나, Host 가 아니거나, 이미 보냈거나, 갈 곳이 없는 경우다.
        /// </returns>
        public bool ReturnPartyToLobby()
        {
            var runner = _sessionBackend?.ActiveRunner;

            // 상태를 바꾸기 전에 묻는다. 아래 두 줄이 역할 스냅샷을 지우고
            // 경기 백엔드를 놓으므로, 뒤에 물으면 이미 놓은 뒤다.
            if (PartyReturnRules.CanReturn(
                    isServer: runner != null && runner.IsServer,
                    returnInFlight: _partyReturnInFlight,
                    preGameSceneValid: _preGameScene.IsValid,
                    matchPhaseReady: IsMatchPhaseReady,
                    phase: CurrentMatchPhase) == false)
            {
                return false;
            }

            // 직전 경기의 배정 역할을 지운다. 희망 역할은 남긴다.
            _roleSnapshot.Clear();

            // 씬·스폰 플래그·경기 씬 표시를 갈 때 찍은 값으로 되돌리고 경기 백엔드를 놓는다.
            RestorePreGameScene();

            // 두 번 부르면 두 번 전파된다. 그러면 이미 세운 로비 백엔드가 씬과 함께
            // 다시 사라지고, 그 사이 복귀 알림을 받은 화면은 죽은 코디네이터를 들게 된다
            // (S15P21E101-238 에서 같은 부류의 사고가 났다).
            //
            // 「부르는 쪽이 한 번만 부른다」에 기대지 않는다. 결과 화면의 버튼을
            // 두 번 누르는 것이 실제로 일어난다.
            //
            // 내리는 곳은 씬 로드 완료 하나다 — 그 자리에서 복귀 처리가 끝난다.
            _partyReturnInFlight = true;

            // 되돌린 값으로 전파한다. RestorePreGameScene 이 _networkScene 을 세웠다.
            //
            // ⚠️ 여기도 반환값을 버린다 — LoadNetworkScene 의 전파와 같은 모양이다.
            // 읽다가 깨지면 바로 위 걸쇠가 선 채로 남는다. 내리는 자리 넷 중 이 경로에
            // 해당하는 것은 씬 로드 완료(HandleSceneLoadDone)뿐이고 그것이 안 오므로,
            // 나머지 셋(방 새로 열기·정리)은 세션을 떠나야 닿는다 — 그 판에서는 재시도가 막힌다.
            // 씬 전환 실패 처리로 묶어 후속에서 본다 (S15P21E101-459 에서 확인).
            runner.LoadScene(_networkScene);

            return true;
        }

        /// <summary>
        /// 찍어둔 희망 역할을 새 로비에 되돌린다. <b>Host 에서만, 복귀할 때만 부른다.</b>
        ///
        /// <para>
        /// <b>도둑은 건너뛴다.</b> <c>LobbyPlayerState.Joined</c> 가 이미 도둑을 넣으므로
        /// 되돌릴 것이 없고, 요청 경로도 값이 같으면 아무 일도 하지 않는다.
        /// 실제로 되돌아가는 것은 <b>집주인을 희망했던 사람</b>뿐이다.
        /// </para>
        ///
        /// <para>
        /// <b>명부에 없는 사람은 건너뛴다.</b> 경기 중에 나간 사람의 id 가 스냅샷에 남아
        /// 있는데, 그대로 요청하면 그 경로가 거절 알림을 낸다 — 받을 사람이 없는 거절이
        /// UI 로 나간다.
        /// </para>
        /// </summary>
        private void RestorePreferredRoles(LobbyCoordinator lobby)
        {
            if (_preferredRoleSnapshot.Count == 0) { return; }

            // 명부를 돌면서 고치지 않는다. 대상을 먼저 뜨고, 그 다음에 요청한다.
            //
            // LobbyCoordinator.Players 는 내부 리스트를 그대로 돌려준다(=> _playerInfos).
            // 아래 HandleRequest 는 PublishAndRefresh 를 타면서 그 리스트를 Clear 하고
            // 다시 채운다 — 즉 돌고 있는 리스트를 그 안에서 갈아끼운다.
            //
            // 한 번에 도는 방식도 지금은 맞게 동작한다. 희망 역할 변경이 사람을 더하지도
            // 빼지도 정렬을 바꾸지도 않아 인덱스가 그대로 유효하기 때문이다. 그것이 조건이고,
            // 깨지면 예외도 로그도 없이 일부만 복원된 채 남는다. 조건에 기대지 않는다.
            var players = lobby.Players;
            var targets = new List<PlayerId>(players.Count);

            for (var i = 0; i < players.Count; i++)
            {
                var id = players[i].Id;

                if (_preferredRoleSnapshot.TryGetValue(id, out var wish) == false) { continue; }
                if (wish == RolePreference.Thief) { continue; }

                targets.Add(id);
            }

            for (var i = 0; i < targets.Count; i++)
            {
                var id = targets[i];

                lobby.HandleRequest(
                    id,
                    LobbyRequestKind.ChangePreferredRole,
                    _preferredRoleSnapshot[id],
                    ready: false);
            }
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

            // 복귀 표시도 내린다. 이것이 남으면 다음에 방을 새로 열 때
            // LobbyAvailable 대신 LobbyRebuilt 가 나가고, 낡은 스냅샷으로
            // 희망 역할이 되돌려진다 — 새 방인데 지난 경기 값이 붙는다.
            _returningToParty = false;
            _partyReturnInFlight = false;

            var runner = _sessionBackend.ActiveRunner;

            if (runner != null)
            {
                runner.RemoveCallbacks(_relay);
                runner.Shutdown();
            }

            ReleaseSpawnState();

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
                new PreferenceRandomRoleAssignment(count => UnityEngine.Random.Range(0, count)),
                () => Time.unscaledTimeAsDouble,

                // 로비를 벗어났음을 세션에 알리는 통로.
                // 이것이 없으면 한 번 로비에 들어간 뒤로 방 생성·참가가 영구히 막힌다.
                _session.NotifyLobbyExited,

                // 세션을 실제로 끊는 통로 (S15P21E101-126).
                //
                // 예전에는 로비 백엔드의 LeaveSession 이 했는데, 그 객체는 로비 씬과 함께
                // 죽어서 경기 중에는 러너를 못 잡았다. 예외 없이 조용히 돌아서서 러너가
                // 살아남았고, 화면만 메인 메뉴로 갔다.
                //
                // 여기서는 세션 백엔드가 러너를 들고 있어 씬과 무관하게 닿는다.
                //
                // ?. 를 쓰면 안 된다. ActiveRunner 는 FusionSessionBackend 의 필드를 그대로
                // 내는데 그 필드는 스폰 때 한 번 대입되고 어디서도 null 로 되돌려지지
                // 않는다. Shutdown 된 러너는 유니티가 오브젝트를 파괴하지만 참조는 남으므로,
                // ?. 는 그것을 「있다」로 읽고 파괴된 오브젝트에 Shutdown 을 부른다.
                // 아래 HandleLobbyExited 가 같은 이유로 == 로 검사한다.
                () =>
                {
                    var runner = _sessionBackend == null ? null : _sessionBackend.ActiveRunner;

                    if (runner != null) { runner.Shutdown(); }
                },

                // 신규 접수를 여닫는 통로 (S15P21E101-459).
                //
                // 카운트다운이 시작되면 닫고 접히면 다시 연다 — 코디네이터가 그 짝을
                // 들고 있다. 전에는 씬 전파 직전에만 닫았고, 그 사이에 들어온 사람이
                // 역할 없이 경기로 갔다.
                //
                // ★ 이 두 호출부는 로비 안이라 세션이 확실히 살아 있다.
                // SetSessionOpen 설명이 「씬 전환 뒤에 만지는 것이 안전한지 모른다」고
                // 적어 둔 그 위험 구간이 아니다.
                open => SetSessionOpen(open));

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
                foreach (var player in runner.ActivePlayers) { NotifyPlayerJoined(lobby, runner, player); }

                // 찍어둔 희망 역할을 되돌린다. 위 루프가 전원을 Thief 로 넣은 직후여야 한다 —
                // 먼저 넣으면 그 사람이 명부에 아직 없어서 요청이 거절된다.
                //
                // 기존 요청 경로를 그대로 쓴다. 권한 검사(CanChangePreferredRole)와 전파가
                // 그 안에 있어서, 되돌리기 전용 통로를 새로 뚫지 않는다.
                if (_returningToParty) { RestorePreferredRoles(lobby); }

                // 신규 접수를 다시 연다. 마지막이어야 한다 — UI 가 못 박았다:
                // 「경기 종료 신호만으로 참가를 다시 열지는 않습니다. 파티 로비가
                // 참가자를 받을 준비를 마친 뒤 다시 허용해 주세요.」
                //
                // 이 자리가 그 「준비를 마친 뒤」다. 로비가 세워지고 명부까지 채운 다음이다.
                // 씬 로드 완료에 두면 아직 로비가 없어서, 그 사이에 들어온 사람이 빈 로비를 본다.
                //
                // 복귀일 때만 부른다. 첫 입장에서는 방이 이미 열려 있다.
                if (_returningToParty) { SetSessionOpen(true); }
            }

            // 스폰도 같은 이유로 여기서 한 번 훑는다.
            // 방을 연 사람 자신은 러너 콜백이 이 시점보다 먼저 지나가 있다.
            //
            // 로비에서는 세우지 않는다. 아직 바닥이 없어 그대로 떨어진다
            // (2026-08-31 실측: 이 줄을 막지 않아 로비에서 수직속도 -266 이 나왔다).
            //
            // 게임 씬은 "씬을 다 읽었다" 시점의 SpawnAll 이 맡는다.
            // 옛 주석이 예고한 이동이 그것이다.
            //
            // 다만 이 줄이 로비 전용은 아니다. RebuildLobbyForReturn 이 이 함수를
            // 게임 씬에서도 들어오게 만들었고(S15P21E101-238), 게임 씬에서 _spawnPlayers 는
            // true 다 (LoadNetworkScene 이 그렇게 세운다). 2026-09-08 실측에서 실제로
            // 이 줄을 게임 씬에서 통과했다.
            //
            // 그때 아무 일도 안 난 이유는 PlayerSpawner._requested 가 아직 그 사람들을
            // 들고 있어서다 — 이 파일 밖의 가드다. NotifySceneChanged 가 그 집합을 비우므로,
            // 씬 전환과 복귀 사이의 순서가 바뀌면 여기서 다시 세우게 된다.
            if (_spawnPlayers) { _spawner?.SpawnAll(runner); }

            // 전부 성공했다. 이제 밖에 내놓는다.
            lobby.LobbyExited += HandleLobbyExited;

            _lobby = lobby;

            // 알리기 전에 세운다. LobbyAvailable 을 받은 UI 가 그 자리에서
            // LobbyLoadout 을 읽는데 아직 null 이면 안 된다.
            _lobbyLoadout = new LobbyLoadoutCatalog();

            // 같은 이유로 알리기 전에 켠다. 이 값이 거짓이면 Lobby 접근자가 null 을
            // 돌려주므로, 알림을 받고 바로 읽는 구독자가 빈손으로 돌아간다.
            _lobbyIsCurrentContext = true;

            _awaitingLobbyBackend = false;

            // 붙은 순간을 남긴다. 이 줄이 없으면 성공은 아무것도 안 찍히고 실패만 찍혀서,
            // 「복귀했는데 파티 화면이 안 뜬다」 는 신고가 들어와도 백엔드를 못 세운 것인지
            // 세웠는데 알림이 안 간 것인지 로그로 못 가른다. 경기 국면 백엔드에 같은 줄이
            // 있고 같은 이유다.
            //
            // Host= 가 있어야 클라이언트에서도 세워졌는지가 갈린다 — 스폰은 Host 만 하지만
            // 찾기는 전원이 한다. 복귀= 는 첫 입장과 복귀를 가른다.
            //
            // 식별자를 찍지 않는다. 방 코드는 이 게임의 참가 자격이라(GAME_RULES: 비공개
            // 방 코드로만 참가) 로그에 남으면 로그를 공유하는 순간 그 방에 들어올 수 있다.
            Debug.Log($"로비 백엔드에 붙었습니다. Host={runner.IsServer}, 복귀={_returningToParty}", this);

            // 대입한 다음에 알린다. 먼저 알리면 구독자가 읽는 순간 아직 null 이다.
            // 구독자에서 난 예외가 여기까지 올라와 로비를 무너뜨리면 안 된다.
            try
            {
                // 둘 중 하나만 낸다. 복귀에 방 입장 알림을 내면 UI 가 조용히 지나간다 —
                // 받는 쪽이 「이미 로비를 들고 있으면 반환」으로 시작하고, 복귀하면
                // 코디네이터가 새 객체인데 UI 는 옛 객체를 들고 있다.
                // 어느 갈래로 갔든 이 씬에서 로비를 세운 것이다.
                _lobbyBuiltSinceSceneLoad = true;

                if (_returningToParty)
                {
                    _returningToParty = false;
                    LobbyRebuilt?.Invoke();

                    // 복귀에도 첫 입장 알림을 낸다. 갈래를 나눈 이유가 여기서는
                    // 성립하지 않는다 — 그 이유는 「받는 쪽이 이미 로비를 들고 있으면
                    // 반환한다」였고, 그건 씬을 넘어 살아남는 구독자에게만 맞다.
                    // 로비 씬과 함께 새로 만들어지는 구독자는 아무것도 안 들고 있어
                    // 이 알림을 받아야 화면을 채운다.
                    //
                    // 살아남는 구독자는 두 알림을 다 받는다. 두 번째는 그쪽 가드
                    // (「이미 로비를 들고 있으면 반환」)가 흡수한다 — 2피어 실측에서
                    // 확인했다 (S15P21E101-259, 2026-09-09).
                    //
                    // 순서는 결과를 바꾸지 않는다. 뒤집으면 옛 코디네이터가 그 가드를
                    // 막고, 그 뒤 복귀 알림이 버리고 다시 붙는다 — 막는 이유만 다르고
                    // 끝 상태는 같다. 출제에서 확인했다.
                    //
                    // 그래도 복귀 알림을 먼저 두는 것은 읽는 순서 때문이다.
                    // 좁은 경우를 먼저, 일반 알림을 나중에 둔다.
                    LobbyAvailable?.Invoke();
                }
                else
                {
                    LobbyAvailable?.Invoke();
                }
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        /// <summary>
        /// 누가 들어왔다. 로비 목록에 넣고 몸을 하나 세워준다.
        ///
        /// 로비가 아직 없어도 스폰은 해야 한다. 백엔드를 찾는 데 몇 프레임이 걸리는데
        /// 그 사이에 들어온 사람을 건너뛰면 그 사람만 몸이 없는 채로 남는다.
        /// </summary>
        private void HandlePlayerJoined(PlayerRef player)
        {
            NotifyPlayerJoined(_lobby, _sessionBackend == null ? null : _sessionBackend.ActiveRunner, player);

            // 로비에 있는 동안은 세우지 않는다. 본게임 씬을 읽을 때 SpawnAll 이 전원을 세운다.
            if (_spawnPlayers) { _spawner?.Spawn(_sessionBackend.ActiveRunner, player); }
        }

        /// <summary>
        /// 입장을 코어에 알린다. 아직 <see cref="_lobby"/> 에 대입하기 전에도 쓸 수 있도록
        /// 대상을 인자로 받는다. <paramref name="runner"/> 도 같은 이유로 받는다 —
        /// 러너를 세우는 중이라 <c>_sessionBackend.ActiveRunner</c> 가 아직 비어 있을 수 있다.
        /// </summary>
        private void NotifyPlayerJoined(LobbyCoordinator lobby, NetworkRunner runner, PlayerRef player)
        {
            if (lobby == null) { return; }

            var id = FusionLobbyBackend.ToPlayerId(player);

            lobby.NotifyPlayerJoined(id, ResolveDisplayName(runner, player));
        }

        /// <summary>
        /// 명부에 올릴 이름을 정한다. <b>이 자리가 신뢰 경계다</b> —
        /// 값이 밖에서 오고, 여기서 정한 것이 전 피어에 복제된다.
        ///
        /// <para>
        /// 순서가 셋이다.
        /// <list type="number">
        /// <item>★ <b>자기 자신은 토큰을 거치지 않는다.</b>
        /// <c>GetPlayerConnectionToken</c> 은 「서버로 접속할 때 플레이어가 쓴 토큰」을
        /// 돌려주는데 Host 는 자기에게 접속하지 않는다. 그래서 자기 줄은
        /// <see cref="FusionSessionBackend.LocalDisplayName"/> 에서 가져온다.</item>
        /// <item>남이 보낸 토큰을 읽는다. 길이·인코딩이 못 쓸 것이면 빈 문자열이 온다
        /// (<see cref="DisplayNameToken.Decode"/>).</item>
        /// <item>둘 다 못 구하면 대체 이름을 짓는다. <b>빈 이름을 명부에 올리지 않는다</b> —
        /// 화면에 이름 없는 줄이 서면 그게 누구인지 아무도 모른다.</item>
        /// </list>
        /// </para>
        ///
        /// <para>
        /// <b>클라이언트에서도 지나간다.</b> 러너 콜백이 전 피어에 오기 때문이다.
        /// 거기서는 토큰이 언제나 null 이라 대체 이름이 나오지만,
        /// <c>LobbyCoordinator.NotifyPlayerJoined</c> 가 Host 가 아니면 바로 돌아가므로
        /// 그 값은 쓰이지 않는다. 명부는 복제로 내려온다.
        /// </para>
        /// </summary>
        private string ResolveDisplayName(NetworkRunner runner, PlayerRef player)
        {
            if (runner != null && player == runner.LocalPlayer)
            {
                string own = _sessionBackend == null ? string.Empty : _sessionBackend.LocalDisplayName;

                if (string.IsNullOrEmpty(own) == false) { return own; }
            }
            else if (runner != null)
            {
                // ★ 자기 자신이 아닐 때만 묻는다. Host 가 아니면 null 이 온다(Fusion 문서).
                string sent = DisplayNameToken.Decode(runner.GetPlayerConnectionToken(player));

                if (string.IsNullOrEmpty(sent) == false) { return sent; }
            }

            return FusionLobbyBackend.BuildPlaceholderName();
        }

        /// <summary>
        /// 누가 나갔다. 목록에서 빼고 <b>몸도 치운다.</b>
        /// 치우지 않으면 나간 사람이 그 자리에 그대로 서 있다.
        /// </summary>
        private void HandlePlayerLeft(PlayerRef player)
        {
            _lobby?.NotifyPlayerLeft(FusionLobbyBackend.ToPlayerId(player));

            // 몸을 치우기 전에 알린다. 받는 쪽이 Runner.TryGetPlayerObject 로 마지막
            // 위치를 읽어 장비를 떨어뜨리는데, 디스폰 뒤에는 그 오브젝트가 없다.
            //
            // 구독자에서 난 예외가 몸 치우기를 막으면 나간 사람이 그 자리에 그대로
            // 서 있는다. 구독자는 씬 오브젝트라 구독을 안 풀고 사라질 수 있어
            // 실제로 던질 수 있다 — NetworkSceneLoaded 와 같은 이유로 감싼다.
            try
            {
                PlayerLeftSession?.Invoke(player);
            }
            catch (System.Exception exception)
            {
                // 예외만 찍으면 읽는 사람이 「무엇이 안 끝났는가」를 모른다.
                // 이 구독자가 좌석·함정 지점·장비를 걷고 이탈 판정을 내는 쪽이라,
                // 중간에 끊기면 마지막 도둑이 나가도 경기가 끝나지 않는다 —
                // 시간이 다 차기를 기다려야 끝난다. 그게 어디서 왔는지 알려준다.
                Debug.LogError(
                    $"이탈 통보 구독자가 던졌습니다. player={player} — 좌석·함정 지점·장비 정리와 "
                    + "이탈 판정이 중간에 끊겼을 수 있습니다. 아래 예외를 보세요.", this);
                Debug.LogException(exception, this);
            }

            _spawner?.Despawn(_sessionBackend.ActiveRunner, player);
        }

        /// <summary>
        /// 네트워크 씬을 다 읽었다. <b>플레이어를 세우는 정식 시점이 여기다.</b>
        ///
        /// <para>
        /// 세션이 시작될 때 한 번, 그 뒤 <c>Runner.LoadScene</c> 마다 다시 불린다.
        /// 로비에서 게임 씬으로 넘어가면 그전에 세운 몸이 사라지므로
        /// 여기서 전원을 다시 세워야 한다.
        /// </para>
        ///
        /// 입장 시점 스폰(<see cref="HandlePlayerJoined"/>)은 그대로 둔다.
        /// 씬이 이미 올라온 뒤에 들어온 사람은 이 콜백을 받지 못한다.
        /// 두 경로가 겹쳐도 스포너가 걸러낸다.
        /// </summary>
        private void HandleSceneLoadDone()
        {
            // 씬이 바뀌었으니 로비 백엔드는 죽었다. 스폰된 오브젝트고 DontDestroyOnLoad 가
            // 아니다. 이 콜백은 relay 로 걸려 Host·클라이언트 양쪽에서 돈다 —
            // 그래서 클라이언트도 다시 세울 수 있게 된다.
            _lobbyBuiltSinceSceneLoad = false;

            if (_spawner != null)
            {
                _spawner.NotifySceneChanged();

                // 로비에서는 세우지 않는다. 아직 바닥이 없어 그대로 떨어진다.
                if (_spawnPlayers) { _spawner.SpawnAll(_sessionBackend.ActiveRunner); }
            }

            // 로비 연습 장비는 씬이 바뀌면 끝난다. 본게임 장비는 Scene 진입 시 역할별로
            // 새로 초기화되며 이 값과 무관하다 — 살려두면 UI 가 본게임 HUD 를 여기에
            // 붙여 로비 연습 수량을 본게임에 표시할 수 있다.
            //
            // 여기여야 한다 — 처음에 씬을 로드하는 자리에 뒀는데 그건 Host 전용이라
            // 클라이언트에서는 안 지워졌다 (실측으로 잡았다). UI 는 전 피어에서 도는데
            // 정작 클라에 값이 남아 있었다 — 바로 아래 주석이 말하는 그 함정이다.
            //
            // 조건 없이 지우는 근거는 "세션의 첫 씬 로드가 로비"라는 것 하나다.
            // 그때는 아직 로비 백엔드를 못 찾았으므로 없는 것을 지운다.
            //
            // ⚠️ 였던 것 — 다시 세우는 곳이 로비 백엔드를 처음 찾은 자리 한 군데뿐이라,
            //    "경기 후 로비 복귀" 처럼 로비 씬을 다시 로드하는 경로가 생기면 여기서
            //    지운 값이 영영 안 돌아온다고 적어 뒀다.
            //
            //    해소됐다. 그 경로를 만든 티켓(S15P21E101-238)이 같이 풀었다 —
            //    RebuildLobbyForReturn 이 _awaitingLobbyBackend 를 다시 켜서 그 자리를
            //    다시 돌게 한다. 지우는 조건을 좁히지 않아도 된다.
            _lobbyLoadout = null;

            // 씬이 바뀌었으니 로비는 이 화면의 관할이 아니다. 위 _lobbyLoadout 과 같은 이유·같은 수명.
            //
            // 로비 씬으로 들어오는 로드에서도 꺼진다. 그래도 맞다 — 그 시점에는 아직
            // 백엔드를 못 찾았고, 찾으면 그 자리에서 다시 켠다.
            //
            // 다시 켜는 곳은 위 _lobbyLoadout 과 마찬가지로 백엔드를 찾는 자리 하나뿐이다.
            // 그래서 "로비 씬을 다시 로드하면서 백엔드 탐색을 다시 열지 않는" 경로가
            // 생기면 이 값이 영영 안 돌아온다 — 파티 복귀는 탐색을 다시 열도록
            // 만들어져 있다(S15P21E101-238).
            _lobbyIsCurrentContext = false;

            // 전 피어가 찾아본다. Host 만 스폰하지만, 클라이언트도 스스로 찾지 않으면
            // 국면을 영원히 못 본다 — 씬 전환은 Host 만 시작하기 때문이다.
            BeginLookingForMatchBackend();

            // 명부를 여기서 찍는다. 이름은 로비 백엔드가 실어 오는데 게임 씬이 열리면
            // 그 백엔드가 디스폰돼 물어볼 곳이 없어진다. 코디네이터(_lobby)는 씬을 넘어
            // 살아남아 마지막으로 받은 목록을 들고 있다 — 그것을 베낀다.
            //
            // 이 함수여야 한다 — CaptureRoles 는 LoadNetworkScene 안이고 그 함수는
            // Host 전용(IsServer 검사)이라 클라이언트는 아예 안 돈다. 클라이언트가
            // 끼어들 수 있는 자리는 「씬을 다 읽었다」 하나다. 티켓-184 에서 같은
            // 함정을 실측으로 잡았다.
            //
            // 함수 안에서의 자리는 두 조건 사이다.
            //   앞이어야 하는 것   NetworkSceneLoaded 알림 — 받은 UI 가 그 자리에서
            //                    명부를 읽는데 아직 비어 있으면 안 된다
            //   뒤로 미룬 것       BeginLookingForMatchBackend — 이 줄은 try 로 감싸여
            //                    있지 않아서, 여기서 예외가 나면 탐색까지 같이 죽는다
            var hadParticipants = _participants.Count > 0;
            _participants = MatchRosterRules.Build(_lobby?.Players);

            // 명부가 바뀌면 CanSpectate 의 답도 바뀐다 — 명부에 없으면 거짓이기 때문이다.
            // 로비에서 미리 구독한 화면은 이 알림이 없으면 명부가 빈 채로 굳는다.
            //
            // 「새 명부가 비었나」가 아니라 「둘 중 하나라도 있었나」로 본다.
            // 새 것만 보면 5명 → 0명이 조용히 지나간다 — 그때가 답이 제일 크게
            // 바뀌는 순간이다. 아래 ReleaseSpawnState 도 옛 상태를 본다.
            //
            // 여기 둬도 위 표의 「뒤로 미룬 것」에 안 걸린다 — 이 알림은 안에서
            // 예외를 막으므로 아래 탐색·알림을 죽이지 않는다.
            if (hadParticipants || _participants.Count > 0) { RaiseSpectatorTargetsChanged(); }

            // 알림이 먼저 나가면 UI 가 로딩을 지우는데 아직 아무도 안 서 있다.
            // 구독자에서 난 예외가 스폰까지 되돌리면 안 되므로 여기서 막는다.
            try
            {
                NetworkSceneLoaded?.Invoke();
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception, this);
            }

            // 명부 표시 점검. 「고칠 수 있나」가 아니라 「조용히 틀렸는지」를 보는 자리다.
            //
            // 「함수 맨 끝이다.」 위 알림들 앞에 두면 여기서 던지는 순간 씬 로드
            // 알림이 안 나가고 UI 가 로딩 화면에 갇힌다 — 이 함수 앞부분 주석이
            // 말하는 그 상자 안이다. 명부는 이미 위에서 만들어졌으니 이 자리로
            // 밀어도 답이 같다. 옮길 수 있으면 옮긴다.
            //
            // 이 목록을 만드는 곳이 이 함수 한 곳뿐이라, 만드는 순간 표시가 틀리면
            // 경기 내내 그대로 남는다. 로비는 값이 바뀔 때마다 다시 내보내서 저절로
            // 고쳐지는데 여기는 그 경로가 없다.
            //
            // 두 숫자를 따로 찍는다. 방장이 0 이면 방장 id 가 아직 안 온 것이고,
            // 본인이 0 이면 복제된 목록에 자기가 없는 것이다 — 원인이 다르다.
            // 식별자는 찍지 않는다. 방 코드가 참가 자격이라 로그를 공유하면 그대로 들어온다.
            //
            // 「빈 명부」는 일부러 보지 않는다. 이 함수는 로비 씬 로드에서도 도는데
            // 그때는 빈 명부가 정상이고, 「지금 게임 씬인가」를 가르는 _matchSceneActive 는
            // 클라이언트에서 영원히 거짓이라(S15P21E101-238) 피어 무관하게 구분할 방법이 없다.
            //
            // ⚠️ 그 값을 조건에 넣으면 238 과 같은 Host 전용 결함이 다시 생긴다.
            //    경기 중 빈 명부는 이름도 방장도 본인도 없는 더 나쁜 상태인데
            //    여기서는 안 걸린다는 사실을 그대로 적어 둔다.
            if (_participants.Count > 0)
            {
                var hostCount = MatchRosterRules.CountHosts(_participants);
                var selfCount = MatchRosterRules.CountSelves(_participants);

                if (hostCount != 1 || selfCount != 1)
                {
                    Debug.LogWarning(
                        $"경기 명부의 방장·본인 표시가 하나가 아닙니다. " +
                        $"방장={hostCount}, 본인={selfCount}, 인원={_participants.Count}. " +
                        $"이 목록은 씬 로드 완료에서 한 번만 만들어져 경기 내내 이 값으로 남습니다.",
                        this);
                }
                else
                {
                    // 개수가 맞았다. 이제 「누구를」 가리키는지 본다.
                    //
                    // 개수만으로는 부족하다. 명부가 복제 상태로 바뀌면 Host 가 만든 표가
                    // 전 피어로 가는데, 그 표에도 본인은 정확히 하나다 — Host 자기 자신이다.
                    // 위 검사는 통과하고 지목 대상만 틀린다. 그때 화면에서는 남의 결과가
                    // 자기 결과로 강조되고, 비방장이 「내가 나가면 방이 닫힙니다」 경고를 받는다.
                    //
                    // 변환은 FusionLobbyBackend.ToPlayerId 를 쓴다. RawEncoded 와
                    // PlayerRef.PlayerId 가 이름만 비슷하고 값이 다른 함정이 있어
                    // (2026-09-01 Interaction 실측) 규칙을 한 곳에만 둔다.
                    var runnerForRoster = _sessionBackend?.ActiveRunner;

                    var localId = runnerForRoster == null
                        ? PlayerId.None
                        : FusionLobbyBackend.ToPlayerId(runnerForRoster.LocalPlayer);

                    var selfId = MatchRosterRules.FindSelfId(_participants);

                    // 러너가 없으면 비교 기준이 없다. 모르는 것을 틀렸다고 하지 않는다.
                    if (localId.IsValid && selfId != localId)
                    {
                        Debug.LogWarning(
                            $"경기 명부의 본인 칸이 다른 사람을 가리킵니다. " +
                            $"명부={selfId.Value}, 이 피어={localId.Value}, 인원={_participants.Count}. " +
                            $"개수는 맞으므로 개수 검사로는 걸리지 않습니다 — " +
                            $"명부가 복제 상태로 바뀌면 이렇게 됩니다.",
                            this);
                    }
                }
            }

            // 파티 복귀인지 씬으로 판정한다. Fusion 이 씬 정보를 복제로 나르므로
            // 이 물음의 답이 Host·클라이언트에서 같다 — 걸쇠를 두면 그 걸쇠를
            // 세우는 자리가 Host 전용이 되고, 클라이언트는 영영 로비를 못 세운다
            // (S15P21E101-238 에서 잡힌 부류다).
            //
            // 로비를 가진 적이 없으면 복귀가 아니다. 세션의 첫 씬 로드는 이 콜백을
            // 내지 않으므로(2026-09-09 실측) 여기 오는 로비 씬 로드는 복귀뿐이다.
            //
            // 걸쇠는 판정과 무관하게 내린다. 이 값의 뜻은 「전파를 보냈고 씬 로드
            // 완료를 기다린다」이고, 그 기다림은 여기서 끝난다.
            //
            // 판정 안에 두면 안 된다 — SceneCount 가드가 걸려 판정이 거짓이 되는
            // 날, 걸쇠가 참으로 남아 다시 시도조차 못 하게 된다. 그 가드는
            // 「로비가 안 세워진다」는 복구 가능한 실패로 내리려고 넣은 것인데,
            // 걸쇠가 그것을 복구 불가로 승격시킨다.
            _partyReturnInFlight = false;

            // RebuildLobbyForReturn 은 위에서 _lobbyBuiltSinceSceneLoad 를 내린 뒤여야
            // 가드를 통과한다. 그 줄이 이 함수 맨 위에 있다.
            if (_lobby != null && IsPartyLobbyLoaded())
            {

                RebuildLobbyForReturn();

            }
        }

        /// <summary>
        /// 지금 러너가 들고 있는 네트워크 씬이 파티 로비인가.
        ///
        /// <para>
        /// <b>복제되는 값을 본다.</b> <c>NetworkRunner.SceneInfo</c> 는 Fusion 이 씬을
        /// 따라오게 하는 그 값이라 피어마다 같다. 로컬 활성 씬을 쓰지 않는 이유는
        /// Multiple Peer 모드에서 그것이 Fusion 임시 씬을 가리킨 선례가 있기 때문이다
        /// (2026-08-27).
        /// </para>
        ///
        /// <para>
        /// 로비 씬 기준이 무효면 거짓이다 — 빌드 목록 밖이라 로비를 열지 못한 경우이고,
        /// 그때는 돌아갈 로비가 없다.
        /// </para>
        /// </summary>
        private bool IsPartyLobbyLoaded()
        {
            if (_partyLobbyScene.IsValid == false) { return false; }

            var runner = _sessionBackend?.ActiveRunner;

            if (runner == null) { return false; }

            var info = runner.SceneInfo;

            // 우리 전이는 단일 로드다. 둘 이상이면 우리가 모르는 경로이므로
            // 답하지 않는다.
            //
            // 이 줄이 없으면 추론 하나에 세션이 걸린다. runner.LoadScene 의
            // 씬 로드 모드 기본값이 Fusion 문서에 적혀 있지 않다 — 단일이라고 보는
            // 근거는 열거형 0 이 Single 이라는 것과 게임 전환 뒤 로비가 사라진 것을
            // 본 것뿐이다(2026-09-09). 그 추론이 틀려 로비 씬이 목록에 남으면
            // 경기 씬 로드 완료에서 이 함수가 참을 돌려주고, 그러면 경기 중에
            // 로비 백엔드를 찾다가 AbandonLobbyBackend 가 세션과 러너를 닫는다 —
            // 전원이 경기 중에 방에서 튕긴다.
            //
            // 개수를 먼저 보면 그 경우에 판정이 거짓이 되어, 치명적 실패가
            // 「로비가 안 세워진다」는 보이는 실패로 내려간다.
            if (info.SceneCount != 1) { return false; }

            return info.Scenes[0] == _partyLobbyScene;

        }


        // ────────────────────────────────────────────────────────────
        //  경기 백엔드 — 로비 백엔드와 같은 스폰·발견 방식이다
        // ────────────────────────────────────────────────────────────

        /// <summary>
        /// 지금 국면. 백엔드가 아직 없으면 <see cref="MatchPhase.Preparation"/> 이다.
        ///
        /// <para>
        /// 준비를 기본값으로 두는 이유는 그것이 유일하게 안전한 오답이기 때문이다 —
        /// 늦게 받은 피어가 잠깐 준비로 보이면 다음 복제에 따라잡지만, 종료로 보이면
        /// 그 사이에 종료 연출이 뜬다.
        /// </para>
        /// </summary>
        public MatchPhase CurrentMatchPhase
            => _matchBackend == null ? MatchPhase.Preparation : _matchBackend.Phase;

        /// <summary>경기 백엔드가 서서 국면을 물어볼 수 있는가.</summary>
        public bool IsMatchPhaseReady => _matchBackend != null && _matchBackend.IsReady;

        /// <summary>
        /// 국면 · 시계 유무 · 남은 시간을 <b>한 번에</b> 읽는다. UI 가 HUD 에 쓰는 값이다.
        ///
        /// <para>
        /// <b>따로 읽지 말라는 뜻이다.</b> <see cref="CurrentMatchPhase"/> ·
        /// <see cref="IsMatchPhaseReady"/> · <see cref="TryGetMatchElapsedSeconds"/> 를
        /// 차례로 부르면 그 사이에 값이 바뀌어 「국면은 침입인데 시계는 아직 없음」 같은
        /// <b>찢어진 조합</b>이 나온다. 화면에 그리면 사용자가 모순된 HUD 를 본다.
        /// </para>
        ///
        /// <para>
        /// <b>기존 조회는 그대로 둔다.</b> Interaction 어댑터가
        /// <see cref="TryGetMatchElapsedSeconds"/> 로 본게임 경과를 받아
        /// <c>EscapeTimeWindow.JudgeAt</c> 에 넘기는데, 그 쪽이 필요한 것은 남은 시간이
        /// 아니라 경과다. 화면용 값과 판정용 값을 한 표면으로 합치면 둘 중 하나가
        /// 상대에게 맞지 않는 모양이 된다.
        /// </para>
        ///
        /// <para>
        /// <b>타이머는 이 값을 주기적으로 다시 읽어 그린다.</b> 카운트다운은 초마다
        /// 바뀌는 값이라 이벤트로 밀 수 없다 — 계약 v1 불변조건 6(폴링 금지)의
        /// 예외이고, 그 근거는 계약 근거 문서에 적었다. 국면 전환처럼
        /// <b>순간</b>이 필요한 것은 <see cref="MatchPhaseChanged"/> 를 쓴다.
        /// </para>
        ///
        /// <para>백엔드가 아직 없으면 준비 · 시계 없음 · 0 이다.</para>
        /// </summary>
        public MatchPhaseSnapshot CurrentMatchSnapshot
            => _matchBackend == null
                ? MatchPhaseSnapshot.NotReady
                : _matchBackend.Snapshot;

        /// <summary>
        /// 본게임 참가자 명부 — 이름과 확정 역할. <b>Host·Client 양쪽에서 읽힌다.</b>
        ///
        /// <para>
        /// <c>UI_UX</c> 8.5 가 「도둑팀 상태 — 이름과 상태 아이콘」을 요구한다.
        /// <b>상태 아이콘은 여기 없다</b> — 속박·수면·기절은 Interaction·Player 것이다.
        /// 여기 담으면 같은 값이 두 경로로 흐르고 어느 쪽이 최신인지가 갈린다.
        /// </para>
        ///
        /// <para>
        /// <b>⚠️ 다만 UI 가 그 상태를 물을 경로가 아직 없다.</b> 조회 인터페이스
        /// <c>IIncapacitationQuery</c> 는 <c>GetOut.Core</c> 에, 유일한 구현
        /// <c>PlayerHealthController</c> 는 <c>GetOut.Player</c> 에 있는데
        /// <c>GetOut.UI</c> 는 둘 다 참조하지 않는다.
        /// </para>
        ///
        /// <para>
        /// <b>이 목록은 이름과 역할까지만 준다.</b> 상태를 붙이는 경로는 별도 계약이
        /// 필요하고, 경기 결과 읽기 계약과 같은 종류의 문제다 — 값은 있는데 UI 가
        /// 닿을 어셈블리가 없다. <b>이 목록을 쓰는 쪽이 그것까지 된다고 가정하지 않게
        /// 여기 적어 둔다.</b>
        /// </para>
        ///
        /// <para>
        /// <b><see cref="TryResolveRole"/> 과 다른 값이다.</b> 저쪽은 <b>Host 전용</b>
        /// 스폰용 스냅샷이라 클라이언트에서는 언제나 <c>false</c> 다. 이 목록은 전 피어가
        /// 읽는 표시용이다. 둘이 같은 원천(<see cref="Lobby"/> 의 참가자 목록)을 보지만
        /// 찍는 시점이 다르다 — 저쪽은 씬 로드 <b>전</b>(스폰이 바로 필요해서),
        /// 이쪽은 씬 로드 <b>완료 후</b>(클라이언트가 그때만 끼어들 수 있어서)다.
        /// </para>
        ///
        /// <para>
        /// <b>경기 중 바뀌지 않는다.</b> 경기 중 입장이 없고, 이탈해도 항목을 지우지
        /// 않는다 — UI 가 「이탈」로 표시할 대상이 남아 있어야 한다. 그래서 변경
        /// 이벤트가 없고, <b>UI 는 매핑을 한 번 만들어 끝까지 쓸 수 있다.</b>
        /// </para>
        ///
        /// <para>
        /// <b>순서가 전 피어에서 같다.</b> <c>StableOrder</c> 로 정렬한다 —
        /// 피어마다 순서가 다르면 같은 화면이 서로 다르게 그려진다.
        /// </para>
        ///
        /// <para>비어 있으면 아직 본게임 씬을 안 읽었거나 로비를 안 지난 판이다.</para>
        ///
        /// <para>
        /// <b>⚠️ 역할로 거를 때 <c>Unassigned</c> 를 같이 버리지 않는다.</b>
        /// 도둑팀 HUD 를 그리려고 <c>Role == Thief</c> 로 필터하면, 어떤 이유로 역할이
        /// <c>Unassigned</c> 로 남은 사람이 <b>화면에서 사라진다</b> — 이 목록이 그를
        /// 일부러 담고 있는 이유가 바로 그걸 막으려는 것인데, 거르는 쪽에서 되살아난다.
        /// </para>
        ///
        /// <para>
        /// <c>Unassigned</c> 는 <b>「도둑이 아니다」가 아니라 「모른다」</b>다.
        /// 카운트다운이 끝나면 전원 확정되므로 정상 흐름에는 없지만, 나왔을 때
        /// <b>역할 없이 보이는 편이 사라지는 것보다 낫다.</b>
        /// </para>
        /// </summary>
        public IReadOnlyList<MatchParticipant> MatchParticipants => _participants;

        /// <summary>
        /// 지금 경기의 번호. <b>경기 백엔드가 붙어 있을 때만 답한다.</b>
        ///
        /// <para>
        /// <b>값을 갖고 있어도 백엔드가 없으면 내주지 않는다.</b> 이것이 이 표면의
        /// 핵심이다 — 씬이 바뀌면 백엔드를 놓으므로, <b>다음 경기의 명부가 서는 동안
        /// 지난 경기의 번호가 나오는 창이 없어진다.</b> 그 창이 열려 있으면 조립기가
        /// 「유효한 값이니 쓰자」로 새 명부에 옛 번호를 찍는다.
        /// </para>
        ///
        /// <para>
        /// <b>결과에 붙은 번호를 여기서 가져오면 안 된다.</b> 조립기는 자기가 복제해
        /// 둔 번호를 읽어야 하고, 이 조회는 <b>그 번호가 아직 현재 경기의 것인지를
        /// 대조할 때</b> 쓴다. 현재 번호를 옛 결과에 붙이면 대조 자체가 무의미해진다.
        /// </para>
        /// </summary>
        /// <returns>백엔드가 붙어 있고 번호가 찍혀 있으면 <c>true</c>.</returns>
        public bool TryGetCurrentMatchId(out MatchId matchId)
        {
            // 백엔드의 MatchId 가 IsReady 를 먼저 보므로 디스폰된 뒤에도 안전하다.
            matchId = _matchBackend != null ? _matchBackend.MatchId : MatchId.None;

            return matchId.IsValid;
        }

        /// <summary>
        /// <b>그 경기의</b> 명부. 번호가 현재 경기의 것이 아니면 <c>false</c> 다.
        ///
        /// <para>
        /// <b><see cref="MatchParticipants"/> 와 다른 점이 번호 대조 하나다.</b>
        /// 그쪽은 「지금 명부」를 그냥 내주고, 이쪽은 <b>부르는 쪽이 들고 있는 번호와
        /// 같을 때만</b> 내준다. 결과 조립이 이쪽을 쓰는 이유는
        /// <b>명부와 결과가 각각 다른 경기를 가리키는 것을 막기 위해서</b>다 —
        /// 두 조회 사이에 경기가 바뀌면 그냥 내주는 쪽은 그것을 알 방법이 없다.
        /// </para>
        ///
        /// <para>
        /// <b>실패해도 <paramref name="participants"/> 는 <c>null</c> 이 아니다.</b>
        /// 빈 목록이 나간다 — 부르는 쪽이 <c>false</c> 를 보고도 목록을 만지는
        /// 경로가 있을 때 그 자리에서 터지지 않게 한다.
        /// </para>
        /// </summary>
        public bool TryGetParticipants(MatchId matchId, out IReadOnlyList<MatchParticipant> participants)
        {
            participants = System.Array.Empty<MatchParticipant>();

            if (matchId.IsValid == false) { return false; }

            if (TryGetCurrentMatchId(out var current) == false) { return false; }

            if (current != matchId) { return false; }

            participants = _participants;

            return true;
        }

        // ────────────────────────────────────────────────────────────
        //  경기 결과 — 받아 두고 조회로 내준다 (S15P21E101-343)
        // ────────────────────────────────────────────────────────────

        /// <summary>확정 결과 한 판분. 수명 규칙은 이 클래스가 아니라 저쪽에 있다.</summary>
        private readonly MatchResultStore _resultStore = new MatchResultStore();

        /// <summary>
        /// 종료 뒤 대기 시계와 이번 경기의 게시 추적. <b>상태는 전부 저쪽에 있다.</b>
        ///
        /// <para>
        /// <b>왜 뗐나.</b> 판정이 이 클래스 안에 있을 때는 그 분기에 도달하려면
        /// Fusion 세션과 조립기가 다 돌아야 했다 — 그래서 단위 테스트가 거짓 사유
        /// 차단 분기를 한 번도 안 지났고, UX/UI 가 리뷰에서 그것을 짚었다
        /// (2026-09-16, S15P21E101-410).
        /// </para>
        ///
        /// <para>
        /// 여기 남는 것은 <b>시각을 넣는 일과 결과값으로 로그·알림을 고르는 일</b>뿐이다.
        /// </para>
        /// </summary>
        /// <remarks>
        /// ⚠️ <see cref="Awake"/> 에서 만든다. 필드 초기화로는 못 만든다 —
        /// 저장소를 인자로 받는데, 필드 초기화는 다른 인스턴스 필드를 못 읽는다.
        /// </remarks>
        private MatchResultFailureWatch _failureWatch;

        /// <summary>
        /// 지금 등록된 조립기의 핸들. <b>하나뿐이다.</b>
        ///
        /// <para>
        /// 나중 등록이 먼저 것을 밀어내지 않는다 — 밀어내면 먼저 등록한 쪽은 자기
        /// 핸들이 죽은 것을 게시할 때에야 안다.
        /// </para>
        /// </summary>
        private MatchResultPublisherHandle _activePublisher;

        /// <summary>
        /// 결과가 확정됐다. <b>한 경기에 한 번만 나간다.</b>
        ///
        /// <para>
        /// 같은 내용 재게시로는 다시 나가지 않는다 — 화면이 같은 알림을 여러 번 받아
        /// 결과창을 다시 열지 않게 하는 자리다.
        /// </para>
        /// </summary>
        public event Action<MatchId> MatchResultSettled;

        /// <summary>
        /// 결과 제공이 닫혔다. <b>화면을 바꾸라는 신호가 아니다</b> —
        /// 「이 값을 현재 결과로 쓰지 말라」는 뜻이고 화면 흐름은 UX/UI 가 정한다.
        /// </summary>
        public event Action<MatchId> MatchResultClosed;

        /// <summary>
        /// 결과가 끝내 안 올라왔다. <b>판정하는 그 순간에만 나간다.</b>
        ///
        /// <para>
        /// <b>이것은 진단이다.</b> 패배 판정도, 자동 이탈도, 게시 재시도 중단도 아니다.
        /// 제공이 열려 있는 동안 늦게라도 게시가 성공하면 실패는 비워지고 정상 결과로
        /// 복구된다.
        /// </para>
        ///
        /// <para>
        /// <b>놓쳐도 조회로 읽을 수 있다.</b> 알림은 순간이라 늦게 붙은 화면은 못 받는데,
        /// <see cref="TryGetPublishFailure"/> 가 그 구간 동안 계속 답한다.
        /// </para>
        /// </summary>
        public event Action<MatchResultPublishFailure> MatchResultPublishFailing;

        /// <summary>
        /// 지금 화면에 내줄 지속 실패.
        ///
        /// <para>
        /// <b>현재 결과 제공 구간에서만 답한다.</b> 제공이 닫혔거나 경기가 바뀌었거나
        /// 세션이 없으면 <c>false</c> 다 — 확정 결과와 달리 <c>ResultClosed</c> 같은
        /// 사유를 내지 않는다. 실패는 「지금 문제가 있다」는 신호라, 구간이 지나면
        /// 내줄 뜻 자체가 없다.
        /// </para>
        /// </summary>
        public bool TryGetPublishFailure(out MatchResultPublishFailure failure)
        {
            TryGetCurrentMatchId(out var currentMatchId);

            return _resultStore.TryGetFailure(HasLiveSession, currentMatchId, out failure);
        }

        /// <summary>
        /// 지금 화면에 내줄 확정 결과.
        ///
        /// <para>
        /// <b>이 조회가 성공했다는 것 자체가 「확정됐다」는 뜻이다.</b> 미확정·부분
        /// 결과는 여기로 나오지 않고 사유와 함께 실패한다.
        /// </para>
        ///
        /// <para>
        /// <b>현재 경기 번호를 못 읽어도 실패하지 않는다.</b> 결과 표시 중에 원천이
        /// 사라지면 번호를 읽을 수 없는데, 그것은 「다른 경기다」가 아니다 —
        /// 그렇게 처리하면 <b>이 계약이 캐시를 둔 이유인 바로 그 경우에 화면이 빈손이 된다.</b>
        /// </para>
        /// </summary>
        public bool TryGetCurrentMatchResult(
            out MatchResultSnapshot snapshot, out MatchResultUnavailableReason reason)
        {
            TryGetCurrentMatchId(out var currentMatchId);

            return _resultStore.TryGetCurrent(
                HasLiveSession, currentMatchId, out snapshot, out reason);
        }

        /// <summary>
        /// 결과를 올릴 통로를 받는다. <b>조립기(Interaction)만 부른다.</b>
        ///
        /// <para>
        /// <b>등록도 실패한다.</b> 핸들을 그냥 돌려주면 실패를 알릴 통로가 없어서,
        /// 조립기가 「등록은 됐겠지」로 게시까지 가서야 막힌다.
        /// </para>
        /// </summary>
        public bool TryRegisterMatchResultPublisher(
            out IMatchResultPublisher publisher, out MatchResultRegisterRejected rejection)
        {
            publisher = null;

            if (HasLiveSession == false)
            {
                rejection = MatchResultRegisterRejected.NoSession;
                return false;
            }

            if (_resultStore.IsProvisionOpen == false)
            {
                rejection = MatchResultRegisterRejected.ProvisionClosed;
                return false;
            }

            if (TryGetCurrentMatchId(out var matchId) == false)
            {
                rejection = MatchResultRegisterRejected.MatchIdNotSet;
                return false;
            }

            if (_activePublisher != null)
            {
                rejection = MatchResultRegisterRejected.AlreadyRegistered;
                return false;
            }

            // 번호를 여기서도 건다. 이 줄까지 왔다는 것은 유효한 번호를 방금 읽었다는
            // 뜻인데, 폴링(Update)만 걸면 그 사실이 다음 프레임까지 어디에도 안 남는다.
            //
            // 그 사이에 백엔드가 디스폰되면 ReleaseMatchBackend 에서 다시 걸 수도 없다 —
            // TryGetCurrentMatchId 는 IsReady 를 먼저 보므로 디스폰된 뒤에는 None 이다.
            // 그러면 「읽을 수 있었던 번호」가 「모른다」로 나간다.
            //
            // UX/UI 지적 (2026-09-15): 「아직 공급 안 됨」과 「폴링이 아직 저장 안 함」이
            // 구분되지 않는다. 이 줄이 뒤엣것을 없앤다.
            LatchProvisionMatchId();

            _activePublisher = new MatchResultPublisherHandle(this, matchId);
            publisher = _activePublisher;
            rejection = default;

            // 해제한 뒤에도 참으로 남는다 — 「등록조차 안 했다」와 「등록했다가 놓았다」는
            // 다른 진단이고, 앞엣것만 NeverRegistered 다.
            _failureWatch.NoteRegistered();

            return true;
        }

        /// <summary>
        /// 세션이 살아 있는가. <b>러너가 있는지로 본다.</b>
        ///
        /// <para>
        /// 파괴된 러너는 유니티가 진짜 <c>null</c> 로 만들지 않으므로 <c>?.</c> 를
        /// 쓰지 않는다 — <c>HandleLobbyExited</c> 가 같은 이유를 적어 뒀다.
        /// </para>
        /// </summary>
        private bool HasLiveSession
        {
            get
            {
                if (_sessionBackend == null) { return false; }

                var runner = _sessionBackend.ActiveRunner;

                return runner != null;
            }
        }

        /// <summary>
        /// 핸들이 게시를 요청했다. <b>시도와 결과를 여기서 한 번에 기록한다.</b>
        ///
        /// <para>
        /// 판정은 <see cref="EvaluatePublish"/> 가 하고 이 메서드는 그 결과를 추적에
        /// 반영만 한다. <b>가른 이유는 거절 지점이 일곱이기 때문</b>이다 — 각 <c>return</c>
        /// 앞에 기록을 넣으면 하나를 빠뜨리고, 그러면 그 사유만 진단에서 조용히 사라진다.
        /// </para>
        /// </summary>
        private bool PublishFromHandle(
            MatchResultPublisherHandle handle,
            in MatchResultSnapshot snapshot,
            out MatchResultRejected rejection)
        {
            var accepted = EvaluatePublish(handle, in snapshot, out rejection);

            // 시도 세기·시계 멈춤·거절 기록이 전부 시계 쪽 일이다. 셋이 같이 움직여야
            // 진단이 맞으므로 한 자리에 둔다 — 세는 규칙과 멈추는 규칙은 그쪽 주석에 있다.
            _failureWatch.NotePublishResult(accepted, rejection);

            return accepted;
        }

        /// <summary>
        /// 게시를 받아들일지 판정하고, 받아들였으면 저장과 알림까지 한다.
        ///
        /// <para>
        /// <b>판정은 <see cref="MatchResultStore.EvaluatePublish"/> 가 한다.</b>
        /// 거절 우선순위가 그쪽 한 곳에 있고, 여기는 <b>세션·핸들·현재 번호처럼
        /// 이 클래스만 아는 값을 모아 넘기고</b> 결과에 따라 저장·알림·로그를 낸다.
        /// </para>
        ///
        /// <para>
        /// <b>가른 이유는 시험이다.</b> 판정이 이 안에 있으면 세션과 러너를 다 세워야
        /// 한 줄을 확인할 수 있는데, 저쪽은 값만 넣어 표로 돌릴 수 있다.
        /// </para>
        /// </summary>
        private bool EvaluatePublish(
            MatchResultPublisherHandle handle,
            in MatchResultSnapshot snapshot,
            out MatchResultRejected rejection)
        {
            TryGetCurrentMatchId(out var currentMatchId);

            var accepted = _resultStore.EvaluatePublish(
                HasLiveSession,
                ReferenceEquals(_activePublisher, handle),
                currentMatchId,
                in snapshot,
                out rejection,
                out var isNewSettlement,
                out var incompleteDetail);

            if (accepted == false)
            {
                LogPublishRejection(rejection, snapshot.MatchId, incompleteDetail);

                return false;
            }

            // 동일 내용 재게시다. 캐시도 알림도 건드리지 않는다 — 화면이 같은 알림을
            // 여러 번 받아 결과창을 다시 열지 않게 하는 자리다.
            if (isNewSettlement == false) { return true; }

            _resultStore.Settle(snapshot);

            // 알림은 저장이 끝난 뒤에 낸다. 중간에 내면 구독자가 되물었을 때
            // 아직 없는 결과를 본다.
            RaiseMatchResultSettled(snapshot.MatchId);

            return true;
        }

        /// <summary>
        /// 거절을 로그로 남긴다. <b>조립기가 보는 것은 사유 하나뿐이라</b>
        /// 「무엇이 모자랐나」는 여기에만 남는다.
        ///
        /// <para>
        /// <b>전부 남기지는 않는다.</b> 재시도·재등록으로 이어지는 사유
        /// (<c>MatchIdNotSet</c>·<c>NotRegistered</c>)는 정상 흐름에서 반복되므로
        /// 남기면 로그가 그것으로 덮인다. <b>남기는 둘은 「일어나면 안 되는 것」이다.</b>
        /// </para>
        /// </summary>
        private void LogPublishRejection(
            MatchResultRejected rejection, MatchId matchId, string incompleteDetail)
        {
            switch (rejection)
            {
                case MatchResultRejected.AlreadySettled:
                    // 확정된 값만 올라와야 하는데 달라졌다 — 그 자체가 신호다.
                    Debug.LogWarning(
                        $"확정된 결과와 내용이 다른 재게시를 거절했습니다. 경기={matchId}", this);
                    break;

                case MatchResultRejected.Incomplete:
                    Debug.LogWarning(
                        $"결과 게시를 거절했습니다 — {incompleteDetail}. 경기={matchId}", this);
                    break;
            }
        }

        /// <summary>핸들이 스스로 놓았다. 이미 바뀐 핸들이면 아무 일도 없다.</summary>
        private void ReleaseHandle(MatchResultPublisherHandle handle)
        {
            if (ReferenceEquals(_activePublisher, handle)) { _activePublisher = null; }
        }

        /// <summary>
        /// 시계를 확인한다. <see cref="Update"/> 에서 매 프레임 돈다.
        ///
        /// <para>
        /// <b>판정은 <see cref="MatchResultFailureWatch"/> 가 한다.</b> 여기 남는 것은
        /// <b>시각을 넣는 일</b>과 <b>결과값으로 로그·알림을 고르는 일</b>뿐이다 —
        /// 그 둘이 유니티에 묶여 있어서 저쪽으로 못 간다.
        /// </para>
        ///
        /// <para>
        /// <b>판정은 언제나 제공이 열린 구간 안에서 일어난다.</b> 시계가 제공 종료로
        /// 멈추기 때문이다 — 그래서 알림에 따로 한정을 걸 필요가 없다.
        /// </para>
        /// </summary>
        private void TickFailureWatch()
        {
            var outcome = _failureWatch.Tick(Time.unscaledTimeAsDouble, out var failure);

            switch (outcome)
            {
                case MatchResultFailureWatchOutcome.Raised:
                    // 진단은 로그로만 남는다. 조회 표면에 안 실린다 — 「무슨 일이 있었나」와
                    // 「지금 화면에 내줄 것이 있나」는 다른 물건이다.
                    Debug.LogWarning(
                        $"결과가 올라오지 않았습니다 — {failure}. " +
                        $"국면 종료 뒤 {_failureWatch.GraceSeconds}초를 기다렸습니다.",
                        this);

                    RaiseMatchResultPublishFailing(in failure);
                    return;

                case MatchResultFailureWatchOutcome.BlockedUntrustedReason:
                    // ★ 도달 불가여야 하는 조합이다. 여기 왔다면 앞의 불변이 깨진 것이라
                    // LogError 다 — 왜 도달 불가인지는 MatchResultFailureWatch.Tick 에 있다.
                    Debug.LogError(
                        $"실패 사유를 만들 수 없어 알림을 내지 않습니다 — 시도는 " +
                        $"{_failureWatch.PublishAttempts}회인데 거절 기록이 없습니다. " +
                        $"경기={_failureWatch.WatchedMatchId}. 게시가 성공했는데 확정이 없다는 뜻이라 " +
                        $"앞의 불변이 깨진 것입니다. (S15P21E101-410)",
                        this);
                    return;

                case MatchResultFailureWatchOutcome.BlockedBySettled:
                    // 확정이 이미 있다. 화면에 내줄 것이 있으므로 조용히 끝낸다 —
                    // 막고도 알리면 저장소만 깨끗하고 화면에는 거짓 실패가 뜬다.
                    return;

                default:
                    return;
            }
        }

        /// <summary>
        /// 씬 전환이 <b>시작됐다.</b> 결과 제공을 닫는다.
        ///
        /// <para>
        /// <b>완료가 아니라 시작이다.</b> 완료에서 닫으면 전환 시작과 완료 사이가
        /// 뚫린다 — 그 구간에 조회가 오면 다음 씬으로 가는 중인데도 지난 경기
        /// 결과가 현재 값으로 나간다.
        /// </para>
        ///
        /// <para>
        /// <b>지금은 모든 목적지에서 닫는다.</b> 계약은 「목적지를 보고 가른다」로
        /// 적었고 그 판정 자리가 여기인데, <b>우리 씬 셋 사이의 전환은 전부 닫아야
        /// 하는 것들이다</b> — 파티 로비 복귀도, 다음 경기도. 「결과 표시를 유지하는
        /// 씬 이동」은 아직 없다.
        /// </para>
        ///
        /// <para>
        /// <b>그래도 목적지를 읽어 로그로 남긴다.</b> 그런 이동이 생기면 여기에 예외를
        /// 더하게 되는데, 그때 <b>어떤 목적지들이 실제로 지나갔는지</b>를 알아야 무엇을
        /// 예외로 둘지 정할 수 있다. <b>조건문을 미리 만들어 두지 않는 이유는 아무것도
        /// 가르지 않는 조건이 「판정이 있다」는 착각을 주기 때문이다.</b>
        /// </para>
        ///
        /// <para>
        /// <b>씬 개수가 1 이 아니어도 닫는다.</b> 우리 전이는 단일 로드라 그것은
        /// 모르는 경로인데, <b>모를 때는 닫는 쪽이 안전하다</b> — 안 닫으면 결과가
        /// 조용히 새어 나가고 예외도 로그도 안 남는다. 개수는 로그에 적어 둔다.
        /// </para>
        /// </summary>
        private void HandleSceneLoadStarting(SceneRef destination, int sceneInfoCount)
        {
            var isPartyLobby = _partyLobbyScene.IsValid && destination == _partyLobbyScene;
            var wasOpen = _resultStore.IsProvisionOpen;

            // 완료 기준에 있는 로그다 — Host·Client 각각에서 목적지와 종료 시점이
            // 남아야 피어별로 대조할 수 있다. 한쪽만 찍히면 「언제 닫혔나」를
            // 비교할 대상이 없다.
            // ⚠️ 칸 이름이 「씬수」가 아니다. 씬 활동 줄(씬 로드·씬 해체)의 「씬수」와
            //    다른 것을 센다 — 저쪽은 그 순간 열려 있는 씬의 수
            //    (SceneManager.sceneCount) 이고, 이 값은 Fusion 이 이 세션에 싣는
            //    씬의 개수(runner.SceneInfo.SceneCount, 곧 Scenes 배열의 길이)다.
            //
            //    같은 이름으로 두면 두 줄의 숫자를 나란히 놓고 증감으로 읽게 된다 —
            //    실제 판에서 전환 시작이 1, 곧이은 경기 씬 로드가 2 였는데
            //    씬이 하나 는 것이 아니라 애초에 세는 대상이 달랐다 (S15P21E101-467).
            Debug.Log(
                $"씬 전환이 시작됐습니다 — 목적지={destination} 싣는씬개수={sceneInfoCount} " +
                $"파티로비={isPartyLobby} 제공열림이었나={wasOpen}",
                this);

            CloseResultProvision();
        }

        /// <summary>
        /// 결과 확정을 알린다. <b>구독자 예외를 여기서 막는다.</b>
        ///
        /// <para>
        /// <b>이 알림은 조립기의 <c>TryPublish</c> 안에서 동기로 나간다.</b> 막지 않으면
        /// 구독자가 던진 예외가 <b>게시 호출로 그대로 올라간다</b> — 계약이
        /// 「거절은 예외가 아니라 사유와 함께 <c>false</c>」로 못 박은 통로에서
        /// 예외가 나오는 것이고, 조립기가 그것을 잡을 이유가 생긴다.
        /// </para>
        ///
        /// <para>
        /// <b>처음에는 일부러 안 감쌌다.</b> 「삼키면 부른 쪽이 자기 호출이 어디까지
        /// 갔는지 모른 채 성공을 돌려받는다」가 이유였는데, <b>MR !352 리뷰의 반론이
        /// 더 맞다</b> — 저장은 이미 끝났으므로 게시는 실제로 성공한 것이고, 화면이
        /// 못 그린 것은 로그에 남는다. 부른 쪽이 받는 <c>true</c> 는 거짓이 아니다.
        /// </para>
        /// </summary>
        private void RaiseMatchResultSettled(MatchId matchId)
        {
            try
            {
                MatchResultSettled?.Invoke(matchId);
            }
            catch (System.Exception exception)
            {
                Debug.LogError(
                    $"결과 확정 구독자가 던졌습니다. 경기={matchId} — 결과 화면이 "
                    + "안 떴을 수 있습니다. 게시 자체는 성공했습니다. 아래 예외를 보세요.",
                    this);

                Debug.LogException(exception, this);
            }
        }

        /// <summary>
        /// 이 제공 구간의 경기 번호를 <b>처음 읽히는 순간에 건다.</b>
        ///
        /// <para>
        /// <b>왜 여는 자리에서 끝나지 않나.</b> 제공은 경기 백엔드가 준비되는 순간
        /// 열리는데, 번호는 그 백엔드의 <c>Spawned</c> 에서 찍혀 클라이언트에는
        /// <b>복제로</b> 온다. 여는 프레임에 아직 안 왔을 수 있다.
        /// </para>
        ///
        /// <para>
        /// <b>왜 닫는 자리에서 물으면 안 되나.</b> 파티 로비 복귀는 백엔드를 먼저
        /// 놓고 씬 전환을 시작한다 — 닫을 때는 읽을 원천이 이미 없다.
        /// </para>
        ///
        /// <para>
        /// <b>이미 걸렸으면 매 프레임 아무 일도 안 한다.</b> 저장 쪽이 먼저 거른다.
        /// </para>
        ///
        /// <para>
        /// <b>부르는 곳이 셋이다.</b> 폴링 하나로는 「읽을 수 있었던 번호」를 놓치는
        /// 구간이 남아서, 번호가 확실한 두 시점을 더 넣었다 (UX/UI 지적, 2026-09-15).
        /// <list type="bullet">
        /// <item><c>Update</c> — 복제가 늦게 올 때 처음 읽히는 순간을 잡는다</item>
        /// <item><c>TryRegisterMatchResultPublisher</c> — 유효한 번호를 방금 읽은 자리</item>
        /// <item><c>ReleaseMatchBackend</c> — <b>호스트</b>가 번호를 읽을 수 있는 마지막 순간</item>
        /// </list>
        /// </para>
        ///
        /// <para>
        /// <b>클라이언트에는 마지막 순간이 없다.</b> 그쪽은 백엔드를 스스로 놓지 않고
        /// Fusion 이 씬을 내리면서 디스폰하는데, 그때 <c>IsReady</c> 가 꺼져 번호가
        /// <c>None</c> 이 된다. 제공을 닫는 자리는 그보다 뒤다.
        /// <b>2026-09-15 실측에서 닫는 자리에 latch 를 넣어 봤고 안 걸렸다</b>
        /// (t394-latch). 그래서 클라이언트를 받치는 것은 <c>Update</c> 폴링 하나이고,
        /// 실제로는 경기 시작 직후에 걸려 닫힐 때까지 수십 초가 남는다.
        /// </para>
        ///
        /// <para>
        /// <b>셋을 다 넣어도 무조건 보장은 아니다.</b> 그 경기의 번호가 <b>한 번도</b>
        /// 읽히지 않은 채 구간이 닫히면 <c>MatchId.None</c> 이 나간다. 그것이
        /// 「모른다」의 뜻이고, 「지난 판 번호」로 물러나는 것보다 낫다는 것이
        /// 6절의 결정이다.
        /// </para>
        /// </summary>
        private void LatchProvisionMatchId([System.Runtime.CompilerServices.CallerMemberName] string from = "")
        {
            if (_resultStore.IsProvisionOpen == false) { return; }
            if (_resultStore.ProvisionMatchId.IsValid) { return; }

            if (TryGetCurrentMatchId(out var matchId) == false) { return; }

            if (_resultStore.LatchProvisionMatchId(matchId))
            {
                // 어느 자리가 걸었는지 같이 남긴다. 셋 중 무엇이 잡았는지가
                // 「아직 공급 안 됨」과 「폴링이 늦었을 뿐」을 가르는 정보다 —
                // 그 구분을 요구한 것이 UX/UI 지적이었다 (2026-09-15).
                // CallerMemberName 이라 부르는 쪽은 아무것도 안 넘긴다.
                Debug.Log($"결과 제공 구간의 경기 번호를 걸었습니다. 경기={matchId} 건자리={from}", this);
            }
        }

        /// <summary>
        /// 결과 제공을 닫는다. <b>같은 경기 안에서는 다시 열리지 않는다.</b>
        ///
        /// <para>
        /// <b>방어를 둘 단다.</b> 살아 있는 핸들을 무효로 만들고, 게시 경로에서도
        /// 제공 상태를 본다. 하나만 두면 <b>닫는 것과 게시가 같은 틱에 겹치는 구간</b>이
        /// 남는다.
        /// </para>
        ///
        /// <para>
        /// <b>실을 번호는 여기서 묻지 않는다.</b> 구간이 열릴 때 걸어 둔 것을 쓴다 —
        /// 이유는 <see cref="LatchProvisionMatchId"/> 에 적었다.
        /// </para>
        /// </summary>
        private void CloseResultProvision()
        {
            // ⚠️ 시계를 아래 early return 보다 먼저 멈춘다. 뒤에 두면 이미 닫힌 구간에서
            // 돌던 시계가 살아남아 5초 뒤에 알림을 낸다 — 조회는 제공 상태로 막히지만
            // 알림은 그대로 나가서, 이미 로비로 돌아간 화면이 실패 알림을 받는다.
            //
            // 「멈추면 아무것도 만들지 않는다」가 이 계약의 보장이고, 그 보장이
            // 이 한 줄의 위치에 걸려 있다.
            _failureWatch.Stop();

            if (_resultStore.IsProvisionOpen == false) { return; }

            // ⚠️ 닫히는 것은 「이 제공 구간의 경기」다. 그 번호는 구간이 열릴 때
            // 걸어 둔 것을 쓴다.
            //
            // ⚠️ SettledMatchId 로 물러나지 않는다. 저장은 경기가 바뀌어도 비우지
            //    않으므로(OnMatchBegan 주석), 이번 판이 한 번도 확정되지 않으면
            //    지난 판의 번호가 나간다 — 실패 판정이 나는 판이 정확히 그 경우다.
            //    2026-09-14 에 그렇게 돼 있었고 UX/UI 가 잡았다 (티켓 394).
            //
            // ⚠️ 여기서 현재 번호를 물어서도 안 된다 — 물어도 못 읽는다.
            //    양쪽 피어가 각각 다른 이유로 그렇다.
            //
            //    호스트   파티 로비 복귀가 RestorePreGameScene 에서 백엔드를 먼저 놓는다
            //    클라이언트 Fusion 이 씬을 내리면서 백엔드를 먼저 디스폰한다 —
            //            FusionMatchBackend.Despawned 가 IsReady 를 끄므로
            //            그 뒤의 MatchId 는 None 이다
            //
            //    2026-09-15 실측(t394-latch)에서 확인했다. 폴링을 끄고 돌렸더니
            //    닫는 자리에 latch 를 넣어도 클라이언트는 Match(none) 그대로였다.
            //    「닫을 때 다시 읽으면 된다」는 길은 여기서 닫힌다.
            var closingMatchId = _resultStore.ProvisionMatchId;

            _resultStore.CloseProvision();
            _activePublisher = null;

            // 이 값이 안 보이면 틀려도 못 잡는다. 실제로 못 잡았다 — 9/14 실측에서
            // 「번호 없음」이 세 번 나갔는데 찍는 곳이 없어 아무도 못 봤다.
            Debug.Log($"결과 제공을 닫았습니다. 경기={closingMatchId}", this);

            RaiseMatchResultClosed(closingMatchId);
        }

        /// <summary>
        /// 제공 종료를 알린다. <b>구독자 예외를 여기서 막는다.</b>
        ///
        /// <para>
        /// <b>이 알림은 Fusion 의 씬 로드 시작 콜백 안에서 나간다.</b> 구독자가 던지면
        /// 예외가 그 콜백까지 올라가 <b>전환 경로의 남은 일이 실행되지 않는다</b> —
        /// 2026-09-14 에 같은 경로에서 실측 로그가 던져 <c>SceneLoadDone</c> 이
        /// 도달하지 못한 적이 있다. <see cref="HandleMatchPhaseChanged"/> 와 같은 방어다.
        /// </para>
        /// </summary>
        private void RaiseMatchResultClosed(MatchId matchId)
        {
            try
            {
                MatchResultClosed?.Invoke(matchId);
            }
            catch (System.Exception exception)
            {
                Debug.LogError(
                    $"결과 제공 종료 구독자가 던졌습니다. 경기={matchId} — 결과 화면이 "
                    + "안 닫혔을 수 있습니다. 아래 예외를 보세요.", this);
                Debug.LogException(exception, this);
            }
        }

        /// <summary>
        /// 지속 실패를 알린다. <b>구독자 예외를 여기서 막는다.</b>
        ///
        /// <para>
        /// 이쪽은 <see cref="Update"/> 에서 나간다. 막지 않으면 그 프레임의 나머지가
        /// 끊기고, <b>판정은 한 번만 하므로 다음 프레임에 다시 알리지도 않는다</b> —
        /// 구독자 하나가 던지면 이 실패가 통째로 사라진다.
        /// </para>
        ///
        /// </summary>
        private void RaiseMatchResultPublishFailing(in MatchResultPublishFailure failure)
        {
            try
            {
                MatchResultPublishFailing?.Invoke(failure);
            }
            catch (System.Exception exception)
            {
                Debug.LogError(
                    $"결과 실패 구독자가 던졌습니다. {failure} — 실패 안내가 "
                    + "안 떴을 수 있습니다. 아래 예외를 보세요.", this);
                Debug.LogException(exception, this);
            }
        }

        /// <summary>
        /// 조립기가 들고 다니는 핸들. <b>밖에서 만들 수 없다.</b>
        ///
        /// <para>
        /// 판정을 이 클래스가 하지 않고 전부 <see cref="NetworkServices"/> 로 되돌리는
        /// 이유는, <b>유효성의 근거가 전부 그쪽에 있기 때문</b>이다. 여기서 미리
        /// 「나는 아직 유효한가」를 들고 있으면 그 값이 실제 상태와 갈린다.
        /// </para>
        /// </summary>
        private sealed class MatchResultPublisherHandle : IMatchResultPublisher
        {
            private readonly NetworkServices _owner;

            /// <summary>등록 시점의 경기. <b>진단용이다</b> — 판정은 소유자가 한다.</summary>
            private readonly MatchId _matchId;

            public MatchResultPublisherHandle(NetworkServices owner, MatchId matchId)
            {
                _owner = owner;
                _matchId = matchId;
            }

            public bool TryPublish(in MatchResultSnapshot snapshot, out MatchResultRejected rejection)
            {
                if (_owner == null)
                {
                    rejection = MatchResultRejected.NoSession;
                    return false;
                }

                return _owner.PublishFromHandle(this, in snapshot, out rejection);
            }

            public void Release() => _owner?.ReleaseHandle(this);

            public override string ToString() => $"결과게시핸들({_matchId})";
        }

        /// <summary>
        /// <b>지금 이 사람을 관전해도 되는가.</b> 모르면 언제나 거짓이다.
        ///
        /// <para>
        /// 판정은 Interaction 이 한다 — 개인 결과가 미확정이고 속박이 아닌 도둑이다.
        /// 이 클래스는 <b>부르기 전후로 지키는 약속</b>만 담당한다.
        /// </para>
        ///
        /// <code>
        /// 1  명부에 없는 id 면        거짓
        /// 2  술어가 없으면            거짓
        /// 3  술어를 부른다
        /// 4  술어가 던지면            거짓 (예외는 밖으로 안 나간다)
        /// </code>
        ///
        /// <para>
        /// <b>1번을 이 클래스가 하는 것은 UI 요청이다</b> (2026-09-04) — 공개 표면의
        /// 약속이 술어 구현과 무관해야 한다. 명부를 이미 들고 있고 정원이
        /// <see cref="LobbyRules.SessionCapacity"/> 명이라 훑는 비용은 없다.
        /// </para>
        ///
        /// <para>
        /// <b>다만 호출마다 클로저가 하나 생긴다</b> — 아래 예외 로그가 <c>id</c> 를
        /// 캡처하기 때문이고, 술어가 던지지 않아도 만들어진다. 알림을 받았을 때만
        /// 도는 경로라 전이 1회당 정원만큼이다. 프레임마다 부르면 그 가정이 깨진다.
        /// </para>
        ///
        /// <para>
        /// <b>명부가 비어 있는 구간은 전부 거짓이다.</b> 로비와 씬 로드 이전이 그렇고,
        /// 그때는 관전할 대상 자체가 없으므로 맞는 답이다.
        /// </para>
        ///
        /// <para>
        /// <b>목록으로 내지 않는다.</b> 부를 때마다 새 목록을 만들면 프레임마다
        /// 쓰레기가 쌓인다. 정원이 5명이라 UI 가
        /// <see cref="MatchParticipants"/> 를 이 술어로 거르는 편이 싸다 (UI 동의).
        /// </para>
        ///
        /// <para>
        /// <b>술어 안에 계약에 없는 조건이 하나 더 있다 — 아바타 존재 확인.</b>
        /// Interaction 이 <c>Runner.TryGetPlayerObject</c> 실패를 거짓으로 처리한다
        /// (S15P21E101-220 에서 통보받음). <b>결과·팀·접속·속박 조건을 대신하는
        /// 주 판정이 아니고, 실제로 관전 가능한 아바타가 존재하는지를 확인하는
        /// 마지막 안전 조건이다</b> (UI 표현 그대로, 유지하기로 확정).
        /// </para>
        ///
        /// <para>
        /// <b>「주 판정이 아니다」를 적어 두는 이유.</b> 그 말이 없으면 다음 사람이
        /// 중복 검사로 보고 지운다. 계약 문서에 없고 코드에만 있는 조건은
        /// 그렇게 사라진다.
        /// </para>
        /// </summary>
        public bool CanSpectate(PlayerId id)
            => SpectatorTargetRules.CanSpectate(
                _participants,
                _spectatorTargetCheck,
                id,
                exception =>
                {
                    // 무엇이 안 됐는지 적는다. 예외만 찍으면 읽는 사람이 관전 문제인지 모른다.
                    Debug.LogError(
                        $"관전 대상 판정이 던졌습니다. id={id} — 그 사람이 관전 대상에서 "
                        + "빠졌을 수 있습니다. 아래 예외를 보세요.", this);
                    Debug.LogException(exception, this);
                });

        /// <summary>
        /// 관전 대상 <b>판정이 준비됐는가.</b> 준비 전에는
        /// <see cref="CanSpectate"/> 가 전원 거짓이다.
        ///
        /// <para>
        /// <b>준비된 것은 「대상」이 아니라 「판정」이다.</b> 이 값이 참이어도
        /// 관전할 사람이 있다는 뜻은 아니다 — 물어볼 곳이 생겼다는 뜻이다.
        /// </para>
        ///
        /// <para>
        /// <b>왜 필요한가.</b> <see cref="CanSpectate"/> 는 「판정이 없다」와
        /// 「판정했는데 아니다」를 같은 거짓으로 낸다. 씬이 갈릴 때 술어를 꽂는
        /// 쪽과 뽑는 쪽이 서로 다른 컴포넌트라, 두 사건 사이가 벌어지면 그 틈에
        /// <b>전원 거짓</b>이 된다. 그 구간을 「관전할 사람이 없다」로 읽으면
        /// UI 가 관전 화면을 껐다 켠다 (UI 요청, 2026-09-07).
        /// </para>
        ///
        /// <para>
        /// <b>명부와 같이 보면 세 상태가 갈린다.</b>
        /// </para>
        ///
        /// <code>
        /// 명부 비었다                      로비이거나 씬을 아직 안 읽었다
        /// 명부 있다 · 준비 false            전환 중.  「전원 거짓」은 답이 아니라 모름이다
        /// 명부 있다 · 준비 true · 전원 거짓   실제로 관전할 사람이 없다
        /// </code>
        ///
        /// <para>
        /// <b>이 값이 바뀌는 순간은 <see cref="SpectatorTargetsChanged"/> 가
        /// 나는 순간이다.</b> 값이 바뀌는 자리가 셋이고 전부 그 알림을 내므로
        /// 알림을 새로 만들지 않는다. 받은 쪽은 알림에서 이 값을 다시 읽으면 된다.
        /// </para>
        ///
        /// <code>
        /// 등록·교체   RegisterSpectatorTargetCheck     테스트로 덮었다
        /// 해제       UnregisterSpectatorTargetCheck   테스트로 덮었다
        /// 정리       ReleaseMatchBackend              코드로만 확인했다  ⚠️
        /// </code>
        ///
        /// <para>
        /// <b>「정리」는 테스트가 없다.</b> 그 경로는 경기 백엔드가 있어야 돌아서,
        /// <c>Awake</c> 를 안 태우는 배선 테스트로는 재지 못한다.
        /// <b>그 자리의 <c>hadSpectatorCheck</c> 가드나 알림을 지우면 어떤 테스트도
        /// 깨지지 않는다.</b> 실제로는 방이 끝날 때 UI 가 알림을 못 받아,
        /// 준비되지 않은 상태를 준비된 것으로 보게 된다 — 이 표면이 없애려는
        /// 혼동 그대로다.
        /// </para>
        ///
        /// <para>
        /// <b>지금 그렇게 도는 것은 실측으로 확인돼 있다.</b> 2026-09-04 관전 표면
        /// 실측에서 방을 끝냈을 때 알림 #3 이 「술어만 없어졌다(명부는 1명인데
        /// 불가)」로 나왔다. 그 알림은 <c>hadSpectatorCheck</c> 가 참일 때만 나므로,
        /// <b>그 순간 이 값이 참에서 거짓으로 간 것이다.</b>
        /// </para>
        ///
        /// <para>
        /// <b>그래서 남은 것은 회귀 감지뿐이고 실측으로는 안 된다</b> — 한 번 본 것이
        /// 다음에 지워지는 것을 막지 못한다. <b>그 자리를 고칠 때는 손으로 확인한다.</b>
        /// </para>
        ///
        /// <para>
        /// <b>이 값으로 할 수 없는 것.</b>
        /// </para>
        ///
        /// <code>
        /// 「누가」 관전 대상인지   CanSpectate 를 사람마다 물어야 한다
        /// 전환이 얼마나 걸리는지   알 수 없다.  시간으로 추정하는 용도가 아니다
        /// 경기 종료 판단         무관하다.  Host 의 종료 확정을 따른다
        /// </code>
        ///
        /// <b>세 번째가 제일 위험하다.</b> 준비 <c>false</c> 를 경기 종료로 읽으면
        /// 전환 중에 결과 화면이 뜬다.
        /// </summary>
        public bool IsSpectatorTargetCheckReady => _spectatorTargetCheck != null;

        /// <summary>
        /// 관전 가능한 대상 집합이 바뀐 순간. <b>누가 바뀌었는지는 싣지 않는다.</b>
        ///
        /// <para>
        /// 받은 쪽은 <see cref="MatchParticipants"/> 를 <see cref="CanSpectate"/> 로
        /// 다시 거르면 된다. 「누가」를 실어도 결국 전체를 다시 훑게 되므로 싣지 않는다.
        /// </para>
        ///
        /// <para>
        /// <b>이게 없으면 UI 가 매 프레임 물어야 한다</b> — 그게 폴링이고 계약 v1
        /// 불변조건 6 이 금지한다. <see cref="MatchPhaseChanged"/> 와 같은 이유·같은 모양이다.
        /// </para>
        ///
        /// <para>
        /// <b>답이 달라지는 모든 자리에서 낸다.</b> Interaction 이 내는 것은 하나이고
        /// 나머지 넷은 이 클래스가 낸다.
        /// </para>
        ///
        /// <code>
        /// Interaction   탈출·속박·속박 해제·이탈로 집합이 달라질 때
        /// 이 클래스     술어가 등록·교체·해제될 때
        ///               명부가 찰 때     (씬 로드 완료)
        ///               명부가 비워질 때  (방 종료)
        ///               술어를 놓을 때    (경기 백엔드 정리)
        /// </code>
        ///
        /// <para>
        /// <b>같은 값으로 다시 등록하면 내지 않는다.</b> 답이 안 바뀌었는데 알리면
        /// 받는 쪽이 명부를 헛되이 다시 훑는다.
        /// </para>
        ///
        /// <para>
        /// <b>방이 끝날 때는 두 번 날 수 있다.</b> 술어와 명부를 각각 놓기 때문이다
        /// (<c>AbandonLobbyBackend</c>). 두 번 다 답은 「전부 거짓」이라 받는 쪽은
        /// 그냥 다시 거르면 된다 — 지우려면 두 정리 함수가 서로를 알아야 해서 두지 않았다.
        /// </para>
        /// </summary>
        public event Action SpectatorTargetsChanged;

        /// <summary>
        /// <b>Interaction 이 부른다.</b> 유효 대상 집합이 달라졌음을 알린다.
        ///
        /// <para>
        /// 집합이 실제로 달라지지 않았으면 부르지 않아도 된다 — 이미 속박된 대상에
        /// 속박이 또 적용되는 경우 같은 것 (2026-09-04 UI 합의).
        /// </para>
        /// </summary>
        public void NotifySpectatorTargetsChanged() => RaiseSpectatorTargetsChanged();

        /// <summary>
        /// 구독자에서 난 예외를 여기서 막는다. 안 막으면 부른 쪽으로 올라가는데,
        /// 그 쪽은 Interaction 의 상태 전이 코드다 —
        /// <see cref="HandleMatchPhaseChanged"/> 와 같은 이유다.
        /// </summary>
        private void RaiseSpectatorTargetsChanged()
        {
            try
            {
                SpectatorTargetsChanged?.Invoke();
            }
            catch (System.Exception exception)
            {
                Debug.LogError(
                    "관전 대상 변경 구독자가 던졌습니다 — 관전 화면이 옛 대상을 "
                    + "들고 있을 수 있습니다. 아래 예외를 보세요.", this);
                Debug.LogException(exception, this);
            }
        }

        /// <summary>
        /// 국면이 바뀐 순간. <b>새 국면</b>을 넘긴다. <b>Host·Client 양쪽에서 발생한다.</b>
        ///
        /// <para>
        /// <c>UI_UX</c> 8.5 가 「단계 전환 시 짧은 공지」와 「본게임 5분에 자동차·하수구
        /// 활성화 자막」을 요구한다. <b>공지는 「바뀐 순간」이 있어야 띄운다.</b>
        /// 조회만 있으면 UI 가 직전 값을 들고 매 프레임 비교해야 하는데, 그게 폴링이다.
        /// </para>
        ///
        /// <para>
        /// <b>구독을 유지해도 된다.</b> 경기 백엔드는 판마다 교체되지만 이 이벤트는
        /// 이 클래스의 것이고, 이 클래스는 <c>DontDestroyOnLoad</c> 로 세션을 넘어 산다.
        /// 붙고 놓는 것은 안에서 한다.
        /// </para>
        ///
        /// <para>
        /// <b>늦게 들어온 피어는 못 받는다.</b> 이미 지나간 전이는 그 피어에게 일어난
        /// 적이 없다. 현재 값은 <see cref="CurrentMatchSnapshot"/> 으로 얻는다 —
        /// <see cref="NetworkSceneLoaded"/> 와 조회 표면이 같이 있는 것과 같은 구조다.
        /// </para>
        /// </summary>
        public event Action<MatchPhase> MatchPhaseChanged;

        /// <summary>
        /// 백엔드의 전이를 받아 밖으로 넘긴다.
        ///
        /// <para>
        /// 구독자에서 난 예외를 여기서 막는다. 여기를 지나면 백엔드의
        /// <c>Render</c> 로 올라가 그 프레임의 다른 렌더가 끊긴다 —
        /// <see cref="NetworkSceneLoaded"/> · <see cref="PlayerLeftSession"/> 과 같은 이유다.
        /// </para>
        /// </summary>
        private void HandleMatchPhaseChanged(MatchPhase phase)
        {
            // 씬 활동 로그가 쓸 마지막 국면을 여기서 잡는다 (S15P21E101-451).
            //
            // ★ 여기여야 한다. 씬 로그 쪽에서만 갱신하면 경기 중에는 씬 사건이 없어
            // 캐시가 빈 채로 남고, 정작 경기가 끝난 뒤 파티 복귀의 로비 씬 줄에
            // 「국면=없음」이 찍힌다 — 그 줄이 제일 알고 싶은 줄이다.
            //
            // 아래 구독자 알림보다 먼저 한다. 구독자가 던져도 이 값은 남아야 한다 —
            // 바로 아래 시계를 먼저 돌리는 것과 같은 이유다.
            _lastSeenPhase = phase;

            // 종료로 바뀌는 순간부터 결과를 기다린다. 구독자 알림보다 먼저 하는 이유는,
            // 구독자가 던져도 시계는 돌아야 하기 때문이다 — 아래 catch 가 예외를 삼키지만
            // 그 뒤 줄들은 실행되지 않는다.
            if (phase == MatchPhase.Ended)
            {
                TryGetCurrentMatchId(out var endedMatchId);

                _failureWatch.Begin(endedMatchId, Time.unscaledTimeAsDouble);
            }

            try
            {
                MatchPhaseChanged?.Invoke(phase);
            }
            catch (System.Exception exception)
            {
                // 무엇이 안 됐는지 적는다. 예외만 찍으면 읽는 사람이 화면 문제인지
                // 모른다 — 이 구독자는 전환 공지·자막을 띄우는 쪽이다.
                Debug.LogError(
                    $"국면 변경 구독자가 던졌습니다. phase={phase} — 전환 공지나 자막이 "
                    + "안 떴을 수 있습니다. 아래 예외를 보세요.", this);
                Debug.LogException(exception, this);
            }
        }

        /// <summary>
        /// 경기 시작이 막힌 사유. 막히지 않았으면 빈 문자열이다.
        ///
        /// <para>
        /// 백엔드가 <c>[Networked]</c> 로 복제하므로 <b>클라이언트에서도 읽힌다.</b>
        /// 문구는 등록된 검사가 만든 것을 그대로 낸다 — Network 는 문구를 만들지 않는다.
        /// </para>
        /// </summary>
        public string MatchStartBlockReason
        {
            get
            {
                if (IsMatchStartBlocked == false) { return string.Empty; }

                // 한 번만 문자열로 만든다. 사유는 경기당 한 번 정해지는데, 이 속성은
                // UI 가 매 프레임 폴링하는 자리다 — 부를 때마다 만들면 버려지는
                // 문자열이 프레임마다 쌓인다. IsMatchStartBlocked 를 NetworkBool 로
                // 따로 둔 이유와 같다.
                if (_cachedBlockReason.Length == 0)
                {
                    _cachedBlockReason = _matchBackend.MatchStartBlockReason.ToString();
                }

                return _cachedBlockReason;
            }
        }

        /// <summary>경기 시작이 막혔는가.</summary>
        public bool IsMatchStartBlocked => _matchBackend != null && _matchBackend.IsMatchStartBlocked;

        /// <summary>
        /// 조기 종료를 반영한다. <b>Host 에서만 실제로 바뀐다.</b>
        /// 탈출로 소진·전원 속박·전원 결과 확정을 통보받은 쪽이 부른다.
        /// </summary>
        /// <returns>국면이 바뀌었으면 true. 이미 종료였으면 false 다.</returns>
        public bool TryEndMatch() => _matchBackend != null && _matchBackend.HostEndMatch();

        /// <summary>
        /// 본게임 경과 초. <b>준비 60초는 빼고 센다.</b>
        ///
        /// <para>
        /// Interaction 어댑터가 이 값을 스냅샷에 실어 보내고, 규칙(<c>CarDepartureRule</c> ·
        /// <c>SewerEscapeRule</c>)이 <c>EscapeTimeWindow.JudgeAt</c> 을 부른다.
        /// Network 는 <c>JudgeAt</c> 을 직접 부르지 않는다 (계약 합의 2026-09-02).
        /// </para>
        ///
        /// <para>
        /// <b>국면도 같은 값에서 나온다.</b> 그래서 "국면은 탈출인데 홀드는 거절" 이
        /// 생길 수 없다.
        /// </para>
        /// </summary>
        /// <param name="seconds">시계가 없으면 0 이다.</param>
        /// <returns>시계가 돌고 있으면 true.</returns>
        public bool TryGetMatchElapsedSeconds(out float seconds)
        {
            if (_matchBackend == null || _matchBackend.HasClock == false)
            {
                seconds = 0f;

                return false;
            }

            seconds = _matchBackend.MatchElapsedSeconds;

            return true;
        }

        /// <summary>
        /// 경기 시작 조건 검사를 등록한다. <b>null 이면 통과다.</b>
        ///
        /// <para>
        /// 검사는 문자열을 돌려준다 — 비었으면 통과, 있으면 그 사유로 시작을 막는다.
        /// "유효 후보가 없으면 오류를 표시하고 경기를 시작하지 않는다"(GAME_RULES)를
        /// Network 가 혼자 판단할 수 없어(금고·하수구는 Interaction 것) 등록 지점만 낸다.
        /// <c>TryResolveRole</c> 을 Interaction 설치 컴포넌트가 가져다 쓰는 것과 같은 방향이다.
        /// </para>
        ///
        /// <para>
        /// <b>막히면 「준비」에 머무른다.</b> 침입·탈출·종료로 가지 않는 것이
        /// "경기를 시작하지 않는다" 다. 시계는 계속 돈다 — 멈추면 원인 파악이 어려워진다.
        /// 사유는 <c>FusionMatchBackend.MatchStartBlockReason</c> 으로 복제되니 UI 가 읽는다.
        /// </para>
        ///
        /// <para>
        /// <b>백엔드가 뜨기 전에 불러도 된다.</b> 들고 있다가 붙는 순간 넘긴다 —
        /// Interaction 설치 컴포넌트가 <c>Start()</c> 에서 등록하는데 그때 백엔드가
        /// 아직 없을 수 있다.
        /// </para>
        /// </summary>
        public void RegisterMatchStartCheck(Func<string> check)
        {
            _matchStartCheck = check;

            _matchBackend?.SetStartCheck(check);
        }

        /// <summary>
        /// 경기 시작 조건 검사를 <b>내가 넣은 것일 때만</b> 해제한다.
        ///
        /// <para>
        /// <b>왜 필요한가.</b> <see cref="RegisterMatchStartCheck"/> 는 덮어쓰기라
        /// <c>null</c> 을 넘기면 누구 것이든 지워진다. 씬이 겹치는 순간
        /// (다음 씬 설치 → 이전 씬 파괴)에 내려가는 컴포넌트가 <b>뒤에 등록된
        /// 검사를 지운다.</b> 그러면 경기 시작 차단 사유가 조용히 사라진다 —
        /// 예외도 경고도 남지 않는다 (S15P21E101-220 에서 J3 가 지적).
        /// </para>
        ///
        /// <para>
        /// <b>참조가 아니라 델리게이트 값으로 비교한다</b>
        /// (<see cref="Delegate.Equals(object)"/>. <c>==</c> 가 아니다 —
        /// 타입 매개변수에서는 그것이 참조 비교가 된다).
        /// <c>event -=</c> 와 같은 규약이다. 참조로 비교하면
        /// <c>Register(CheckMatchStart)</c> 와 <c>Unregister(CheckMatchStart)</c> 가
        /// <b>서로 다른 델리게이트가 되어 영원히 해제되지 않는다</b> — 메서드 그룹은
        /// 호출 지점마다 새로 만들어진다. 호출자가 필드에 담아 두어야만 동작하는
        /// 표면은 계약이 아니다.
        /// </para>
        ///
        /// <para>
        /// <b>내 것이 아니면 아무 일도 하지 않는다.</b> <c>null</c> 을 넘겨도
        /// 그렇다 — 해제할 대상을 말하지 않은 것이므로 지울 근거가 없다.
        /// </para>
        ///
        /// <para>
        /// <b>검사가 이미 돈 뒤에는 차단이 풀리지 않는다.</b> 시작 검사는
        /// 준비 → 침입 경계에서 <b>한 번만</b> 돈다
        /// (<c>FusionMatchBackend.HostRunStartCheckIfDue</c> 의 <c>_startCheckDone</c>).
        /// 그 시점이 지난 뒤 해제하면 <c>_matchStartCheck</c> 와 백엔드의 검사는
        /// 비워지지만 <b>복제된 차단 상태와 사유는 그대로 남는다.</b>
        /// 되돌리는 자리는 백엔드 재설정 하나뿐이다.
        /// </para>
        ///
        /// <para>
        /// <b>그래서 해제로 「경기를 시작시킬」 수는 없다.</b> 차단된 뒤에 새 검사를
        /// 등록해도 다시 돌지 않아, 통과하는 검사를 넣어도 준비 단계에 머문다.
        /// <b>이 표면이 고치는 것은 「남의 검사를 지우는 것」 하나다.</b>
        /// </para>
        /// </summary>
        public void UnregisterMatchStartCheck(Func<string> check)
        {
            // 내 것이 아니면(null 후보 포함) 아무 일도 하지 않는다.
            if (RegistrationOwnership.CanRelease(_matchStartCheck, check) == false) { return; }

            _matchStartCheck = null;

            _matchBackend?.SetStartCheck(null);
        }

        /// <summary>
        /// 관전 대상 판정을 등록한다. <b>Interaction 설치 컴포넌트가 부른다.</b>
        ///
        /// <para>
        /// 술어는 「이 사람을 관전해도 되는가」다 — 개인 결과가 미확정이고 속박이
        /// 아닌 도둑. <b>수면·기절은 조건이 아니다</b> (스스로 풀리므로 자유 도둑이다).
        /// </para>
        ///
        /// <para>
        /// <b>언제 불러도 된다.</b> 경기 백엔드와 무관하고, 등록 전에 물어보면
        /// <see cref="CanSpectate"/> 가 거짓을 낸다.
        /// </para>
        ///
        /// <para>
        /// <b>등록·교체·해제 모두 <see cref="SpectatorTargetsChanged"/> 를 낸다.</b>
        /// 등록 순간에 답이 달라지기 때문이다 — 그 전에는 전부 거짓이었다.
        /// <c>null</c> 을 넘기면 해제다. <b>같은 것을 다시 넣으면 내지 않는다.</b>
        /// </para>
        /// </summary>
        public void RegisterSpectatorTargetCheck(Func<PlayerId, bool> check)
        {
            // 같은 것을 다시 넣으면 답이 안 바뀐다. 그때는 알리지 않는다.
            if (ReferenceEquals(_spectatorTargetCheck, check)) { return; }

            _spectatorTargetCheck = check;

            RaiseSpectatorTargetsChanged();
        }

        /// <summary>
        /// 관전 대상 판정을 <b>내가 넣은 것일 때만</b> 해제한다.
        ///
        /// <para>
        /// <b>왜 필요한가.</b> <see cref="RegisterSpectatorTargetCheck"/> 에
        /// <c>null</c> 을 넘기면 누구 것이든 지워진다. 씬이 겹치는 순간
        /// 내려가는 컴포넌트가 <b>뒤에 등록된 술어를 지우고</b>, 그러면 관전이
        /// 통째로 꺼진다 — <see cref="CanSpectate"/> 가 전부 거짓을 낸다.
        /// 예외도 경고도 남지 않아 원인이 보이지 않는다
        /// (S15P21E101-220 에서 J3 가 지적).
        /// </para>
        ///
        /// <para>
        /// <b>참조가 아니라 델리게이트 값으로 비교한다</b>
        /// (<see cref="Delegate.Equals(object)"/>. <c>==</c> 가 아니다 —
        /// 타입 매개변수에서는 그것이 참조 비교가 된다).
        /// <c>event -=</c> 와 같은 규약이라 호출자가 델리게이트를 필드에 담아
        /// 두지 않아도 된다. <see cref="UnregisterMatchStartCheck"/> 와 같은 이유다.
        /// </para>
        ///
        /// <para>
        /// <b>실제로 비웠을 때만 <see cref="SpectatorTargetsChanged"/> 를 낸다.</b>
        /// 안 비웠으면 답이 안 바뀌었으니 알릴 것이 없다 —
        /// <see cref="RegisterSpectatorTargetCheck"/> 의 규약과 같다.
        /// </para>
        /// </summary>
        public void UnregisterSpectatorTargetCheck(Func<PlayerId, bool> check)
        {
            // 내 것이 아니면 아무 일도 하지 않는다. Register 쪽 ReferenceEquals 와 뜻이 다르다 —
            // 저쪽은 「알릴 필요 없나」, 이쪽은 「내 것인가」를 본다. 통일하지 않는다.
            if (RegistrationOwnership.CanRelease(_spectatorTargetCheck, check) == false) { return; }

            _spectatorTargetCheck = null;

            RaiseSpectatorTargetsChanged();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>
        /// <b>S15P21E101-170 검증 전용.</b> 씬 전환 없이 경기 백엔드를 세운다.
        ///
        /// <para>
        /// 경기 백엔드는 본게임 씬을 다 읽은 뒤에 뜨는데, Network/dev 에는 게임 씬이 없어
        /// 그 경로를 탈 수 없다. 복제와 권한을 확인하려면 입구가 하나 필요하다.
        /// </para>
        ///
        /// <para>
        /// 클라이언트에서 누르면 <b>다시 찾기 시작</b>이라는 뜻이다 — 스폰은 어차피
        /// <c>runner.IsServer</c> 가 거른다. 테스트 씬에서는 Host 가 버튼을 늦게 누르므로
        /// 클라이언트의 첫 찾기가 이미 시한을 넘겼을 수 있다.
        /// </para>
        ///
        /// <para>실제 시계가 붙는 Task 171 에서 이 메서드와 MatchPhaseProbe 를 같이 지운다.</para>
        /// </summary>
        public void DebugBeginMatchBackend()
        {
            _matchSceneActive = true;

            BeginLookingForMatchBackend();
        }

#endif

        /// <summary>
        /// 씬을 다 읽었다. <b>전 피어가</b> 경기 백엔드를 찾기 시작한다.
        ///
        /// <para>
        /// <b>Host 만 스폰하지만 찾는 것은 전원이 한다.</b> 씬 전환은 Host 만 시작하므로
        /// (<see cref="LoadNetworkScene"/> 이 <c>IsServer</c> 로 거른다) "본게임 씬인가" 를
        /// 아는 것도 Host 뿐이다. 클라이언트가 그 판단을 기다리면 국면을 영영 못 본다.
        /// </para>
        ///
        /// <para>
        /// <b>못 찾는 것이 정상인 경우가 있다.</b> 로비 씬 로드에는 경기 백엔드가 없다.
        /// 그래서 시한이 지나도 조용히 멈추고, 오류로 남기는 것은 <b>Host 가 스폰을
        /// 요청했는데도 못 찾은 경우</b>뿐이다.
        /// </para>
        ///
        /// <para>이미 붙어 있으면 아무것도 하지 않는다.</para>
        /// </summary>
        private void BeginLookingForMatchBackend()
        {
            if (_matchBackend != null) { return; }
            if (_awaitingMatchBackend) { return; }

            _awaitingMatchBackend = true;
            _matchBackendSpawnRequested = false;
            _matchBackendDeadline = Time.unscaledTimeAsDouble + MatchBackendTimeoutSeconds;
        }

        /// <summary>
        /// 경기 백엔드를 찾는다. Host 는 본게임 씬일 때 스폰까지 한다.
        ///
        /// <para>
        /// <b>실패해도 세션을 닫지 않는다.</b> 로비 백엔드가 없으면 사용자가 아무것도 못 하는
        /// 상태에 갇히지만, 국면이 없으면 국면 표시와 종료가 안 될 뿐 이동과 상호작용은 돈다.
        /// 방을 닫아버리면 그 편이 더 나쁘다.
        /// </para>
        /// </summary>
        private void PumpMatchBackend()
        {
            var runner = _sessionBackend.ActiveRunner;

            if (runner == null)
            {
                // 세션이 없으면 찾을 것도 없다. 로비 백엔드와 달리 오류가 아니다.
                StopLookingForMatchBackend();
                return;
            }

            // 스폰은 Host 가 본게임 씬으로 넘어갔을 때만 한다.
            // 클라이언트와 로비 씬은 이 블록을 통째로 건너뛴다.
            if (_matchSceneActive && runner.IsServer && _matchBackendSpawnRequested == false)
            {
                if (matchBackendPrefab == null)
                {
                    AbandonMatchBackend(
                        $"{nameof(matchBackendPrefab)} 이 비어 있습니다. " +
                        "NetworkServices 의 인스펙터에 Match Backend Prefab 을 지정하세요.");

                    return;
                }

                // 로비 백엔드와 같은 이유로 SpawnAsync 다.
                // 동기 Spawn 은 프리팹이 아직 메모리에 없으면 예외를 던진다.
                runner.SpawnAsync(matchBackendPrefab);
                _matchBackendSpawnRequested = true;
            }

            // GetAllBehaviours 는 리스트를 비우지 않고 덧붙인다. 반드시 먼저 비운다.
            _foundMatchBackends.Clear();

            runner.GetAllBehaviours(_foundMatchBackends);

            if (_foundMatchBackends.Count > 0)
            {
                var backend = _foundMatchBackends[0];

                // 러너는 Spawned() 전에도 컴포넌트를 목록에 넣어준다.
                // 그 사이에 [Networked] 속성을 읽으면 예외가 난다.
                if (backend.IsReady)
                {
                    _matchBackend = backend;
                    _awaitingMatchBackend = false;

                    // 결과 제공을 연다. 경기마다 다시 열려야 한다 —
                    // 「한 번 닫히면 다시 열리지 않는다」는 같은 경기 안에서의 규칙이고,
                    // 다음 경기까지 닫아 두면 그 판의 결과를 아무도 못 받는다.
                    //
                    // 저장은 건드리지 않는다. 지난 경기 결과가 남아 있어야 이 사이의
                    // 조회가 MatchChanged 로 답할 수 있다 — 비우면 「아직 안 나왔다」와
                    // 구분이 안 된다.
                    //
                    // 번호는 여기서 이미 읽히는 것이 보통이다 — 백엔드가 IsReady 여야
                    // 여기 오고, 번호는 그 백엔드의 Spawned 에서 찍힌다. 그래도 복제가
                    // 늦을 수 있으므로 못 읽으면 MatchId.None 으로 열고, 그 뒤에
                    // 건다(LatchProvisionMatchId). 거는 자리가 셋이다 — Update 의
                    // 폴링, 등록, 백엔드를 놓기 직전. 그쪽 주석에 이유가 있다.
                    TryGetCurrentMatchId(out var beganMatchId);

                    // 이 값이 유효하지 않으면 클라이언트가 한동안 번호를 모르는
                    // 구간이 생긴다. S15P21E101-406 이 그 구간을 없애려던 티켓이고,
                    // 실측 다섯 판에서 전부 유효해 취소했다 — 다만 「관측되지
                    // 않았다」이지 「보장된다」가 아니다. Fusion 이 IsReady 전에
                    // 복제를 마친다는 약속은 문서에 없다.
                    //
                    // 그래서 값을 남긴다. 깨지는 판이 나오면 이 줄에 찍히고,
                    // 그것이 406 을 다시 열 조건이다. UX/UI 에도 그렇게 답했다.
                    if (beganMatchId.IsValid == false)
                    {
                        Debug.LogWarning(
                            "결과 제공을 번호 없이 엽니다 — 경기 백엔드를 찾은 시점에 " +
                            "번호 복제가 아직 안 왔습니다. 폴링이 뒤에 겁니다. (S15P21E101-406)",
                            this);
                    }

                    _resultStore.OnMatchBegan(beganMatchId);

                    // 지난 경기의 시도 횟수·거절 사유가 남으면 새 판의 실패가 옛 값을
                    // 달고 나간다.
                    _failureWatch.ResetForNewMatch();

                    // 새 경기가 섰으니 지난 판의 게시 핸들은 죽는다.
                    //
                    // 여기가 「누군가 끝냈다」가 아니라 「새 경기가 섰다」로 비우는
                    // 유일한 자리다. 나머지 셋(핸들 자진 반납·제공 종료·방 종료)은
                    // 전부 앞쪽 뜻이다.
                    //
                    // ⚠️ 지금은 이 줄이 실제로 무언가를 비우는 경우가 없다.
                    //    _matchBackend 를 null 로 만드는 곳이 ReleaseMatchBackend
                    //    하나인데, 그걸 부르는 파티 복귀와 방 종료가 둘 다
                    //    CloseResultProvision 을 먼저 부른다 — 그래서 여기 올 때는
                    //    _activePublisher 가 이미 null 이다.
                    //
                    //    즉 이것은 불변 조건이지 지금 나는 결함을 막는 코드가 아니다.
                    //    「새 경기가 서면 옛 핸들은 죽는다」를 한 자리에 모아, 나중에
                    //    씬 전환 없이 백엔드가 새로 서는 경로가 생겨도 조용히 새지
                    //    않게 하는 것이 목적이다.
                    //
                    //    2026-09-14 실측: DebugBeginMatchBackend 로는 재현되지 않는다.
                    //    BeginLookingForMatchBackend 가 「이미 붙어 있으면」 돌아가서
                    //    이 블록에 도달하지 못한다. 백엔드를 놓았다가 다시 붙이는
                    //    일회용 훅을 따로 만들어 9·10 을 확인했다 (티켓 394).
                    _activePublisher = null;

                    // 등록이 백엔드보다 먼저 올 수 있다. 들고 있던 검사를 여기서 넘긴다.
                    _matchBackend.SetStartCheck(_matchStartCheck);

                    // ★ 씬 활동 로그의 옛 국면(_lastSeenPhase)을 여기서 버리지 않는다.
                    //   한 번 버리게 해 봤고, 실측에서 두 가지가 드러나 되돌렸다
                    //   (2026-09-17, 3인 두 판 · 파티 복귀로 이어 돌림).
                    //
                    //   ① 늦다. 게임 씬은 이 자리보다 먼저 로드된다 —
                    //      「씬 로드 — Game Main … 틱=19515」 이 백엔드가 붙기 전에 찍힌다.
                    //      그 줄 뒤로는 IsMatchPhaseReady 가 참이라 PhaseForLog 가
                    //      지금 값을 읽는다. 즉 여기서 버려도 바뀌는 줄이 없다.
                    //
                    //   ② 버려서 얻는 값이 거짓이다. 둘째 경기의 씬 로드 줄을 「없음」으로
                    //      만들면 SceneActivityLog.NoPhase 의 뜻대로 「경기를 한 번도 본
                    //      적이 없다」가 되는데, 그 판에는 끝난 경기가 실제로 있었다.
                    //      「Ended(마지막)」 이 맞는 값이고, 꼬리표가 이미 「지금 읽은 값이
                    //      아니다」를 말한다.
                    //
                    //   첫 경기가 「없음」이고 둘째가 「Ended(마지막)」 인 것은 어긋난 것이
                    //   아니라 두 상황이 다른 것이다.

                    // 국면 전이를 밖으로 이어 낸다. 백엔드는 경기마다 교체되는
                    // 오브젝트라 UI 가 직접 구독하면 판마다 다시 붙어야 한다 —
                    // 여기서 한 번 받아 이 클래스의 이벤트로 넘긴다.
                    _matchBackend.PhaseChanged += HandleMatchPhaseChanged;

                    // 붙은 순간을 남긴다. 이 줄이 없으면 "국면이 안 바뀐다" 는 신고가 들어와도
                    // 백엔드를 못 찾은 것인지 전이가 안 된 것인지 로그로 못 가른다.
                    // 클라이언트에도 찍혀야 한다 — 스폰은 Host 만 하지만 찾기는 전원이 한다.
                    Debug.Log($"경기 국면 백엔드에 붙었습니다. Host={runner.IsServer}", this);

                    return;
                }
            }

            if (Time.unscaledTimeAsDouble < _matchBackendDeadline) { return; }

            // 여기부터는 시한이 지났다.
            // Host 가 스폰을 요청했는데도 못 찾았다면 진짜 고장이다.
            if (_matchBackendSpawnRequested)
            {
                AbandonMatchBackend(
                    $"{MatchBackendTimeoutSeconds}초를 넘겼습니다. 찾은 개수={_foundMatchBackends.Count}. " +
                    "0 이면 스폰이 안 된 것이고, 1 이상이면 Spawned() 가 불리지 않은 것입니다.");

                return;
            }

            // 스폰을 요청한 적이 없으면 이 씬에 경기 백엔드가 없는 것이다 — 로비 씬이 그렇다.
            StopLookingForMatchBackend();
        }

        /// <summary>
        /// 경기 백엔드를 세우지 못했다. 기다림만 멈추고 세션은 그대로 둔다.
        /// 이유를 남기지 않으면 국면이 안 바뀌는 이유를 아무도 못 찾는다.
        /// </summary>
        private void AbandonMatchBackend(string reason)
        {
            StopLookingForMatchBackend();

            Debug.LogError($"경기 국면 백엔드를 세우지 못했습니다. {reason}", this);
        }

        /// <summary>찾기를 멈춘다. 없는 것이 정상인 경우라 로그를 남기지 않는다.</summary>
        private void StopLookingForMatchBackend()
        {
            _awaitingMatchBackend = false;
            _matchBackendSpawnRequested = false;
        }

        /// <summary>
        /// 붙여둔 경기 백엔드를 놓는다. 다음 경기에서 새로 찾게 하려는 것이다.
        /// 들고 있으면 지난 경기의 디스폰된 백엔드에 국면을 물어보게 된다.
        /// </summary>
        private void ReleaseMatchBackend()
        {
            // 번호를 읽을 수 있는 마지막 순간이다 — 이 아래에서 _matchBackend 를 놓는다.
            //
            // 부르는 곳이 셋이고 셋의 사정이 다르다.
            //
            //   ReturnPartyToLobby → RestorePreGameScene
            //       백엔드를 먼저 놓고, 씬 전환이 시작될 때 CloseResultProvision 이 닫는다.
            //       그 사이에 폴링이 한 번도 안 돌면 걸린 번호가 없는 채로 닫힌다.
            //       이 줄이 막으려는 것이 이 경로다.  runner.LoadScene 보다 앞이라
            //       여기서는 백엔드가 아직 살아 있고 번호가 읽힌다.
            //
            //   방 종료
            //       반대 순서다 — CloseResultProvision 을 먼저 부른다.
            //       그래서 여기 올 때는 제공이 이미 닫혀 있고 이 줄은 아무 일도 안 한다.
            //
            //   ReleaseSpawnState → RestorePreGameScene   (러너 종료)
            //       제공을 닫지 않고 들어온다.  그래서 여기서도 실제로 걸린다.
            //       걸어 두는 편이 맞다 — 그 뒤에 닫히더라도 번호가 실린다.
            //
            // 셋 다 안전한 근거는 저장 쪽 불변 조건 둘이다.
            // 「걸린 번호는 안 바뀐다」와 「닫힌 뒤에는 안 건다」 — 테스트가 있다.
            LatchProvisionMatchId();

            // 구독을 먼저 끊는다. 참조를 버린 뒤에는 끊을 대상이 없다.
            //
            // 디스폰된 백엔드가 Despawned 에서 자기 이벤트를 비우지만, 그 순서를
            // 여기서 기대하지 않는다 — 백엔드를 못 찾아 놓는 경로도 있다.
            if (_matchBackend != null) { _matchBackend.PhaseChanged -= HandleMatchPhaseChanged; }

            _matchBackend = null;

            // 검사 둘을 같이 놓는다. 등록한 것은 게임 씬의 설치 컴포넌트인데 이 클래스는
            // DontDestroyOnLoad 라 씬을 넘어 산다. 안 놓으면 파괴된 오브젝트를 가리키는
            // 델리게이트가 남아, 다음 경기에서 그걸 부르게 된다.
            //
            // 관전 판정은 놓는 것 자체가 답을 바꾼다 — 놓은 뒤에는 CanSpectate 가
            // 전부 거짓이다. 그래서 알림을 같이 낸다.
            _matchStartCheck = null;
            var hadSpectatorCheck = _spectatorTargetCheck != null;
            _spectatorTargetCheck = null;
            _cachedBlockReason = string.Empty;

            StopLookingForMatchBackend();

            // 알림은 정리가 다 끝난 뒤에 낸다. 중간에 내면 구독자가 되물었을 때
            // 반쯤 정리된 상태를 본다.
            if (hadSpectatorCheck) { RaiseSpectatorTargetsChanged(); }
        }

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
            // 이 시점의 러너는 코어의 세션 종료 통로가 이미 Shutdown 한 뒤라 파괴돼 있을 수 있다.
            // 유니티는 파괴된 오브젝트를 진짜 null 로 만들지 않고 == 오버로드로만 알려주는데,
            // ?. 는 그 오버로드를 타지 않아 파괴된 러너에 그대로 호출한다.
            var runner = _sessionBackend.ActiveRunner;

            if (runner != null) { runner.RemoveCallbacks(_relay); }

            _lobby.LobbyExited -= HandleLobbyExited;
            _relayRegistered = false;
            _lobbyBackendSpawnRequested = false;
            _lobby = null;
            _lobbyLoadout = null;
            _lobbyIsCurrentContext = false;
            _awaitingLobbyBackend = false;
            _partyReturnInFlight = false;
            _matchSceneActive = false;

            // 씬 활동 로그가 들고 있던 옛 국면을 여기서 버린다 (S15P21E101-451).
            //
            // ★ 세션 경계다. 이 값이 넘어가면 다음 방의 로비 씬 로드 줄에
            // 「국면=Ended(마지막)」 이 붙어, 경기가 한 번도 없었던 세션이
            // 경기가 끝난 세션처럼 읽힌다.
            //
            // 파티 복귀는 여기를 지나지 않는다 — 로비를 나가는 것이 아니라 다시 세운다.
            // 그래서 복귀의 로비 씬 줄에 찍히는 「Ended(마지막)」 은 그대로 살아 있다.
            _lastSeenPhase = null;

            // 제공을 「닫고」 나서 비운다. 아래 Clear 도 제공을 내리지만 알림을 안 내서,
            // 이 경로로만 끝나면 화면이 결과를 띄운 채 남는다 — 씬 전환으로 끝날 때는
            // 늘 알리는데 세션이 끊겨 끝날 때만 조용했다.
            //
            // ReleaseMatchBackend 보다 먼저다. 그 뒤에는 경기 번호를 읽을 수 없어
            // 알림에 실을 번호가 사라진다.
            CloseResultProvision();

            ReleaseMatchBackend();

            // 방이 끝났다. 결과는 저장까지 비운다 — 돌아올 화면이 없다.
            // 제공 종료(ResultClosed)와 달리 여기서는 남겨 둘 이유가 없다.
            _resultStore.Clear();
            _activePublisher = null;

            _failureWatch.ResetForNewMatch();

            ReleaseSpawnState();
        }

        /// <summary>
        /// 방이 끝났을 때 스폰 쪽 흔적을 지운다.
        ///
        /// <b>입력 제공자를 반드시 끊어야 한다.</b> 플레이어 오브젝트는 러너와 함께 사라지는데
        /// 델리게이트는 이 릴레이가 계속 들고 있다. 그대로 두면 다음 방에서
        /// 이미 파괴된 오브젝트의 메서드를 부른다.
        /// </summary>
        private void ReleaseSpawnState()
        {
            _spawner?.Reset();

            if (_relay != null) { _relay.ProvideInput = null; }

            // 찍어둔 역할도 버린다. 남겨두면 지난 판의 집주인이
            // 다음 방에서도 집주인 자리에 선다. 역할은 방마다 새로 정한다.
            _roleSnapshot.Clear();

            // 명부도 같이 버린다. 남겨두면 다음 방의 HUD 에 지난 판의 이름이 뜬다.
            //
            // null 이 아니라 빈 목록으로 되돌린다 — 읽는 쪽이 null 검사를 하지 않아도
            // 되게 한 것이 이 표면의 약속이다.
            //
            // 비우는 것 자체가 CanSpectate 의 답을 바꾼다 — 명부에 없으면 거짓이다.
            // 그래서 담고 있던 것이 있었으면 알림을 낸다. 이 함수만 도는 경로가
            // 있어서(러너 종료) ReleaseMatchBackend 의 알림에 기댈 수 없다.
            var hadParticipants = _participants.Count > 0;
            _participants = System.Array.Empty<MatchParticipant>();

            // 게임 씬으로 옮겨간 값을 되돌린다. 이게 없으면 다음 방이 게임 씬에서 열린다.
            RestorePreGameScene();

            // 알림은 정리가 다 끝난 뒤에 낸다. 중간에 내면 구독자가 되물었을 때
            // 반쯤 정리된 상태 — 아직 게임 씬으로 남아 있는 값 — 을 본다.
            // ReleaseMatchBackend 도 같은 이유로 맨 뒤에서 낸다.
            if (hadParticipants) { RaiseSpectatorTargetsChanged(); }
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

            if (_awaitingMatchBackend) { PumpMatchBackend(); }

            LatchProvisionMatchId();

            TickFailureWatch();
        }

        private void OnDestroy()
        {
            // 구독을 먼저 뺀다. 빼기는 멱등이라 구독한 적 없는 인스턴스에서도 안전하고,
            // 대리자는 대상 인스턴스까지 같아야 지워지므로 Awake 에서 버려진 중복
            // 인스턴스가 살아남은 쪽의 구독을 지우지 못한다.
            //
            // ★ 구간의 끝을 글로 남긴 뒤에 뺀다. 종료할 때 이 컴포넌트와 검증용 계측
            // 도구 중 누가 먼저 파괴되는지는 유니티가 보장하지 않는다 — 그래서
            // 「마지막 해체가 이 로그에 있나 없나」가 판마다 갈린다. 구간을 적어 두면
            // 세는 쪽이 그 한 건을 추정하지 않고 읽을 수 있다.
            if (_instance == this) { Debug.Log(SceneActivityLog.Stopped(), this); }

            SceneManager.sceneLoaded -= HandleSceneLoadedForLog;
            SceneManager.sceneUnloaded -= HandleSceneUnloadedForLog;

            if (_instance == this) { _instance = null; }
        }

        /// <summary>
        /// 씬이 열렸다 — 한 줄 남긴다 (S15P21E101-451).
        ///
        /// <para>
        /// <b>줄을 만드는 일은 <see cref="SceneActivityLog"/> 가 한다.</b> 여기서는 값만 모은다.
        /// 국면은 <see cref="IsMatchPhaseReady"/> 로 걸러서 넘긴다 —
        /// <see cref="CurrentMatchPhase"/> 가 경기 백엔드 없이도 값을 돌려주므로,
        /// 그대로 넘기면 로비 줄에 「Preparation」이 찍힌다.
        /// </para>
        /// </summary>
        private void HandleSceneLoadedForLog(Scene scene, LoadSceneMode mode)
        {
            var phase = PhaseForLog(out var observedNow);

            // 씬수는 여기서 읽는다 — 로그 조립은 유니티를 안 보는 순수 함수로 둔다.
            // 이 콜백은 그 씬이 올라온 뒤에 오므로 이 값에 방금 열린 씬이 포함된다.
            // 같은 판에서 확인했다 (S15P21E101-467) — 로드 3회 × 5피어 전부
            // 열린 씬의 핸들이 목록에 있었고 isLoaded 도 true 였다.
            Debug.Log(
                SceneActivityLog.Loaded(
                    scene.name, scene.buildIndex, scene.handle, mode, phase, observedNow, TickForLog(),
                    SceneManager.sceneCount),
                this);
        }

        /// <summary>
        /// 씬이 내려갔다 — 한 줄 남긴다. 모드 칸이 없는 이유는 <see cref="SceneActivityLog.Unloaded"/> 에 있다.
        ///
        /// <para>
        /// <b>⚠️ 이 줄을 「씬 전환」으로 세면 안 된다.</b> 내려간 이유가 한 가지가 아니다.
        /// 실측한 판에서 해체가 넷이었는데 <b>씬 전환은 하나뿐</b>이었다
        /// (S15P21E101-467, 2026-09-19 · 5피어). 넷의 정체는 이렇게 갈렸다 —
        /// </para>
        ///
        /// <para>
        /// <c>Bootstrap</c> 해체는 진짜 전환이다. 유니티가 <c>Single</c> 로드로 밀어낸 것이다.
        /// <c>Lobby</c> 와 <c>Game Main</c> 해체 둘은 <b>합쳐진 것</b>이고,
        /// 러너 씬 해체 하나는 <b>세션이 끝나며 내려간 것</b>이다.
        /// </para>
        ///
        /// <para>
        /// Fusion 이 멀티피어로 돌기 때문이다(<c>PeerMode</c> 가 <c>Multiple</c>). 러너마다 자기 씬이
        /// 있고, 세션이 읽은 씬을 <b>그 러너 씬에 합친다</b>. 합치면 원본 씬 껍데기가 사라지므로
        /// 유니티가 해체 콜백을 부른다 — 스택이 <c>NetworkSceneManagerDefault</c> 의
        /// <c>SceneManager.MergeScenes</c> 를 거쳐 여기로 온다.
        /// </para>
        ///
        /// <para>
        /// 그래서 <b>로비에 들어간 직후 「로비 해체」가 찍히는데 플레이어는 로비에 그대로 있다.</b>
        /// 경기 씬도 같다 — 로드 줄 바로 뒤에 해체 줄이 따라온다.
        /// </para>
        ///
        /// <para>
        /// <b>이 줄만으로는 둘을 못 가른다.</b> 가르는 칸을 넣을지는 아직 안 정했다 —
        /// 넣으면 로그 형식이 또 바뀌고 읽는 쪽이 같이 바뀐다.
        /// </para>
        /// </summary>
        private void HandleSceneUnloadedForLog(Scene scene)
        {
            var phase = PhaseForLog(out var observedNow);

            // 씬수는 여기서 읽는다 — 로그 조립은 유니티를 안 보는 순수 함수로 둔다.
            //
            // ★ 실측으로 답했다 (S15P21E101-467, 2026-09-19).
            //    5피어 한 판 · 해체 4회 × 5피어 = 20 관측, 예외 없음.
            //    잰 방법은 이 콜백 안에서 SceneManager 목록을 이름·핸들까지 찍어
            //    내려가는 씬의 핸들이 그 안에 있는지 본 것이다(일회용 프로브).
            //
            //    답 — 이 값은 「빠진 씬을 이미 뺀 수」가 아니다.
            //    내려가는 그 씬이 목록에 그대로 있고, 이 값이 그것을 아직 세고 있다.
            //    다만 그 씬의 isLoaded 는 이미 false 다.
            //
            // ⚠️ 그래서 이 칸을 「지금 살아 있는 씬의 수」로 읽으면 안 된다.
            //    관측된 넷이 전부 2 였는데 구성은 셋으로 갈렸다 —
            //      Bootstrap 해체   내려가는 것 + 들어오는 것
            //      로비·경기 씬 해체  내려가는 것 + 러너 씬
            //      러너 씬 해체      내려가는 것 + Fusion 의 임시 빈 씬
            //    숫자가 같아도 무엇이 들었는지는 이 칸이 말하지 않는다.
            //
            //    ★ 절대값은 통합본에서도 같았다 — 통합 브랜치를 합친 빌드로 따로 한 판을 더 돌려
            //    로드 셋·해체 넷, 곧 피어마다 일곱 자리의 씬수가 전부 일치했다(창 다섯 전부).
            //    씬을 얹는 코드가 이 모듈 밖에 없어서다.
            //
            //    ⚠️ 그 일치는 조건부다 — 남의 모듈이 씬을 더 얹기 시작하면 달라진다.
            //    반대로 핸들 칸은 두 판에서 전부 달랐다(예: 러너 씬 -3420 대 -8224).
            //    핸들은 판 사이에 비교하지 않는다.
            Debug.Log(
                SceneActivityLog.Unloaded(
                    scene.name, scene.buildIndex, scene.handle, phase, observedNow, TickForLog(),
                    SceneManager.sceneCount),
                this);
        }

        /// <summary>
        /// 로그에 실을 국면과 「지금 물어본 값인가」.
        ///
        /// <para>
        /// <b>파티 복귀의 씬 줄에서는 경기 백엔드가 이미 없다.</b> 그 경로는
        /// <see cref="RestorePreGameScene"/> 안에서 백엔드를 놓은 뒤에 씬을 전파하므로,
        /// 뒤따르는 로비 씬 로드·해체에서 물으면 언제나 못 읽는다.
        /// </para>
        ///
        /// <para>
        /// ⚠️ <b>게임 씬 해체가 아니다.</b> Fusion 은 씬을 Additive 로 연 뒤 곧바로
        /// <c>SceneManager.MergeScenes</c> 로 러너 씬에 합쳐서, 이름 붙은 게임 씬의
        /// 해체는 경기가 <b>시작하고 200ms 안</b>에 일어난다 (2026-09-17 실측, 187ms).
        /// 경기가 끝나는 자리에는 이름 붙은 씬 활동이 없다.
        /// </para>
        ///
        /// <para>
        /// <b>그 줄이 제일 알고 싶은 줄이라 마지막 값을 들고 있는다.</b> 「없음」으로
        /// 적으면 경기가 끝난 판과 경기가 없던 판이 같은 줄이 된다.
        /// 옛값이라는 것은 <see cref="SceneActivityLog.StalePhaseMark"/> 로 드러난다.
        /// </para>
        ///
        /// <para>
        /// ⚠️ <b>그 값을 채우는 것은 여기가 아니라 <see cref="HandleMatchPhaseChanged"/> 다.</b>
        /// 여기서만 채우면 경기 중에 씬 사건이 없어 캐시가 빈 채로 남고, 정작 복귀의
        /// 로비 씬 줄에 「없음」이 찍힌다. 아래 대입은 읽는 김에 하는 보조다.
        /// </para>
        /// </summary>
        private MatchPhase? PhaseForLog(out bool observedNow)
        {
            if (IsMatchPhaseReady)
            {
                _lastSeenPhase = CurrentMatchPhase;
                observedNow = true;

                return _lastSeenPhase;
            }

            observedNow = false;

            return _lastSeenPhase;
        }

        /// <summary>
        /// 로그에 실을 틱. 러너가 없으면 <c>null</c> 이다.
        ///
        /// <para>
        /// <b>0 으로 채우지 않는다.</b> 0 은 유효한 틱이라, 세션 밖의 씬 활동과
        /// 세션이 막 선 첫 틱의 씬 활동이 같은 줄이 된다 — 이 로그가 가르려는 구간이다.
        /// </para>
        /// </summary>
        private int? TickForLog()
        {
            var runner = _sessionBackend?.ActiveRunner;

            return runner == null ? (int?)null : runner.Tick;
        }
    }
}
