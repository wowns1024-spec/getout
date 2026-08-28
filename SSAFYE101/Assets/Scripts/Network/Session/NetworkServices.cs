using Fusion;
using UnityEngine;

namespace GetOut.Network
{
    /// <summary>
    /// 세션 서비스를 조립하고 씬을 넘어 살려두는 얇은 래퍼.
    /// 실제 로직은 <see cref="SessionCoordinator"/> 에 있고 여기서는 Unity 수명주기만 담당한다.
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
        private static NetworkServices _instance;

        private SessionCoordinator _coordinator;

        /// <summary>UI 가 참조하는 세션 서비스. 초기화 전에는 null 이다.</summary>
        public ISessionService Session => _coordinator;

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

            _coordinator = new SessionCoordinator(
                new FusionSessionBackend(CreateRunner),
                RoomCodeGenerator.Generate,
                () => Time.unscaledTimeAsDouble);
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

        /// <summary>
        /// 쿨다운이 끝나는 순간을 코디네이터에 알린다.
        /// 이 호출이 빠지면 참가 실패 후 UI 버튼이 다시 켜지지 않는다.
        /// 값 자체는 시각으로 계산되지만, 변경 알림은 누군가 확인해줘야 나간다.
        /// </summary>
        private void Update() => _coordinator?.Tick();

        private void OnDestroy()
        {
            if (_instance == this) { _instance = null; }
        }
    }
}
