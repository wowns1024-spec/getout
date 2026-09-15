using GetOut.Core;
using GetOut.Network;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.UI
{
    /// <summary>제품 게임 씬에서 체력 HUD를 생성한다. 경기·아바타 준비 전에는 표시하지 않는다.</summary>
    public sealed class CombatHealthInstaller : MonoBehaviour
    {
        private CombatHealthRuntime _runtime;
        private NetworkServices _services;
        private float _nextServiceCheck;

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
                if (root.GetComponent<CombatHealthInstaller>() != null) return;
            var go = new GameObject("CombatHealthInstaller");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<CombatHealthInstaller>();
        }

        private void Update()
        {
            var services = NetworkServices.Instance;
            if (_runtime != null && _services != services)
            {
                _runtime.SetPresentationAllowed(false);
                _runtime.enabled = false;
                Destroy(_runtime.gameObject);
                _runtime = null;
            }
            if (_runtime == null)
            {
                if (Time.unscaledTime < _nextServiceCheck) return;
                _nextServiceCheck = Time.unscaledTime + .1f;
                if (!IsLocalMatchReady(services, gameObject.scene)) return;
                _services = services;
                var root = new GameObject("CombatHealthRuntime");
                root.transform.SetParent(transform, false);
                _runtime = root.AddComponent<CombatHealthRuntime>();
                _runtime.Initialize(gameObject.scene.handle);
            }
            _runtime.SetPresentationAllowed(IsLocalMatchReady(_services, gameObject.scene));
        }

        public static bool IsLocalMatchReady(NetworkServices services, Scene scene)
        {
            if (services == null || services != NetworkServices.Instance || !scene.isLoaded ||
                !services.IsMatchPhaseReady || services.CurrentMatchPhase == MatchPhase.Ended ||
                !LocalAvatarCamera.IsReady(scene.handle)) return false;
            int selfCount = 0;
            bool validRole = false;
            foreach (var player in services.MatchParticipants)
            {
                if (!player.IsSelf) continue;
                selfCount++;
                validRole = player.Role == FinalRole.Homeowner || player.Role == FinalRole.Thief;
            }
            return selfCount == 1 && validRole;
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
