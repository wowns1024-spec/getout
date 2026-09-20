using GetOut.Network;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.UI
{
    /// <summary>
    /// 기존 게임 씬 연결에서 금고 미니게임 화면을 만든다. Scene/Prefab 에 컴포넌트를 저장하지 않는다.
    ///
    /// <para>
    /// <b>역할로 가르지 않는다.</b> 집주인에게는 패널이 뜨지 않지만(권한이 없으므로 <c>IsShown</c> 이 거짓)
    /// E 를 눌렀을 때의 거부 문구 「집주인은 금고를 열 수 없습니다」는 떠야 한다.
    /// 역할로 설치를 막으면 그 안내까지 사라진다.
    /// </para>
    /// </summary>
    public sealed class SafeMinigameInstaller : MonoBehaviour
    {
        private SafeMinigameRuntime _runtime;
        private NetworkServices _services;
        private MatchId _matchId;
        private float _nextCheck;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => SceneManager.sceneLoaded -= Loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneLoaded += Loaded;
            for (int i = 0; i < SceneManager.sceneCount; i++) Loaded(SceneManager.GetSceneAt(i), LoadSceneMode.Additive);
        }

        private static void Loaded(Scene scene, LoadSceneMode mode)
        {
            var path = Resources.Load<TextAsset>("UI/CombatHealthScene");
            if (path == null || !scene.isLoaded || scene.path != path.text.Trim()) return;
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponent<SafeMinigameInstaller>() != null) return;
            var rootObject = new GameObject("SafeMinigameInstaller");
            SceneManager.MoveGameObjectToScene(rootObject, scene);
            rootObject.AddComponent<SafeMinigameInstaller>();
        }

        private void Update()
        {
            var services = NetworkServices.Instance;
            var matchId = services != null && services.TryGetCurrentMatchId(out var current) ? current : MatchId.None;
            // 서비스나 경기가 갈리면 화면을 버린다. 지난 판의 조작 상태가 다음 판에 남지 않게 한다.
            if (_runtime != null && (services != _services || matchId != _matchId))
            {
                _runtime.SetPresentationAllowed(false);
                _runtime.enabled = false;
                Destroy(_runtime.gameObject);
                _runtime = null;
            }

            bool ready = CombatHealthInstaller.IsLocalMatchReady(services, gameObject.scene);
            if (_runtime == null)
            {
                if (Time.unscaledTime < _nextCheck) return;
                _nextCheck = Time.unscaledTime + .1f;
                if (!ready) return;
                _services = services;
                _matchId = matchId;
                var root = new GameObject("SafeMinigameRuntime");
                root.transform.SetParent(transform, false);
                _runtime = root.AddComponent<SafeMinigameRuntime>();
                _runtime.Initialize(gameObject.scene.handle);
            }
            _runtime.SetPresentationAllowed(ready);
        }

        private void OnDisable()
        {
            if (_runtime == null) return;
            _runtime.SetPresentationAllowed(false);
            _runtime.enabled = false;
        }

        private void OnEnable() { if (_runtime != null) _runtime.enabled = true; }
    }
}
