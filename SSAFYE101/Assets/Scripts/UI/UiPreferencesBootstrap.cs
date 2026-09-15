using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.UI
{
    /// <summary>Bootstrap에서 UI 설정을 한 번 복원하고 씬 수명과 분리한다.</summary>
    public sealed class UiPreferencesBootstrap : MonoBehaviour
    {
        public static UiPreferencesService Service { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { Service = null; SceneManager.sceneLoaded -= Loaded; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install() { SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded; }
        private static void Loaded(Scene scene, LoadSceneMode mode)
        {
            var path = Resources.Load<TextAsset>("UI/UiPreferencesBootstrapScene");
            if (Service != null || path == null || scene.path != path.text.Trim()) return;
            var root = new GameObject("UiPreferencesBootstrap"); DontDestroyOnLoad(root);
            string file = Path.Combine(Application.persistentDataPath, "ui-preferences-v1.json");
#if UNITY_EDITOR
            // Editor 검사는 실제 플레이어 설정 파일과 분리한다.
            file = System.Environment.GetEnvironmentVariable("GETOUT_UI_PREFERENCES_TEST_PATH") ?? Path.Combine(Application.persistentDataPath, "ui-preferences-editor-v1.json");
#elif (GETOUT_UI_SETTINGS_SMOKE || GETOUT_UI_HEALTH_PEER) && DEVELOPMENT_BUILD
            file = System.Environment.GetEnvironmentVariable("GETOUT_UI_PREFERENCES_TEST_PATH");
            if (string.IsNullOrEmpty(file) || !Path.IsPathRooted(file)) throw new System.InvalidOperationException("설정 검증 빌드에는 격리 저장 경로가 필요합니다.");
#endif
            Service = new UiPreferencesService(new UnityUiPreferencesPlatform(), new UiPreferencesStore(file));
            root.AddComponent<UiPreferencesBootstrap>(); UiLanguage.Initialize();
        }
        private void Update() => Service?.Tick(Time.unscaledDeltaTime);
        private void OnDestroy() { Service?.Revert(Service.DisplayToken); Service = null; }
        private void OnApplicationQuit() => Service?.Revert(Service.DisplayToken);
    }
}
