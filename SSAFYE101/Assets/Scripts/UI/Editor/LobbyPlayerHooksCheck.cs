using System;
using System.Reflection;
using System.Linq;
using GetOut.Core;
using GetOut.Network;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GetOut.UI.Editor
{
    /// <summary>기존 로비 씬에서 UI 수명주기와 Core 계약을 검사한다. 실제 피어/입력 검사는 별도다.</summary>
    [InitializeOnLoad]
    public static class LobbyPlayerHooksCheck
    {
        private const string Key = "GetOut.UI136.Hooks.";
        private static int _frames;
        private static int _checks;

        static LobbyPlayerHooksCheck()
        {
            EditorApplication.update += Tick;
            Application.logMessageReceived += (message, stack, type) =>
            {
                if (SessionState.GetBool(Key + "Active", false) &&
                    (type == LogType.Error || type == LogType.Exception || type == LogType.Assert))
                    SessionState.SetString(Key + "Error", message);
            };
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Key + "Stopping", false)) return;
                string previous = SessionState.GetString(Key + "PreviousStart", "");
                EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous)
                    ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
                SessionState.SetBool(Key + "Stopping", false);
                EditorApplication.Exit(SessionState.GetBool(Key + "Passed", false) ? 0 : 1);
            };
        }

        public static void RunBatch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("전용 배치 검사입니다.");
            SessionState.SetString(Key + "PreviousStart", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(LobbyEnvironmentIntegrator.LobbyPath);
            EditorSceneManager.OpenScene(LobbyEnvironmentIntegrator.LobbyPath, OpenSceneMode.Single);
            SessionState.SetBool(Key + "Active", true);
            SessionState.SetBool(Key + "PendingPlay", true);
            SessionState.SetBool(Key + "Stopping", false);
            SessionState.SetString(Key + "Error", "");
            SessionState.SetString(Key + "Deadline", DateTime.UtcNow.AddMinutes(4).Ticks.ToString());
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(Key + "Active", false)) return;
            try
            {
                if (DateTime.UtcNow.Ticks > long.Parse(SessionState.GetString(Key + "Deadline", "0")))
                    throw new TimeoutException("UI 연결 검사 시간 초과");
                if (SessionState.GetBool(Key + "PendingPlay", false))
                {
                    if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
                    SessionState.SetBool(Key + "PendingPlay", false);
                    EditorApplication.EnterPlaymode();
                    return;
                }
                if (!EditorApplication.isPlaying || ++_frames < 40) return;
                string error = SessionState.GetString(Key + "Error", "");
                if (error.Length > 0) throw new InvalidOperationException(error);
                CheckHooks();
                error = SessionState.GetString(Key + "Error", "");
                if (error.Length > 0) throw new InvalidOperationException(error);
                Debug.Log($"[UI-136-HOOKS] PASS: {_checks} assertions. 실제 키 입력/Network 아바타/Host+Client 검증은 별도.");
                Stop(true);
            }
            catch (Exception exception)
            {
                Debug.LogError("[UI-136-HOOKS] FAIL: " + exception);
                Stop(false);
            }
        }

        private static void CheckHooks()
        {
            LobbyUiController ui = UnityEngine.Object.FindFirstObjectByType<LobbyUiController>();
            Check(ui != null && ui.LocalPreviewEnabled, "로비 단독 미리보기");
            int scene = ui.gameObject.scene.handle;
            const int otherScene = -136;
            object view = Field<object>(ui, "view");
            GameObject exitModal = Field<GameObject>(view, "ExitModal");
            GameObject radialWheel = Field<GameObject>(view, "RadialWheel");
            Camera camera = Field<Camera>(ui, "sceneEnvironmentCamera");
            AudioListener listener = camera.GetComponent<AudioListener>();
            Check(InputFocus.IsUiFocused(scene), "메인 메뉴 취득");
            Check(camera.enabled && listener.enabled, "초기 환경 카메라/리스너");
            Invoke(ui, "OpenExitModal");
            Invoke(ui, "HandleBackInput");
            Check(!exitModal.activeSelf && InputFocus.IsUiFocused(scene), "모달 닫아도 메뉴 포커스 유지");
            ui.PresentLobbyEntered();
            Check(InputFocus.IsUiFocused(scene), "아바타 없는 로비 버튼 허용");
            LocalAvatarCamera.SetReady(otherScene, true);
            Check(camera.enabled && listener.enabled && InputFocus.IsUiFocused(scene), "다른 씬 Ready 무시");
            LocalAvatarCamera.SetReady(scene, true);
            Check(!camera.enabled && !listener.enabled, "Ready 환경 카메라/리스너 끄기");
            camera.enabled = true;
            listener.enabled = true;
            Invoke(ui, "LateUpdate");
            Check(!camera.enabled && !listener.enabled, "외부 재활성 뒤 프레임 끝에 중복 카메라/리스너 복구");
            Check(!InputFocus.IsUiFocused(scene), "준비된 아바타 HUD는 입력을 잠그지 않음");
            CanvasGroup group = Field<GameObject>(view, "PartyLobbyScreen").GetComponent<CanvasGroup>();
            Check(!group.interactable && !group.blocksRaycasts, "조작 모드 버튼 차단");
            Check(EventSystem.current.currentSelectedGameObject == null, "조작 모드 키보드 선택 제거");
            Invoke(ui, "HandleBackInput");
            Check(InputFocus.IsUiFocused(scene) && group.interactable && group.blocksRaycasts, "Esc UI 모드");
            Invoke(ui, "OpenExitModal");
            Invoke(ui, "HandleBackInput");
            Check(!exitModal.activeSelf && InputFocus.IsUiFocused(scene), "Esc 모달 닫기 우선");
            Invoke(ui, "SetRadialVisible", true);
            Check(InputFocus.IsUiFocused(scene) && !group.interactable, "UI 모드 위 휠 취득");
            Invoke(ui, "HandleBackInput");
            Check(!radialWheel.activeSelf && InputFocus.IsUiFocused(scene), "휠 닫아도 UI 모드 유지");
            Invoke(ui, "HandleBackInput");
            Check(!InputFocus.IsUiFocused(scene) && !group.interactable, "Esc 조작 복귀");
            Invoke(ui, "SetRadialVisible", true);
            Check(InputFocus.IsUiFocused(scene), "조작 위 휠 취득");
            Invoke(ui, "SetRadialVisible", false);
            Check(!InputFocus.IsUiFocused(scene), "휠 닫기 해제");
            Invoke(ui, "SetRadialVisible", true);
            Invoke(ui, "OnApplicationFocus", false);
            Check(!radialWheel.activeSelf && !InputFocus.IsUiFocused(scene), "창 포커스 상실 시 홀드 정리");
            Invoke(ui, "SetRadialVisible", true);
            ui.enabled = false;
            ui.enabled = true;
            Check(!radialWheel.activeSelf && !InputFocus.IsUiFocused(scene), "비활성 동안 놓친 홀드 정리");
            object external = new object();
            InputFocus.Acquire(scene, external);
            Invoke(ui, "HandleBackInput");
            Invoke(ui, "HandleBackInput");
            Check(InputFocus.IsUiFocused(scene), "외부 요청 유지");
            InputFocus.Release(scene, external);
            Check(!InputFocus.IsUiFocused(scene), "UI 요청 누수 없음");
            CheckDynamicLoadout(ui, view, scene);
            ui.PresentCountdownTick(3);
            Check(InputFocus.IsUiFocused(scene) && !group.interactable, "카운트다운 로컬 잠금");
            Invoke(ui, "HandleBackInput");
            Check(InputFocus.IsUiFocused(scene), "Esc 카운트다운 우회 불가");
            ui.PresentCountdownAborted(CountdownAbortReason.NotEnoughPlayers);
            Check(!InputFocus.IsUiFocused(scene), "카운트다운 취소 복원");
            ui.PresentGameSceneTransitionRequested();
            Check(InputFocus.IsUiFocused(scene), "씬 이동 중 잠금");
            // 씬 전환 실패: 전환 오버레이가 켜진 뒤에 카운트다운 중단이 온다 (S15P21E101-459 후속).
            // Network 의 새 사유(SceneTransitionFailed)는 동기화 전이라 기존 값으로 같은 순서만 재현한다.
            ui.PresentCountdownAborted(CountdownAbortReason.NotEnoughPlayers);
            Check(!Field<GameObject>(view, "TransitionOverlay").activeSelf && !InputFocus.IsUiFocused(scene),
                "씬 전환 실패 취소가 전환 오버레이를 내리고 조작을 복원");
            ui.PresentGameSceneTransitionRequested();
            Check(InputFocus.IsUiFocused(scene), "씬 이동 중 잠금 (재진입 전)");
            ui.PresentLobbyEntered();
            Check(!InputFocus.IsUiFocused(scene), "재진입 UI 모드 초기화");
            LocalAvatarCamera.SetReady(otherScene, false);
            Check(!camera.enabled && !listener.enabled, "다른 씬 Lost 무시");
            LocalAvatarCamera.SetReady(scene, false);
            Check(camera.enabled && listener.enabled && InputFocus.IsUiFocused(scene), "Lost 환경/버튼 복원");
            ui.enabled = false;
            Check(!InputFocus.IsUiFocused(scene), "OnDisable 해제");
            LocalAvatarCamera.SetReady(scene, true);
            ui.enabled = true;
            Check(!camera.enabled && !listener.enabled && !InputFocus.IsUiFocused(scene), "늦은 구독 IsReady 초기 동기화");
            Invoke(ui, "HandleBackInput");
            ui.enabled = false;
            Check(!InputFocus.IsUiFocused(scene), "UI 모드 중 비활성 해제");
            ui.enabled = true;
            Check(InputFocus.IsUiFocused(scene), "재활성 시 UI 모드 복원");
            UnityEngine.Object.DestroyImmediate(ui.gameObject);
            Check(!InputFocus.IsUiFocused(scene), "파괴 시 해제");
            LocalAvatarCamera.SetReady(scene, false);
        }

        private static void CheckDynamicLoadout(LobbyUiController ui, object view, int scene)
        {
            ui.SetLocalPreviewEnabled(false);
            GameObject wheel = Field<GameObject>(view, "RadialWheel");
            RectTransform hitArea = Field<RectTransform>(view, "RadialWheelHitArea");
            GameObject trapHud = Field<GameObject>(view, "TrapHintRoot");
            WeaponSlotState[] weapons = { new WeaponSlotState(0, "TranquilizerGun", 125, 1000, false) };
            TrapSlotState[] traps = Enumerable.Range(0, 12)
                .Select(index => new TrapSlotState(index, new[] { "Lego", "Banana", "Slime" }[index % 3],
                    index + 1, index == 11 ? int.MaxValue : 100 + index, false)).ToArray();

            foreach (int count in new[] { 0, 1, 3, 9, 12 })
            {
                ui.PresentLoadout(weapons, traps.Take(count).ToArray());
                Transform[] slots = hitArea.Cast<Transform>().Where(child => child.name.StartsWith("Slot_")).ToArray();
                Check(slots.Count(slot => slot.gameObject.activeSelf) == count, $"동적 목록 {count}개 표시");
                Check(trapHud.activeSelf == (count > 0), $"동적 목록 {count}개 HUD 가시성");
                for (int index = 0; index < count; index++)
                {
                    Transform slot = hitArea.Find($"Slot_{index + 1}");
                    TMP_Text label = slot.Find("Content/Count").GetComponent<TMP_Text>();
                    Check(label.text == $"{traps[index].RemainingCount} / {traps[index].MaxCount}",
                        $"목록 {count}개 중 슬롯 {index + 1} 실제 수량 유지");
                    Check(slot.GetSiblingIndex() < hitArea.Find("Center").GetSiblingIndex(), "중앙 안내 그리기 순서 유지");
                    if (count > 1)
                    {
                        Type layout = typeof(LobbyRadialSegmentGraphic).Assembly.GetType("GetOut.UI.LobbyRadialLayout");
                        object[] angles = { count, 0, index, 0f, 0f };
                        layout.GetMethod("GetAngles").Invoke(null, angles);
                        float radians = (float)angles[3] * Mathf.Deg2Rad;
                        Vector2 point = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * 220f;
                        int hit = (int)layout.GetMethod("HitTest").Invoke(null, new object[] { point, count, 0 });
                        Check(hit == index, $"목록 {count}개 중 슬롯 {index + 1} 조각 중심 입력 판정");
                        Check(Mathf.Approximately((float)angles[4], 360f / count), $"목록 {count}개 모든 조각의 균등 각도 유지");
                    }
                }
                Invoke(ui, "SetRadialVisible", true);
                Check(wheel.activeSelf == (count > 1), $"동적 목록 {count}개 선택 휠 열기");
                Invoke(ui, "SetRadialVisible", false);
                Check(!InputFocus.IsUiFocused(scene), $"동적 목록 {count}개 휠 포커스 누수 없음");
            }

            Transform lastSlot = hitArea.Find("Slot_12");
            ui.PresentLoadout(weapons, traps.Take(3).ToArray());
            ui.PresentLoadout(weapons, traps);
            Check(hitArea.Find("Slot_12") == lastSlot && hitArea.Cast<Transform>().Count(child => child.name.StartsWith("Slot_")) == 12,
                "목록 축소 후 확대 시 슬롯 재사용");
            object weaponHud = Field<object>(view, "WeaponHud");
            Check(Field<TMP_Text>(weaponHud, "CountLabel").text == "125 / 1000", "탄약 공급값 및 자릿수 유지");

            Invoke(ui, "SetRadialVisible", true);
            typeof(LobbyUiController).GetField("radialHoverIndex", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(ui, 11);
            ui.PresentLoadout(weapons, traps);
            Check(Field<TMP_Text>(view, "RadialCenterCount").text.Contains("12 / 2147483647"),
                "데이터 갱신 시 선택 장비가 아닌 호버 후보의 중앙 수량 유지");
            Invoke(ui, "CommitRadialSelection");
            Check(Field<int>(ui, "selectedTrapIndex") == 11, "8번째 이후 슬롯 선택 가능");
            ui.PresentLoadout(weapons, traps.Take(3).ToArray());
            Check(wheel.activeSelf && Field<int>(ui, "radialHoverIndex") == -1 && Field<int>(ui, "selectedTrapIndex") == 2,
                "휠 열린 중 목록 축소 시 사라진 호버 취소 및 선택 범위 보정");
            Check(Field<TMP_Text>(view, "RadialCenterCount").text == string.Empty, "취소 호버의 중앙에 이전 수량을 남기지 않음");
            ui.PresentLoadout(weapons, traps.Take(1).ToArray());
            Check(!wheel.activeSelf && !InputFocus.IsUiFocused(scene) && trapHud.activeSelf,
                "1개로 축소 시 HUD 유지, 휠 닫기 및 포커스 해제");
            ui.PresentLoadout(weapons, traps);
            Invoke(ui, "SetRadialVisible", true);
            ui.PresentLoadout(weapons, Array.Empty<TrapSlotState>());
            Check(!wheel.activeSelf && !trapHud.activeSelf && !InputFocus.IsUiFocused(scene),
                "빈 목록 수신 시 휠·HUD 숨김과 입력 포커스 해제");

            ui.PresentLoadout(weapons, traps);
            Invoke(ui, "OpenExitModal");
            Invoke(ui, "SetRadialVisible", true);
            ui.PresentLoadout(weapons, Array.Empty<TrapSlotState>());
            Check(!wheel.activeSelf && InputFocus.IsUiFocused(scene), "빈 목록으로 휠을 닫아도 확인 모달 포커스 유지");
            Invoke(ui, "HandleBackInput");
            Check(!InputFocus.IsUiFocused(scene), "남은 확인 모달을 닫으면 포커스 해제");
            object external = new object();
            InputFocus.Acquire(scene, external);
            ui.PresentLoadout(weapons, traps);
            Invoke(ui, "SetRadialVisible", true);
            ui.PresentLoadout(weapons, Array.Empty<TrapSlotState>());
            Check(InputFocus.IsUiFocused(scene), "빈 목록 처리 시 외부 포커스 요청 유지");
            InputFocus.Release(scene, external);
            Check(!InputFocus.IsUiFocused(scene), "외부 요청 해제 뒤 UI 포커스 누수 없음");
            ui.SetLocalPreviewEnabled(true);
        }

        private static T Field<T>(object target, string name)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            FieldInfo field = target.GetType().GetField(name, flags);
            return (T)(field != null ? field.GetValue(target) : target.GetType().GetProperty(name, flags).GetValue(target));
        }

        private static void Invoke(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, args);

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            _checks++;
            Debug.Log("[UI-136-HOOKS] OK: " + message);
        }

        private static void Stop(bool passed)
        {
            SessionState.SetBool(Key + "Active", false);
            SessionState.SetBool(Key + "Passed", passed);
            SessionState.SetBool(Key + "Stopping", true);
            EditorApplication.ExitPlaymode();
        }
    }
}
