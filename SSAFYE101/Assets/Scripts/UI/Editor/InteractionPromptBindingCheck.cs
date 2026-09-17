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
        private static readonly string Output = Path.GetFullPath(Environment.GetEnvironmentVariable("GETOUT_UI_PROMPT_REVIEW") ??
            Path.Combine(Application.dataPath, "../../docs/ui_ux/S359_review"));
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
                CheckHoldSource(source, scene, other, owner);
                CheckHoldResults(scene, other, owner);
                CheckContractBoundaries(scene, owner);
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

        private static void CheckHoldResults(int scene, int other, object owner)
        {
            scene += 12000; other += 14000;
            LocalAvatarCamera.SetReady(scene, true);
            AimStateFeed.Publish(scene, Aim(InteractableKind.Door), owner);
            double now = 0;
            var memory = new InteractionHoldFeedbackMemory();
            int before = Subscriptions(typeof(InteractionHoldFeed), "Completed"), events = 0;
            InteractionHoldResult Result(int id, HoldOutcome outcome, InteractableKind kind = InteractableKind.RestrainedPlayer) =>
                new(id, kind, 19, outcome, HoldDenyReason.TooFar, HoldCancelReason.InputReleased);
            InteractionPromptSource Create()
            {
                var s = new InteractionPromptSource(scene, memory, () => now);
                s.SetCopy(Resources.Load<StringTable>("UI/InteractionKo")); s.SetPresentationAllowed(true);
                s.Feedback += _ => events++;
                return s;
            }
            using (var s = Create())
            {
                InteractionHoldFeed.Raise(other, Result(90, HoldOutcome.Completed));
                Check(events == 0, "홀드 결과 다른 씬 무시");
                InteractionHoldFeed.Raise(scene, Result(1, HoldOutcome.Denied, InteractableKind.Safe));
                Check(s.CurrentSnapshot.State == InteractionPromptState.Error && s.CurrentSnapshot.Secondary.Contains("거리가"), "시작 전 거절·실제 사유 연결");
                s.Refresh(); InteractionHoldFeed.Raise(scene, Result(1, HoldOutcome.Denied, InteractableKind.Safe));
                Check(events == 1, "이벤트와 LastResult·중복 RPC 결과 1회");
                s.SetCopy(Resources.Load<StringTable>("UI/InteractionEn"));
                Check(events == 1 && s.CurrentSnapshot.Primary == "Interaction denied", "언어 전환은 결과 사건을 재발행하지 않음");
                now = 2; s.Refresh(); Check(s.CurrentSnapshot.State == InteractionPromptState.Available, "결과 시간 만료 후 실제 조준 안내 복귀");
                InteractionHoldFeed.Publish(scene, new InteractionHold(true, InteractableKind.Sewer, 5, .5f, 1, 3, default), owner);
                InteractionHoldFeed.Raise(scene, Result(2, HoldOutcome.Completed));
                Check(s.CurrentSnapshot.State == InteractionPromptState.Hold && s.CurrentSnapshot.Progress01 == .5f, "이전 결과가 새 시도 진행을 덮지 않음");
                InteractionHoldFeed.Publish(scene, new InteractionHold(true, InteractableKind.None, 0, 0, 0, 0, default), owner);
                InteractionHoldFeed.Raise(scene, Result(3, HoldOutcome.Canceled, InteractableKind.Sewer));
                Check(s.CurrentSnapshot.State == InteractionPromptState.Interrupted, "취소 Outcome 분리");
                InteractionHoldFeed.Raise(scene, Result(4, HoldOutcome.Completed));
                Check(s.CurrentSnapshot.State == InteractionPromptState.Complete, "한 틱 완료·진행 미관측 결과 표시");
                s.SetPresentationAllowed(false); s.SetPresentationAllowed(true);
                Check(s.CurrentSnapshot.State != InteractionPromptState.Complete, "숨김 후 지난 결과 재생 없음");
            }
            using (var s = Create()) Check(s.CurrentSnapshot.State != InteractionPromptState.Complete, "재활성 동일 메모리 중복 방지");
            InteractionHoldFeed.Publish(scene, new InteractionHold(true, InteractableKind.None, 0, 0, 0, 0, Result(5, HoldOutcome.Completed)), owner);
            using (var s = Create())
            {
                Check(s.CurrentSnapshot.State == InteractionPromptState.Complete, "늦은 구독의 미관측 LastResult 수신");
                InteractionHoldFeed.Raise(scene, Result(6, HoldOutcome.Completed, InteractableKind.PlacedTrap));
                now = 4; s.Refresh(); Check(s.CurrentSnapshot.State == InteractionPromptState.Available, "함정 회수 결과 중복 표시 없음");
            }
            Check(Subscriptions(typeof(InteractionHoldFeed), "Completed") == before, "홀드 정적 결과 구독 완전 해제");
            InteractionHoldFeed.Clear(scene, owner); InteractionHoldFeed.Clear(other);
            LocalAvatarCamera.SetReady(scene, false); AimStateFeed.Clear(scene, owner);
        }

        private static void CheckContractBoundaries(int scene, object owner)
        {
            scene += 16000;
            double now = 0;
            int attempt = 0, feedback = 0;
            LocalAvatarCamera.SetReady(scene, true);
            using var source = new InteractionPromptSource(scene, clock: () => now);
            source.SetCopy(Resources.Load<StringTable>("UI/InteractionKo"));
            source.SetPresentationAllowed(true);
            source.Feedback += _ => feedback++;
            void Result(InteractableKind target, HoldOutcome outcome)
            {
                InteractionHoldFeed.Raise(scene, new InteractionHoldResult(++attempt, target, 19, outcome,
                    HoldDenyReason.TooFar, HoldCancelReason.InputReleased));
            }
            try
            {
                AimStateFeed.Publish(scene, Aim(InteractableKind.Safe, 19), owner); source.Refresh();
                Check(source.CurrentSnapshot.State == InteractionPromptState.Available && source.CurrentSnapshot.Secondary == "· 금고",
                    "금고 조준 이름표는 유지");
                foreach (var outcome in new[] { HoldOutcome.Completed, HoldOutcome.Canceled })
                {
                    Result(InteractableKind.Safe, outcome);
                    Check(source.CurrentSnapshot.State == InteractionPromptState.Available && feedback == 0,
                        "공급하지 않는 금고 홀드 결과를 표시하지 않음 " + outcome);
                }
                Result(InteractableKind.Safe, HoldOutcome.Denied);
                Check(source.CurrentSnapshot.State == InteractionPromptState.Error && feedback == 1 &&
                    source.CurrentSnapshot.Secondary.Contains("금고"), "금고 진입 거절은 대상·사유와 함께 유지");
                now += 2; source.Refresh();
                foreach (var target in new[] { InteractableKind.Sewer, InteractableKind.EscapeCar })
                {
                    int before = feedback;
                    AimStateFeed.Publish(scene, Aim(target, 19), owner);
                    InteractionHoldFeed.Publish(scene, new InteractionHold(true, target, 19, 1, 1, ++attempt, default), owner);
                    source.Refresh();
                    Check(source.CurrentSnapshot.State == InteractionPromptState.Hold && source.CurrentSnapshot.Progress01 == 1 && feedback == before,
                        "탈출 100%는 성공 아님 " + target);
                    InteractionHoldFeed.Clear(scene, owner); source.Refresh();
                    Check(source.CurrentSnapshot.State == InteractionPromptState.Available && !source.CurrentSnapshot.Progress01.HasValue && feedback == before,
                        "탈출 Clear 먼저 수신 시 게이지 제거·결과 추론 없음 " + target);
                    LocalAvatarCamera.SetReady(scene, false);
                    Check(source.CurrentSnapshot.State == InteractionPromptState.Hidden && feedback == before,
                        "탈출 아바타 소멸 뒤 표시 잔류 없음 " + target);
                    LocalAvatarCamera.SetReady(scene, true);
                    InteractionHoldFeed.Publish(scene, new InteractionHold(true, target, 19, .5f, 1, ++attempt, default), owner);
                    source.Refresh(); LocalAvatarCamera.SetReady(scene, false);
                    Check(source.CurrentSnapshot.State == InteractionPromptState.Hidden, "탈출 카메라 소멸 먼저 수신 시 즉시 숨김 " + target);
                    InteractionHoldFeed.Clear(scene, owner); source.Refresh(); LocalAvatarCamera.SetReady(scene, true);
                    Check(source.CurrentSnapshot.State == InteractionPromptState.Available && !source.CurrentSnapshot.Progress01.HasValue && feedback == before,
                        "다음 아바타에 이전 탈출 게이지·성공 잔류 없음 " + target);
                    Result(target, HoldOutcome.Completed);
                    Check(source.CurrentSnapshot.State == InteractionPromptState.Available && feedback == before,
                        "탈출 성공을 홀드 결과로 처리하지 않음 " + target);
                    foreach (var outcome in new[] { HoldOutcome.Canceled, HoldOutcome.Denied })
                    {
                        Result(target, outcome);
                        Check(source.CurrentSnapshot.State == (outcome == HoldOutcome.Canceled ? InteractionPromptState.Interrupted : InteractionPromptState.Error),
                            "탈출 취소·거절 지원 유지 " + target + "/" + outcome);
                        now += 2; source.Refresh();
                    }
                }
            }
            finally
            {
                InteractionHoldFeed.Clear(scene, owner);
                AimStateFeed.Clear(scene, owner);
                LocalAvatarCamera.SetReady(scene, false);
            }
        }

        private static void CheckHoldSource(InteractionPromptSource source, int scene, int other, object owner)
        {
            void PublishHold(InteractableKind target, int id, float elapsed = .5f, float total = 1f)
            {
                InteractionHoldFeed.Publish(scene, new InteractionHold(true, target, id, elapsed, total), owner);
                source.Refresh();
            }
            int feedback = 0;
            void OnFeedback(InteractionPromptSnapshot _) => feedback++;
            source.Feedback += OnFeedback;
            try
            {
                foreach (var target in new[] { InteractableKind.Sewer,
                    InteractableKind.EscapeCar, InteractableKind.RestrainedPlayer })
                {
                    PublishHold(target, 3);
                    Check(source.CurrentSnapshot.State == InteractionPromptState.Hold &&
                        source.CurrentSnapshot.Progress01 == .5f, "S419 실제 공급 비율 표시 " + target);
                }
                string heldTarget = source.CurrentSnapshot.TargetId;
                AimStateFeed.Publish(scene, Aim(InteractableKind.GroundEquipment, 91), owner);
                source.Refresh();
                Check(source.CurrentSnapshot.TargetId == heldTarget, "조준 대상 변경이 예약 대상 게이지를 바꾸지 않음");
                AimStateFeed.Clear(scene, owner); source.Refresh();
                Check(source.CurrentSnapshot.State == InteractionPromptState.Hold, "조준 후보 미수신 중에도 실제 홀드 표시");
                PublishHold(InteractableKind.RestrainedPlayer, 4);
                Check(source.CurrentSnapshot.TargetId != heldTarget, "실제 속박 대상 배우 ID 교체 반영");
                PublishHold(InteractableKind.RestrainedPlayer, 4, 3, 3);
                Check(source.CurrentSnapshot.State == InteractionPromptState.Hold && source.CurrentSnapshot.Progress01 == 1,
                    "100%도 완료 사건으로 만들지 않음");
                PublishHold(InteractableKind.RestrainedPlayer, 4, 4, 3);
                Check(source.CurrentSnapshot.Progress01 == 1, "Host 공급 초과 진행률 상한");
                PublishHold(InteractableKind.RestrainedPlayer, 4, -1, 3);
                Check(source.CurrentSnapshot.Progress01 == 0, "Host 공급 음수 진행률 하한");
                PublishHold(InteractableKind.RestrainedPlayer, 4, 0, 0);
                Check(source.CurrentSnapshot.State == InteractionPromptState.Hold && source.CurrentSnapshot.Progress01 == 0,
                    "시작 전 분모 0은 계약대로 진행률 0");
                PublishHold(InteractableKind.RestrainedPlayer, 4, float.NaN, 3);
                Check(source.CurrentSnapshot.State == InteractionPromptState.Hidden, "비정상 진행값은 게이지에 전달하지 않음");
                PublishHold(InteractableKind.RestrainedPlayer, 4, .5f, float.PositiveInfinity);
                Check(source.CurrentSnapshot.State == InteractionPromptState.Hidden, "비정상 총시간 숨김");
                AimStateFeed.Publish(scene, Aim(InteractableKind.Door), owner);
                foreach (var target in new[] { InteractableKind.Safe, InteractableKind.PlacedTrap, InteractableKind.Door, (InteractableKind)255 })
                {
                    PublishHold(target, 1);
                    Check(source.CurrentSnapshot.State == InteractionPromptState.Hidden, "타 UI 소유·미지원 홀드 중 일반 조준 안내 억제 " + target);
                }
                PublishHold(InteractableKind.Sewer, 5);
                source.SetPresentationAllowed(false);
                Check(source.CurrentSnapshot.State == InteractionPromptState.Hidden, "경기 표시 종료 즉시 홀드 숨김");
                source.SetPresentationAllowed(true);
                InputFocus.Acquire(scene, owner);
                Check(source.CurrentSnapshot.State == InteractionPromptState.Hidden, "메뉴/휠 포커스 중 홀드 숨김");
                InputFocus.Release(scene, owner);
                source.SetCopy(Resources.Load<StringTable>("UI/InteractionEn"));
                Check(source.CurrentSnapshot.State == InteractionPromptState.Hold && source.CurrentSnapshot.Primary == "Interact",
                    "홀드에서도 기존 영어 문구 사용");
                source.SetCopy(Resources.Load<StringTable>("UI/InteractionKo"));
                InteractionHoldFeed.Clear(scene, owner); source.Refresh();
                Check(source.CurrentSnapshot.State == InteractionPromptState.Available && !source.CurrentSnapshot.Progress01.HasValue && feedback == 0,
                    "홀드 종료는 조준 안내 복귀이며 성공/취소 결과를 추론하지 않음");
                InteractionHoldFeed.Publish(other, new InteractionHold(true, InteractableKind.Sewer, 5, .5f, 1), owner);
                source.Refresh();
                Check(source.CurrentSnapshot.State == InteractionPromptState.Available, "다른 씬 홀드가 로컬 안내에 섞이지 않음");
            }
            finally
            {
                source.Feedback -= OnFeedback;
                InteractionHoldFeed.Clear(scene, owner);
                InteractionHoldFeed.Clear(other, owner);
                InputFocus.Release(scene, owner);
                AimStateFeed.Publish(scene, Aim(InteractableKind.Door), owner);
                source.Refresh();
            }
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
                int attempt = 100;
                foreach (bool ko in new[] { true, false })
                {
                    UiLanguage.SetKorean(ko);
                    InteractionHoldFeed.Publish(scene, new InteractionHold(true, InteractableKind.RestrainedPlayer, 29, .5f, 1, ++attempt, default), owner);
                    await Settle();
                    await Capture(runtime, camera, 1920, (ko ? "ko" : "en") + "-hold-progress");
                    await Capture(runtime, camera, 1440, (ko ? "ko" : "en") + "-hold-progress-1440");
                }
                InteractionHoldFeed.Publish(scene, new InteractionHold(true, InteractableKind.None, 0, 0, 0, 0, default), owner);
                foreach (bool ko in new[] { true, false })
                foreach (var outcome in new[] { HoldOutcome.Completed, HoldOutcome.Canceled, HoldOutcome.Denied })
                {
                    UiLanguage.SetKorean(ko);
                    var target = outcome == HoldOutcome.Denied ? InteractableKind.Safe : InteractableKind.RestrainedPlayer;
                    var result = new InteractionHoldResult(++attempt, target, 19, outcome, HoldDenyReason.TooFar, HoldCancelReason.InputReleased);
                    InteractionHoldFeed.Raise(scene, result);
                    await Capture(runtime, camera, 1920, (ko ? "ko" : "en") + "-" + target + "-" + outcome);
                }
                runtime.SetPresentationAllowed(false); runtime.SetPresentationAllowed(true);
                foreach (bool ko in new[] { true, false })
                foreach (var target in new[] { InteractableKind.Sewer, InteractableKind.EscapeCar })
                {
                    UiLanguage.SetKorean(ko);
                    AimStateFeed.Publish(scene, Aim(target, 19), owner);
                    InteractionHoldFeed.Publish(scene, new InteractionHold(true, target, 19, 1, 1, ++attempt, default), owner);
                    await Settle();
                    Check(runtime.CurrentSnapshot.State == InteractionPromptState.Hold, "실제 Runtime 탈출 100%도 진행 상태 " + target);
                    await Capture(runtime, camera, 1920, (ko ? "ko" : "en") + "-" + target + "-100pct");
                    InteractionHoldFeed.Clear(scene, owner);
                    LocalAvatarCamera.SetReady(scene, false); await Settle();
                    Check(runtime.CurrentSnapshot.State == InteractionPromptState.Hidden && !runtime.View.enabled && !runtime.Rescue.DisplayAllowed,
                        "실제 Runtime 탈출 Clear·카메라 상실 뒤 게이지 제거 " + target);
                    await Capture(runtime, camera, 1920, (ko ? "ko" : "en") + "-" + target + "-despawn");
                    LocalAvatarCamera.SetReady(scene, true);
                }
                await CheckRescue(runtime, camera, scene, owner);
                runtime.SetLocalThief(false);
                runtime.SetPresentationAllowed(false); InteractionHoldFeed.Clear(scene); runtime.SetPresentationAllowed(true);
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

        private static async Task CheckRescue(InteractionPromptRuntime runtime, Camera camera, int scene, object owner)
        {
            int attempt = 500;
            InteractionHoldResult Result(int id, HoldOutcome outcome) => new(id, InteractableKind.RestrainedPlayer, 29,
                outcome, HoldDenyReason.MissingEquipment, HoldCancelReason.InputReleased);
            void Hold(float elapsed) => InteractionHoldFeed.Publish(scene,
                new InteractionHold(true, InteractableKind.RestrainedPlayer, 29, elapsed, 3, attempt, default), owner);
            runtime.Rescue.ReduceMotion = true;
            InteractionHoldFeed.Clear(scene, owner);
            runtime.SetLocalThief(true);
            AimStateFeed.Publish(scene, Aim(InteractableKind.RestrainedPlayer, 29), owner);
            await Settle();
            Check(!runtime.Rescue.DisplayAllowed && runtime.View.enabled, "구조 조준 후보만으로 가능·가위 보유를 추론하지 않음");
            foreach (bool ko in new[] { true, false })
            {
                UiLanguage.SetKorean(ko); ++attempt;
                Hold(1.5f); await Settle();
                string id = runtime.CurrentSnapshot.TargetId;
                Check(runtime.Rescue.DisplayAllowed && !runtime.View.enabled && runtime.Rescue.DisplayedState == InteractionPromptState.Hold,
                    "도둑의 실제 홀드는 구조 전용 표시 하나로 연결");
                Check(runtime.CurrentSnapshot.Primary == (ko ? "길게 누르기 · 동료 구조" : "Hold · Rescue teammate"), "구조 Localization");
                foreach (int width in new[] { 1440, 1920, 2560 }) await Capture(runtime, camera, width, (ko ? "ko" : "en") + "-rescue-hold-" + width);
                AimStateFeed.Publish(scene, Aim(InteractableKind.Door), owner); await Settle();
                Check(runtime.CurrentSnapshot.TargetId == id, "구조 중 조준 이동에도 실제 대상·시도 고정");
                Hold(3); await Settle();
                Check(runtime.Rescue.DisplayedState == InteractionPromptState.Hold, "구조 100%는 완료가 아님");
                Hold(1.5f); await Settle();
                InteractionHoldFeed.Raise(scene, Result(attempt, HoldOutcome.Canceled));
                await Task.Yield();
                Check(runtime.CurrentSnapshot.TargetId == id && runtime.CurrentSnapshot.Progress01 == .5f, "취소는 같은 시도·마지막 실제 진행률 보존");
                await Capture(runtime, camera, 1920, (ko ? "ko" : "en") + "-rescue-canceled");
                await Settle(); await Settle();
                InteractionHoldFeed.Raise(scene, Result(attempt, HoldOutcome.Completed)); await Settle();
                Check(!runtime.Rescue.DisplayAllowed && runtime.View.enabled, "취소한 시도의 늦은 완료·남은 진행 패킷 무시");
                foreach (var outcome in new[] { HoldOutcome.Completed, HoldOutcome.Denied })
                {
                    InteractionHoldFeed.Clear(scene, owner);
                    InteractionHoldFeed.Raise(scene, Result(++attempt, outcome)); await Task.Yield();
                    Check(runtime.Rescue.DisplayAllowed && !runtime.View.enabled, "진행 미관측 결과도 구조 전용으로 연결 " + outcome);
                    await Capture(runtime, camera, 1920, (ko ? "ko" : "en") + "-rescue-" + outcome);
                    runtime.enabled = false; runtime.enabled = true; await Settle();
                    Check(!runtime.Rescue.DisplayAllowed, "비활성 재활성에서 지난 구조 결과 재생 방지 " + outcome);
                }
            }
            ++attempt; Hold(1); await Settle();
            HudFeedbackLayout.SetCentralFeedback(scene, owner, true); await Settle();
            Check(!runtime.Rescue.GetComponentsInChildren<Transform>(true).Single(x => x.name == "RescuePrompt").gameObject.activeInHierarchy,
                "다른 중앙 결과 영역 우선순위 보존");
            HudFeedbackLayout.Release(scene, owner);
            InputFocus.Acquire(scene, owner); await Settle();
            Check(!runtime.Rescue.DisplayAllowed && !runtime.View.enabled, "메뉴 포커스는 두 표시 모두 숨김");
            InteractionHoldFeed.Raise(scene, Result(attempt, HoldOutcome.Completed));
            InputFocus.Release(scene, owner); await Settle();
            Check(!runtime.Rescue.DisplayAllowed, "메뉴에서 끝난 결과는 닫은 뒤 재생하지 않음");
            ++attempt; Hold(1); runtime.SetLocalThief(false); await Settle();
            Check(!runtime.Rescue.DisplayAllowed && runtime.View.enabled && runtime.CurrentSnapshot.Primary == "Interact",
                "집주인 속박을 도둑 구조라고 표시하지 않음");
            int subscriptions = Subscriptions(typeof(InteractionHoldFeed), "Completed");
            runtime.enabled = false;
            Check(Subscriptions(typeof(InteractionHoldFeed), "Completed") == subscriptions - 1 && !runtime.Rescue.DisplayAllowed,
                "일반·구조 단일 Feed 구독과 비활성 정리");
            runtime.enabled = true;
            Check(Subscriptions(typeof(InteractionHoldFeed), "Completed") == subscriptions, "재활성 구독 하나만 복원");
        }
    }
}
