using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.Network
{
    /// <summary>
    /// Bootstrap 에서 다음 씬을 열고, 로비가 "이제 갈 시간" 이라고 하면 게임 씬으로 넘긴다.
    /// <see cref="NetworkServices"/> 와 같은 오브젝트에 붙인다.
    ///
    /// <para>
    /// <b>두 전환은 성격이 다르다.</b>
    /// </para>
    ///
    /// <code>
    /// Bootstrap -> Lobby    각자 로컬에서 연다. 아직 세션이 없다
    /// Lobby -> Game         Host 가 Runner.LoadScene 으로 전파한다
    ///                       각 피어가 따로 열면 5명이 흩어진다
    /// </code>
    ///
    /// <para>
    /// <b>아직 어느 씬에도 붙어 있지 않다 (2026-08-31).</b>
    /// Bootstrap 씬은 팀장 소관이고 저장소에 없다. 그 씬이 생기면
    /// <see cref="NetworkServices"/> 와 같은 오브젝트에 컴포넌트로 추가한다.
    /// 그때까지 이 클래스는 코드로만 존재하고 실행되지 않는다.
    /// </para>
    ///
    /// <para>
    /// 검증은 Bootstrap·Lobby·GAME 씬을 갖춘 임시 브랜치에서 2피어로 했다.
    /// 로비 전환, 게임 씬 전파, 로비 씬 정리까지 확인했다.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NetworkServices))]
    public sealed class BootstrapSceneLoader : MonoBehaviour
    {
        [Header("빌드 목록 번호")]
        [SerializeField]
        [Tooltip("Bootstrap 다음에 열 씬. 빌드 목록의 번호다.")]
        private int lobbySceneBuildIndex = 1;

        [SerializeField]
        [Tooltip("카운트다운이 끝나면 갈 씬. Host 가 Runner.LoadScene 으로 전파한다.")]
        private int gameSceneBuildIndex = 2;

        [Header("로비")]
        [SerializeField]
        [Tooltip("로비에서도 플레이어를 세울지. 로비 씬에 바닥과 스폰 지점이 들어오면 켠다. " +
                 "지금 켜면 설 자리가 없어 그대로 떨어진다.")]
        private bool spawnPlayersInLobby = false;

#if UNITY_EDITOR
        [Header("실험용 (에디터 전용)")]
        [SerializeField]
        [Tooltip("5명을 모으지 않고 게임 씬 전환을 눌러보기 위한 버튼. 5인 확인이 끝나면 지운다.")]
        private bool showForceTransitionButton = false;
#endif

        private NetworkServices _services;
        private ILobbyService _lobby;

        /// <summary>
        /// 퇴장 뒤 로비 화면을 다시 열어야 하는지.
        /// 씬 정리가 끝나면 <see cref="Update"/> 가 처리한다.
        /// </summary>
        private bool _restorePending;

        private void Start()
        {
            _services = GetComponent<NetworkServices>();

            _services.LobbyAvailable += HandleLobbyAvailable;

            // 복귀는 다른 알림으로 온다. 아래 HandleLobbyAvailable 은 이미 들고 있으면
            // 반환하므로 복귀를 그 함수로 받을 수 없다.
            _services.LobbyRebuilt += HandleLobbyRebuilt;

            // 늦게 붙었을 수 있다. 구독 직후에 한 번 더 본다.
            HandleLobbyAvailable();

            LoadLobbyIfInBootstrap();
        }

        private void OnDestroy()
        {
            if (_services != null)
            {
                _services.LobbyAvailable -= HandleLobbyAvailable;
                _services.LobbyRebuilt -= HandleLobbyRebuilt;
            }

            DetachLobby();
        }

        /// <summary>
        /// Bootstrap 에 있으면 로비 씬을 연다.
        ///
        /// <para>
        /// <b>여기서는 <c>Runner.LoadScene</c> 을 쓰지 않는다.</b> 아직 러너가 없다.
        /// 방을 만들기 전이므로 각자 자기 화면을 여는 것이 맞다.
        /// </para>
        ///
        /// 이미 로비에 있으면 아무것도 하지 않는다. 로비 씬을 직접 열어 실행하는
        /// 경우가 있어서 그때 무한히 다시 열지 않도록 막는다.
        /// </summary>
        private void LoadLobbyIfInBootstrap()
        {
            if (IsLobbyIndexOutOfRange())
            {
                Debug.LogError(
                    $"로비 씬 번호 {lobbySceneBuildIndex} 가 빌드 목록 범위 밖입니다. " +
                    $"지금 목록에 {SceneManager.sceneCountInBuildSettings}개가 있습니다.",
                    this);

                return;
            }

            // 방은 로비에서 연다. 네트워크 씬을 로비로 바꿔둔다.
            //
            // 이 줄이 없으면 초기화 시점의 씬(Bootstrap)이 네트워크 씬으로 남아,
            // 로비에 있는데도 플레이어가 Bootstrap 에 스폰된다. Bootstrap 에는 바닥이 없다
            // (2026-08-29 실측: Y 가 -1642 까지 떨어졌고 오디오 리스너가 둘이 됐다).
            //
            // 이미 로비에 있는 경우에도 불러야 한다. 로비 씬을 직접 열어 실행하면
            // 아래 조기 반환으로 빠지기 때문이다.
            _services.SetNetworkScene(lobbySceneBuildIndex, spawnPlayersInLobby);

            var active = SceneManager.GetActiveScene().buildIndex;

            if (active == lobbySceneBuildIndex) { return; }

            SceneManager.LoadScene(lobbySceneBuildIndex);
        }

        private void HandleLobbyAvailable()
        {
            if (_lobby != null) { return; }

            _lobby = _services.Lobby;

            if (_lobby == null) { return; }

            // 새 방이 열렸다. 늦게 도착한 복구가 이 방의 화면을 덮지 않도록 예약을 취소한다.
            // 나가자마자 다시 방을 만들면 실제로 이 순서가 될 수 있다.
            _restorePending = false;

            _lobby.GameSceneTransitionRequested += HandleGameSceneTransitionRequested;
            _lobby.LobbyExited += HandleLobbyExited;
        }

        /// <summary>
        /// 파티로 돌아와 로비가 <b>새 객체로 다시 세워졌다.</b> 들고 있던 것을 버리고 새로 붙는다.
        ///
        /// <para>
        /// <b>왜 <see cref="HandleLobbyAvailable"/> 로는 안 되나.</b>
        /// 그 함수는 <c>_lobby != null</c> 이면 반환한다 — 늦게 붙는 구독자를 위해
        /// 여러 번 불려도 되게 만든 가드다. 복귀 시점에는 죽은 코디네이터가 들어 있어
        /// 그 가드에 걸려 아무 일도 하지 않는다.
        /// </para>
        ///
        /// <para>
        /// <b>안 붙으면 두 번째 경기가 시작되지 않는다.</b> 카운트다운이 끝났다는 신호는
        /// <c>GameSceneTransitionRequested</c> 로 오는데, 그 구독이 죽은 객체에 걸려 있으면
        /// 아무도 <see cref="LoadGameScene"/> 를 부르지 않는다. 예외도 로그도 나지 않는다.
        /// </para>
        ///
        /// <para>
        /// 퇴장 경로는 이 문제가 없다 — <see cref="HandleLobbyExited"/> 가
        /// <see cref="DetachLobby"/> 로 비워두고 다음 <c>LobbyAvailable</c> 이 붙인다.
        /// 복귀는 <b>퇴장 없이</b> 교체하므로 그 통로를 타지 않는다 (S15P21E101-238).
        /// </para>
        /// </summary>
        private void HandleLobbyRebuilt()
        {
            DetachLobby();
            HandleLobbyAvailable();
        }

        private void DetachLobby()
        {
            if (_lobby == null) { return; }

            _lobby.GameSceneTransitionRequested -= HandleGameSceneTransitionRequested;
            _lobby.LobbyExited -= HandleLobbyExited;

            _lobby = null;
        }

        /// <summary>
        /// 로비가 끝났다. <b>구독을 끊고, 로비 화면을 다시 열 예약을 건다.</b>
        ///
        /// <para>
        /// <b>왜 화면이 사라지는가.</b> Multiple Peer 모드의 Fusion 은 세션이 시작될 때
        /// 러너마다 씬을 하나 만들고 그 안으로 씬 내용을 옮긴다. 한 프로세스에 피어를
        /// 여럿 띄우기 위한 구조다. 그때부터 로비 UI 는 그 러너 씬 안에 살고,
        /// 러너가 멈추면 씬째로 사라진다.
        /// </para>
        ///
        /// <code>
        /// 퇴장 순간   씬 2개 [NetworkRunner (...)_[Player:1] 로드중, FusionSceneManager_TempEmptyScene]
        /// +2프레임    씬 1개 [FusionSceneManager_TempEmptyScene]
        /// </code>
        ///
        /// <para>
        /// <see cref="LoadLobbyIfInBootstrap"/> 는 <c>Start</c> 에서 한 번만 도는데
        /// <see cref="NetworkServices"/> 는 <c>DontDestroyOnLoad</c> 라 두 번 오지 않는다.
        /// 그래서 아무도 다시 열지 않고 검은 화면만 남는다
        /// (2026-09-01 측정, UI Task S15P21E101-133 보고).
        /// </para>
        ///
        /// <b>여기서 바로 열면 안 된다.</b> 이 시점의 러너 씬은 아직 내려가는 중이라
        /// 그 위에 씬을 얹으면 Fusion 의 정리와 겹친다.
        /// </summary>
        private void HandleLobbyExited(LobbyExitReason reason)
        {
            DetachLobby();

            _restorePending = true;
        }

        /// <summary>
        /// 예약된 로비 복구를 처리한다. <b>시간이 아니라 조건으로 기다린다.</b>
        ///
        /// <para>
        /// 내려가는 중인 씬(<c>isLoaded == false</c>)이 하나라도 있으면 정리가 안 끝난 것이다.
        /// 몇 프레임인지는 적지 않는다 — 측정값은 2프레임이었지만 그건 이 PC 의 이번 값이다.
        /// 고정 시간 대기로 우회하지 말라는 것이 UI 의 요청이기도 하다.
        /// </para>
        ///
        /// <para>
        /// <b>사유를 보지 않는다.</b> SelfLeft·HostLeft·NetworkError 가 모두 같은 경로로 돌아온다.
        /// 사유별 안내 문구는 UI 가 자기 화면에서 맡고, 여기서는 화면을 되돌려 놓기만 한다.
        /// </para>
        /// </summary>
        private void Update()
        {
            if (_restorePending == false) { return; }
            if (IsSceneTeardownInProgress()) { return; }

            _restorePending = false;

            // 이미 로비면 다시 열지 않는다. 두 번 열면 UI 와 EventSystem 이 겹친다.
            if (SceneManager.GetActiveScene().buildIndex == lobbySceneBuildIndex) { return; }

            // 범위 밖이면 Start 에서 이미 오류를 남겼다. 여기서 또 남기지 않는다.
            if (IsLobbyIndexOutOfRange()) { return; }

            SceneManager.LoadScene(lobbySceneBuildIndex);
        }

        /// <summary>
        /// 로비 씬 번호가 빌드 목록 밖인지.
        /// 여는 곳이 두 군데(<see cref="Start"/> 와 퇴장 복구)라 판정을 한 곳에 둔다.
        /// </summary>
        private bool IsLobbyIndexOutOfRange()
            => lobbySceneBuildIndex < 0 || lobbySceneBuildIndex >= SceneManager.sceneCountInBuildSettings;

        /// <summary>정리 중인 씬이 하나라도 있는지.</summary>
        private static bool IsSceneTeardownInProgress()
        {
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                if (SceneManager.GetSceneAt(i).isLoaded == false) { return true; }
            }

            return false;
        }

        /// <summary>
        /// 카운트다운이 끝났다. <b>Host 만 부른다.</b>
        /// 클라이언트는 Fusion 이 알아서 따라온다.
        /// </summary>
        private void HandleGameSceneTransitionRequested() => LoadGameScene();

        private void LoadGameScene()
        {
            if (_services.LoadNetworkScene(gameSceneBuildIndex) == false)
            {
                Debug.LogError($"게임 씬({gameSceneBuildIndex}) 전환에 실패했습니다.", this);
            }
        }

#if UNITY_EDITOR
        /// <summary>
        /// 5명을 모으지 않고 씬 전환을 눌러보기 위한 임시 버튼. <b>에디터에서만 그린다.</b>
        ///
        /// 빌드에도 나오면 테스트 빌드를 남에게 줄 때 디버그 버튼이 화면에 남는다.
        /// 필드와 함께 <c>UNITY_EDITOR</c> 로 묶어둔다 (Task 89 MR 리뷰 지적, 2026-08-31).
        ///
        /// 5인 확인이 끝나면 이 블록을 통째로 지운다.
        /// </summary>
        private void OnGUI()
        {
            if (showForceTransitionButton == false) { return; }
            if (_lobby == null) { return; }

            using (new GUILayout.AreaScope(new Rect(10f, Screen.height - 60f, 300f, 50f)))
            {
                if (GUILayout.Button("[실험] 게임 씬으로 전환 (Host 만 눌러도 전원 이동)"))
                {
                    LoadGameScene();
                }
            }
        }
#endif
    }
}
