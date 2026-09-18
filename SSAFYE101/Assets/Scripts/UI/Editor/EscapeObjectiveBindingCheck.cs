using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using GetOut.Network;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;

namespace GetOut.UI.Editor
{
    /// <summary>실제 Bootstrap Play와 공개 경기값 형태의 오프라인 주입 검사. 네트워크 검증과 구분한다.</summary>
    [InitializeOnLoad]
    public static class EscapeObjectiveBindingCheck
    {
        private const string Key = "GetOut.UI371.Check.";
        private static int _checks, _captures;
        private static readonly string Output = Path.GetFullPath("../docs/ui_ux/S371_review");

        static EscapeObjectiveBindingCheck()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (!SessionState.GetBool(Key + "Active", false)) return;
                if (state == PlayModeStateChange.EnteredPlayMode) Run();
                if (state != PlayModeStateChange.EnteredEditMode) return;
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString(Key + "Previous", ""));
                SessionState.SetBool(Key + "Active", false);
                EditorApplication.Exit(SessionState.GetBool(Key + "Pass", false) ? 0 : 1);
            };
        }

        public static void RunBatch()
        {
            if (!Application.isBatchMode || Application.isPlaying) throw new InvalidOperationException("전용 Editor 배치에서 실행하세요.");
            EscapeObjectiveLocalizationSetup.Prepare();
            BootstrapSceneSetup.ValidateEntryScene();
            SessionState.SetString(Key + "Previous", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath, OpenSceneMode.Single);
            SessionState.SetBool(Key + "Active", true);
            SessionState.SetBool(Key + "Pass", false);
            EditorApplication.EnterPlaymode();
        }

        private static EscapeObjectiveMatchState State(MatchPhase phase, string id = "fixture:1",
            FinalRole role = FinalRole.Homeowner, bool allowed = true, float seconds = 60) =>
            new(id, new MatchPhaseSnapshot(phase, true, seconds), role, true, allowed);

        private static void BindingChecks()
        {
            var binding = new EscapeObjectiveBinding();
            binding.Observe(default, true);
            Check(!binding.Visible && !binding.RequestNotice, "미수신 숨김");
            binding.Observe(State(MatchPhase.Intrusion, seconds: float.NaN), true);
            Check(!binding.Visible, "S325가 표시할 수 없는 시계값은 목표도 숨김");
            binding.Observe(State(MatchPhase.Intrusion, seconds: 0), true);
            Check(binding.Visible && !binding.RequestNotice && binding.NoticeId != "escape", "시간 0으로 탈출을 추정하지 않음");
            binding.Observe(State(MatchPhase.Escape, seconds: 240), true);
            Check(binding.RequestNotice && binding.ObjectiveKey == "homeowner-escape", "실제 Escape만 전환·집주인 목표");
            Check(binding.PreviousObjectiveKey == "homeowner-intrusion", "공지 동안 이전 목표 보존");
            binding.Observe(State(MatchPhase.Escape), true);
            Check(!binding.RequestNotice, "중복 상태 무시");
            binding.Observe(State(MatchPhase.Intrusion), true);
            binding.Observe(State(MatchPhase.Escape), true);
            Check(!binding.RequestNotice, "같은 경기의 국면 재통지 중복 차단");
            binding.Observe(State(MatchPhase.Preparation, "fixture:2"), true);
            binding.Observe(State(MatchPhase.Escape, "fixture:2"), true);
            Check(binding.RequestNotice, "다음 경기의 새 전환 허용");
            binding.Observe(State(MatchPhase.Escape, "fixture:3"), true);
            Check(!binding.RequestNotice && binding.Visible, "늦은 연결은 현재 목표만");
            binding.Observe(default, true);
            binding.Observe(State(MatchPhase.Escape, "fixture:3"), true);
            Check(!binding.RequestNotice, "서비스 미준비 후 같은 경기 복원");
            binding.Observe(State(MatchPhase.Intrusion, "fixture:4"), true);
            binding.Observe(State(MatchPhase.Escape, "fixture:4", allowed: false), true);
            binding.Observe(State(MatchPhase.Escape, "fixture:4"), true);
            Check(!binding.RequestNotice, "메뉴 중 지나간 공지 지연 재생 없음");
            binding.Observe(State(MatchPhase.Intrusion, "fixture:5"), true);
            binding.Suspend();
            binding.Observe(State(MatchPhase.Escape, "fixture:5"), true);
            Check(!binding.RequestNotice, "비활성 중 놓친 공지 재생 없음");
            binding.Observe(State(MatchPhase.Intrusion, "fixture:6"), false);
            binding.Observe(State(MatchPhase.Escape, "fixture:6"), true);
            Check(!binding.RequestNotice, "언어 초기화 전 공지 재생 없음");
            binding.Observe(State(MatchPhase.Escape, "fixture:6", FinalRole.Thief), true);
            Check(binding.ObjectiveKey == "awaiting-objective", "도둑 돈보따리 미수신을 빈손으로 추정하지 않음");
            binding.Observe(State(MatchPhase.Escape, role: FinalRole.Unassigned), true);
            Check(!binding.Visible, "미확정 역할 숨김");
            binding.Observe(State(MatchPhase.Ended), true);
            Check(!binding.Visible && !binding.RequestNotice, "종료 우선");
            foreach (var phase in new[] { MatchPhase.Preparation, MatchPhase.Intrusion, MatchPhase.Escape, MatchPhase.Ended })
            {
                var state = State(phase, "clock:" + phase);
                binding.Observe(state, true);
                var timer = MatchHudState.FromSnapshot(state.Match);
                Check(timer.Visible == binding.Visible && timer.IsEscape == (phase == MatchPhase.Escape), "S325와 같은 국면 스냅샷 " + phase);
            }
        }

        private static int Subscribers() => ((Delegate)typeof(UiLanguage).GetField("Changed", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null))?.GetInvocationList().Length ?? 0;
        private static string Label(EscapeObjectiveHudView view, string name) => view.GetComponentsInChildren<TMP_Text>(true).Single(t => t.name == name).text;
        private static void Check(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException(name);
            _checks++;
        }
        private static async Task Until(Func<bool> predicate, string name)
        {
            double end = Time.realtimeSinceStartupAsDouble + 60;
            while (!predicate())
            {
                if (Time.realtimeSinceStartupAsDouble >= end) throw new TimeoutException(name);
                await Task.Yield();
            }
            Check(true, name);
        }

        private static async void Run()
        {
            _checks = _captures = 0;
            string error = null;
            Application.LogCallback log = (message, stack, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error ??= message; };
            Application.logMessageReceived += log;
            try
            {
                Directory.CreateDirectory(Output);
                BindingChecks();
                var ko = Resources.Load<StringTable>("UI/EscapeObjectiveKo");
                var en = Resources.Load<StringTable>("UI/EscapeObjectiveEn");
                Check(ko != null && en != null && ko.Count == 7 && en.Count == 7, "ko/en 테이블 7키");
                foreach (var entry in ko.Values) Check(!string.IsNullOrWhiteSpace(en.GetEntry(entry.KeyId)?.LocalizedValue), "대응 영어 번역 " + entry.KeyId);
                await Until(() => SceneManager.GetActiveScene().path == BootstrapSceneSetup.LobbyPath, "Bootstrap Play → Lobby");
                Check(UnityEngine.Object.FindObjectsByType<EscapeObjectiveRuntime>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 0, "로비에 목표 HUD를 설치하지 않음");
                var load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath, LoadSceneMode.Single);
                await Until(() => load.isDone, "기존 Game Main 오프라인 로드");
                await Until(() => UiLanguage.IsReady, "실제 Localization 초기화");
                var products = UnityEngine.Object.FindObjectsByType<EscapeObjectiveRuntime>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                Check(products.Length == 1 && !products[0].CurrentSnapshot.Visible, "제품 설치 1개·네트워크 미준비 숨김");
                products[0].enabled = false;

                var state = State(MatchPhase.Intrusion);
                int baseline = Subscribers();
                var runtime = new GameObject("OfflineEscapeBindingFixture").AddComponent<EscapeObjectiveRuntime>();
                runtime.Initialize(() => state);
                Check(Subscribers() == baseline + 1, "언어 이벤트 단일 구독");
                runtime.Refresh();
                await Task.Yield();
                Check(runtime.CurrentSnapshot.Visible && !runtime.View.NoticeVisible, "준비된 기본 목표");
                state = State(MatchPhase.Escape);
                runtime.Refresh();
                await Until(() => runtime.View.NoticeVisible && runtime.View.NoticeAge >= .3, "확정 Escape 배너 재생");
                Check(!runtime.CurrentSnapshot.RequestEscapeNotice, "새 소비자에게 과거 요청을 남기지 않음");
                double age = runtime.View.NoticeAge;
                UiLanguage.SetKorean(false); runtime.Refresh();
                await Task.Yield();
                Check(Label(runtime.View, "EscapeNoticeTitle") == "ESCAPE ROUTES ACTIVE" && runtime.View.NoticeAge >= age, "언어 변경·배너 재시작 없음");
                Check(runtime.View.ObjectiveBlend == 0, "배너 유지 중 이전 목표");
                runtime.enabled = false;
                Check(Subscribers() == baseline && !runtime.CurrentSnapshot.Visible, "비활성 언어 구독 해제·즉시 숨김");
                runtime.enabled = true; runtime.Refresh(); await Task.Yield();
                Check(Subscribers() == baseline + 1 && !runtime.View.NoticeVisible && runtime.View.AccessibleText.Contains("Stop the Money Bag"), "재활성 최신 목표만 복원");
                UnityEngine.Object.Destroy(runtime.View); await Task.Yield(); await Task.Yield(); runtime.Refresh();
                await Task.Yield();
                Check(runtime.View != null && !runtime.View.NoticeVisible, "View 재생성 후 과거 공지 없음");

                var report = new StringBuilder("S371 실제 Bootstrap Play → Lobby → 오프라인 Game Main. 제품 Runtime에 공개값 형태를 주입. 실제 Host/Client 경기·Player 시점·전체 HUD 조합 검증 아님.\n");
                var capture = typeof(EscapeObjectiveHudCheck).GetMethod("Capture", BindingFlags.NonPublic | BindingFlags.Static);
                var camera = Camera.main;
                Check(camera != null, "맵 카메라 존재");
                // 새 Library의 첫 렌더/폰트 준비 시간이 짧은 공지 애니메이션을 소진하지 않게 정적 화면부터 그린다.
                await (Task)capture.Invoke(null, new object[] { runtime.View, camera, 1920, 1080,
                    Path.Combine(Output, "en-homeowner-warmup.png"), runtime.CurrentSnapshot });
                _captures++; report.AppendLine("en-homeowner-warmup.png");
                foreach (bool korean in new[] { true, false })
                foreach (int width in new[] { 1920, 1440 })
                foreach (string name in new[] { "notice", "homeowner", "thief-unknown" })
                {
                    string id = "capture:" + korean + width + name;
                    UiLanguage.SetKorean(korean);
                    state = State(MatchPhase.Intrusion, id); runtime.Refresh(); await Task.Yield();
                    state = State(MatchPhase.Escape, id, name == "thief-unknown" ? FinalRole.Thief : FinalRole.Homeowner);
                    runtime.Refresh();
                    await Task.Yield(); await Task.Yield();
                    if (name == "notice") await Until(() => runtime.View.NoticeVisible && runtime.View.NoticeAge >= .3, "공지 캡처 유지 구간");
                    else await Until(() => !runtime.View.NoticeVisible && runtime.View.ObjectiveBlend == 1, "목표 전환 완료");
                    var expected = runtime.CurrentSnapshot;
                    expected.RequestEscapeNotice = name == "notice";
                    string file = $"{(korean ? "ko" : "en")}-{name}-{width}.png";
                    await (Task)capture.Invoke(null, new object[] { runtime.View, camera, width, 1080, Path.Combine(Output, file), expected });
                    report.AppendLine(file); _captures++;
                }
                state = State(MatchPhase.Ended); runtime.Refresh();
                Check(!runtime.CurrentSnapshot.Visible && runtime.View.AccessibleText == "", "경기 종료 즉시 숨김");
                UnityEngine.Object.Destroy(runtime.gameObject); await Task.Yield(); await Task.Yield();
                Check(Subscribers() == baseline, "파괴 시 정적 이벤트 해제");
                load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.LobbyPath, LoadSceneMode.Single);
                await Until(() => load.isDone, "로비 복귀");
                Check(UnityEngine.Object.FindObjectsByType<EscapeObjectiveRuntime>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 0, "씬 종료 제품 표시 수명 정리");
                Check(error == null, "실행 오류 없음: " + error);
                string result = $"[UI-371] PASS {_checks} checks, {_captures} captures. 오프라인 연결 검사, 네트워크 미검증.";
                report.AppendLine(result); File.WriteAllText(Path.Combine(Output, "checks.txt"), report.ToString()); Debug.Log(result);
                SessionState.SetBool(Key + "Pass", true);
            }
            catch (Exception exception) { Debug.LogError("[UI-371] FAIL " + exception); }
            finally { Application.logMessageReceived -= log; EditorApplication.ExitPlaymode(); }
        }
    }
}
