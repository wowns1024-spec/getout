using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.UI
{
    /// <summary>본게임 Scene 로드 시 HUD를 생성하고 Scene과 함께 제거한다.</summary>
    public static class MatchHudSceneInstaller
    {
        private static MatchHudSceneBinding _binding;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            _binding = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            _binding = Resources.Load<MatchHudSceneBinding>(MatchHudSceneBinding.ResourcePath);
            if (_binding == null || _binding.Prefab == null)
            {
                Debug.LogError("[UI-325] 본게임 HUD Scene 연결 에셋 또는 Prefab이 없습니다.");
                return;
            }
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            // 첫 Scene 직접 실행 및 Scene 재로드를 끈 Editor에서도 같은 연결을 사용한다.
            for (int i = 0; i < SceneManager.sceneCount; i++) Install(SceneManager.GetSceneAt(i));
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Install(scene);

        private static void Install(Scene scene)
        {
            if (!scene.isLoaded || scene.path != _binding.GameScenePath) return;
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponentInChildren<MatchPhaseHud>(true) != null) return;

            var hud = Object.Instantiate(_binding.Prefab);
            hud.name = _binding.Prefab.name;
            SceneManager.MoveGameObjectToScene(hud.gameObject, scene);
            // 권한/국면을 만들지 않는다. 실제 Network snapshot이 준비될 때까지 숨김을 유지한다.
        }
    }
}
