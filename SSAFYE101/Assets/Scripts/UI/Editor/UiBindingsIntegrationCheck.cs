using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using GetOut.Core;
using GetOut.Interaction;
using GetOut.Network;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace GetOut.UI.Editor
{
    /// <summary>Bootstrap Play 후 네 제품 연결과 공통 HUD를 함께 검사한다. 공급값은 오프라인 fixture이다.</summary>
    [InitializeOnLoad]
    public static class UiBindingsIntegrationCheck
    {
        private const string Key = "GetOut.UI397.Bindings.";
        private static readonly string Output = Path.GetFullPath("../docs/ui_ux/S397_bindings_review/composite");
        private static readonly StringBuilder Report = new();
        private static int _checks, _captures;
        private sealed class TimerSource : IMatchHudSource
        {
            public MatchPhaseSnapshot CurrentSnapshot { get; private set; }
            public event Action<MatchPhase> PhaseChanged;
            public void Set(MatchPhase phase) { CurrentSnapshot = new(phase, true, 120); PhaseChanged?.Invoke(phase); }
        }
        private sealed class MenuContext : IInGameMenuRuntimeContext
        {
            public bool Ready => true;
            public int SceneHandle { get; set; }
            public string ContextId => "offline-bindings";
            public string LeavePolicy => "host";
            public void RequestLeave() => throw new InvalidOperationException("오프라인 검사에서 실제 이탈 요청 금지");
        }
        static UiBindingsIntegrationCheck()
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
            if (!Application.isBatchMode || Application.isPlaying) throw new InvalidOperationException("전용 배치 Editor에서 실행하세요.");
            BootstrapSceneSetup.ValidateEntryScene();
            SessionState.SetString(Key + "Previous", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath, OpenSceneMode.Single);
            SessionState.SetBool(Key + "Active", true); SessionState.SetBool(Key + "Pass", false);
            EditorApplication.EnterPlaymode();
        }
        private static void Check(bool condition, string name)
        { if (!condition) throw new InvalidOperationException(name); _checks++; Report.AppendLine("PASS | " + name); }
        private static async Task Frames() { for (int i = 0; i < 8; i++) await Task.Yield(); }
        private static async Task Until(Func<bool> condition)
        {
            double end = Time.realtimeSinceStartupAsDouble + 60;
            while (!condition()) { if (Time.realtimeSinceStartupAsDouble > end) throw new TimeoutException(); await Task.Yield(); }
        }
        private static RectTransform Part(Component root, string name) => root.GetComponentsInChildren<RectTransform>(true).Single(t => t.name == name);
        private static T Child<T>(GameObject root, string name) where T : Component
        { var go = new GameObject(name); go.transform.SetParent(root.transform, false); return go.AddComponent<T>(); }

        private static async void Run()
        {
            Directory.CreateDirectory(Output); Report.Clear(); _checks = _captures = 0;
            Report.AppendLine("실제 Bootstrap Play→Lobby→오프라인 Game Main. 공개 Feed와 준비 조건 주입. Host 승인·복제·실제 Player 카메라 검증 아님.");
            string error = null; int scene = -1, sequence = 0; GameObject root = null;
            var owner = new object(); InputAction action = null; bool wasEnabled = false; Keyboard keyboard = null;
            Application.LogCallback log = (message, stack, type) => { if (type is LogType.Error or LogType.Exception or LogType.Assert) error ??= message; };
            Application.logMessageReceived += log;
            try
            {
                await Until(() => SceneManager.GetActiveScene().path == BootstrapSceneSetup.LobbyPath && UiLanguage.IsReady);
                Check(true, "Bootstrap Play→Lobby 도달");
                var load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath); await Until(() => load.isDone);
                scene = SceneManager.GetActiveScene().handle;
                Check(UnityEngine.Object.FindObjectsByType<InteractionPromptInstaller>(FindObjectsSortMode.None).Length == 1, "S359 Installer 1개");
                Check(UnityEngine.Object.FindObjectsByType<HomeownerTrapLoadoutInstaller>(FindObjectsSortMode.None).Length == 1, "S362 Installer 1개");
                var objectiveProducts = UnityEngine.Object.FindObjectsByType<EscapeObjectiveRuntime>(FindObjectsSortMode.None);
                var thiefProducts = UnityEngine.Object.FindObjectsByType<ThiefEquipmentRuntime>(FindObjectsSortMode.None);
                Check(objectiveProducts.Length == 1 && thiefProducts.Length == 1, "S368/S371 제품 자동 설치 각 1개");
                Check(!objectiveProducts[0].CurrentSnapshot.Visible && !thiefProducts[0].CurrentSnapshot.Visible, "실제 경기 미준비 제품은 숨김");
                objectiveProducts[0].enabled = false; thiefProducts[0].enabled = false;
                root = new GameObject("OfflineBindingsFixture");
                action = Resources.Load<InputActionReference>("UI/InteractionInput").action;
                wasEnabled = action.enabled;
                if (Keyboard.current == null) keyboard = InputSystem.AddDevice<Keyboard>();
                action.Enable(); // 오프라인 fixture에서만 입력을 소유한다.
                LocalAvatarCamera.SetReady(scene, true);
                var prompt = Child<InteractionPromptRuntime>(root, "Prompt"); prompt.Initialize(scene); prompt.SetPresentationAllowed(true); prompt.View.ReduceMotion = true;
                var trap = Child<HomeownerTrapLoadoutRuntime>(root, "Trap"); trap.Initialize(scene); trap.SetPresentationAllowed(true);
                bool thiefAllowed = false;
                var thief = Child<ThiefEquipmentRuntime>(root, "Thief"); thief.Initialize(() => thiefAllowed && !InputFocus.IsUiFocused(scene));
                var phase = MatchPhase.Intrusion; var role = FinalRole.Homeowner; string match = "fixture:0";
                var objective = Child<EscapeObjectiveRuntime>(root, "Objective");
                objective.Initialize(() => new EscapeObjectiveMatchState(match, new MatchPhaseSnapshot(phase, true, 120), role, true, !InputFocus.IsUiFocused(scene)));
                var timer = Child<MatchPhaseHud>(root, "Timer"); var timerSource = new TimerSource(); timer.Bind(timerSource); timerSource.Set(phase);
                var combat = Child<CombatHealthRuntime>(root, "Combat"); combat.Initialize(scene); combat.SetPresentationAllowed(true);
                var menu = Child<InGameMenuRuntime>(root, "Menu"); menu.Initialize(new MenuContext { SceneHandle = scene }); menu.SendMessage("OnApplicationFocus", true);
                await Until(() => menu.IsReady);
                var gun = new EquipmentSlotView(true, EquipmentKind.TranquilizerGun, 3971, true, true, 4, 6);
                var scissors = new EquipmentSlotView(true, EquipmentKind.Scissors, 3972, false, false, 0, 0);
                WeaponLoadoutFeed.Publish(scene, new WeaponLoadout(true, HandSlot.BasicWeapon, gun, scissors), owner);
                LocalPlayerHealth.Publish(scene, owner, 70, 100);
                TrapLoadoutFeed.Publish(scene, new TrapLoadout(true, new[] { new TrapLoadoutEntry(TrapKind.Lego, 3), new TrapLoadoutEntry(TrapKind.Banana, 4) }, TrapKind.Lego, 7, 24));
                AimStateFeed.Publish(scene, new AimState(true, true, false, default, default, 2, 0, Vector3.zero, InteractableKind.Door, 3973));
                await Frames();
                Canvas[] canvases = { combat.View.HudCanvas, timer.HudCanvas, prompt.View.HudCanvas, trap.View.HudCanvas, thief.View.HudCanvas, objective.View.HudCanvas, menu.View.HudCanvas, menu.SettingsView.HudCanvas };
                var capture = typeof(CombatVisibilityCheck).GetMethod("Capture", BindingFlags.NonPublic | BindingFlags.Static);
                async Task Save(string name, int width)
                {
                    await (Task)capture.Invoke(null, new object[] { canvases, Camera.main, width, 1080, Path.Combine(Output, name + "-" + width + ".png") });
                    _captures++; Report.AppendLine("CAPTURE | " + name + "-" + width);
                }
                void Result(TrapWorkOutcome outcome)
                {
                    TrapWorkFeed.Publish(scene, new TrapWork(true, TrapWorkKind.None, TrapKind.None, 0, 0, 0, default));
                    TrapWorkFeed.Raise(scene, new TrapWorkResult(++sequence, TrapWorkKind.Retrieving, TrapKind.Lego, 501, outcome, HoldDenyReason.TrapSlotFull, HoldCancelReason.InputReleased));
                }
                await Save("warmup", 1920);
                foreach (bool ko in new[] { true, false })
                foreach (int width in new[] { 1920, 1440 })
                {
                    UiLanguage.SetKorean(ko); string prefix = ko ? "ko" : "en";
                    thiefAllowed = false; role = FinalRole.Homeowner; trap.SetPresentationAllowed(true);
                    match = prefix + width; phase = MatchPhase.Intrusion; timerSource.Set(phase); objective.Refresh();
                    await Frames();
                    foreach (var outcome in new[] { TrapWorkOutcome.Canceled, TrapWorkOutcome.Denied })
                    {
                        Result(outcome); await Frames();
                        Check(Part(trap.View, "TrapMicroFeedback").gameObject.activeInHierarchy && HudFeedbackLayout.HasCentralFeedback(scene), "함정 결과 중앙 점유 " + outcome);
                        Check(prompt.CurrentSnapshot.State == InteractionPromptState.Available && !Part(prompt.View, "InteractionPrompt").gameObject.activeInHierarchy,
                            "유효한 일반 대상은 유지하고 표시만 대기 " + outcome);
                        Check(string.IsNullOrEmpty(prompt.View.AccessibleText), "가려진 Prompt 접근성 문구 비움");
                        await Save(prefix + "-" + outcome, width);
                    }
                    Result(TrapWorkOutcome.Completed); phase = MatchPhase.Escape; timerSource.Set(phase); objective.Refresh();
                    await Until(() => objective.View.NoticeVisible && objective.View.NoticeAge >= .3); await Frames();
                    var notice = Part(trap.View, "TrapNotice"); var banner = Part(objective.View, "EscapeNotice");
                    Check(notice.gameObject.activeInHierarchy && banner.gameObject.activeInHierarchy, "완료/탈출 공지를 모두 표시");
                    Check(notice.anchoredPosition.y <= banner.anchoredPosition.y - banner.rect.height - 11.9f, "상단 공지 간격12·겹침 없음");
                    Check(Part(prompt.View, "InteractionPrompt").gameObject.activeInHierarchy && !string.IsNullOrEmpty(prompt.View.AccessibleText), "중앙 영역 해제 후 최신 일반 안내 복원");
                    await Save(prefix + "-notices", width);
                    await Until(() => !notice.gameObject.activeInHierarchy && !objective.View.NoticeVisible);
                    Check(!HudFeedbackLayout.HasCentralFeedback(scene) && HudFeedbackLayout.TrapNoticeTop(scene) == -150, "기존 시간 만료·배치 반납");
                    trap.SetPresentationAllowed(false); thiefAllowed = true; role = FinalRole.Thief; objective.Refresh(); await Frames();
                    Check(thief.CurrentSnapshot.Visible && !trap.CurrentSnapshot.Visible, "도둑 장비/집주인 HUD 역할 분리");
                    await Save(prefix + "-thief", width);
                }
                menu.RouteBack(); await Until(() => menu.View.PanelAlpha == 1); await Frames();
                Check(InputFocus.IsUiFocused(scene) && !thief.CurrentSnapshot.Visible && !objective.CurrentSnapshot.Visible && prompt.CurrentSnapshot.State == InteractionPromptState.Hidden, "메뉴 점유 중 각 연결 숨김");
                await Save("en-menu", 1920);
                menu.RouteBack(); await Until(() => menu.View.PanelAlpha == 0); await Frames();
                Check(thief.CurrentSnapshot.Visible && objective.CurrentSnapshot.Visible && !InputFocus.IsUiFocused(scene), "메뉴 닫기 후 표시 복원");
                trap.SetPresentationAllowed(true); Result(TrapWorkOutcome.Canceled); await Frames();
                trap.enabled = false; await Frames();
                Check(!HudFeedbackLayout.HasCentralFeedback(scene), "함정 Runtime 비활성 점유 해제");
                trap.enabled = true; await Frames();
                Check(!HudFeedbackLayout.HasCentralFeedback(scene), "재활성 이전 결과 재생 없음");
                var extra = new object(); HudFeedbackLayout.SetCentralFeedback(scene, extra, true); HudFeedbackLayout.SetTopNotice(scene, extra, -250);
                load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.LobbyPath); await Until(() => load.isDone); await Frames();
                Check(root == null && !HudFeedbackLayout.HasCentralFeedback(scene) && HudFeedbackLayout.TrapNoticeTop(scene) == -150, "씬 종료 시 남은 표시 소유권 정리");
                Check(error == null, "실행 오류 없음: " + error);
                Report.AppendLine($"PASS {_checks} checks, {_captures} captures. 오프라인 합성 검사, 실제 다중 참가자 미검증.");
                File.WriteAllText(Path.Combine(Output, "checks.txt"), Report.ToString());
                SessionState.SetBool(Key + "Pass", true);
            }
            catch (Exception exception) { Debug.LogError(exception); File.WriteAllText(Path.Combine(Output, "failure.txt"), Report + "\n" + exception); }
            finally
            {
                if (root != null) UnityEngine.Object.DestroyImmediate(root);
                LocalPlayerHealth.Clear(scene, owner); WeaponLoadoutFeed.Clear(scene, owner);
                TrapWorkFeed.Clear(scene); TrapLoadoutFeed.Clear(scene); AimStateFeed.Clear(scene); LocalAvatarCamera.SetReady(scene, false);
                if (action != null && !wasEnabled) action.Disable();
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                Application.logMessageReceived -= log; EditorApplication.ExitPlaymode();
            }
        }
    }
}
