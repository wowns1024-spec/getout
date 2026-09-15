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
using UnityEngine.UI;

namespace GetOut.UI.Editor
{
    /// <summary>기존 UI를 함께 실행하는 진단. 관전/휠 상태는 주입하며 발견한 연결 누락을 통과로 세지 않는다.</summary>
    [InitializeOnLoad]
    public static class CombatVisibilityCheck
    {
        private const string Key = "GetOut.UI346.Visibility.";
        private static int _checks, _captures;
        private static readonly StringBuilder Report = new();
        private sealed class MenuContext : IInGameMenuRuntimeContext
        {
            public bool Ready => true;
            public int SceneHandle { get; set; }
            public string ContextId => "offline-visibility";
            public string LeavePolicy => "host";
            public void RequestLeave() => throw new InvalidOperationException("진단에서 실제 이탈 금지");
        }
        private sealed class TrapSource : IHomeownerTrapHudSource
        {
            public HomeownerTrapHudSnapshot CurrentSnapshot { get; private set; }
            public event Action Changed;
            public void Set(HomeownerTrapHudSnapshot value) { CurrentSnapshot = value; Changed?.Invoke(); }
        }
        private sealed class SpectatorSource : ISpectatorHudSource
        {
            public SpectatorHudSnapshot CurrentSnapshot { get; private set; }
            public event Action Changed;
            public void Set(SpectatorHudSnapshot value) { CurrentSnapshot = value; Changed?.Invoke(); }
            public void RequestSwitch(SpectatorSwitchDirection direction) { }
        }
        static CombatVisibilityCheck()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (!SessionState.GetBool(Key + "Active", false)) return;
                if (state == PlayModeStateChange.EnteredPlayMode) Run();
                if (state != PlayModeStateChange.EnteredEditMode) return;
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString(Key + "Previous", ""));
                SessionState.SetBool(Key + "Active", false);
                EditorApplication.Exit(SessionState.GetBool(Key + "Done", false) ? 0 : 1);
            };
        }
        public static void RunBatch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("전용 배치 실행 필요");
            BootstrapSceneSetup.ValidateEntryScene();
            SessionState.SetString(Key + "Previous", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath, OpenSceneMode.Single);
            SessionState.SetBool(Key + "Active", true); SessionState.SetBool(Key + "Done", false);
            EditorApplication.EnterPlaymode();
        }
        private static void Check(bool value, string message)
        {
            if (!value) throw new InvalidOperationException(message);
            _checks++; Report.AppendLine("PASS | " + message);
        }
        private static GameObject Part(Component root, string name) => root.GetComponentsInChildren<Transform>(true).Single(x => x.name == name).gameObject;
        private static async Task Frames() { for (int i = 0; i < 5; i++) await Task.Yield(); }
        private static async Task Until(Func<bool> predicate)
        {
            double deadline = EditorApplication.timeSinceStartup + 45;
            while (!predicate()) { if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException(); await Task.Yield(); }
        }
        private static async void Run()
        {
            var owner = new object(); var wheelFocus = new object(); int scene = -1;
            GameObject root = null;
            string error = null;
            Application.LogCallback log = (message, stack, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error ??= message; };
            Application.logMessageReceived += log;
            string directory = Path.GetFullPath("../docs/ui_ux/S346_visibility_review"); Directory.CreateDirectory(directory);
            try
            {
                await Until(() => SceneManager.GetActiveScene().path == BootstrapSceneSetup.LobbyPath && UiLanguage.IsReady);
                var operation = SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath); await Until(() => operation.isDone);
                scene = SceneManager.GetActiveScene().handle;
                Check(UnityEngine.Object.FindObjectsByType<CombatHealthRuntime>(FindObjectsSortMode.None).Length == 0, "실제 경기 미준비 시 자동 HUD 없음");
                root = new GameObject("OfflineVisibilityFixture");
                var combat = new GameObject("Combat").AddComponent<CombatHealthRuntime>(); combat.transform.SetParent(root.transform);
                combat.Initialize(scene); combat.SetPresentationAllowed(true);
                var menu = new GameObject("Menu").AddComponent<InGameMenuRuntime>(); menu.transform.SetParent(root.transform);
                menu.Initialize(new MenuContext { SceneHandle = scene }); menu.SendMessage("OnApplicationFocus", true);
                var trap = new GameObject("Trap").AddComponent<HomeownerTrapHudView>(); trap.transform.SetParent(root.transform);
                var trapSource = new TrapSource(); trap.Bind(trapSource);
                var spectator = new GameObject("Spectator").AddComponent<SpectatorHudView>(); spectator.transform.SetParent(root.transform);
                var spectatorSource = new SpectatorSource(); spectator.Bind(spectatorSource);
                await Until(() => menu.IsReady);
                Canvas[] canvases = { combat.View.HudCanvas, trap.HudCanvas, spectator.HudCanvas, menu.View.HudCanvas, menu.SettingsView.HudCanvas };
                var gun = new EquipmentSlotView(true, EquipmentKind.TranquilizerGun, 9346, true, true, 4, 6);
                WeaponLoadoutFeed.Publish(scene, new WeaponLoadout(true, HandSlot.BasicWeapon, gun, default));
                AimStateFeed.Publish(scene, new AimState(true, true, true, EquipmentKind.TranquilizerGun, AimWeaponTarget.Valid, 2, 9, Vector3.zero));
                Report.AppendLine("오프라인 실제 맵 + 제품 Runtime/View. 체력/무기/조준/관전/휠 값과 앱 포커스 주입. 네트워크/물리 입력 검증 아님.");
                foreach (bool ko in new[] { true, false })
                {
                    UiLanguage.SetKorean(ko); combat.SetPresentationAllowed(true); LocalPlayerHealth.Publish(scene, owner, 70, 100); await Frames();
                    Check(combat.CurrentSnapshot.Visible && Part(combat.View, "Crosshair").activeSelf, "기본 체력·조준점 표시 " + ko);
                    await Save("normal");
                    float scale = Time.timeScale;
                    menu.RouteBack(); await Until(() => menu.View.PanelAlpha == 1);
                    Check(menu.View.IsOpen && InputFocus.IsUiFocused(scene), "실제 메뉴 라우터·포커스 획득 " + ko);
                    LocalPlayerHealth.Publish(scene, owner, 42, 100); await Frames();
                    Check(combat.CurrentSnapshot.Visible && combat.CurrentSnapshot.Health == 42 && Part(combat.View, "HealthNumber").GetComponent<TMP_Text>().text == "42 / 100", "메뉴 중 좌하단 체력 유지·최신값 갱신 " + ko);
                    Check(Time.timeScale == scale, "메뉴가 Time Scale을 멈추지 않음 " + ko); await Save("menu-updated");
                    menu.View.RequestSettings(); await Until(() => menu.SettingsView.IsOpen && !menu.SettingsView.IsTransitioning);
                    Check(menu.SettingsView.IsOpen && InputFocus.IsUiFocused(scene), "설정 진입·포커스 유지 " + ko); await Save("settings");
                    menu.RouteBack(); await Until(() => !menu.SettingsView.IsOpen); Check(menu.View.IsOpen, "Esc 설정→메뉴 " + ko);
                    await Frames(); menu.RouteBack(); await Until(() => menu.View.PanelAlpha == 0); Check(!menu.View.IsOpen && !InputFocus.IsUiFocused(scene), "Esc 메뉴 닫기·포커스 반환 " + ko);
                    Check(combat.CurrentSnapshot.Health == 42, "메뉴 닫기 후 최신 체력 " + ko);
                    var stateMethod = typeof(HomeownerTrapHudCheck).GetMethod("State", BindingFlags.NonPublic | BindingFlags.Static);
                    trapSource.Set((HomeownerTrapHudSnapshot)stateMethod.Invoke(null, new object[] { "wheel", ko }));
                    // S362 입력 연결 대신 계약을 재현한다. 실제 G 키 입력은 실행하지 않는다.
                    InputFocus.Acquire(scene, wheelFocus); await Frames();
                    menu.RouteBack(); Check(!menu.View.IsOpen && InputFocus.IsUiFocused(scene), "휠 소유 포커스가 있으면 메뉴 진입 거절 " + ko);
                    Check(trap.SuppressCrosshair && Mathf.Approximately(trap.NonessentialHudAlpha, .45f), "휠이 조준점 숨김·45% 계약 제공 " + ko);
                    Report.AppendLine("GAP | wheel | Crosshair active=" + Part(combat.View, "Crosshair").activeInHierarchy + ", combat panel alpha=" + EffectiveAlpha(Part(combat.View, "CombatStatus")) + "; expected hidden / .45 before wheel dim");
                    await Save("wheel-gap");
                    trapSource.Set(null); InputFocus.Release(scene, wheelFocus); await Frames();
                    var spec = new SpectatorHudSnapshot { Active = true, RailVisible = true, InputEnabled = false, Availability = SpectatorTargetAvailability.Ready, ContextId = "fixture", TargetId = "target-2", Nickname = "QA Target", WatchingLabel = ko ? "관전 중" : "Watching", PreviousLabel = ko ? "이전" : "Previous", NextLabel = ko ? "다음" : "Next", ReduceMotion = true };
                    spectatorSource.Set(spec); await Frames();
                    Report.AppendLine("GAP | spectator | observer combat visible=" + combat.CurrentSnapshot.Visible + "; expected owner HUD hidden after confirmed observer state. No real observer adapter.");
                    await Save("spectator-gap");
                    spec.Availability = SpectatorTargetAvailability.NoTargets; spec.TargetId = ""; spectatorSource.Set(spec); await Frames();
                    Check(Part(spectator, "SpectatorNickname").GetComponent<TMP_Text>().text == "", "관전 대상 없음은 이전 닉네임 제거 " + ko); await Save("no-target-gap");
                    combat.SetPresentationAllowed(false); await Frames();
                    Check(!combat.CurrentSnapshot.Visible && !Part(combat.View, "Crosshair").activeInHierarchy, "명시적 개인 표시 종료 게이트는 HUD 전체 숨김 " + ko); await Save("explicit-hidden");
                    spectatorSource.Set(default); combat.SetPresentationAllowed(true); await Frames();
                    Check(combat.CurrentSnapshot.Visible && combat.CurrentSnapshot.Health == 42 && combat.CurrentSnapshot.Ammo == 4, "게이트 복원은 최신값·잔탄 보존 " + ko); await Save("restored");

                    async Task Save(string name)
                    {
                        foreach (int width in new[] { 1920, 1440 })
                        {
                            await Capture(canvases, Camera.main, width, 1080, Path.Combine(directory, $"{(ko ? "ko" : "en")}-{name}-{width}.png"));
                            _captures++;
                        }
                    }
                }
                Check(error == null, "실행 오류·예외 없음: " + error);
                Report.AppendLine($"DIAGNOSTIC COMPLETED: {_checks} checks, {_captures} captures. OPEN GAPS: wheel crosshair/alpha; observer/personal-result automatic gate. Integration NOT complete.");
                File.WriteAllText(Path.Combine(directory, "checks.txt"), Report.ToString());
                SessionState.SetBool(Key + "Done", true);
            }
            catch (Exception exception) { Debug.LogError(exception); File.WriteAllText(Path.Combine(directory, "failure.txt"), Report + "\n" + exception); }
            finally
            {
                InputFocus.Release(scene, wheelFocus); if (root != null) UnityEngine.Object.DestroyImmediate(root);
                LocalPlayerHealth.Clear(scene, owner); WeaponLoadoutFeed.Clear(scene); AimStateFeed.Clear(scene);
                Application.logMessageReceived -= log; EditorApplication.ExitPlaymode();
            }
        }
        private static float EffectiveAlpha(GameObject target)
        {
            float alpha = 1; foreach (var group in target.GetComponentsInParent<CanvasGroup>(true)) alpha *= group.alpha; return alpha;
        }
        private static async Task Capture(Canvas[] canvases, Camera camera, int width, int height, string path)
        {
            var modes = canvases.Select(c => c.renderMode).ToArray(); var cameras = canvases.Select(c => c.worldCamera).ToArray();
            var planes = canvases.Select(c => c.planeDistance).ToArray();
            var transforms = canvases.SelectMany(c => c.GetComponentsInChildren<Transform>(true)).Distinct().ToArray();
            var layers = transforms.Select(t => t.gameObject.layer).ToArray();
            var previousTarget = camera.targetTexture; float previousAspect = camera.aspect; int previousMask = camera.cullingMask;
            var previousActive = RenderTexture.active;
            var target = RenderTexture.GetTemporary(width, height, 24); var map = RenderTexture.GetTemporary(width, height, 24);
            var overlayObject = new GameObject("OfflineCompositeCamera", typeof(Camera)); var overlay = overlayObject.GetComponent<Camera>();
            overlay.enabled = false; overlay.clearFlags = CameraClearFlags.SolidColor; overlay.cullingMask = 1 << 31; overlay.nearClipPlane = .1f;
            overlay.transform.SetPositionAndRotation(camera.transform.position, camera.transform.rotation);
            var backgroundObject = new GameObject("OfflineMap", typeof(RectTransform), typeof(RawImage)); backgroundObject.layer = 31;
            var background = backgroundObject.GetComponent<RawImage>(); background.texture = map; background.raycastTarget = false;
            background.rectTransform.SetParent(canvases.OrderBy(c => c.sortingOrder).First().transform, false);
            background.rectTransform.SetAsFirstSibling(); background.rectTransform.anchorMin = Vector2.zero; background.rectTransform.anchorMax = Vector2.one;
            background.rectTransform.offsetMin = background.rectTransform.offsetMax = Vector2.zero;
            Texture2D pixels = null;
            try
            {
                camera.targetTexture = map; camera.aspect = (float)width / height; camera.cullingMask &= ~(1 << 31);
                overlay.targetTexture = target; overlay.aspect = camera.aspect;
                foreach (var item in transforms) item.gameObject.layer = 31;
                foreach (var canvas in canvases)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = overlay; canvas.planeDistance = 1;
                    typeof(CanvasScaler).GetMethod("Handle", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(canvas.GetComponent<CanvasScaler>(), null);
                }
                await Frames(); Canvas.ForceUpdateCanvases();
                camera.Render(); overlay.Render(); RenderTexture.active = target;
                pixels = new Texture2D(width, height, TextureFormat.RGBA32, false); pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0); pixels.Apply();
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget; camera.aspect = previousAspect; camera.cullingMask = previousMask;
                for (int i = 0; i < canvases.Length; i++) { canvases[i].renderMode = modes[i]; canvases[i].worldCamera = cameras[i]; canvases[i].planeDistance = planes[i]; }
                for (int i = 0; i < transforms.Length; i++) if (transforms[i] != null) transforms[i].gameObject.layer = layers[i];
                RenderTexture.active = previousActive; overlay.targetTexture = null; background.texture = null; backgroundObject.SetActive(false);
                UnityEngine.Object.Destroy(backgroundObject); UnityEngine.Object.Destroy(overlayObject); if (pixels != null) UnityEngine.Object.Destroy(pixels);
                RenderTexture.ReleaseTemporary(target); RenderTexture.ReleaseTemporary(map);
            }
        }
    }
}
