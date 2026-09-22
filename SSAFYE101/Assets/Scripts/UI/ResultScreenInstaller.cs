using GetOut.Network;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.UI
{
    /// <summary>
    /// 본게임 씬에 결과 화면 한 벌을 만든다. Scene/Prefab 에 컴포넌트를 저장하지 않는다.
    ///
    /// <para>
    /// <b>경기가 끝나기를 기다렸다 만들지 않는다.</b> 확정 알림은 한 경기에 한 번만 나가므로,
    /// 끝난 뒤에 만들면 그 알림을 놓친 채로 붙는다. 미리 만들어 두고 화면을 띄울지는
    /// <c>IsShown</c> 이 정한다 — 결과가 없는 동안에는 아무것도 그리지 않는다.
    /// </para>
    ///
    /// <para>
    /// <b>경기 번호가 갈렸다고 버리지 않는다.</b> 결과를 보여 주는 동안 원천이 사라지면
    /// 번호를 읽을 수 없는데, 그것은 「다른 경기다」가 아니다 — 확정 캐시를 두고도
    /// 화면이 빈손이 되는 바로 그 경우다(공급 계약 주석). 서비스가 통째로 갈릴 때만 버린다.
    /// </para>
    /// </summary>
    public sealed class ResultScreenInstaller : MonoBehaviour
    {
        private ResultScreenRuntime _runtime;
        private NetworkServices _services;
        private float _nextCheck;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => SceneManager.sceneLoaded -= Loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneLoaded += Loaded;
            for (int i = 0; i < SceneManager.sceneCount; i++) { Loaded(SceneManager.GetSceneAt(i), LoadSceneMode.Additive); }
        }

        private static void Loaded(Scene scene, LoadSceneMode mode)
        {
            var path = Resources.Load<TextAsset>("UI/CombatHealthScene");
            if (path == null || !scene.isLoaded || scene.path != path.text.Trim()) { return; }
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.GetComponent<ResultScreenInstaller>() != null) { return; }
            }
            var rootObject = new GameObject("ResultScreenInstaller");
            SceneManager.MoveGameObjectToScene(rootObject, scene);
            rootObject.AddComponent<ResultScreenInstaller>();
        }

        private void Update()
        {
            var services = NetworkServices.Instance;

            // 세션이 통째로 갈리면 지난 판의 결과와 요청 상태가 다음 판에 남지 않게 버린다.
            if (_runtime != null && services != _services)
            {
                Destroy(_runtime.gameObject);
                _runtime = null;
            }

            if (_runtime != null || services == null) { return; }
            if (Time.unscaledTime < _nextCheck) { return; }
            _nextCheck = Time.unscaledTime + .1f;

            _services = services;
            var host = new GameObject("ResultScreenRuntime");
            host.transform.SetParent(transform, false);
            _runtime = host.AddComponent<ResultScreenRuntime>();
            _runtime.Initialize(services);
        }
    }
}
