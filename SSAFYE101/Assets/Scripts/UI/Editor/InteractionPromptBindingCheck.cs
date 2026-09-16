using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using GetOut.Core;
using GetOut.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;

namespace GetOut.UI.Editor
{
    /// <summary>실제 공개 피드와 제품 Runtime을 잇는 오프라인 검사. 네트워크/Host 승인은 주입하지 않는다.</summary>
    [InitializeOnLoad]
    public static class InteractionPromptBindingCheck
    {
        private const string Key = "GetOut.UI359.Check";
        private static int _checks, _captures;
        private static readonly string Output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../docs/ui_ux/S359_review"));
        static InteractionPromptBindingCheck()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (!SessionState.GetBool(Key, false)) return;
                if (state == PlayModeStateChange.EnteredPlayMode) Run();
                if (state == PlayModeStateChange.EnteredEditMode)
                {
                    EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString(Key + "Previous", ""));
                    SessionState.SetBool(Key, false);
                    EditorApplication.Exit(SessionState.GetBool(Key + "Pass", false) ? 0 : 1);
                }
            };
        }
        public static void RunBatch()
        {
            if (!Application.isBatchMode || Application.isPlaying) throw new InvalidOperationException("전용 배치 실행 필요");
            InteractionPromptBindingSetup.Prepare();
            BootstrapSceneSetup.ValidateEntryScene();
            Directory.CreateDirectory(Output);
            SessionState.SetString(Key + "Previous", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath, OpenSceneMode.Single);
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + "Pass", false);
            // 새 작업 폴더의 Editor Search 초기화가 Play 전환과 겹치지 않게 시작 큐를 먼저 비운다.
            double readyAt = EditorApplication.timeSinceStartup + 3;
            void BeginWhenReady()
            {
                if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.timeSinceStartup < readyAt) return;
                EditorApplication.update -= BeginWhenReady;
                EditorApplication.EnterPlaymode();
            }
            EditorApplication.update += BeginWhenReady;
        }
        private static void Check(bool value, string name)
        {
            if (!value) throw new InvalidOperationException(name);
            _checks++;
            Debug.Log("[UI-359 CHECK] " + name);
        }
        public static void RunViewRegressionBatch()
        {
            if (!Application.isBatchMode || Application.isPlaying) throw new InvalidOperationException("전용 배치 실행 필요");
            double readyAt = EditorApplication.timeSinceStartup + 3;
            void BeginWhenReady()
            {
                if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.timeSinceStartup < readyAt) return;
                EditorApplication.update -= BeginWhenReady;
                InteractionPromptCheck.RunBatch();
            }
            EditorApplication.update += BeginWhenReady;
        }
        private static async Task Until(Func<bool> value, string name)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 50;
            while (!value()) { if (Time.realtimeSinceStartupAsDouble > deadline) throw new TimeoutException(name); await Task.Yield(); }
        }
        private static async Task Settle()
        {
            double until = Time.realtimeSinceStartupAsDouble + .15;
            while (Time.realtimeSinceStartupAsDouble < until) await Task.Yield();
        }
        private static AimState Aim(InteractableKind kind, int id = 0, bool candidate = true) =>
            new(true, candidate, false, default, default, float.PositiveInfinity, 0, Vector3.zero, kind, id);
        private static int Subscriptions(Type type, string name) =>
            ((Delegate)type.GetField(name, BindingFlags.Static | BindingFlags.NonPublic).GetValue(null))?.GetInvocationList().Length ?? 0;

        private static void CheckSource()
        {
            const int scene = -359, other = -360;
            int before = Subscriptions(typeof(InputFocus), "Changed");
            int lostBefore = Subscriptions(typeof(LocalAvatarCamera), "Lost");
            var owner = new object();
            using (var source = new InteractionPromptSource(scene))
            {
                source.SetCopy(Resources.Load<StringTable>("UI/InteractionKo"));
                source.SetBinding("F"); source.SetPresentationAllowed(true);
                AimStateFeed.Publish(scene, Aim(InteractableKind.Door), owner);
                source.Refresh(); Check(source.CurrentSnapshot.State == InteractionPromptState.Hidden, "아바타 준비 전 숨김");
                LocalAvatarCamera.SetReady(scene, true);
                Check(source.CurrentSnapshot.State == InteractionPromptState.Available, "늦은 구독·현재 조준 후보 연결");
                Check(source.CurrentSnapshot.Binding == "F" && !source.CurrentSnapshot.Progress01.HasValue, "공급 키 표시·진행률 미수신 보존");
                InputFocus.Acquire(other, owner);
                Check(source.CurrentSnapshot.State == InteractionPromptState.Available, "다른 씬 포커스 무시");
                InputFocus.Acquire(scene, owner);
                Check(source.CurrentSnapshot.State == InteractionPromptState.Hidden, "메뉴/G 포커스 숨김");
                InputFocus.Release(scene, owner);
                Check(source.CurrentSnapshot.State == InteractionPromptState.Available, "포커스 복귀 최신값");
                int changes = 0; source.Changed += () => changes++;
                source.Refresh(); source.Refresh(); Check(changes == 0, "같은 상태 반복 통지 없음");
                AimStateFeed.Publish(other, Aim(InteractableKind.Safe, 99), owner);
                source.Refresh(); Check(source.CurrentSnapshot.Secondary == "· 문", "타 피어 게시값 격리");
                AimStateFeed.Publish(scene, Aim(InteractableKind.GroundEquipment, 11), owner); source.Refresh();
                string first = source.CurrentSnapshot.TargetId;
                AimStateFeed.Publish(scene, Aim(InteractableKind.GroundEquipment, 12), owner); source.Refresh();
                Check(first != source.CurrentSnapshot.TargetId, "공급된 장비 대상 ID 교체");
                foreach (var kind in new[] { InteractableKind.None, InteractableKind.PlacedTrap, (InteractableKind)255 })
                {
                    AimStateFeed.Publish(scene, Aim(kind), owner); source.Refresh();
                    Check(source.CurrentSnapshot.State == InteractionPromptState.Hidden, "미지원/함정 소유 범위 숨김 " + kind);
                }
                AimStateFeed.Publish(scene, Aim(InteractableKind.Door, 0, false), owner); source.Refresh();
                Check(source.CurrentSnapshot.State == InteractionPromptState.Hidden, "대상 종류만 있고 후보가 아니면 숨김");
                AimStateFeed.Publish(scene, Aim(InteractableKind.Door), owner);
                var idle = new TrapWork(true, TrapWorkKind.None, default, 0, 0, 0, default);
                TrapWorkFeed.Publish(scene, idle, owner); source.Refresh();
                Check(source.CurrentSnapshot.State == InteractionPromptState.Available, "집주인 유휴 함정 피드가 일반 안내를 막지 않음");
                var work = new TrapWork(true, TrapWorkKind.Retrieving, default, 4, .5f, 1, default);
                TrapWorkFeed.Publish(scene, work, owner); source.Refresh();
                Check(source.CurrentSnapshot.State == InteractionPromptState.Hidden, "함정 진행 표시와 중복 없음");
                TrapWorkFeed.Clear(scene, owner);
                var preview = new TrapPlacementPreview(true, false, false, default, default, Vector3.zero, Quaternion.identity, .5f);
                TrapPreviewFeed.Publish(scene, preview); source.Refresh();
                Check(source.CurrentSnapshot.State == InteractionPromptState.Hidden, "함정 미리보기 안내와 중복 없음");
                TrapPreviewFeed.Clear(scene);
                var safe = new SafeMinigameState(true, default, 1, null, 0, 0, 0, 0, 0, 0, 0, 0);
                SafeMinigameFeed.Publish(scene, safe); source.Refresh();
                Check(source.CurrentSnapshot.State == InteractionPromptState.Hidden, "금고 조작 UI와 중복 없음");
                SafeMinigameFeed.Clear(scene); source.Refresh();
                int feedback = 0; source.Feedback += _ => feedback++;
                InteractionDenialFeed.Publish(scene, InteractionDenial.HoldBegin(HoldDenyReason.TargetBusy));
                Check(feedback == 0 && source.CurrentSnapshot.State == InteractionPromptState.Available, "식별값 없는 늦은 거절을 현재 대상에 붙이지 않음");
                source.SetBinding(""); Check(source.CurrentSnapshot.Binding == "", "미수신 키를 E로 대체하지 않음");
                source.SetCopy(null); Check(source.CurrentSnapshot.State == InteractionPromptState.Hidden, "문구 미수신 숨김");
                source.SetCopy(Resources.Load<StringTable>("UI/InteractionEn"));
                Check(source.CurrentSnapshot.Primary == "Interact", "실제 영어 테이블 사용");
                LocalAvatarCamera.SetReady(scene, false);
                Check(source.CurrentSnapshot.State == InteractionPromptState.Hidden, "아바타 상실 즉시 숨김");
                source.Dispose(); source.Dispose();
                LocalAvatarCamera.SetReady(scene, true);
                Check(source.CurrentSnapshot.State == InteractionPromptState.Hidden, "중복 Dispose·이전 소비자 재활성 방지");
            }
            Check(Subscriptions(typeof(InputFocus), "Changed") == before &&
                Subscriptions(typeof(LocalAvatarCamera), "Lost") == lostBefore, "정적 이벤트 구독 해제");
            InputFocus.Release(other, owner);
            LocalAvatarCamera.SetReady(scene, false);
            AimStateFeed.Clear(scene, owner); AimStateFeed.Clear(other, owner);
        }

        private static async void Run()
        {
            _checks = _captures = 0;
            string error = null;
            Application.LogCallback log = (message, stack, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error ??= message; };
            Application.logMessageReceived += log;
            InteractionPromptRuntime runtime = null;
            InputAction action = null;
            Keyboard testKeyboard = null;
            string overrides = null;
            bool enabledBefore = false;
            int scene = -1;
            var owner = new object();
            try
            {
                CheckSource();
                await Until(() => SceneManager.GetActiveScene().path == BootstrapSceneSetup.LobbyPath, "Bootstrap → Lobby");
                Check(UnityEngine.Object.FindObjectsByType<InteractionPromptInstaller>(FindObjectsSortMode.None).Length == 0, "로비에는 인게임 Prompt 설치 안 함");
                var load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath, LoadSceneMode.Single);
                await Until(() => load.isDone && UiLanguage.IsReady, "오프라인 Game Main·언어 준비");
                scene = SceneManager.GetActiveScene().handle;
                Check(UnityEngine.Object.FindObjectsByType<InteractionPromptInstaller>(FindObjectsSortMode.None).Length == 1, "게임 씬 Installer 한 개");
                Check(UnityEngine.Object.FindObjectsByType<InteractionPromptRuntime>(FindObjectsSortMode.None).Length == 0, "경기 계약 준비 전 Runtime 생성 안 함");
                action = Resources.Load<InputActionReference>("UI/InteractionInput").action;
                var capsule = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Scripts/Player/Capsule.prefab");
                var adapter = capsule.GetComponents<MonoBehaviour>().First(x => x != null && x.GetType().Name == "PlayerInputAdapter");
                var playerReference = (InputActionReference)new SerializedObject(adapter).FindProperty("interactAction").objectReferenceValue;
                Check(playerReference.action == action, "Player Prefab이 사용하는 실제 Action과 동일 참조");
                enabledBefore = action.enabled; overrides = action.actionMap.SaveBindingOverridesAsJson();
                if (Keyboard.current == null) testKeyboard = InputSystem.AddDevice<Keyboard>();
                action.Enable(); // 검사에서만 소유한다. 제품 Runtime은 입력을 변경하지 않는다.
                LocalAvatarCamera.SetReady(scene, true);
                int focusSubscribers = Subscriptions(typeof(InputFocus), "Changed");
                int languageSubscribers = Subscriptions(typeof(UiLanguage), "Changed");
                runtime = new GameObject("S359OfflineBindingFixture").AddComponent<InteractionPromptRuntime>();
                runtime.Initialize(scene); runtime.View.ReduceMotion = true; runtime.SetPresentationAllowed(true);
                Check(action.controls.Any(control => control.device is Keyboard), "검사 입력 장치에서 실제 Interact Binding 해석");
                var camera = Camera.main;
                Check(camera != null, "실제 맵 배경 카메라");
                foreach (bool ko in new[] { true, false })
                foreach (var kind in new[] { InteractableKind.Door, InteractableKind.GroundEquipment, InteractableKind.MoneyBag,
                    InteractableKind.Safe, InteractableKind.EscapeCar, InteractableKind.Sewer, InteractableKind.RestrainedPlayer })
                {
                    UiLanguage.SetKorean(ko);
                    AimStateFeed.Publish(scene, Aim(kind, kind == InteractableKind.GroundEquipment ? 7 : 0), owner);
                    await Settle();
                    Check(runtime.CurrentSnapshot.State == InteractionPromptState.Available &&
                        runtime.CurrentSnapshot.Primary == (ko ? "상호작용" : "Interact"), "런타임 대상·언어 연결 " + kind + "/" + ko);
                    await Capture(runtime, camera, 1920, (ko ? "ko-" : "en-") + kind);
                }
                for (int binding = 0; binding < action.bindings.Count; binding++)
                    if (action.bindings[binding].effectivePath == "<Keyboard>/e") { action.ApplyBindingOverride(binding, "<Keyboard>/f"); break; }
                await Settle(); Check(runtime.CurrentSnapshot.Binding == "F", "런타임 실제 바인딩 변경 F 반영: " + runtime.CurrentSnapshot.Binding);
                foreach (int width in new[] { 1440, 1728, 2560 })
                    await Capture(runtime, camera, width, "en-rebound-" + width);
                InputFocus.Acquire(scene, owner); await Settle();
                Check(runtime.CurrentSnapshot.State == InteractionPromptState.Hidden && !runtime.View.enabled, "제품 Runtime 포커스 전환 숨김");
                await Capture(runtime, camera, 1920, "hidden-focus");
                InputFocus.Release(scene, owner); await Settle();
                Check(runtime.View.enabled, "포커스 해제 재표시");
                runtime.enabled = false; Check(!runtime.View.enabled && action.enabled, "소비자 해제는 Player 입력을 끄지 않음");
                AimStateFeed.Publish(scene, Aim(InteractableKind.MoneyBag), owner);
                runtime.enabled = true; await Settle();
                Check(runtime.CurrentSnapshot.Secondary == "· Money bag", "재활성 최신 대상");
                action.Disable(); await Settle();
                Check(!runtime.View.enabled && !action.enabled, "Player가 입력을 끄면 UI가 다시 켜지 않음");
                action.Enable(); await Settle();
                runtime.SetPresentationAllowed(false); await Settle();
                Check(runtime.CurrentSnapshot.State == InteractionPromptState.Hidden, "경기 종료/명부 미준비 숨김");
                runtime.SetPresentationAllowed(true); await Settle();
                UnityEngine.Object.Destroy(runtime.gameObject); await Settle();
                Check(action.enabled, "파괴 후 입력 보존");
                Check(Subscriptions(typeof(InputFocus), "Changed") == focusSubscribers &&
                    Subscriptions(typeof(UiLanguage), "Changed") == languageSubscribers, "Runtime 파괴 후 포커스·언어 구독 복원");
                Check(error == null, "검사 중 오류 0: " + error);
                string report = $"S359 PASS checks={_checks} captures={_captures}\nBootstrap → Lobby → offline Game Main. 공개 피드 주입·제품 Runtime 캡처. 실제 네트워크 상호작용/Host 승인 검증 아님.\n";
                File.WriteAllText(Path.Combine(Output, "checks.txt"), report);
                Debug.Log(report); SessionState.SetBool(Key + "Pass", true);
            }
            catch (Exception exception) { Debug.LogError("[UI-359 FAIL] " + exception); }
            finally
            {
                if (action != null)
                {
                    if (overrides != null) action.actionMap.LoadBindingOverridesFromJson(overrides);
                    if (!enabledBefore) action.Disable();
                }
                if (runtime != null) UnityEngine.Object.Destroy(runtime.gameObject);
                if (testKeyboard != null) InputSystem.RemoveDevice(testKeyboard);
                if (scene >= 0) { InputFocus.Release(scene, owner); LocalAvatarCamera.SetReady(scene, false); AimStateFeed.Clear(scene, owner); }
                Application.logMessageReceived -= log;
                EditorApplication.ExitPlaymode();
            }
        }
        private static async Task Capture(InteractionPromptRuntime runtime, Camera camera, int width, string name)
        {
            var method = typeof(InteractionPromptCheck).GetMethod("Capture", BindingFlags.Static | BindingFlags.NonPublic);
            await (Task)method.Invoke(null, new object[] { runtime.View, camera, width, 1080,
                Path.Combine(Output, name + ".png"), runtime.CurrentSnapshot });
            _captures++;
        }
    }
}
