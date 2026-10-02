using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using GetOut.Interaction;
using GetOut.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;

namespace GetOut.UI.Editor
{
    /// <summary>실제 S299 피드 소비와 제품 Runtime을 검사한다. 게시값 주입이므로 네트워크 검증은 아니다.</summary>
    [InitializeOnLoad]
    public static class TrapLoadoutBindingCheck
    {
        private const string Key = "GetOut.UI362.Binding.";
        private static readonly StringBuilder Report = new();
        private static int _checks, _captures;
        private sealed class MenuContext : IInGameMenuRuntimeContext
        {
            public bool Ready => true;
            public int SceneHandle { get; set; }
            public string ContextId => "S362-input-check";
            public string LeavePolicy => "host";
            public void RequestLeave() => throw new InvalidOperationException("입력 검사 중 이탈 요청 금지");
        }
        static TrapLoadoutBindingCheck()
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
            const string root = "Assets/UI/Resources/UI/";
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionReference>(root + "TrapWheelAction.asset") == null)
            {
                var actions = AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>("Assets/Prefab/InputSystem_Actions.inputactions");
                var reference = UnityEngine.InputSystem.InputActionReference.Create(actions.FindAction("Player/TrapWheel", true));
                AssetDatabase.CreateAsset(reference, root + "TrapWheelAction.asset");
            }
            var shared = AssetDatabase.LoadAssetAtPath<SharedTableData>(root + "TrapLoadoutShared.asset");
            if (shared == null)
            {
                shared = ScriptableObject.CreateInstance<SharedTableData>(); shared.TableCollectionName = "TrapLoadoutHud";
                AssetDatabase.CreateAsset(shared, root + "TrapLoadoutShared.asset");
            }
            string[] keys = { "homeowner", "empty", "not-selected", "unknown", "trap-Lego", "trap-Banana", "trap-Slime", "selection", "release", "cancel", "trap-Punch", "trap-Collapse", "trap-Flour", "trap-Bounce" };
            string[] korean = { "집주인", "보유 함정 없음", "함정 미선택", "알 수 없는 함정", "블록 함정", "바나나", "슬라임", "길게 눌러 선택", "놓아서 선택", "중앙 또는 Esc로 취소", "주먹 기계", "바닥 붕괴", "밀가루 포대", "바운스 패드" };
            string[] english = { "Homeowner", "No traps owned", "No trap selected", "Unknown trap", "Block trap", "Banana", "Slime", "Hold to select", "Release to select", "Center or Esc to cancel", "Punch machine", "Floor collapse", "Flour sack", "Bounce pad" };
            foreach (bool ko in new[] { true, false })
            {
                string path = root + (ko ? "TrapLoadoutKo.asset" : "TrapLoadoutEn.asset");
                var table = AssetDatabase.LoadAssetAtPath<StringTable>(path);
                if (table == null)
                {
                    table = ScriptableObject.CreateInstance<StringTable>(); table.SharedData = shared;
                    table.LocaleIdentifier = new LocaleIdentifier(ko ? "ko" : "en"); AssetDatabase.CreateAsset(table, path);
                }
                for (int i = 0; i < keys.Length; i++)
                    if (table.GetEntry(keys[i]) == null) table.AddEntry(keys[i], (ko ? korean : english)[i]);
                EditorUtility.SetDirty(table);
            }
            EditorUtility.SetDirty(shared); AssetDatabase.SaveAssets();
        }
        public static void PrepareAndWarm() { Prepare(); HudLocalizationCheck.WarmEditor(); }
        public static void RunBatch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("전용 배치가 필요합니다.");
            BootstrapSceneSetup.ValidateEntryScene();
            SessionState.SetString(Key + "Previous", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath, OpenSceneMode.Single);
            SessionState.SetBool(Key + "Active", true); SessionState.SetBool(Key + "Pass", false); EditorApplication.EnterPlaymode();
        }
        public static void RunInputBatch() { SessionState.SetBool(Key + "Input", true); RunBatch(); }
        public static void RunPreviewRegression()
        {
            SessionState.SetString(Key + "Output", "S362_preview_review/input-regression"); RunInputBatch();
        }
        private static void Check(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException(name);
            _checks++; Report.AppendLine("PASS | " + name);
        }
        private static async Task Until(Func<bool> condition)
        {
            double deadline = EditorApplication.timeSinceStartup + 50;
            while (!condition()) { if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException(); await Task.Yield(); }
        }
        private static async Task Frames() { for (int i = 0; i < 6; i++) await Task.Yield(); }
        private static GameObject Part(HomeownerTrapHudView view, string name) => view.GetComponentsInChildren<Transform>(true).Single(t => t.name == name).gameObject;
        private static string Text(HomeownerTrapHudView view, string name) => Part(view, name).GetComponent<TMP_Text>().text;
        private static async Task InputChecks(HomeownerTrapLoadoutRuntime runtime, int scene, string directory)
        {
            // 배치 Editor에는 전경 GameView가 없다. 제품 포커스 정책과 분리한 합성 장치 전용 설정이다.
            var originalSettings = InputSystem.settings;
            var originalFlags = originalSettings.hideFlags; originalSettings.hideFlags = HideFlags.DontSave;
            var inputFixture = UnityEngine.Object.Instantiate(originalSettings);
            inputFixture.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            inputFixture.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = inputFixture;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            int requests = 0, requestedScene = -1; TrapKind requestedKind = TrapKind.None;
            Action<int, TrapKind> requested = (s, kind) => { requests++; requestedScene = s; requestedKind = kind; };
            InteractionInputRequests.HoldTrapRequested += requested;
            var other = new object();
            var menuRoot = new GameObject("OfflineTrapMenuFixture");
            var menu = menuRoot.AddComponent<InGameMenuRuntime>(); menu.Initialize(new MenuContext { SceneHandle = scene });
            menu.SendMessage("OnApplicationFocus", true);
            var entries = new[] { new TrapLoadoutEntry(TrapKind.Lego, 8), new TrapLoadoutEntry(TrapKind.Banana, 5), new TrapLoadoutEntry(TrapKind.Slime, 15) };
            void Publish(TrapKind selected = TrapKind.Lego) => TrapLoadoutFeed.Publish(scene, new TrapLoadout(true, entries, selected, entries.Sum(e => e.Count), 28));
            async Task Keys(params UnityEngine.InputSystem.Key[] keys) { InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys)); InputSystem.Update(); await Frames(); }
            async Task Point(Vector2 point) { InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); InputSystem.Update(); await Frames(); }
            try
            {
                runtime.SendMessage("OnApplicationFocus", true); Publish(); await Frames();
                Check(runtime.CurrentSnapshot.SelectionBinding == "G", "기존 Player/TrapWheel G 바인딩 표시");
                InputFocus.Acquire(scene, other); await Keys(UnityEngine.InputSystem.Key.G);
                Check(!runtime.View.WheelVisible, "다른 모달 포커스 중 G 차단");
                await Keys(); InputFocus.Release(scene, other);
                await Keys(UnityEngine.InputSystem.Key.G); await Point(runtime.View.WheelScreenCenter);
                Check(runtime.View.WheelVisible && InputFocus.IsUiFocused(scene) && runtime.CurrentSnapshot.CandidateIndex == -1, "G 유지·휠 표시·중앙 후보 없음·입력 잠금: wheel=" + runtime.View.WheelVisible + ", focus=" + InputFocus.IsUiFocused(scene) + ", candidate=" + runtime.CurrentSnapshot.CandidateIndex + ", app=" + typeof(HomeownerTrapLoadoutRuntime).GetField("_focused", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(runtime) + ", pressed=" + keyboard.gKey.isPressed + ", visible=" + runtime.CurrentSnapshot.Visible);
                Check(runtime.CurrentSnapshot.SelectedIndex == 0 && requests == 0, "열기만으로 확정 선택·요청 변경 없음");
                Check(InputFocus.TryGetKind(scene, out var overlay) && overlay == InputFocusKind.Overlay, "제품 휠은 Overlay 등급 취득");
                InputFocus.Acquire(scene, other, InputFocusKind.Panel);
                Check(InputFocus.TryGetKind(scene, out var panel) && panel == InputFocusKind.Panel, "Panel이 Overlay보다 우선");
                InputFocus.Release(scene, other);
                Check(InputFocus.TryGetKind(scene, out overlay) && overlay == InputFocusKind.Overlay, "다른 요청자 Panel 해제 뒤 Overlay 복원");
                InputFocus.Acquire(scene, other);
                Check(InputFocus.TryGetKind(scene, out var modal) && modal == InputFocusKind.Modal, "Modal이 Overlay보다 우선");
                InputFocus.Release(scene, other);
                Check(InputFocus.TryGetKind(scene, out overlay) && overlay == InputFocusKind.Overlay, "Modal만 해제 뒤 Overlay 유지");
                await Keys(); Check(!runtime.View.WheelVisible && requests == 0 && !InputFocus.IsUiFocused(scene), "중앙 release 취소·포커스 해제");
                await Keys(UnityEngine.InputSystem.Key.G);
                var wheel = (RectTransform)Part(runtime.View, "Wheel").transform;
                var destination = RectTransformUtility.WorldToScreenPoint(runtime.View.HudCanvas.worldCamera, wheel.TransformPoint(new Vector3(220, 0)));
                await Point(destination);
                int candidate = runtime.CurrentSnapshot.CandidateIndex;
                Check(candidate >= 0 && candidate != runtime.CurrentSnapshot.SelectedIndex, "화면 좌표·Canvas 배율을 적용한 다른 조각 후보");
                var kind = (TrapKind)Enum.Parse(typeof(TrapKind), runtime.CurrentSnapshot.Items[candidate].Id);
                var capture = typeof(CombatVisibilityCheck).GetMethod("Capture", BindingFlags.NonPublic | BindingFlags.Static);
                foreach (bool ko in new[] { true, false })
                {
                    UiLanguage.SetKorean(ko); await Frames();
                    foreach (int width in new[] { 1920, 1440 })
                    {
                        await (Task)capture.Invoke(null, new object[] { new[] { runtime.View.HudCanvas }, Camera.main, width, 1080, Path.Combine(directory, (ko ? "ko" : "en") + "-wheel-" + width + ".png") });
                        _captures++;
                    }
                }
                await Point(destination); await Keys();
                Check(requests == 1 && requestedScene == scene && requestedKind == kind, "release는 동일 씬·정확한 종류 요청 1회");
                Check(runtime.CurrentSnapshot.SelectedIndex == 0 && runtime.CurrentSnapshot.Items[0].Quantity == "8", "Host 응답 전 선택·수량 예측 금지");
                await Frames(); Check(requests == 1, "release 후 요청 중복 없음");
                Publish(kind); await Frames(); Check(runtime.CurrentSnapshot.Items[runtime.CurrentSnapshot.SelectedIndex].Id == kind.ToString(), "Host 확정 피드 이후 선택 반영");
                await Keys(UnityEngine.InputSystem.Key.G); await Point(destination);
                InputFocus.Acquire(scene, other, InputFocusKind.Panel); await Keys();
                Check(!runtime.View.WheelVisible && requests == 1 && InputFocus.IsUiFocused(scene), "선택 중 Panel이 생기면 release 요청 차단·Panel 소유권 보존");
                InputFocus.Release(scene, other);
                await Keys(UnityEngine.InputSystem.Key.G); await Point(destination); await Keys(UnityEngine.InputSystem.Key.G, UnityEngine.InputSystem.Key.Escape);
                Check(!runtime.View.WheelVisible && !InputFocus.IsUiFocused(scene) && requests == 1, "Esc 취소·요청 없음");
                await Keys(); Check(requests == 1, "Esc 이후 G release는 요청하지 않음");
                Check(!menu.View.IsOpen, "휠 취소 Esc가 실제 제품 메뉴로 전파되지 않음");
                await Keys(UnityEngine.InputSystem.Key.Escape); Check(menu.View.IsOpen, "다음 Esc는 실제 제품 메뉴 열기");
                await Keys(); await Keys(UnityEngine.InputSystem.Key.G); Check(!runtime.View.WheelVisible, "제품 메뉴가 열린 상태 G 차단");
                await Keys(); await Keys(UnityEngine.InputSystem.Key.Escape); await Keys();
                await Until(() => menu.View.PanelAlpha == 0 && !InputFocus.IsUiFocused(scene));
                Check(!menu.View.IsOpen, "제품 메뉴 Esc 닫기·종료 모션 후 포커스 복원");
                await Keys(UnityEngine.InputSystem.Key.G); InputFocus.Acquire(scene, other); runtime.enabled = false;
                Check(InputFocus.IsUiFocused(scene) && !runtime.View.enabled && requests == 1, "비활성은 자기 포커스만 해제·요청 없음");
                InputFocus.Release(scene, other); await Keys(); runtime.enabled = true; await Frames();
                await Keys(UnityEngine.InputSystem.Key.G); runtime.SendMessage("OnApplicationFocus", false);
                Check(!runtime.View.WheelVisible && !InputFocus.IsUiFocused(scene), "앱 포커스 상실 취소");
                await Keys(); runtime.SendMessage("OnApplicationFocus", true); await Keys(UnityEngine.InputSystem.Key.G);
                entries = new[] { new TrapLoadoutEntry(TrapKind.Banana, 5), new TrapLoadoutEntry(TrapKind.Lego, 8), new TrapLoadoutEntry(TrapKind.Slime, 15) }; Publish(); await Frames();
                Check(!runtime.View.WheelVisible && requests == 1, "휠 표시 중 종류 순서 변경 시 안전 취소");
                await Keys(); await Keys(UnityEngine.InputSystem.Key.G); runtime.SetPresentationAllowed(false);
                Check(!runtime.View.WheelVisible && !InputFocus.IsUiFocused(scene) && requests == 1, "역할·경기 표시 게이트 종료 취소");
                await Keys(); runtime.SetPresentationAllowed(true);
                entries = new[] { new TrapLoadoutEntry(TrapKind.Lego, 8) }; Publish(); await Frames(); await Keys(UnityEngine.InputSystem.Key.G);
                Check(!runtime.View.WheelVisible, "1종은 휠 열기 차단");
                await Keys();
                entries = Array.Empty<TrapLoadoutEntry>(); Publish(); await Frames(); await Keys(UnityEngine.InputSystem.Key.G);
                Check(!runtime.View.WheelVisible, "0종은 휠 열기 차단");
                await Keys();
                entries = Enum.GetValues(typeof(TrapKind)).Cast<TrapKind>().Where(k => k != TrapKind.None)
                    .Select(k => new TrapLoadoutEntry(k, 4)).ToArray();
                Publish(); await Frames();
                int beforeSix = requests;
                for (int i = 0; i < entries.Length; i++)
                {
                    await Keys(UnityEngine.InputSystem.Key.G);
                    HomeownerTrapRadialLayout.GetAngles(entries.Length, 0, i, out float angle, out float span);
                    var localPoint = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * 220;
                    await Point(RectTransformUtility.WorldToScreenPoint(runtime.View.HudCanvas.worldCamera, wheel.TransformPoint(localPoint)));
                    Check(Mathf.Abs(span - 60) < .001f && runtime.CurrentSnapshot.CandidateIndex == i,
                        "6종 균등 조각 중심의 실제 입력 후보 " + entries[i].Kind);
                    if (i == 3)
                    {
                        foreach (bool ko in new[] { true, false })
                        {
                            UiLanguage.SetKorean(ko); await Frames();
                            foreach (var size in new[] { new Vector2Int(1920, 1080), new Vector2Int(1280, 720), new Vector2Int(1440, 1080) })
                            {
                                await (Task)capture.Invoke(null, new object[] { new[] { runtime.View.HudCanvas }, Camera.main, size.x, size.y,
                                    Path.Combine(directory, (ko ? "ko" : "en") + "-six-wheel-" + size.x + ".png") });
                                _captures++;
                                for (int slotIndex = 0; slotIndex < entries.Length; slotIndex++)
                                {
                                    var slotRoot = Part(runtime.View, "TrapSlot" + slotIndex).transform;
                                    foreach (var labelName in new[] { "Name", "Quantity" })
                                    {
                                        var label = Part(runtime.View, labelName + slotIndex).GetComponent<TMP_Text>();
                                        label.ForceMeshUpdate();
                                        bool inside = !label.isTextOverflowing;
                                        foreach (var character in label.textInfo.characterInfo.Take(label.textInfo.characterCount).Where(c => c.isVisible))
                                        foreach (var corner in new[] { character.bottomLeft, character.topLeft, character.topRight, character.bottomRight })
                                        {
                                            Vector2 local = slotRoot.InverseTransformPoint(label.transform.TransformPoint(corner));
                                            inside &= local.magnitude > 128 && local.magnitude < 288 && HomeownerTrapRadialLayout.HitTest(local, entries.Length, 0) == slotIndex;
                                        }
                                        Check(inside, "6종 글리프가 자기 조각 내부 유지 " + ko + "/" + size + "/" + labelName + slotIndex);
                                    }
                                }
                            }
                        }
                        await Point(RectTransformUtility.WorldToScreenPoint(runtime.View.HudCanvas.worldCamera, wheel.TransformPoint(localPoint)));
                    }
                    await Keys();
                    Check(requests == beforeSix + i + 1 && requestedKind == entries[i].Kind && requestedScene == scene,
                        "6종 release 공개 요청 정확히 1회 " + entries[i].Kind);
                    Check(runtime.CurrentSnapshot.SelectedIndex == 0 && runtime.CurrentSnapshot.Items.All(item => item.Quantity == "4"),
                        "6종 Host 승인 전 수량·선택 보존 " + entries[i].Kind);
                }
            }
            finally
            {
                runtime.SendMessage("OnApplicationFocus", false);
                InputFocus.Release(scene, other); InteractionInputRequests.HoldTrapRequested -= requested;
                InputSystem.RemoveDevice(keyboard); InputSystem.RemoveDevice(mouse);
                UnityEngine.Object.DestroyImmediate(menuRoot);
                InputSystem.settings = originalSettings; originalSettings.hideFlags = originalFlags;
                UnityEngine.Object.DestroyImmediate(inputFixture);
            }
        }
        private static void SourceChecks()
        {
            const int self = -7362, other = -7363;
            using var source = new HomeownerTrapLoadoutSource(self);
            source.SetCopy(Resources.Load<StringTable>("UI/TrapLoadoutKo")); source.SetPresentationAllowed(true);
            Check(!source.CurrentSnapshot.Visible, "미게시 피드 숨김");
            var entries = new[] { new TrapLoadoutEntry(TrapKind.Slime, 15), new TrapLoadoutEntry(TrapKind.Lego, 8) };
            var data = new TrapLoadout(true, entries, TrapKind.Lego, 23, 28, 3);
            try
            {
                TrapLoadoutFeed.Publish(other, data); source.Refresh(); Check(!source.CurrentSnapshot.Visible, "다른 씬 피드 비노출");
                TrapLoadoutFeed.Publish(self, data); source.Refresh();
                Check(source.CurrentSnapshot.Visible && source.CurrentSnapshot.Items[0].Id == "Slime" && source.CurrentSnapshot.SelectedIndex == 1, "공급 순서와 확정 선택 보존");
                Check(source.CurrentSnapshot.Items[0].Quantity == "15" && source.CurrentSnapshot.Items[1].Quantity == "8", "기본 지급량 4 초과·종류별 /28 오표기 방지");
                Check(source.CurrentSnapshot.Items.All(i => i.Icon != null && i.Availability == ""), "기존 승인 아이콘 재사용·설치 가능 추정 없음");
                Check(!source.CurrentSnapshot.ShowWheel && source.CurrentSnapshot.Progress01 == null, "휠·진행 가짜 상태 없음");
                // 케이블타이 수는 같은 피드에서 온다(Interaction 공급 2026-09-18). 0 은 「다 썼다」이고,
                // 「모른다」는 IsShown false 로 띠 전체가 숨는 쪽이다 — 아래 두 검사가 그 둘을 가른다.
                Check(source.CurrentSnapshot.CableTieQuantity == "3", "케이블타이 수량 공급값 그대로");
                TrapLoadoutFeed.Publish(self, new TrapLoadout(true, entries, TrapKind.Lego, 23, 28)); source.Refresh();
                Check(source.CurrentSnapshot.CableTieQuantity == "0", "다 쓴 0 은 빈칸이 아니라 0");
                TrapLoadoutFeed.Publish(self, data); source.Refresh();
                int events = 0; source.Changed += () => events++;
                source.Refresh(); source.Refresh(); Check(events == 0, "동일 피드 반복은 변경 이벤트 없음");
                entries[1] = new TrapLoadoutEntry(TrapKind.Lego, 7); source.Refresh();
                Check(events == 1 && source.CurrentSnapshot.Items[1].Quantity == "7", "동일 목록 인스턴스의 수량 갱신 감지");
                TrapLoadoutFeed.Publish(self, new TrapLoadout(true, entries, TrapKind.None, 22, 28)); source.Refresh();
                Check(source.CurrentSnapshot.SelectedIndex == -1 && source.CurrentSnapshot.EmptyLabel == "함정 미선택", "무기 들기 상태에서 첫 함정을 선택으로 위장하지 않음");
                source.SetCopy(Resources.Load<StringTable>("UI/TrapLoadoutEn"));
                Check(source.CurrentSnapshot.Items[1].Name == "Block trap" && source.CurrentSnapshot.EmptyLabel == "No trap selected", "영어 테이블 즉시 반영");
                source.SetPresentationAllowed(false); Check(!source.CurrentSnapshot.Visible && source.CurrentSnapshot.Items.Count == 0, "로컬 역할·경기 게이트 닫힘 시 정보 제거");
                source.SetPresentationAllowed(true); Check(source.CurrentSnapshot.Items[1].Quantity == "7", "게이트 재개 최신값 복원");
                TrapLoadoutFeed.Publish(self, new TrapLoadout(false, entries, TrapKind.Lego, 22, 28)); source.Refresh();
                Check(!source.CurrentSnapshot.Visible && source.CurrentSnapshot.Items.Count == 0, "IsShown false는 수량이 있어도 숨김");
                TrapLoadoutFeed.Publish(self, new TrapLoadout(true, Array.Empty<TrapLoadoutEntry>(), TrapKind.None, 0, 28)); source.Refresh();
                Check(source.CurrentSnapshot.Visible && source.CurrentSnapshot.EmptyLabel == "No traps owned", "자격 있음·재고 없음 구분");
                TrapLoadoutFeed.Clear(self); source.Refresh(); Check(!source.CurrentSnapshot.Visible, "피드 정리 후 잔상 없음");
                var six = Enum.GetValues(typeof(TrapKind)).Cast<TrapKind>().Where(k => k != TrapKind.None)
                    .Select(k => new TrapLoadoutEntry(k, 4)).ToArray();
                foreach (bool ko in new[] { true, false })
                {
                    source.SetCopy(Resources.Load<StringTable>(ko ? "UI/TrapLoadoutKo" : "UI/TrapLoadoutEn"));
                    foreach (var entry in six)
                    {
                        TrapLoadoutFeed.Publish(self, new TrapLoadout(true, six, entry.Kind, 24, 28)); source.Refresh();
                        var selectedItem = source.CurrentSnapshot.Items[source.CurrentSnapshot.SelectedIndex];
                        Check(selectedItem.Id == entry.Kind.ToString() && !string.IsNullOrEmpty(selectedItem.Name) &&
                            selectedItem.Name != (ko ? "알 수 없는 함정" : "Unknown trap"), "6종 한영 명칭·확정 선택 " + ko + "/" + entry.Kind);
                        Check(selectedItem.Icon != null, "6종 실제 아이콘 리소스 연결 " + entry.Kind);
                    }
                }
                TrapLoadoutFeed.Publish(self, data); source.Dispose(); source.Refresh();
                Check(!source.CurrentSnapshot.Visible && TrapLoadoutFeed.Get(self).IsShown, "소비자 Dispose는 게시자 피드를 지우지 않음");
            }
            finally { TrapLoadoutFeed.Clear(self); TrapLoadoutFeed.Clear(other); }
        }
        private static async void Run()
        {
            bool input = SessionState.GetBool(Key + "Input", false); SessionState.SetBool(Key + "Input", false);
            string output = SessionState.GetString(Key + "Output", ""); SessionState.SetString(Key + "Output", "");
            string directory = Path.GetFullPath(Environment.GetEnvironmentVariable("GETOUT_UI_INPUT_REVIEW") ?? "../docs/ui_ux/" + (string.IsNullOrEmpty(output) ? (input ? "S362_input_review" : "S362_loadout_review") : output)); Directory.CreateDirectory(directory);
            string error = null; GameObject root = null; int scene = -1;
            Application.LogCallback log = (message, stack, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error ??= message; };
            Application.logMessageReceived += log;
            try
            {
                await Until(() => SceneManager.GetActiveScene().path == BootstrapSceneSetup.LobbyPath && UiLanguage.IsReady);
                SourceChecks();
                var load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath); await Until(() => load.isDone);
                scene = SceneManager.GetActiveScene().handle;
                Check(!HomeownerTrapLoadoutInstaller.IsLocalHomeownerReady(null, SceneManager.GetActiveScene()), "오프라인에서 Installer 권한 추정 금지");
                Check(SceneManager.GetActiveScene().GetRootGameObjects().Count(g => g.GetComponent<HomeownerTrapLoadoutInstaller>() != null) == 1, "게임 씬 자동 Installer 1개");
                root = new GameObject("OfflineTrapLoadoutFixture");
                var runtime = root.AddComponent<HomeownerTrapLoadoutRuntime>(); runtime.Initialize(scene); runtime.SetPresentationAllowed(true);
                if (input) await InputChecks(runtime, scene, directory);
                var capture = typeof(CombatVisibilityCheck).GetMethod("Capture", BindingFlags.NonPublic | BindingFlags.Static);
                foreach (bool ko in new[] { true, false })
                {
                    UiLanguage.SetKorean(ko);
                    foreach (string state in new[] { "selected", "changed", "no-selection", "empty" })
                    {
                        var entries = state == "empty" ? Array.Empty<TrapLoadoutEntry>() : new[] { new TrapLoadoutEntry(TrapKind.Lego, state == "changed" ? 7 : 8), new TrapLoadoutEntry(TrapKind.Slime, 15) };
                        TrapLoadoutFeed.Publish(scene, new TrapLoadout(true, entries, state is "selected" or "changed" ? TrapKind.Lego : TrapKind.None, entries.Sum(e => e.Count), 28));
                        await Frames();
                        Check(runtime.CurrentSnapshot.Visible && !runtime.View.WheelVisible, "실제 피드→Runtime 표시 " + ko + "/" + state);
                        Check(Part(runtime.View, "SelectionHint").activeInHierarchy == (entries.Length > 1) && Text(runtime.View, "SelectedAvailability") == "", "다종 보유 입력 안내·설치 판정 없음 " + ko + "/" + state);
                        if (state is "selected" or "changed") Check(Text(runtime.View, "SelectedQuantity") == (state == "changed" ? "7" : "8"), "실제 수량 텍스트 " + ko + "/" + state);
                        foreach (int width in new[] { 1920, 1440 })
                        {
                            await (Task)capture.Invoke(null, new object[] { new[] { runtime.View.HudCanvas }, Camera.main, width, 1080, Path.Combine(directory, (ko ? "ko" : "en") + "-" + state + "-" + width + ".png") });
                            _captures++;
                        }
                    }
                }
                runtime.enabled = false; Check(!runtime.View.enabled && runtime.CurrentSnapshot == null, "비활성 시 연결/표시 정리");
                TrapLoadoutFeed.Publish(scene, new TrapLoadout(true, new[] { new TrapLoadoutEntry(TrapKind.Banana, 9) }, TrapKind.Banana, 9, 28));
                runtime.enabled = true; await Frames(); Check(runtime.CurrentSnapshot.Items[0].Quantity == "9", "재활성은 최신 피드 읽기");
                TrapLoadoutFeed.Clear(scene); await Frames(); Check(!runtime.CurrentSnapshot.Visible && runtime.View.AccessibleText == "", "실행 피드 Clear 후 즉시 숨김");
                load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.LobbyPath); await Until(() => load.isDone); await Frames();
                Check(runtime == null, "로비 복귀 시 씬 Runtime 파괴");
                Check(error == null, "실행 오류·예외 없음: " + error);
                Report.AppendLine($"PASS {_checks} checks, {_captures} captures. Bootstrap Play→offline Game Main, 실제 S299 피드 게시값 주입. Input System 합성 이벤트={input}. 물리 G/Host 판정/멀티플레이 미검증.");
                File.WriteAllText(Path.Combine(directory, "checks.txt"), Report.ToString()); SessionState.SetBool(Key + "Pass", true);
            }
            catch (Exception exception) { Debug.LogError(exception); File.WriteAllText(Path.Combine(directory, "failure.txt"), Report + "\n" + exception); }
            finally
            {
                if (root != null) UnityEngine.Object.DestroyImmediate(root);
                TrapLoadoutFeed.Clear(scene); Application.logMessageReceived -= log; EditorApplication.ExitPlaymode();
            }
        }
    }
}
