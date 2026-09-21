using GetOut.Network;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.UI
{
    /// <summary>
    /// 제품 게임 씬에서 머리 위 이름표를 생성한다. 경기·아바타 준비 전에는 만들지 않는다.
    ///
    /// <para>
    /// <b><see cref="CombatHealthInstaller"/> 와 같은 꼴이다.</b> 같은 게임 씬에 주입되고,
    /// 같은 게이트(<see cref="CombatHealthInstaller.IsLocalMatchReady"/> — 경기 국면 +
    /// <c>LocalAvatarCamera</c> 준비)를 쓴다. 씬을 가리는 리소스(<c>UI/CombatHealthScene</c>)도
    /// 같은 것을 읽는다 — 둘은 같은 씬에 산다.
    /// </para>
    /// </summary>
    public sealed class NameplateInstaller : MonoBehaviour
    {
        private NameplateView _view;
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
                if (root.GetComponent<NameplateInstaller>() != null) return;
            var go = new GameObject("NameplateInstaller");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<NameplateInstaller>();
        }

        private void Update()
        {
            var services = NetworkServices.Instance;

            // 서비스가 바뀌면(방 재접속 등) 만든 것을 버린다 — CombatHealthInstaller 와 같은 처리.
            if (_view != null && _services != services)
            {
                Destroy(_view.gameObject);
                _view = null;
            }

            if (_view != null) { return; }

            if (Time.unscaledTime < _nextServiceCheck) return;
            _nextServiceCheck = Time.unscaledTime + .1f;

            if (!CombatHealthInstaller.IsLocalMatchReady(services, gameObject.scene)) return;

            _services = services;

            var root = new GameObject("NameplateRuntime");
            root.transform.SetParent(transform, false);
            _view = root.AddComponent<NameplateView>();
            _view.Initialize(services, gameObject.scene.handle, Camera.main);
        }

        private void OnDestroy()
        {
            if (_view != null) { Destroy(_view.gameObject); _view = null; }
        }
    }
}
