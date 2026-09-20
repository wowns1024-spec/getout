using GetOut.Core;
using GetOut.Network;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.UI
{
    /// <summary>기존 경기 HUD와 같은 게임 씬에서 로컬 집주인만 함정 정보를 표시한다.</summary>
    public sealed class HomeownerTrapLoadoutInstaller : MonoBehaviour
    {
        private HomeownerTrapLoadoutRuntime _runtime;
        private NetworkServices _services;
        private float _nextCheck;
        private TrapArmingView _arming;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => SceneManager.sceneLoaded -= Loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded;
            for (int i = 0; i < SceneManager.sceneCount; i++) Loaded(SceneManager.GetSceneAt(i), LoadSceneMode.Additive);
        }
        private static void Loaded(Scene scene, LoadSceneMode mode)
        {
            var path = Resources.Load<TextAsset>("UI/CombatHealthScene");
            if (path == null || !scene.isLoaded || scene.path != path.text.Trim()) return;
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponent<HomeownerTrapLoadoutInstaller>() != null) return;
            var rootObject = new GameObject("HomeownerTrapLoadoutInstaller");
            SceneManager.MoveGameObjectToScene(rootObject, scene);
            rootObject.AddComponent<HomeownerTrapLoadoutInstaller>();
        }
        public static bool IsLocalHomeownerReady(NetworkServices services, Scene scene)
        {
            if (!CombatHealthInstaller.IsLocalMatchReady(services, scene)) return false;
            foreach (var player in services.MatchParticipants)
                if (player.IsSelf) return player.Role == FinalRole.Homeowner;
            return false;
        }
        private void Update()
        {
            var services = NetworkServices.Instance;
            bool matchReady = CombatHealthInstaller.IsLocalMatchReady(services, gameObject.scene);
            // 준비 표시는 집주인 전용 정보가 아니다. 피드 자체가 도둑 은닉 규칙을 적용한다.
            if (_arming == null && matchReady) _arming = gameObject.AddComponent<TrapArmingView>();
            if (_arming != null) _arming.SetPresentationAllowed(matchReady);
            if (_runtime != null && _services != services)
            {
                _runtime.SetPresentationAllowed(false); _runtime.enabled = false;
                Destroy(_runtime.gameObject); _runtime = null;
            }
            bool ready = IsLocalHomeownerReady(services, gameObject.scene);
            if (_runtime == null)
            {
                if (Time.unscaledTime < _nextCheck) return;
                _nextCheck = Time.unscaledTime + .1f;
                if (!ready) return;
                _services = services;
                var root = new GameObject("HomeownerTrapLoadoutRuntime");
                root.transform.SetParent(transform, false);
                _runtime = root.AddComponent<HomeownerTrapLoadoutRuntime>();
                _runtime.Initialize(gameObject.scene.handle);
            }
            _runtime.SetPresentationAllowed(ready);
        }
        private void OnDisable()
        {
            if (_arming != null) _arming.SetPresentationAllowed(false);
            if (_runtime == null) return;
            _runtime.SetPresentationAllowed(false); _runtime.enabled = false;
        }
        private void OnEnable() { if (_runtime != null) _runtime.enabled = true; }
    }
}
