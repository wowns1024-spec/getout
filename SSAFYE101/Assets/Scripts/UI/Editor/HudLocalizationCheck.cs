using System;
using System.Reflection;
using System.Threading.Tasks;
using TMPro;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace GetOut.UI.Editor
{
    /// <summary>S325 테이블·빌드 콘텐츠 및 기존 로비와의 언어 연결 검사. 씬 에셋은 저장하지 않는다.</summary>
    [InitializeOnLoad]
    public static class HudLocalizationCheck
    {
        private const string Key = "GetOut.UI325.Localization.";
        private static int _checks;

        static HudLocalizationCheck()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (!SessionState.GetBool(Key + "Active", false)) return;
                if (state == PlayModeStateChange.EnteredPlayMode) RunRuntimeChecks();
                if (state != PlayModeStateChange.EnteredEditMode) return;
                string previous = SessionState.GetString(Key + "PreviousStart", "");
                EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous)
                    ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
                SessionState.SetBool(Key + "Active", false);
                EditorApplication.Exit(SessionState.GetBool(Key + "Passed", false) ? 0 : 1);
            };
        }

        public static void BuildContent()
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection(HudTextKeys.Table);
            if (collection == null || collection.StringTables.Count != 2)
                throw new InvalidOperationException("HUD 한영 테이블이 필요합니다.");
            foreach (var table in collection.StringTables)
            {
                if (table.GetEntry(HudTextKeys.Preparation) == null || table.GetEntry(HudTextKeys.Match) == null)
                    throw new InvalidOperationException("HUD 번역 키 누락");
            }
            AddressableAssetSettings.BuildPlayerContent(out var result);
            if (!string.IsNullOrEmpty(result.Error)) throw new InvalidOperationException(result.Error);
            Debug.Log("[UI-325] Localization Addressables 콘텐츠 빌드 PASS");
        }

        public static void RunBatch()
        {
            if (!Application.isBatchMode || Application.isPlaying)
                throw new InvalidOperationException("전용 배치에서 실행하세요.");
            SessionState.SetString(Key + "PreviousStart", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(LobbyEnvironmentIntegrator.LobbyPath);
            EditorSceneManager.OpenScene(LobbyEnvironmentIntegrator.LobbyPath, OpenSceneMode.Single);
            SessionState.SetBool(Key + "Passed", false);
            SessionState.SetBool(Key + "Active", true);
            EditorApplication.EnterPlaymode();
        }

        // 첫 에디터 검색 인덱스 초기화를 PlayMode 검사와 분리한다. 오류 필터링은 하지 않는다.
        public static void WarmEditor()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("전용 배치에서 실행하세요.");
            double deadline = EditorApplication.timeSinceStartup + 45;
            void Finish()
            {
                if (EditorApplication.timeSinceStartup < deadline || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
                EditorApplication.update -= Finish;
                Debug.Log("[UI-325] Editor 초기화 대기 완료");
                EditorApplication.Exit(0);
            }
            EditorApplication.update += Finish;
        }

        private static async void RunRuntimeChecks()
        {
            _checks = 0;
            string error = null;
            Application.LogCallback capture = (message, stack, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error ??= message;
            };
            Application.logMessageReceived += capture;
            GameObject labelObject = null;
            try
            {
                // 초기화 완료 전에 바뀐 마지막 선택을 잃지 않는다.
                UiLanguage.SetKorean(false);
                UiLanguage.SetKorean(true);
                UiLanguage.SetKorean(false);
                await Until(() => UiLanguage.IsReady, "언어 초기화");
                Check(!UiLanguage.IsKorean && LocalizationSettings.SelectedLocale.Identifier.Code == "en", "초기화 전 마지막 선택");
                var lobby = UnityEngine.Object.FindFirstObjectByType<LobbyUiController>();
                Check(lobby != null, "실제 로비 Controller 존재");
                var language = typeof(LobbyUiController).GetField("isKorean", BindingFlags.Instance | BindingFlags.NonPublic);
                var setLanguage = typeof(LobbyUiController).GetMethod("SetLanguage", BindingFlags.Instance | BindingFlags.NonPublic);
                Check(!(bool)language.GetValue(lobby), "기존 로비 영어 동기화");
                labelObject = new GameObject("LocalizationCheckLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
                var label = labelObject.GetComponent<TextMeshProUGUI>();
                label.font = LobbyUiResources.LoadFont(LobbyUiTokens.FontFace.NotoBold);
                var localized = labelObject.AddComponent<HudLocalizedLabel>();
                localized.SetKey(HudTextKeys.Match);
                await Until(() => label.text == "MATCH", "실제 테이블 영어 표시");
                setLanguage.Invoke(lobby, new object[] { true });
                await Until(() => label.text == "본게임", "로비 선택 → 한국어 HUD");
                Check(UiLanguage.IsKorean, "한국어 현재값");
                localized.SetKey(HudTextKeys.Preparation);
                await Until(() => label.text == "준비", "국면 키 교체");
                labelObject.SetActive(false);
                string disabledText = label.text;
                LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("en");
                await Until(() => !UiLanguage.IsKorean, "외부 Locale 변경");
                Check(label.text == disabledText, "비활성 라벨 구독 해제");
                Check(!(bool)language.GetValue(lobby), "외부 Locale 변경 → 로비");
                localized.SetKey(HudTextKeys.Match);
                labelObject.SetActive(true);
                await Until(() => label.text == "MATCH", "재활성 라벨 최신값");
                lobby.gameObject.SetActive(false);
                UiLanguage.SetKorean(true);
                lobby.gameObject.SetActive(true);
                Check((bool)language.GetValue(lobby), "로비 재활성 최신 언어");
                Check(error == null, "오류·예외 없음: " + error);
                SessionState.SetBool(Key + "Passed", true);
                Debug.Log($"[UI-325] Localization PlayMode PASS ({_checks} checks)");
            }
            catch (Exception exception) { Debug.LogError("[UI-325] Localization FAIL: " + exception); }
            finally
            {
                Application.logMessageReceived -= capture;
                if (labelObject != null) UnityEngine.Object.Destroy(labelObject);
                EditorApplication.ExitPlaymode();
            }
        }

        private static async Task Until(Func<bool> ready, string name)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 45;
            while (!ready())
            {
                if (Time.realtimeSinceStartupAsDouble >= deadline) throw new TimeoutException(name);
                await Task.Yield();
            }
            Check(true, name);
        }

        private static void Check(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException(name);
            _checks++;
        }
    }
}
