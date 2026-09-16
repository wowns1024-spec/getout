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
using UnityEngine.SceneManagement;

namespace GetOut.UI.Editor
{
    /// <summary>기존 휠과 전투 Runtime의 표시 연결 검사. 장비/휠 값은 주입하며 실제 G·네트워크 검증은 아니다.</summary>
    [InitializeOnLoad]
    public static class TrapWheelPresentationCheck
    {
        private const string Key = "GetOut.UI362.Overlay.";
        private static int _checks, _captures;
        private static readonly StringBuilder Report = new();
        private sealed class TrapSource : IHomeownerTrapHudSource
        {
            public HomeownerTrapHudSnapshot CurrentSnapshot { get; private set; }
            public event Action Changed;
            public void Set(HomeownerTrapHudSnapshot value) { CurrentSnapshot = value; Changed?.Invoke(); }
        }
        private sealed class MenuContext : IInGameMenuRuntimeContext
        {
            public bool Ready => true;
            public int SceneHandle { get; set; }
            public string ContextId => "offline-overlay";
            public string LeavePolicy => "host";
            public void RequestLeave() => throw new InvalidOperationException("실제 이탈 실행 금지");
        }
        static TrapWheelPresentationCheck()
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
            if (!Application.isBatchMode) throw new InvalidOperationException("전용 배치 필요");
            BootstrapSceneSetup.ValidateEntryScene();
            SessionState.SetString(Key + "Previous", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath, OpenSceneMode.Single);
            SessionState.SetBool(Key + "Active", true); SessionState.SetBool(Key + "Pass", false); EditorApplication.EnterPlaymode();
        }
        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            _checks++; Report.AppendLine("PASS | " + message);
        }
        private static GameObject Part(Component root, string name) => root.GetComponentsInChildren<Transform>(true).Single(x => x.name == name).gameObject;
        private static float Alpha(CombatHudView view) => Part(view, "CombatStatus").GetComponent<CanvasGroup>().alpha;
        private static bool Crosshair(CombatHudView view) => Part(view, "Crosshair").activeInHierarchy;
        private static string Text(CombatHudView view, string name) => Part(view, name).GetComponent<TMP_Text>().text;
        private static async Task Frames() { for (int i = 0; i < 5; i++) await Task.Yield(); }
        private static async Task Until(Func<bool> ready)
        {
            double deadline = EditorApplication.timeSinceStartup + 45;
            while (!ready()) { if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException(); await Task.Yield(); }
        }
        private static HomeownerTrapHudSnapshot State(string name, bool ko = true) => (HomeownerTrapHudSnapshot)typeof(HomeownerTrapHudCheck)
            .GetMethod("State", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { name, ko });

        private static async void Run()
        {
            int scene = -1, foreign = -9362; var owner = new object(); var other = new object(); GameObject root = null;
            string error = null;
            Application.LogCallback log = (message, stack, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error ??= message; };
            Application.logMessageReceived += log;
            string directory = Path.GetFullPath("../docs/ui_ux/S362_overlay_review"); Directory.CreateDirectory(directory);
            try
            {
                await Until(() => SceneManager.GetActiveScene().path == BootstrapSceneSetup.LobbyPath && UiLanguage.IsReady);
                var operation = SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath); await Until(() => operation.isDone);
                scene = SceneManager.GetActiveScene().handle;
                root = new GameObject("OfflineWheelPresentationFixture");
                var combat = new GameObject("Combat").AddComponent<CombatHealthRuntime>(); combat.transform.SetParent(root.transform);
                combat.Initialize(scene); combat.SetPresentationAllowed(true);
                var trap = new GameObject("Trap").AddComponent<HomeownerTrapHudView>(); trap.transform.SetParent(root.transform);
                var source = new TrapSource(); trap.Bind(source);
                var menu = new GameObject("Menu").AddComponent<InGameMenuRuntime>(); menu.transform.SetParent(root.transform);
                menu.Initialize(new MenuContext { SceneHandle = scene }); menu.SendMessage("OnApplicationFocus", true); await Until(() => menu.IsReady);
                var canvases = new[] { combat.View.HudCanvas, trap.HudCanvas, menu.View.HudCanvas, menu.SettingsView.HudCanvas };
                var capture = typeof(CombatVisibilityCheck).GetMethod("Capture", BindingFlags.NonPublic | BindingFlags.Static);
                Report.AppendLine("Bootstrap Play→오프라인 Game Main, 제품 Runtime/View. 체력·장비·조준·휠 상태와 메뉴 문맥 주입. 실제 G/네트워크 판정 검증 아님.");
                foreach (bool ko in new[] { true, false })
                {
                    string language = ko ? "ko" : "en";
                    UiLanguage.SetKorean(ko); LocalPlayerHealth.Publish(scene, owner, 70, 100); Equipment(4, AimWeaponTarget.Valid); source.Set(State("idle", ko)); await Frames();
                    Check(Crosshair(combat.View) && Alpha(combat.View) == 1, "기본 조준점·밝기 " + language); await Save("closed");
                    source.Set(State("wheel", ko));
                    Check(!Crosshair(combat.View) && Mathf.Approximately(Alpha(combat.View), .45f), "휠 Changed 즉시 조준점 숨김·45% " + language);
                    Check(!InputFocus.IsUiFocused(scene), "표시 연결이 입력 소유권을 임의 획득하지 않음 " + language); await Save("open");
                    LocalPlayerHealth.Publish(scene, owner, 42, 100); Equipment(0, AimWeaponTarget.Ineffective); await Frames();
                    Check(!Crosshair(combat.View) && Text(combat.View, "HealthNumber") == "42 / 100" && Text(combat.View, "WeaponStatus") == "0 / 6", "휠 중 체력·잔탄·조준 갱신 보존 " + language); await Save("updated");
                    source.Set(State("idle", ko));
                    Check(Crosshair(combat.View) && Alpha(combat.View) == 1 && combat.CurrentSnapshot.Crosshair == CombatHudCrosshairState.Blocked && combat.CurrentSnapshot.Ammo == 0, "닫힘 즉시 최신 조준·잔탄 복원 " + language); await Save("restored");
                    menu.RouteBack(); await Until(() => menu.View.PanelAlpha == 1);
                    Check(Alpha(combat.View) == 1 && combat.CurrentSnapshot.Health == 42 && InputFocus.IsUiFocused(scene), "메뉴는 휠 감쇠를 적용하지 않고 최신 HUD 유지 " + language); await Save("menu");
                    menu.RouteBack(); await Until(() => menu.View.PanelAlpha == 0);
                    Check(!InputFocus.IsUiFocused(scene), "메뉴 종료 입력 반환 " + language);
                    source.Set(State("wheel", ko)); combat.SetPresentationAllowed(false); source.Set(State("idle", ko));
                    Check(!Part(combat.View, "CombatStatus").activeInHierarchy && !Crosshair(combat.View), "휠 닫힘이 종료된 HUD를 되살리지 않음 " + language); await Save("personal-hidden");
                    combat.SetPresentationAllowed(true);
                    async Task Save(string name)
                    {
                        foreach (int width in new[] { 1920, 1728, 1440 })
                        {
                            await (Task)capture.Invoke(null, new object[] { canvases, Camera.main, width, 1080, Path.Combine(directory, language + "-" + name + "-" + width + ".png") });
                            _captures++;
                        }
                    }
                }

                source.Set(State("wheel")); trap.enabled = false;
                Check(Crosshair(combat.View) && Alpha(combat.View) == 1, "휠 비활성 즉시 복원");
                trap.enabled = true; Check(!Crosshair(combat.View) && Alpha(combat.View) == .45f, "휠 재활성 최신 상태");
                trap.Bind(null); Check(Crosshair(combat.View) && Alpha(combat.View) == 1, "휠 공급 해제 복원"); trap.Bind(source);
                combat.View.enabled = false; source.Set(State("idle")); source.Set(State("wheel")); combat.View.enabled = true;
                Check(!Crosshair(combat.View) && Alpha(combat.View) == .45f, "전투 View 재활성 중 열린 휠 현재값 읽기");
                var late = new GameObject("LateCombat").AddComponent<CombatHudView>(); late.transform.SetParent(root.transform);
                Check(Alpha(late) == .45f && !Crosshair(late), "늦게 생성된 HUD도 열린 휠 조회"); UnityEngine.Object.DestroyImmediate(late.gameObject);
                var second = new GameObject("SecondWheel").AddComponent<HomeownerTrapHudView>(); second.transform.SetParent(root.transform); second.Bind(source);
                trap.enabled = false; Check(!Crosshair(combat.View) && Alpha(combat.View) == .45f, "한 소유자 해제는 다른 휠 상태를 지우지 않음");
                UnityEngine.Object.DestroyImmediate(second.gameObject); Check(Crosshair(combat.View) && Alpha(combat.View) == 1, "마지막 휠 파괴 즉시 복원");
                trap.enabled = true; TrapWheelPresentation.SetOpen(scene, other, false);
                Check(!Crosshair(combat.View), "타 소유자의 해제 요청으로 휠 상태 제거 불가");
                source.Set(State("idle")); TrapWheelPresentation.SetOpen(foreign, other, true);
                Check(Crosshair(combat.View) && Alpha(combat.View) == 1, "다른 씬 휠은 본인 HUD에 영향 없음"); TrapWheelPresentation.SetOpen(foreign, other, false);
                foreach (string state in new[] { "hidden", "empty", "single" })
                {
                    source.Set(State("wheel")); source.Set(State(state));
                    Check(!TrapWheelPresentation.IsOpen(scene) && Alpha(combat.View) == 1 && Crosshair(combat.View), "숨김/빈 목록/단일 항목은 휠 조정 해제 " + state);
                }
                source.Set(State("wheel")); LocalPlayerHealth.Clear(scene, owner); source.Set(State("idle"));
                Check(!Part(combat.View, "CombatStatus").activeInHierarchy && !Crosshair(combat.View), "체력 Clear 뒤 닫힘도 잔상 없음");
                source.Set(State("wheel")); UnityEngine.Object.DestroyImmediate(root); root = null;
                Check(!TrapWheelPresentation.IsOpen(scene), "표시 객체 파괴 후 소유권 없음");
                var changed = (Delegate)typeof(TrapWheelPresentation).GetField("Changed", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
                Check(changed == null, "전투 View 파괴 후 표시 이벤트 구독 없음");
                // 씬 수명 방어도 확인한다. 실제 입력/권한 소유자가 아닌 Editor 표시 소유자다.
                TrapWheelPresentation.SetOpen(scene, other, true);
                operation = SceneManager.LoadSceneAsync(BootstrapSceneSetup.LobbyPath); await Until(() => operation.isDone); await Frames();
                Check(!TrapWheelPresentation.IsOpen(scene), "씬 언로드가 남은 표시 소유권 제거");
                Check(!InputFocus.IsUiFocused(scene), "종료 후 입력 소유권 없음");
                Check(error == null, "실행 오류·예외 없음: " + error);
                Report.AppendLine($"PASS {_checks} checks, {_captures} captures. UI overlay connection only; physical G/data authority/multiplayer not tested.");
                File.WriteAllText(Path.Combine(directory, "checks.txt"), Report.ToString()); SessionState.SetBool(Key + "Pass", true);
            }
            catch (Exception exception) { Debug.LogError(exception); File.WriteAllText(Path.Combine(directory, "failure.txt"), Report + "\n" + exception); }
            finally
            {
                if (root != null) UnityEngine.Object.DestroyImmediate(root);
                TrapWheelPresentation.SetOpen(scene, other, false); TrapWheelPresentation.SetOpen(foreign, other, false);
                LocalPlayerHealth.Clear(scene, owner); WeaponLoadoutFeed.Clear(scene); AimStateFeed.Clear(scene);
                Application.logMessageReceived -= log; EditorApplication.ExitPlaymode();
            }
            void Equipment(int ammo, AimWeaponTarget target)
            {
                var gun = new EquipmentSlotView(true, EquipmentKind.TranquilizerGun, 9362, true, true, ammo, 6);
                WeaponLoadoutFeed.Publish(scene, new WeaponLoadout(true, HandSlot.BasicWeapon, gun, default));
                AimStateFeed.Publish(scene, new AimState(true, true, true, EquipmentKind.TranquilizerGun, target, 2, 9, Vector3.zero));
            }
        }
    }
}
