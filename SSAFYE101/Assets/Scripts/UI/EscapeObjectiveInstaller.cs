using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.UI
{
    /// <summary>기존 S325 게임 씬 연결을 재사용한다. Scene·Prefab에 컴포넌트를 저장하지 않는다.</summary>
    public static class EscapeObjectiveInstaller
    {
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
            var binding = Resources.Load<MatchHudSceneBinding>(MatchHudSceneBinding.ResourcePath);
            if (binding == null || !scene.isLoaded || scene.path != binding.GameScenePath) return;
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponentInChildren<EscapeObjectiveRuntime>(true) != null) return;
            var rootObject = new GameObject("EscapeObjectiveRuntime");
            SceneManager.MoveGameObjectToScene(rootObject, scene);
            var context = new NetworkEscapeObjectiveContext(scene);
            rootObject.AddComponent<EscapeObjectiveRuntime>().Initialize(context.Read);
        }
    }
}
