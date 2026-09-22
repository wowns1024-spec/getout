using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.UI
{
    /// <summary>기존 게임 씬 연결을 재사용한다. Scene·Prefab 저장 변경은 없다.</summary>
    public static class ThiefEquipmentInstaller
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
                if (root.GetComponentInChildren<ThiefEquipmentRuntime>(true) != null) return;
            var go = new GameObject("ThiefEquipmentRuntime");
            SceneManager.MoveGameObjectToScene(go, scene);
            var context = new ThiefEquipmentContext(scene);
            go.AddComponent<ThiefEquipmentRuntime>().Initialize(context.IsReady, context.Match, context.ResolveName);
        }
    }
}
