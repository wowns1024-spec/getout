using System;
using System.Threading.Tasks;
using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.Network
{
    /// <summary>
    /// <see cref="ISessionBackend"/> 의 Photon Fusion 구현.
    /// Fusion 타입이 등장하는 유일한 세션 파일이며, 흐름 로직은 여기를 모른다.
    /// 하는 일은 StartGame 호출과 실패 사유 변환 두 가지뿐이다.
    /// </summary>
    public sealed class FusionSessionBackend : ISessionBackend
    {
        private readonly Func<NetworkRunner> _createRunner;

        /// <summary>시작에 성공한 러너. 실패한 러너는 Fusion 이 파괴하므로 여기에 남지 않는다.</summary>
        private NetworkRunner _activeRunner;

        public FusionSessionBackend(Func<NetworkRunner> createRunner)
        {
            _createRunner = createRunner ?? throw new ArgumentNullException(nameof(createRunner));
        }

        /// <summary>현재 살아 있는 러너. 로비·게임 계층이 참조한다. 세션이 없으면 null 이다.</summary>
        public NetworkRunner ActiveRunner => _activeRunner;

        public Task<SessionStartOutcome> StartHostAsync(string sessionName)
            => StartAsync(GameMode.Host, sessionName);

        public Task<SessionStartOutcome> StartClientAsync(string sessionName)
            => StartAsync(GameMode.Client, sessionName);

        private async Task<SessionStartOutcome> StartAsync(GameMode gameMode, string sessionName)
        {
            // 시도마다 러너를 새로 만든다.
            // NetworkRunner.Shutdown 은 기본적으로 자기 GameObject 를 파괴하므로,
            // 오래 사는 서비스와 러너를 같은 오브젝트에 두면 시작 실패 한 번에 서비스까지 사라진다.
            // 실패한 러너를 재사용할 수 없다는 문제도 함께 해결된다.
            var runner = _createRunner();

            if (runner == null) { return SessionStartOutcome.NetworkError; }

            // 방 코드를 세션 이름으로 그대로 쓴다. 별도 매핑 테이블을 두면 조회용 저장소가 필요해진다.
            var result = await runner.StartGame(new StartGameArgs
            {
                GameMode = gameMode,
                SessionName = sessionName,
                Scene = BuildSceneInfo(),
                SceneManager = EnsureSceneManager(runner)
            });

            if (result.Ok == false)
            {
                // 실패한 러너는 Fusion 이 이미 정리했다. 참조를 들고 있지 않는다.
                return ToOutcome(result.ShutdownReason);
            }

            _activeRunner = runner;
            return SessionStartOutcome.Success;
        }

        /// <summary>
        /// 러너가 다룰 네트워크 씬을 지정한다.
        /// PeerMode 가 Multiple 이면 Fusion 이 피어마다 씬 사본을 만들어야 해서 이 값을 요구한다.
        /// 지정하지 않으면 NetworkSceneManagerDefault 가 오류를 남긴다.
        ///
        /// 지금은 현재 활성 씬을 그대로 넘긴다. Lobby 씬이 생기면 어느 씬을 로드할지
        /// 이 클래스 밖에서 받도록 바꾼다. 세션 백엔드가 씬 구성을 알 이유는 없다.
        /// </summary>
        private static NetworkSceneInfo BuildSceneInfo()
        {
            var sceneInfo = new NetworkSceneInfo();
            var activeScene = SceneManager.GetActiveScene();

            // SceneRef 는 빌드 인덱스로 만든다. 빌드 설정에 없는 씬은 인덱스가 -1 이라 쓸 수 없다.
            if (activeScene.buildIndex >= 0 && activeScene.buildIndex < SceneManager.sceneCountInBuildSettings)
            {
                sceneInfo.AddSceneRef(SceneRef.FromIndex(activeScene.buildIndex), LoadSceneMode.Additive);
            }
            else
            {
                Debug.LogWarning(
                    $"활성 씬 '{activeScene.name}' 이 빌드 설정에 없어 네트워크 씬으로 지정할 수 없습니다. " +
                    "멀티피어 모드에서는 Fusion 이 오류를 남깁니다. Build Profiles 의 Scene List 에 추가하세요.");
            }

            return sceneInfo;
        }

        /// <summary>
        /// 씬 매니저가 없으면 기본 구현을 붙인다. FusionBootstrap 이 하는 것과 같은 처리다.
        /// StartGame 이 알아서 붙여주지는 않으므로 호출부가 챙겨야 한다.
        /// </summary>
        private static INetworkSceneManager EnsureSceneManager(NetworkRunner runner)
        {
            var sceneManager = runner.GetComponent<INetworkSceneManager>();

            if (sceneManager == null)
            {
                sceneManager = runner.gameObject.AddComponent<NetworkSceneManagerDefault>();
            }

            return sceneManager;
        }

        /// <summary>
        /// Fusion 의 종료 사유를 세션 흐름이 아는 값으로 옮긴다.
        /// 각 사유의 의미는 Fusion.Runtime.xml 의 ShutdownReason 문서를 근거로 한다.
        /// </summary>
        private static SessionStartOutcome ToOutcome(ShutdownReason reason)
        {
            switch (reason)
            {
                // "the Game the Peer is trying to Join does not exist"
                case ShutdownReason.GameNotFound:
                    return SessionStartOutcome.RoomNotFound;

                // "trying to join a Room with already the max capacity of players"
                case ShutdownReason.GameIsFull:
                    return SessionStartOutcome.RoomFull;

                // "the Game the Peer is trying to Join is Closed"
                // 경기가 시작되면 Host 가 방을 닫으므로 중도 참가가 이 사유로 걸린다.
                case ShutdownReason.GameClosed:
                    return SessionStartOutcome.MatchInProgress;

                // "a Session with the same name was already created"
                // 방 코드 충돌 신호다. 생성 경로에서 코드를 다시 뽑는 근거가 된다.
                case ShutdownReason.GameIdAlreadyExists:
                    return SessionStartOutcome.RoomCodeTaken;

                // "Raised when all CCU available for the Photon Application are in use"
                // 특정 방의 정원이 아니라 서비스 전체 수용량이다. RoomFull 과 합치지 않는다 (계약 v1.1).
                case ShutdownReason.MaxCcuReached:
                    return SessionStartOutcome.ServiceCapacityReached;

                // 연결 거부·타임아웃·인증 실패·리전 오류 등은 사용자가 구분해도 할 수 있는 일이 없다.
                default:
                    // MaxCcuReached 매핑은 문서를 근거로 넣었을 뿐 실제로 관측한 적이 없다.
                    // 다른 사유로 온다면 새 값이 영영 발생하지 않으므로, 무엇으로 왔는지 남긴다.
                    Debug.LogWarning($"[Session] 매핑되지 않은 종료 사유: {reason}");
                    return SessionStartOutcome.NetworkError;
            }
        }
    }
}
