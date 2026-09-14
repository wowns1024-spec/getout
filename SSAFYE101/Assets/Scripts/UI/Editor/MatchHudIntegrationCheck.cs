using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GetOut.Network;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GetOut.UI.Editor
{
    /// <summary>실제 제품 Scene의 UI 연결 검사. 세션을 열지 않는 오프라인 검증이다.</summary>
    [InitializeOnLoad]
    public static class MatchHudIntegrationCheck
    {
        private const string Key = "GetOut.UI325.Integration.";
        private static int _checks;

        private sealed class Source : IMatchHudSource
        {
            public MatchPhaseSnapshot Snapshot;
            public MatchPhaseSnapshot CurrentSnapshot => Snapshot;
            public event Action<MatchPhase> PhaseChanged;
            public void Publish(MatchPhase phase, float seconds)
            {
                Snapshot = new MatchPhaseSnapshot(phase, true, seconds);
                PhaseChanged?.Invoke(phase);
            }
        }

        static MatchHudIntegrationCheck()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (!SessionState.GetBool(Key + "Active", false)) return;
                if (state == PlayModeStateChange.EnteredPlayMode) RunChecks();
                if (state != PlayModeStateChange.EnteredEditMode) return;
                string previous = SessionState.GetString(Key + "PreviousStart", "");
                EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous)
                    ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
                SessionState.SetBool(Key + "Active", false);
                EditorApplication.Exit(SessionState.GetBool(Key + "Passed", false) ? 0 : 1);
            };
        }

        public static void RunBatch()
        {
            if (!Application.isBatchMode || Application.isPlaying) throw new InvalidOperationException("전용 배치에서 실행하세요.");
            BootstrapSceneSetup.ValidateEntryScene();
            MatchHudIntegrationSetup.Prepare();
            SessionState.SetString(Key + "PreviousStart", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath, OpenSceneMode.Single);
            SessionState.SetBool(Key + "Active", true);
            SessionState.SetBool(Key + "Passed", false);
            EditorApplication.EnterPlaymode();
        }

        private static async void RunChecks()
        {
            _checks = 0;
            string error = null;
            Application.LogCallback log = (message, stack, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error ??= message;
            };
            Application.logMessageReceived += log;
            try
            {
                await Until(() => SceneManager.GetActiveScene().path == BootstrapSceneSetup.LobbyPath, "Bootstrap에서 실제 로비 진입");
                Check(AllHud().Length == 0, "로비에 본게임 HUD 생성 안 함");
                Check(NetworkServices.Instance != null && NetworkServices.Instance.Session != null, "실제 Bootstrap 서비스 유지");
                UiLanguage.SetKorean(false);
                await Until(() => UiLanguage.IsReady, "한영 테이블 초기화");

                // 네트워크 시작이나 권한 검사를 우회하지 않는다. 세션 없는 Scene 배선만 검증한다.
                var load = SceneManager.LoadSceneAsync(MatchHudIntegrationSetup.GameScenePath, LoadSceneMode.Single);
                await Until(() => load.isDone, "제품 빌드 목록의 실제 게임 Scene 로드");
                Check(AllHud().Length == 1, "씬 로드 이벤트로 HUD Prefab 하나 자동 생성");
                var hud = AllHud().Single();
                Check(hud.gameObject.scene.path == MatchHudIntegrationSetup.GameScenePath, "HUD 수명은 본게임 Scene에 귀속");
                var timer = hud.HudCanvas.transform.Find("SafeArea/Timer").gameObject;
                Check(!NetworkServices.Instance.CurrentMatchSnapshot.HasClock && !timer.activeSelf, "실제 서비스 시계 미준비에서 타이머 숨김");
                Check(hud.GetComponentInChildren<GraphicRaycaster>() == null, "게임 입력 비차단");
                Check(!UiLanguage.IsKorean, "로비 언어 선택을 본게임으로 전달");

                var source = new Source();
                hud.Bind(source);
                var labels = hud.GetComponentsInChildren<TMP_Text>(true);
                var phase = labels.Single(label => label.name == "Phase");
                var time = labels.Single(label => label.name == "Time");
                source.Publish(MatchPhase.Preparation, 59.2f);
                await Until(() => phase.text == "PREPARATION", "생성된 HUD의 영어 준비 문구");
                Check(timer.activeSelf && time.text == "01:00", "생성된 HUD의 주입 시간 표시");
                UiLanguage.SetKorean(true);
                source.Publish(MatchPhase.Escape, 52.2f);
                await Until(() => phase.text == "본게임", "생성된 HUD의 한국어 본게임 문구");
                Check(time.text == "00:53", "공급된 탈출 시간 표시");
                source.Publish(MatchPhase.Ended, 52.2f);
                Check(!timer.activeSelf, "종료 즉시 타이머 숨김");

                var unload = SceneManager.LoadSceneAsync(BootstrapSceneSetup.LobbyPath, LoadSceneMode.Single);
                await Until(() => unload.isDone && hud == null, "게임 Scene 언로드 시 HUD 제거");
                Check(AllHud().Length == 0, "로비 복귀 시 HUD 잔류 없음");
                Check(error == null, "오류·예외 없음: " + error);
                SessionState.SetBool(Key + "Passed", true);
                string result = $"[UI-325-INTEGRATION] PASS {_checks} checks. 실제 Bootstrap/Lobby/Game Scene, 오프라인 연결 및 주입 데이터 검사. 네트워크 경기/5인 QA와 구분.";
                Debug.Log(result);
                string directory = Path.GetFullPath("../docs/ui_ux/S325_review/integration");
                Directory.CreateDirectory(directory);
                File.WriteAllText(Path.Combine(directory, "checks.txt"), result);
            }
            catch (Exception exception) { Debug.LogError("[UI-325-INTEGRATION] FAIL " + exception); }
            finally
            {
                Application.logMessageReceived -= log;
                EditorApplication.ExitPlaymode();
            }
        }

        private static MatchPhaseHud[] AllHud() => UnityEngine.Object.FindObjectsByType<MatchPhaseHud>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        private static async Task Until(Func<bool> ready, string name)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 45;
            while (!ready())
            {
                if (Time.realtimeSinceStartupAsDouble > deadline) throw new TimeoutException(name);
                await Task.Yield();
            }
            Check(true, name);
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            _checks++;
            Debug.Log("[UI-325-INTEGRATION] CHECK " + message);
        }
    }
}
