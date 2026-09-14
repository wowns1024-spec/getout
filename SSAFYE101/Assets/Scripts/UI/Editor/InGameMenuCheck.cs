using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using GetOut.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GetOut.UI.Editor
{
    [InitializeOnLoad]
    public static class InGameMenuCheck
    {
        private const string Key = "GetOut.UI382.Check.";
        private static int _checks;
        private sealed class Source : IInGameMenuSource
        {
            private Action _changed;
            public InGameMenuSnapshot CurrentSnapshot { get; private set; }
            public event Action Changed { add => _changed += value; remove => _changed -= value; }
            public int Subscribers => _changed?.GetInvocationList().Length ?? 0;
            public int Requests { get; private set; }
            public InGameMenuAction LastAction { get; private set; }
            public void Publish(InGameMenuSnapshot snapshot, bool notify = true) { CurrentSnapshot = snapshot; if (notify) _changed?.Invoke(); }
            public void Request(InGameMenuAction action) { Requests++; LastAction = action; }
        }
        static InGameMenuCheck()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (!SessionState.GetBool(Key + "Active", false)) return;
                if (state == PlayModeStateChange.EnteredPlayMode) RunChecks();
                if (state != PlayModeStateChange.EnteredEditMode) return;
                string previous = SessionState.GetString(Key + "PreviousStart", "");
                EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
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
            SessionState.SetBool(Key + "Active", true); SessionState.SetBool(Key + "Passed", false);
            EditorApplication.EnterPlaymode();
        }
        // 고정 문구와 역할 예시는 실제 Localization/권한/보상/설정 서비스가 아니다.
        private static InGameMenuSnapshot State(string state, bool ko = true)
        {
            string Copy(string korean, string english) => ko ? korean : english;
            var s = new InGameMenuSnapshot {
                Available = true, InputEnabled = state != "unavailable", InputSceneHandle = SceneManager.GetActiveScene().handle,
                ContextId = "offline-match", PolicyRevision = "policy-1", ReduceMotion = state == "reduced",
                CanOpenSettings = true, CanLeave = true, CanQuit = true,
                Title = Copy("게임 메뉴", "Game menu"), Warning = Copy("메뉴를 열어도\n경기는 계속됩니다.", "The match continues\nwhile this menu is open."),
                ContinueLabel = Copy("계속하기", "Continue"), SettingsLabel = Copy("설정", "Settings"), LeaveLabel = Copy("경기 나가기", "Leave match"), QuitLabel = Copy("게임 종료", "Quit game"),
                BackBinding = "Esc", CloseLabel = Copy("닫기", "Close"), CancelLabel = Copy("취소", "Cancel"),
                LeaveTitle = Copy("경기에서 나갈까요?", "Leave this match?"), QuitTitle = Copy("게임을 종료할까요?", "Quit the game?"),
                LeaveDescription = Copy("방장이 나가면 현재 세션이 종료됩니다.\n결과가 확정되지 않으면 모든 플레이어의 재화와 랭킹 보상이 지급되지 않을 수 있습니다.", "If the host leaves, the current session ends.\nIf results are not finalized, currency and ranking rewards may not be granted to any player."),
                QuitDescription = Copy("방장이 게임을 종료하면 현재 세션도 종료됩니다.\n결과가 확정되지 않으면 모든 플레이어의 재화와 랭킹 보상이 지급되지 않을 수 있습니다.", "If the host quits, the current session also ends.\nIf results are not finalized, currency and ranking rewards may not be granted to any player.")
            };
            if (state == "participant") s.LeaveDescription = Copy("현재 경기에서 나갑니다. 이 안내는 참가자 공급 문구의 표시 예시입니다.", "Leave the current match. This is an example of supplied participant copy.");
            if (state == "unknown") { s.LeaveDescription = s.QuitDescription = ""; s.BackBinding = ""; }
            if (state == "unready") s.InputSceneHandle = null;
            return s;
        }
        private static async void RunChecks()
        {
            _checks = 0; string error = null;
            Application.LogCallback log = (message, stack, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error ??= message; };
            Application.logMessageReceived += log;
            try
            {
                await Until(() => SceneManager.GetActiveScene().path == BootstrapSceneSetup.LobbyPath, "실제 Bootstrap Play → Lobby");
                var load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath, LoadSceneMode.Single); await Until(() => load.isDone, "오프라인 Game Main");
                Check(UnityEngine.Object.FindObjectsByType<InGameMenuView>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 0, "제품 자동 생성·가짜 공급 없음");
                var camera = Camera.main; Check(camera != null, "맵 카메라");
                var eventSystem = EventSystem.current; GameObject eventFixture = null;
                if (eventSystem == null) { eventFixture = new GameObject("OfflineMenuEvents", typeof(EventSystem)); eventSystem = eventFixture.GetComponent<EventSystem>(); }
                var root = new GameObject("OfflineMenuFixture"); root.SetActive(false);
                var hud = root.AddComponent<InGameMenuView>(); var source = new Source(); source.Publish(State("base")); hud.Bind(source);
                Check(source.Subscribers == 0, "비활성 생성·Bind 안전"); root.SetActive(true); Check(source.Subscribers == 1, "활성화 단일 구독");
                int scene = SceneManager.GetActiveScene().handle; var otherOwner = new object(); InputFocus.Acquire(scene, otherOwner);
                int openEvents = 0; hud.OpenChanged += _ => openEvents++;
                hud.Open(); Check(hud.IsOpen && eventSystem.currentSelectedGameObject == hud.ContinueButton.gameObject, "즉시 메뉴 Scope·계속하기 포커스");
                await Until(() => hud.PanelAlpha == 1, "승인 메뉴 진입 완료"); hud.Open(); hud.Bind(source);
                Check(openEvents == 1 && source.Subscribers == 1 && hud.PanelAlpha == 1, "중복 열기/Bind·모션 재시작 없음");
                hud.RequestLeave(); Check(hud.ConfirmationVisible && eventSystem.currentSelectedGameObject == hud.CancelButton.gameObject, "확인창 초기 취소 포커스");
                hud.Confirm(); Check(source.Requests == 0, "진입 프레임 즉시 실행 차단");
                ExecuteEvents.Execute(hud.CancelButton.gameObject, new AxisEventData(eventSystem) { moveDir = MoveDirection.Right }, ExecuteEvents.moveHandler);
                Check(eventSystem.currentSelectedGameObject == hud.ConfirmButton.gameObject, "확인창 내부 방향 이동");
                eventSystem.SetSelectedGameObject(hud.ContinueButton.gameObject); await Task.Yield(); await Task.Yield();
                Check(eventSystem.currentSelectedGameObject == hud.CancelButton.gameObject, "모달 바깥 선택 복원");
                hud.HandleBack(); hud.HandleBack(); Check(hud.IsOpen && !hud.ConfirmationVisible, "같은 입력 중복 취소→닫기 방지");
                Check(eventSystem.currentSelectedGameObject == hud.LeaveButton.gameObject, "취소 후 원래 액션 포커스");
                await Task.Yield(); hud.HandleBack(); Check(!hud.IsOpen && InputFocus.IsUiFocused(scene), "퇴장 Fade 중 입력 잠금 유지");
                await Until(() => hud.PanelAlpha == 0, "퇴장 완료"); Check(InputFocus.IsUiFocused(scene), "다른 UI 포커스 보존"); InputFocus.Release(scene, otherOwner);
                Check(!InputFocus.IsUiFocused(scene), "본인 포커스 정확히 반환");
                float previousScale = Time.timeScale;
                try { Time.timeScale = 0; hud.Open(); await Until(() => hud.PanelAlpha == 1, "정지 시간에서도 UI 진입"); hud.Close(); await Until(() => hud.PanelAlpha == 0, "정지 시간에서도 UI 퇴장"); Check(Time.timeScale == 0, "TimeScale 변경 없음"); }
                finally { Time.timeScale = previousScale; }
                hud.Open(); hud.RequestSettings(); Check(source.Requests == 1 && source.LastAction == InGameMenuAction.Settings, "설정 진입 요청 계약");
                hud.SetSettingsVisible(true); await Task.Yield(); hud.HandleBack(); Check(hud.IsOpen && hud.SettingsVisible && InputFocus.IsUiFocused(scene), "설정 내부 Back 우선 소비·메뉴 중복 종료 없음");
                hud.SetSettingsVisible(false); Check(eventSystem.currentSelectedGameObject == hud.SettingsButton.gameObject, "설정 복귀 포커스");
                hud.RequestQuit(); var changed = State("base"); changed.PolicyRevision = "policy-2"; source.Publish(changed);
                Check(!hud.ConfirmationVisible && source.Requests == 1, "정책 변경 재확인 필요");
                hud.RequestLeave(); await Task.Yield(); changed.CanLeave = false; source.Publish(changed, false); hud.Confirm();
                Check(source.Requests == 1, "알림 누락 최신 권한 재검사");
                source.Publish(State("base")); hud.CancelConfirmation(); hud.RequestLeave(); await Task.Yield();
                changed = State("base"); changed.InputSceneHandle = scene + 10000; source.Publish(changed, false); hud.Confirm();
                Check(source.Requests == 1, "알림 누락 입력 씬 변경 요청 차단");
                source.Publish(State("base")); hud.CancelConfirmation(); hud.RequestQuit(); await Task.Yield(); hud.Confirm(); hud.Confirm();
                Check(source.Requests == 2 && source.LastAction == InGameMenuAction.QuitGame && !hud.ConfirmButton.interactable, "최종 요청 한 번·중복 실행 차단");
                changed = State("base"); changed.Available = false; source.Publish(changed);
                Check(!hud.IsOpen && !InputFocus.IsUiFocused(scene), "실행 결과 종료 알림 정리");
                source.Publish(State("unknown")); hud.Open(); Check(!hud.LeaveButton.interactable && !hud.QuitButton.interactable && !Part(hud, "MenuBackKeycap").activeSelf, "미수신 위험 설명·키 임의 대체 없음");
                source.Publish(State("base")); hud.enabled = false; Check(source.Subscribers == 0 && !InputFocus.IsUiFocused(scene), "비활성 구독/입력 해제");
                hud.enabled = true; Check(!hud.IsOpen && source.Subscribers == 1, "재활성 자동 재열림 없음");
                var old = source; source = new Source(); source.Publish(State("base")); hud.Bind(source); Check(old.Subscribers == 0 && source.Subscribers == 1, "공급자 교체");
                hud.Open(); changed = State("base"); changed.ContextId = "next-match"; source.Publish(changed); Check(!hud.IsOpen && !InputFocus.IsUiFocused(scene), "경기 경계 정리");
                Check(hud.GetComponentsInChildren<RawImage>(true).All(g => g.texture != null), "경고·Hover 실 에셋 연결");
                Check(!hud.ConfirmButton.GetComponentsInChildren<RawImage>(true).Any(), "Danger Hover 화살표 없음");
                var directory = Path.GetFullPath("../docs/ui_ux/S382_review/captures"); Directory.CreateDirectory(directory);
                var report = new StringBuilder("S382 실제 Bootstrap Play → Lobby → 오프라인 Game Main + Editor 공급 상태. 실제 경기/관전/설정 서비스/퇴장/종료/물리 키/네트워크 검증 아님.\n");
                int captures = 0;
                foreach (bool ko in new[] { true, false })
                foreach (string state in new[] { "base", "hover", "focus", "pressed", "leave", "quit", "participant", "unavailable", "unknown", "reduced", "unready", "settings-return" })
                foreach (int width in new[] { 1920, 1440, 2560 })
                {
                    hud.Bind(null); source.Publish(State("base", ko)); hud.Bind(source); hud.Open();
                    var s = State(state, ko); source.Publish(s);
                    if (state != "unready") await Until(() => hud.PanelAlpha == 1, "캡처 메뉴 안정");
                    if (state == "leave" || state == "participant") hud.RequestLeave();
                    if (state == "quit") hud.RequestQuit();
                    if (state == "settings-return") { hud.SetSettingsVisible(true); hud.SetSettingsVisible(false); }
                    if (state == "focus") eventSystem.SetSelectedGameObject(hud.LeaveButton.gameObject);
                    if (state == "hover" || state == "pressed") ExecuteEvents.Execute(hud.SettingsButton.gameObject, new PointerEventData(eventSystem), ExecuteEvents.pointerEnterHandler);
                    if (state == "pressed") ExecuteEvents.Execute(hud.SettingsButton.gameObject, new PointerEventData(eventSystem), ExecuteEvents.pointerDownHandler);
                    double until = Time.unscaledTimeAsDouble + .22; await Until(() => Time.unscaledTimeAsDouble >= until, "공통 피드백 안정");
                    string file = $"{(ko ? "ko" : "en")}-{state}-{width}.png";
                    await Capture(hud, camera, width, 1080, Path.Combine(directory, file), state != "unready");
                    report.AppendLine(file); captures++;
                    ExecuteEvents.Execute(hud.SettingsButton.gameObject, new PointerEventData(eventSystem), ExecuteEvents.pointerExitHandler);
                }
                hud.Bind(null); Check(source.Subscribers == 0 && !InputFocus.IsUiFocused(scene), "공급 해제 정리");
                hud.Bind(source); hud.Open(); UnityEngine.Object.Destroy(hud.gameObject); await Task.Yield(); await Task.Yield();
                Check(source.Subscribers == 0 && !InputFocus.IsUiFocused(scene), "파괴 구독/입력 정리");
                if (eventFixture != null) UnityEngine.Object.Destroy(eventFixture);
                Check(error == null, "실행 오류 없음: " + error);
                string result = $"[UI-382] PASS {_checks} checks, {captures} captures. 메뉴·확인창·입력 Scope 오프라인 검사이며 실제 서비스/물리 입력/멀티플레이 미검증.";
                report.AppendLine(result); File.WriteAllText(Path.Combine(directory, "checks.txt"), report.ToString()); Debug.Log(result); SessionState.SetBool(Key + "Passed", true);
            }
            catch (Exception exception) { Debug.LogError("[UI-382] FAIL " + exception); }
            finally { Application.logMessageReceived -= log; EditorApplication.ExitPlaymode(); }
        }
        private static GameObject Part(InGameMenuView hud, string name) => hud.GetComponentsInChildren<Transform>(true).Single(t => t.name == name).gameObject;
        private static void Check(bool condition, string name) { if (!condition) throw new InvalidOperationException(name); _checks++; }
        private static async Task Until(Func<bool> ready, string name)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 45;
            while (!ready()) { if (Time.realtimeSinceStartupAsDouble > deadline) throw new TimeoutException(name); await Task.Yield(); }
            Check(true, name);
        }
        private static async Task Capture(InGameMenuView hud, Camera camera, int width, int height, string path, bool visible)
        {
            var canvas = hud.HudCanvas;
            var previousMode = canvas.renderMode;
            var previousCamera = canvas.worldCamera;
            float previousPlane = canvas.planeDistance;
            var previousTarget = camera.targetTexture;
            float previousAspect = camera.aspect;
            int previousMask = camera.cullingMask;
            var transforms = hud.GetComponentsInChildren<Transform>(true);
            var layers = transforms.Select(child => child.gameObject.layer).ToArray();
            var overlayObject = new GameObject("OfflineHudCaptureCamera", typeof(Camera));
            var overlay = overlayObject.GetComponent<Camera>();
            overlay.transform.SetPositionAndRotation(camera.transform.position, camera.transform.rotation);
            overlay.enabled = false;
            overlay.clearFlags = CameraClearFlags.SolidColor;
            overlay.cullingMask = 1 << 31;
            overlay.nearClipPlane = 0.1f;
            var previousActive = RenderTexture.active;
            var target = RenderTexture.GetTemporary(width, height, 24);
            var mapTarget = RenderTexture.GetTemporary(width, height, 24);
            var backgroundObject = new GameObject("OfflineMapRender", typeof(RectTransform), typeof(RawImage));
            backgroundObject.layer = 31;
            var background = backgroundObject.GetComponent<RawImage>();
            background.raycastTarget = false;
            background.texture = mapTarget;
            background.rectTransform.SetParent(canvas.transform, false);
            background.rectTransform.SetAsFirstSibling();
            background.rectTransform.anchorMin = Vector2.zero;
            background.rectTransform.anchorMax = Vector2.one;
            background.rectTransform.offsetMin = background.rectTransform.offsetMax = Vector2.zero;
            Texture2D pixels = null;
            try
            {
                camera.targetTexture = mapTarget;
                camera.aspect = (float)width / height;
                camera.cullingMask = previousMask & ~(1 << 31);
                foreach (var child in transforms) child.gameObject.layer = 31;
                overlay.targetTexture = target;
                overlay.aspect = camera.aspect;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = overlay;
                canvas.planeDistance = 1;
                typeof(CanvasScaler).GetMethod("Handle", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(canvas.GetComponent<CanvasScaler>(), null);
                Canvas.ForceUpdateCanvases();
                // 새 카메라와 Canvas 연결이 렌더 루프에 반영된 뒤 캡처한다.
                await Task.Yield();
                await Task.Yield();
                Canvas.ForceUpdateCanvases();
                Check(hud.IsOpen == visible, "메뉴 가시 상태");
                foreach (var label in hud.GetComponentsInChildren<TMP_Text>())
                {
                    label.ForceMeshUpdate();
                    Check(!label.isTextOverflowing, $"문구 영역 {Path.GetFileName(path)}/{label.name}: {label.rectTransform.rect.size}/{label.preferredWidth},{label.preferredHeight}");
                    Check(label.preferredHeight <= label.rectTransform.rect.height + .2f, "세로 글리프 잘림 없음: " + label.name);
                }
                // 제품의 Overlay 순서를 재현한다. 색보정 완료된 맵을 배경으로 놓고 제품 HUD를 마지막에 렌더한다.
                camera.Render();
                overlay.Render();
                RenderTexture.active = target;
                pixels = new Texture2D(width, height, TextureFormat.RGBA32, false);
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                pixels.Apply();
                if (visible)
                {
                    foreach (string part in new[] { "InGameMenuPanel", "MenuConfirmationDialog" })
                    {
                        var obj = Part(hud, part); if (!obj.activeInHierarchy) continue;
                        var corners = new Vector3[4]; obj.GetComponent<RectTransform>().GetWorldCorners(corners);
                        var bottomLeft = overlay.WorldToScreenPoint(corners[0]); var topRight = overlay.WorldToScreenPoint(corners[2]);
                        Check(bottomLeft.x >= 0 && bottomLeft.y >= 0 && topRight.x <= width && topRight.y <= height, "화면 경계 " + part + "/" + Path.GetFileName(path));
                    }
                }
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget;
                camera.aspect = previousAspect;
                camera.cullingMask = previousMask;
                for (int i = 0; i < transforms.Length; i++)
                    if (transforms[i] != null) transforms[i].gameObject.layer = layers[i];
                canvas.renderMode = previousMode;
                canvas.worldCamera = previousCamera;
                canvas.planeDistance = previousPlane;
                RenderTexture.active = previousActive;
                overlay.targetTexture = null;
                background.texture = null;
                backgroundObject.SetActive(false);
                UnityEngine.Object.Destroy(backgroundObject);
                RenderTexture.ReleaseTemporary(target);
                RenderTexture.ReleaseTemporary(mapTarget);
                if (pixels != null) UnityEngine.Object.Destroy(pixels);
                UnityEngine.Object.Destroy(overlayObject);
            }
        }
    }
}
