using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using GetOut.Core;
using GetOut.Interaction;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;

namespace GetOut.UI.Editor
{
    /// <summary>S401의 실제 공개 피드에 합성 값을 게시하는 연결·수명·화면 검사. 네트워크 검증과 구분한다.</summary>
    [InitializeOnLoad]
    public static class TrapWorkBindingCheck
    {
        private const string Key = "GetOut.UI362.WorkCheck.";
        private static readonly StringBuilder Report = new();
        private static int _checks, _captures;
        private static readonly string[][] Copy = {
            new[] {"work-placing", "설치 중", "Placing"}, new[] {"work-retrieving", "회수 중", "Recovering"},
            new[] {"work-cancel-input", "눌러 취소", "Press to cancel"}, new[] {"work-release-cancel", "놓으면 취소", "Release to cancel"},
            new[] {"work-placed", "함정 설치 완료", "Trap placed"}, new[] {"work-retrieved", "함정 회수 완료", "Trap recovered"},
            new[] {"work-canceled", "중단됨", "Interrupted"}, new[] {"work-reset", "진행 초기화", "Progress reset"},
            new[] {"work-place-blocked", "설치 불가", "Cannot place"}, new[] {"work-retrieve-blocked", "회수 불가", "Cannot recover"},
            new[] {"work-retrieve", "함정 회수", "Recover trap"}, new[] {"work-hold", "길게 눌러 회수", "Hold to recover"},
            new[] {"work-place", "설치 가능", "Can place"}, new[] {"work-click", "눌러 설치", "Press to place"},
            new[] {"work-full", "함정 슬롯이 가득 찼습니다", "Trap inventory is full"},
            new[] {"work-too-far", "더 가까이 다가가세요", "Move closer"}, new[] {"work-no-sight", "시야가 가려져 있습니다", "Line of sight blocked"},
            new[] {"work-empty", "보유 함정이 없습니다", "No traps owned"}, new[] {"work-trap-close", "다른 함정과 너무 가깝습니다", "Too close to another trap"},
            new[] {"work-player-close", "플레이어와 너무 가깝습니다", "Too close to a player"}, new[] {"work-obstructed", "감지 범위가 막혀 있습니다", "Detection area obstructed"},
            new[] {"work-limit", "설치 한도에 도달했습니다", "Placement limit reached"}, new[] {"work-bag", "돈보따리를 내려놓으세요", "Put down the money bag"},
            new[] {"work-busy", "이미 진행 중입니다", "Already in progress"}, new[] {"work-surface", "다른 위치를 조준하세요", "Aim at another surface"},
            new[] {"work-unavailable", "지금은 사용할 수 없습니다", "Unavailable right now"},
            new[] {"work-arming", "작동 준비", "Arming"}, new[] {"work-seconds", "{0}초", "{0}s"}
        };
        static TrapWorkBindingCheck()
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
        public static void Prepare()
        {
            TrapLoadoutBindingCheck.Prepare();
            foreach (string locale in new[] { "Ko", "En" })
            {
                var table = AssetDatabase.LoadAssetAtPath<StringTable>("Assets/UI/Resources/UI/TrapLoadout" + locale + ".asset");
                foreach (var row in Copy) if (table.GetEntry(row[0]) == null) table.AddEntry(row[0], row[locale == "Ko" ? 1 : 2]);
                EditorUtility.SetDirty(table); EditorUtility.SetDirty(table.SharedData);
            }
            AssetDatabase.SaveAssets();
        }
        public static void PrepareBatch() { Prepare(); HudLocalizationCheck.WarmEditor(); }
        public static void RunBatch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("전용 배치에서 실행하세요.");
            Prepare(); BootstrapSceneSetup.ValidateEntryScene();
            SessionState.SetString(Key + "Previous", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath, OpenSceneMode.Single);
            SessionState.SetBool(Key + "Active", true); SessionState.SetBool(Key + "Pass", false); EditorApplication.EnterPlaymode();
        }
        private static void Check(bool condition, string text)
        { if (!condition) throw new InvalidOperationException(text); _checks++; Report.AppendLine("PASS | " + text); }
        private static async Task Until(Func<bool> condition)
        { double end = EditorApplication.timeSinceStartup + 60; while (!condition()) { if (EditorApplication.timeSinceStartup > end) throw new TimeoutException(); await Task.Yield(); } }
        private static async Task Frames() { for (int i = 0; i < 8; i++) await Task.Yield(); }
        private static TrapWorkResult Result(int seq, TrapWorkOutcome outcome, TrapWorkKind kind = TrapWorkKind.Placing) =>
            new(seq, kind, TrapKind.Lego, 501, outcome, HoldDenyReason.TrapSlotFull, HoldCancelReason.InputReleased);
        private static void Loadout(int scene, bool shown = true) => TrapLoadoutFeed.Publish(scene,
            new TrapLoadout(shown, new[] { new TrapLoadoutEntry(TrapKind.Lego, 3), new TrapLoadoutEntry(TrapKind.Banana, 4) }, TrapKind.Lego, 7, 24));
        private static void Clear(int scene)
        { TrapWorkFeed.Clear(scene); TrapLoadoutFeed.Clear(scene); AimStateFeed.Clear(scene); TrapPreviewFeed.Clear(scene); PlacedTrapsFeed.ClearScene(scene); }
        private static void LogicChecks()
        {
            const int scene = -362401;
            Clear(scene); Loadout(scene); double time = 0;
            var memory = new TrapWorkFeedbackMemory();
            var copy = Resources.Load<StringTable>("UI/TrapLoadoutKo");
            var presentation = new TrapWorkPresentation(scene, memory, () => time);
            HomeownerTrapHudSnapshot Read()
            { presentation.Refresh(true); var s = new HomeownerTrapHudSnapshot(); presentation.Apply(s, copy, "E", "LMB", "RMB"); return s; }
            try
            {
                TrapWorkFeed.Publish(scene, new TrapWork(true, TrapWorkKind.Placing, TrapKind.Lego, 0, 2, 2, default));
                var s = Read(); Check(s.State == HomeownerTrapHudState.Placing && s.Progress01 == 1, "100%만으로 완료하지 않음");
                TrapWorkFeed.Publish(scene, new TrapWork(true, TrapWorkKind.None, TrapKind.None, 0, 0, 0, default));
                TrapWorkFeed.Raise(scene + 1, Result(1, TrapWorkOutcome.Completed));
                Check(Read().State == HomeownerTrapHudState.Idle, "다른 씬 결과 무시");
                TrapWorkFeed.Raise(scene, Result(1, TrapWorkOutcome.Completed));
                Check(Read().State == HomeownerTrapHudState.PlacementComplete, "진행 프레임 없는 완료 이벤트 표시");
                time = 1; TrapWorkFeed.Raise(scene, Result(1, TrapWorkOutcome.Completed));
                s = Read(); Check(s.FeedbackDurationSeconds == 1 && memory.Sequence == 1, "중복 결과 시간 연장 없음");
                time = 3; Check(Read().State == HomeownerTrapHudState.Idle, "완료 알림 만료 뒤 동일 LastResult 재생 없음");
                TrapWorkFeed.Raise(scene, Result(2, TrapWorkOutcome.Canceled)); Check(Read().State == HomeownerTrapHudState.Cancelled, "취소는 완료와 분리");
                TrapWorkFeed.Raise(scene, Result(3, TrapWorkOutcome.Denied, TrapWorkKind.Retrieving));
                Check(Read().State == HomeownerTrapHudState.RecoveryBlocked, "회수 거부 분리");
                presentation.Dispose(); presentation.Dispose();
                TrapWorkFeed.Raise(scene, Result(4, TrapWorkOutcome.Completed)); Check(memory.Sequence == 3, "Dispose 정적 이벤트 구독 해제");
                presentation = new TrapWorkPresentation(scene, memory, () => time);
                Check(Read().State == HomeownerTrapHudState.PlacementComplete && memory.Sequence == 4, "재활성 중 놓친 최신 결과 1회");
                presentation.Dispose(); presentation = new TrapWorkPresentation(scene, memory, () => time);
                Check(Read().State == HomeownerTrapHudState.Idle, "재활성 시 이미 본 결과 재생 없음");
                Loadout(scene, false); TrapWorkFeed.Raise(scene, Result(5, TrapWorkOutcome.Completed));
                Check(Read().State == HomeownerTrapHudState.Idle, "비집주인 결과 비노출");
                Loadout(scene); TrapWorkFeed.Clear(scene); Read();
                TrapWorkFeed.Publish(scene, new TrapWork(true, TrapWorkKind.None, TrapKind.None, 0, 0, 0, default)); Read();
                TrapWorkFeed.Raise(scene, Result(1, TrapWorkOutcome.Completed));
                Check(Read().State == HomeownerTrapHudState.PlacementComplete, "공급 수명 종료 뒤 새 Sequence 1 수신");
            }
            finally { presentation.Dispose(); Clear(scene); TrapWorkFeed.Clear(scene + 1); }
        }
        private static async void Run()
        {
            string directory = Environment.GetEnvironmentVariable("GETOUT_UI_WORK_REVIEW");
            if (string.IsNullOrEmpty(directory)) throw new InvalidOperationException("검증 출력 경로 필요");
            Directory.CreateDirectory(directory); Report.Clear(); _checks = _captures = 0;
            string error = null; int scene = 0; GameObject root = null;
            Application.LogCallback log = (message, stack, type) => { if (type is LogType.Error or LogType.Exception or LogType.Assert) error ??= message; };
            Application.logMessageReceived += log;
            try
            {
                await Until(() => SceneManager.GetActiveScene().path == BootstrapSceneSetup.LobbyPath && UiLanguage.IsReady);
                LogicChecks();
                var load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath); await Until(() => load.isDone);
                scene = SceneManager.GetActiveScene().handle; root = new GameObject("OfflineTrapWorkFixture");
                var runtime = root.AddComponent<HomeownerTrapLoadoutRuntime>(); runtime.Initialize(scene); runtime.SetPresentationAllowed(true);
                var arming = root.AddComponent<TrapArmingView>(); arming.ReviewCamera = Camera.main; arming.SetPresentationAllowed(true);
                var capture = typeof(CombatVisibilityCheck).GetMethod("Capture", BindingFlags.NonPublic | BindingFlags.Static);
                int seq = 10;
                foreach (bool ko in new[] { true, false })
                {
                    UiLanguage.SetKorean(ko); Loadout(scene);
                    foreach (string state in new[] { "placing", "recovering", "placed", "recovered", "canceled", "denied", "recovery", "arming" })
                    {
                        Clear(scene); Loadout(scene); await Frames();
                        var kind = state == "recovering" ? TrapWorkKind.Retrieving : state == "placing" ? TrapWorkKind.Placing : TrapWorkKind.None;
                        TrapWorkFeed.Publish(scene, new TrapWork(true, kind, TrapKind.Lego, 501, .6f, 1, default)); await Frames();
                        if (state is "placed" or "recovered" or "canceled" or "denied")
                            TrapWorkFeed.Raise(scene, Result(++seq, state == "canceled" ? TrapWorkOutcome.Canceled : state == "denied" ? TrapWorkOutcome.Denied : TrapWorkOutcome.Completed,
                                state is "recovered" or "denied" ? TrapWorkKind.Retrieving : TrapWorkKind.Placing));
                        var camera = Camera.main;
                        Vector3 position = camera.transform.position + camera.transform.forward * 3 - camera.transform.up * .2f;
                        if (state is "recovery" or "arming")
                        {
                            PlacedTrapsFeed.Set(scene, new PlacedTrapView(501, TrapKind.Lego, position, Quaternion.identity,
                                state == "arming" ? PlacedTrapState.Arming : PlacedTrapState.Armed, .6f, 1, true));
                            if (state == "recovery") AimStateFeed.Publish(scene, new AimState(true, true, false, default, default, 3, 0, position, InteractableKind.PlacedTrap, 501));
                        }
                        await Frames();
                        Check(runtime.CurrentSnapshot.Visible && runtime.CurrentSnapshot.Items[0].Quantity == "3", "UI가 재고를 선차감/복귀하지 않음 " + state);
                        if (state == "arming")
                        {
                            Check(arming.VisibleCount == 1, "공개 준비 목록의 월드 표시");
                            var material = (Material)typeof(TrapArmingView).GetField("_bracketMaterial", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(arming);
                            var label = arming.GetComponentsInChildren<TMP_Text>().Single(t => t.name == "ArmingText");
                            string before = label.text;
                            float minimum = 1, maximum = 0;
                            double end = EditorApplication.timeSinceStartup + .6;
                            while (EditorApplication.timeSinceStartup < end)
                            {
                                float alpha = material.GetColor("_Color").a;
                                minimum = Mathf.Min(minimum, alpha); maximum = Mathf.Max(maximum, alpha);
                                await Task.Yield();
                            }
                            Check(maximum - minimum > .1f && minimum > 0, "준비 괄호 밝기 변화 중 완전 소실 없음");
                            Check(label.text == before && PlacedTrapsFeed.Get(scene)[0].ArmingRemainingSeconds == .6f,
                                "장식 애니메이션이 공급 시간·표시 문구를 진행시키지 않음");
                        }
                        foreach (var dimensions in new[] { new Vector2Int(1920,1080), new Vector2Int(1280,720), new Vector2Int(1440,1080) })
                        {
                            await (Task)capture.Invoke(null, new object[] { new[] { runtime.View.HudCanvas }, camera, dimensions.x, dimensions.y,
                            Path.Combine(directory, (ko ? "ko" : "en") + "-" + state + "-" + dimensions.x + ".png") }); _captures++;
                        }
                        if (state == "arming")
                        {
                            PlacedTrapsFeed.Set(scene, new PlacedTrapView(501, TrapKind.Lego, position, Quaternion.identity,
                                PlacedTrapState.Armed, 0, 1, true));
                            await Frames(); Check(arming.VisibleCount == 0, "공급 Armed 전환 시 준비 장식 제거");
                        }
                    }
                }
                PlacedTrapsFeed.ClearScene(scene); await Frames(); Check(arming.VisibleCount == 0, "제거/은닉된 함정 마커 정리");
                runtime.enabled = false; Check(runtime.CurrentSnapshot == null, "Runtime 비활성 소스 정리");
                runtime.enabled = true; await Frames(); Check(runtime.CurrentSnapshot.State == HomeownerTrapHudState.Idle, "Runtime 재활성 이전 알림 없음");
                Clear(scene); await Frames(); Check(!runtime.CurrentSnapshot.Visible, "피드 제거 후 HUD 숨김");
                load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.LobbyPath); await Until(() => load.isDone); await Frames();
                Check(runtime == null && arming == null, "로비 복귀 시 Runtime/준비 마커 파괴");
                Check(error == null, "실행 오류 0: " + error);
                Report.AppendLine($"PASS {_checks} checks, {_captures} captures. Bootstrap Play→오프라인 Game Main, S401 합성 피드. 실제 Host 승인·물리 설치/회수 미검증.");
                File.WriteAllText(Path.Combine(directory, "checks.txt"), Report.ToString()); SessionState.SetBool(Key + "Pass", true);
            }
            catch (Exception exception) { Debug.LogError(exception); File.WriteAllText(Path.Combine(directory, "failure.txt"), Report + "\n" + exception); }
            finally { if (root != null) UnityEngine.Object.DestroyImmediate(root); Clear(scene); Application.logMessageReceived -= log; EditorApplication.ExitPlaymode(); }
        }
    }
}
