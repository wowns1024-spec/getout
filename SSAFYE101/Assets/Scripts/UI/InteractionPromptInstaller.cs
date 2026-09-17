using GetOut.Network;
using GetOut.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.UI
{
    /// <summary>기존 게임 씬 연결에서 Prompt를 생성한다. Scene/Prefab에 컴포넌트를 저장하지 않는다.</summary>
    public sealed class InteractionPromptInstaller : MonoBehaviour
    {
        private InteractionPromptRuntime _runtime;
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
                if (root.GetComponent<InteractionPromptInstaller>() != null) return;
            var rootObject = new GameObject("InteractionPromptInstaller");
            SceneManager.MoveGameObjectToScene(rootObject, scene);
            rootObject.AddComponent<InteractionPromptInstaller>();
        }
        private void Update()
        {
            var services = NetworkServices.Instance;
            var matchId = services != null && services.TryGetCurrentMatchId(out var current) ? current : MatchId.None;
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
                var root = new GameObject("InteractionPromptRuntime");
                root.transform.SetParent(transform, false);
                _runtime = root.AddComponent<InteractionPromptRuntime>();
                _runtime.Initialize(gameObject.scene.handle);
            }
            bool thief = false;
            if (ready)
                foreach (var player in services.MatchParticipants)
                    if (player.IsSelf) { thief = player.Role == FinalRole.Thief; break; }
            _runtime.SetLocalThief(thief);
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
