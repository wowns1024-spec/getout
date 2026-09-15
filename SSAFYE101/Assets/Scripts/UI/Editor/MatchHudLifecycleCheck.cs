using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using GetOut.Network;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.UI.Editor
{
    /// <summary>제품 Scene에서 HUD의 반복 생성·구독·정리를 검사한다. 경기 데이터는 주입한다.</summary>
    [InitializeOnLoad]
    public static class MatchHudLifecycleCheck
    {
        private const string Key = "GetOut.UI325.Lifecycle.";
        private static int _checks;
        private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        private sealed class Source : IMatchHudSource
        {
            private Action<MatchPhase> _changed;
            public int Listeners => _changed?.GetInvocationList().Length ?? 0;
            public MatchPhaseSnapshot CurrentSnapshot { get; private set; } = MatchPhaseSnapshot.NotReady;
            public event Action<MatchPhase> PhaseChanged { add => _changed += value; remove => _changed -= value; }
            public void Publish(MatchPhase phase, bool clock, float seconds)
            {
                CurrentSnapshot = new MatchPhaseSnapshot(phase, clock, seconds);
                _changed?.Invoke(phase);
            }
            public Action<MatchPhase> CapturePendingEvent() => _changed;
            public void DropClockWithoutEvent() => CurrentSnapshot = MatchPhaseSnapshot.NotReady;
        }

        static MatchHudLifecycleCheck()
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
                await Until(() => SceneManager.GetActiveScene().path == BootstrapSceneSetup.LobbyPath, "Bootstrap 로비 진입");
                var services = NetworkServices.Instance;
                int baseline = NetworkListeners(services);
                var binding = Resources.Load<MatchHudSceneBinding>(MatchHudSceneBinding.ResourcePath);
                Check(binding != null && binding.Prefab != null, "제품 Prefab 연결");

                for (int round = 1; round <= 3; round++)
                {
                    await Load(MatchHudIntegrationSetup.GameScenePath);
                    var hud = AllHud().Single();
                    Check(NetworkServices.Instance == services, $"{round}회 같은 Bootstrap 서비스 유지");
                    Check(NetworkListeners(services) == baseline + 1, $"{round}회 실제 서비스 구독 하나");
                    AssertEmpty(hud, $"{round}회 새 게임 미준비");
                    Reinstall();
                    Check(AllHud().Length == 1 && hud.GetComponentsInChildren<Canvas>(true).Length == 1, "초기화 중복 호출 시 HUD/Canvas 하나");

                    var first = new Source();
                    first.Publish(MatchPhase.Intrusion, true, 125);
                    hud.Bind(first);
                    Check(NetworkListeners(services) == baseline && first.Listeners == 1, "명시 공급자로 교체 시 실제 서비스 구독 해제");
                    await Label(hud, true, "본게임");
                    Check(TimeText(hud).text == "02:05", "늦게 연결해도 현재 시간 즉시 표시");
                    first.Publish(MatchPhase.Ended, true, 125);
                    AssertEmpty(hud, "조기 종료 시 이전 숫자와 국면 모두 제거");
                    first.Publish(MatchPhase.Preparation, false, 0);
                    AssertEmpty(hud, "동일 공급자의 다음 경기 미준비");
                    first.Publish(MatchPhase.Preparation, true, 58.1f);
                    await Label(hud, false, "PREPARATION");
                    Check(TimeText(hud).text == "00:59", "다음 경기의 새 시간 표시");

                    hud.enabled = false;
                    Check(first.Listeners == 0, "컴포넌트 비활성 구독 해제");
                    AssertEmpty(hud, "컴포넌트 비활성 표시 제거");
                    UiLanguage.SetKorean(true);
                    first.Publish(MatchPhase.Escape, true, 23);
                    hud.enabled = true;
                    await Label(hud, true, "본게임");
                    Check(first.Listeners == 1 && TimeText(hud).text == "00:23", "재활성은 현재 언어·시간·구독 하나");

                    Action<MatchPhase> late = first.CapturePendingEvent();
                    var second = new Source();
                    hud.Bind(second);
                    Check(first.Listeners == 0 && second.Listeners == 1, "공급자 교체 시 구독 이동");
                    AssertEmpty(hud, "공급자 교체 시 이전 값 제거");
                    first.Publish(MatchPhase.Intrusion, true, 999);
                    late?.Invoke(MatchPhase.Intrusion);
                    AssertEmpty(hud, "이전 공급자의 늦은 이벤트가 값을 되살리지 않음");
                    second.Publish(MatchPhase.Intrusion, true, 71);
                    await Label(hud, false, "MATCH");
                    Check(TimeText(hud).text == "01:11", "교체된 공급자의 시간 표시");
                    // Network의 백엔드 해제는 국면 이벤트 없이 현재값만 미준비가 될 수 있다.
                    second.DropClockWithoutEvent();
                    await Until(() => TimeText(hud).text == string.Empty, "이벤트 없는 시계 소실도 주기 조회로 감지");
                    AssertEmpty(hud, "이벤트 없는 연결 해제의 이전 값 제거");
                    second.Publish(MatchPhase.Intrusion, true, 70);
                    await Label(hud, false, "MATCH");
                    hud.gameObject.SetActive(false);
                    Check(second.Listeners == 0, "루트 비활성 구독 해제");
                    Reinstall();
                    Check(AllHud().Length == 1, "비활성 HUD를 중복 생성하지 않음");
                    hud.gameObject.SetActive(true);
                    Check(second.Listeners == 1, "루트 재활성 구독 하나");

                    // 실제 Fusion이 하는 루트 이동·씬 병합의 Unity 수명주기를 오프라인으로 재현한다.
                    if (round == 2)
                    {
                        var game = hud.gameObject.scene;
                        var roots = game.GetRootGameObjects();
                        var owner = new GameObject("OfflineRunnerSceneRoot");
                        SceneManager.MoveGameObjectToScene(owner, game);
                        foreach (var root in roots) root.transform.SetParent(owner.transform, true);
                        var merged = SceneManager.CreateScene("OfflineRunnerScene");
                        SceneManager.MergeScenes(game, merged);
                        Check(hud.gameObject.scene == merged && hud.transform.parent == owner.transform, "씬 병합 뒤 HUD 소유 루트 유지");
                    }

                    await Load(BootstrapSceneSetup.LobbyPath);
                    Check(hud == null && AllHud().Length == 0, "로비 복귀 시 이전 HUD 제거");
                    Check(first.Listeners == 0 && second.Listeners == 0 && NetworkListeners(services) == baseline, "로비 복귀 시 이전 구독 없음");
                    late?.Invoke(MatchPhase.Intrusion);
                    UiLanguage.SetKorean(round % 2 == 0);
                    await Task.Yield();
                    Check(AllHud().Length == 0, "파괴 후 늦은 이벤트·언어 변경에도 HUD 잔류 없음");
                }

                // 자동 Network 연결 경로 자체의 파괴·교체도 검사한다. 실제 세션은 열지 않는다.
                await Load(MatchHudIntegrationSetup.GameScenePath);
                var automatic = AllHud().Single();
                Check(NetworkListeners(services) == baseline + 1, "자동 연결 구독 확인");
                UnityEngine.Object.Destroy(services.gameObject);
                await Until(() => services == null && NetworkServices.Instance == null, "실제 서비스 파괴");
                await Until(() => NetworkListeners(services) == baseline, "파괴된 서비스의 관리 이벤트 구독도 해제");
                AssertEmpty(automatic, "서비스 소실 시 타이머 숨김");
                var replacement = new GameObject("OfflineReplacementServices").AddComponent<NetworkServices>();
                await Until(() => NetworkListeners(replacement) == 1, "새 실제 서비스에 자동 재연결");
                AssertEmpty(automatic, "새 서비스 준비 전 이전 값 없음");
                UnityEngine.Object.Destroy(automatic.gameObject);
                await Until(() => automatic == null && NetworkListeners(replacement) == 0, "HUD 직접 파괴 시 실제 서비스 구독 해제");
                await Load(BootstrapSceneSetup.LobbyPath);
                Check(AllHud().Length == 0, "최종 로비에 HUD 없음");
                Check(error == null, "오류·예외 없음: " + error);
                SessionState.SetBool(Key + "Passed", true);
                string result = $"[UI-325-LIFECYCLE] PASS {_checks} checks. 3회 제품 씬 반복, 공급값 주입, 서비스 파괴·교체, 오프라인 씬 병합. 실제 네트워크 경기 검증은 별도.";
                Debug.Log(result);
                string directory = Path.GetFullPath("../docs/ui_ux/S325_review/lifecycle");
                Directory.CreateDirectory(directory);
                File.WriteAllText(Path.Combine(directory, "checks.txt"), result);
            }
            catch (Exception exception) { Debug.LogError("[UI-325-LIFECYCLE] FAIL " + exception); }
            finally
            {
                Application.logMessageReceived -= log;
                EditorApplication.ExitPlaymode();
            }
        }

        private static int NetworkListeners(NetworkServices services)
        {
            // Unity의 파괴 후에도 관리 객체 이벤트가 구독자를 들고 있는지 확인한다.
            if (ReferenceEquals(services, null)) return 0;
            return (typeof(NetworkServices).GetField("MatchPhaseChanged", Private)?.GetValue(services) as Delegate)?.GetInvocationList().Length ?? 0;
        }

        private static void Reinstall() => typeof(MatchHudSceneInstaller)
            .GetMethod("Initialize", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);

        private static MatchPhaseHud[] AllHud() => UnityEngine.Object.FindObjectsByType<MatchPhaseHud>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        private static TMP_Text TimeText(MatchPhaseHud hud) => hud.GetComponentsInChildren<TMP_Text>(true).Single(text => text.name == "Time");
        private static TMP_Text PhaseText(MatchPhaseHud hud) => hud.GetComponentsInChildren<TMP_Text>(true).Single(text => text.name == "Phase");

        private static void AssertEmpty(MatchPhaseHud hud, string name)
        {
            Check(!hud.HudCanvas.transform.Find("SafeArea/Timer").gameObject.activeSelf &&
                TimeText(hud).text == string.Empty && PhaseText(hud).text == string.Empty,
                $"{name}: time='{TimeText(hud).text}', phase='{PhaseText(hud).text}'");
        }

        private static async Task Label(MatchPhaseHud hud, bool korean, string expected)
        {
            UiLanguage.SetKorean(korean);
            await Until(() => PhaseText(hud).text == expected, "현재 언어 국면: " + expected);
        }

        private static async Task Load(string path)
        {
            var operation = SceneManager.LoadSceneAsync(path, LoadSceneMode.Single);
            await Until(() => operation.isDone, "제품 Scene 로드: " + Path.GetFileNameWithoutExtension(path));
        }

        private static async Task Until(Func<bool> ready, string name)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 30;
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
            Debug.Log("[UI-325-LIFECYCLE] CHECK " + message);
        }
    }
}
