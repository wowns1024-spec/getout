using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GetOut.UI.Editor
{
    [InitializeOnLoad]
    public static class InteractionPromptCheck
    {
        private const string Key = "GetOut.UI358.Check.";
        private static int _checks;
        private sealed class Source : IInteractionPromptSource
        {
            public InteractionPromptSnapshot CurrentSnapshot { get; private set; }
            public event Action Changed;
            public event Action<InteractionPromptSnapshot> Feedback;
            public int Subscribers => (Changed?.GetInvocationList().Length ?? 0) + (Feedback?.GetInvocationList().Length ?? 0);
            public void Publish(InteractionPromptSnapshot snapshot) { CurrentSnapshot = snapshot; Changed?.Invoke(); }
            public void Emit(InteractionPromptSnapshot snapshot) => Feedback?.Invoke(snapshot);
        }
        static InteractionPromptCheck()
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
            foreach (string name in new[] { "prompt-success", "prompt-error" })
            {
                var importer = AssetImporter.GetAtPath("Assets/UI/Resources/UI/Icons/" + name + ".png") as TextureImporter;
                if (importer == null) throw new InvalidOperationException("승인 아이콘 누락: " + name);
                if (importer.mipmapEnabled || !importer.alphaIsTransparency || importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.mipmapEnabled = false;
                    importer.alphaIsTransparency = true;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.SaveAndReimport();
                }
            }
            BootstrapSceneSetup.ValidateEntryScene();
            SessionState.SetString(Key + "PreviousStart", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath, OpenSceneMode.Single);
            SessionState.SetBool(Key + "Active", true);
            SessionState.SetBool(Key + "Passed", false);
            EditorApplication.EnterPlaymode();
        }

        // 실제 Localization과 바인딩은 S359의 책임이다. 이 고정 문구와 값은 Editor에만 둔다.
        private static InteractionPromptSnapshot State(string name, bool korean = true, string target = "safe")
        {
            return name switch
            {
                "hidden" => default,
                "hold" => new(target, InteractionPromptState.Hold, "F", korean ? "길게 누르기" : "Hold", korean ? "· 동료 구조" : "· Rescue teammate", .5f),
                "waiting" => new(target, InteractionPromptState.Hold, "F", korean ? "길게 누르기" : "Hold", korean ? "· 동료 구조" : "· Rescue teammate", 0),
                "unknown" => new(target, InteractionPromptState.Hold, "F", korean ? "진행률 확인 중" : "Waiting for progress", korean ? "· 동료 구조" : "· Rescue teammate"),
                "disabled" => new(target, InteractionPromptState.Disabled, "E", korean ? "열 수 없음" : "Cannot open", korean ? "· 열쇠 필요" : "· Key required"),
                "complete" => new(target, InteractionPromptState.Complete, "", korean ? "완료" : "Complete", "", 1),
                "error" => new(target, InteractionPromptState.Error, "", korean ? "실패 · 권한이 없습니다" : "Failed · Permission denied", ""),
                "interrupted" => new(target, InteractionPromptState.Interrupted, "F", korean ? "중단됨" : "Interrupted", korean ? "· 동료 구조" : "· Rescue teammate", .5f),
                "long" => new(target, InteractionPromptState.Available, "Left Shift", korean ? "상호작용" : "Interact", korean ? "· 정원 창고의 잠긴 보관함" : "· Locked storage container in the garden shed"),
                _ => new(target, InteractionPromptState.Available, "E", korean ? "열기" : "Open", korean ? "· 금고" : "· Safe")
            };
        }

        private static void CheckPresentation()
        {
            var p = new InteractionPromptPresentation();
            Check(p.Alpha == 0 && p.Displayed.State == InteractionPromptState.Hidden, "초기 숨김");
            p.SetCurrent(State("normal")); p.Advance(.05f);
            Check(Mathf.Abs(p.Alpha - .5f) < .01f, "100ms Fade In");
            p.Advance(.05f); Check(p.Alpha == 1, "Fade In 완료");
            p.SetCurrent(State("normal", true, "new")); p.Advance(.04f);
            Check(p.Displayed.TargetId == "safe", "새 대상 80ms 안정화 전 유지");
            p.SetCurrent(State("normal", true, "third")); p.Advance(.04f);
            Check(p.Displayed.TargetId == "safe", "대상 흔들림 안정화 재시작");
            p.Advance(.04f); p.Advance(.04f);
            Check(p.Displayed.TargetId == "third", "안정화 후 콘텐츠 전환");
            p.Reset(); p.ReduceMotion = true;
            p.SetCurrent(State("hold")); p.Advance(0);
            Check(p.Displayed.Progress01 == .5f && p.Alpha == 1, "Reduce Motion 즉시 표시·진행률 공급값");
            p.SetCurrent(State("hold").WithProgress(1)); p.Advance(0);
            Check(p.Displayed.State == InteractionPromptState.Hold && p.Displayed.Progress01 == 1, "100%가 성공을 자체 확정하지 않음");
            p.ShowFeedback(State("interrupted")); p.SetCurrent(State("waiting")); p.Advance(.39f);
            Check(p.Displayed.State == InteractionPromptState.Interrupted && p.Displayed.Progress01 == .5f, "중단 400ms·전달 진행률 고정");
            p.Advance(.02f); Check(p.Displayed.State == InteractionPromptState.Hold && p.Displayed.Progress01 == 0, "중단 뒤 최신 공급값으로 복귀");
            p.ShowFeedback(State("error")); p.SetCurrent(State("disabled")); p.Advance(.99f);
            Check(p.Displayed.State == InteractionPromptState.Error, "실패 1초 유지");
            p.Advance(.02f); Check(p.Displayed.State == InteractionPromptState.Disabled, "실패 뒤 현재 Disabled 복귀");
            p.ShowFeedback(State("complete")); p.Advance(.39f);
            Check(p.Displayed.State == InteractionPromptState.Complete, "완료 확인 400ms");
            p.Advance(.02f); Check(p.Displayed.State == InteractionPromptState.Hidden && p.Alpha == 0, "완료 이후 숨김");
            p.SetCurrent(State("hold")); p.Advance(0); p.ReduceMotion = false;
            p.ShowFeedback(State("complete")); p.Advance(.13f);
            Check(p.Displayed.State == InteractionPromptState.Hold && p.Displayed.Progress01 == 1, "확정 완료 140ms 진행 막대 강조");
            p.Advance(.02f); Check(p.Displayed.State == InteractionPromptState.Complete, "강조 뒤 완료 아이콘");
            p.Advance(.4f); p.Advance(.08f); Check(p.Alpha == 0, "완료 퇴장 Fade");
            p.ReduceMotion = true; p.SetCurrent(State("normal")); p.Advance(0);
            p.ShowFeedback(State("error", true, "old"));
            Check(p.Displayed.State == InteractionPromptState.Available, "이전 대상의 늦은 결과 무시");
            p.ShowFeedback(State("error")); p.SetCurrent(default); p.Advance(0);
            Check(p.Displayed.State == InteractionPromptState.Hidden, "대상 상실이 피드백보다 우선");
            p.SetCurrent(State("normal")); p.Advance(0); p.SetCurrent(State("normal", false, "other")); p.Advance(.04f);
            Check(p.Displayed.TargetId == "safe", "Reduce Motion에도 대상 안정화 유지");
            p.Advance(.041f); Check(p.Displayed.TargetId == "other", "안정화 뒤 즉시 교체");
            p.ReduceMotion = false; p.SetCurrent(default); p.Advance(.04f);
            Check(p.Alpha > 0 && p.Alpha < 1, "80ms Fade Out");
            p.Reset(); Check(p.Alpha == 0 && p.ContentAlpha == 1, "Reset 잔상·애니메이션 제거");
            p.ReduceMotion = true;
            p.SetCurrent(State("interrupted")); p.Advance(.39f);
            Check(p.Displayed.State == InteractionPromptState.Interrupted, "늦은 구독 결과 Snapshot 직접 표시");
            p.Advance(.02f);
            Check(p.Displayed.State == InteractionPromptState.Hidden, "취소 문구를 일반 Available 안내로 재사용하지 않음");
        }

        private static async void RunChecks()
        {
            _checks = 0;
            string error = null;
            Application.LogCallback log = (message, stack, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error ??= message; };
            Application.logMessageReceived += log;
            try
            {
                CheckPresentation();
                await Until(() => SceneManager.GetActiveScene().path == BootstrapSceneSetup.LobbyPath, "Bootstrap → Lobby");
                var load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath, LoadSceneMode.Single);
                await Until(() => load.isDone, "오프라인 Game Main");
                Check(UnityEngine.Object.FindObjectsByType<InteractionPromptView>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 0, "제품 자동 생성·가짜 데이터 없음");
                var camera = Camera.main;
                Check(camera != null && camera.gameObject.scene.path == BootstrapSceneSetup.GamePath, "실제 맵 카메라");
                foreach (string name in new[] { "prompt-success", "prompt-error" }) Check(LobbyUiResources.LoadUiIcon(name) != null, "Figma 원본 아이콘 " + name);
                var hud = new GameObject("OfflineInteractionPromptFixture").AddComponent<InteractionPromptView>();
                hud.ReduceMotion = true;
                var source = new Source(); hud.Bind(source);
                Check(source.Subscribers == 2, "값·피드백 구독");
                source.Publish(State("normal")); await Until(() => Text(hud, "Primary") == "열기" && Part(hud, "InteractionPrompt").activeSelf, "기본 표시");
                source.Publish(State("disabled", false)); await Until(() => Text(hud, "Primary") == "Cannot open", "언어 변경 주입");
                Check(Part(hud, "Keycap").GetComponent<Image>().color == LobbyUiTokens.DisabledBorder, "Disabled 키 테두리");
                hud.enabled = false; Check(source.Subscribers == 0 && !Part(hud, "InteractionPrompt").activeSelf, "비활성 해제·숨김");
                source.Publish(State("hold")); hud.enabled = true;
                await Until(() => Text(hud, "Primary") == "길게 누르기", "재활성 최신값");
                var old = source; source = new Source(); source.Publish(State("normal", false)); hud.Bind(source); hud.Bind(source);
                old.Emit(State("error")); await Until(() => Text(hud, "Primary") == "Open", "재연결 최신 공급자");
                Check(old.Subscribers == 0 && source.Subscribers == 2, "중복 구독 없음");
                Check(hud.GetComponentsInChildren<Graphic>(true).All(graphic => !graphic.raycastTarget) && hud.GetComponentsInChildren<GraphicRaycaster>(true).Length == 0, "입력·포커스 가로채기 없음");
                source.Publish(new InteractionPromptSnapshot("safe", InteractionPromptState.Available, "", "열기", "· 금고"));
                await Until(() => !Part(hud, "Keycap").activeSelf, "미수신 키를 E로 대체하지 않음");
                source.Publish(new InteractionPromptSnapshot("safe", InteractionPromptState.Available, "E", "열기", new string('가', 500), null, "· 보관함", "전체 접근성 문구"));
                await Until(() => Text(hud, "Secondary") == "· 보관함", "공급된 공식 Short Label");
                Check(hud.AccessibleText == "전체 접근성 문구", "전체 접근성 문구 보존");
                source.Publish(new InteractionPromptSnapshot("safe", InteractionPromptState.Available, "E", "열기", "금고 ·", null, null, "금고 열기", true));
                await Until(() => Text(hud, "Secondary") == "금고 ·", "언어별 어순");
                Check(Part(hud, "Secondary").GetComponent<RectTransform>().anchoredPosition.x < Part(hud, "Primary").GetComponent<RectTransform>().anchoredPosition.x, "대상 우선 문법 배치");
                float previousScale = Time.timeScale;
                try
                {
                    Time.timeScale = 0;
                    hud.ReduceMotion = false;
                    source.Publish(State("disabled", false));
                    await Until(() => Text(hud, "Primary") == "Cannot open" && Part(hud, "Content").GetComponent<CanvasGroup>().alpha == 1, "시간 정지 중 unscaled 콘텐츠 전환");
                    source.Publish(default);
                    await Until(() => !Part(hud, "InteractionPrompt").activeSelf, "시간 정지 중 Fade Out");
                }
                finally { Time.timeScale = previousScale; hud.ReduceMotion = true; }

                string directory = Path.GetFullPath("../docs/ui_ux/S358_review/captures"); Directory.CreateDirectory(directory);
                var report = new StringBuilder("S358 오프라인 PlayMode: 실제 Game Main 배경 + Editor 고정 상태를 공급한 Prompt. 네트워크/실제 입력/플레이어 시점 검증 아님.\n");
                report.AppendLine($"Camera: {camera.name}, position={camera.transform.position}, rotation={camera.transform.eulerAngles}, FOV={camera.fieldOfView}");
                int captures = 0;
                foreach (bool korean in new[] { true, false })
                foreach (string state in new[] { "normal", "waiting", "hold", "unknown", "disabled", "complete", "error", "interrupted", "long", "hidden" })
                foreach (int width in new[] { 1920, 1728, 1440 })
                {
                    var snapshot = State(state, korean);
                    hud.Bind(null); hud.Bind(source);
                    // 일회성 결과도 촬영마다 새 이벤트로 공급한다. 전환 시간 자체는 위 독립 검사로 검증한다.
                    source.Publish(State("normal", korean));
                    if (state == "complete" || state == "error" || state == "interrupted") source.Emit(snapshot); else source.Publish(snapshot);
                    await Task.Yield(); await Task.Yield();
                    string name = $"{(korean ? "ko" : "en")}-{state}-{width}.png";
                    await Capture(hud, camera, width, 1080, Path.Combine(directory, name), snapshot);
                    report.AppendLine(name + " | " + snapshot.State);
                    captures++; await Task.Yield();
                }
                hud.Bind(null); Check(source.Subscribers == 0 && !Part(hud, "InteractionPrompt").activeSelf, "해제 시 잔상 없음");
                hud.Bind(source); UnityEngine.Object.Destroy(hud.gameObject); await Task.Yield(); await Task.Yield();
                Check(source.Subscribers == 0, "파괴 시 구독 해제");
                Check(error == null, "오류·예외 없음: " + error);
                string result = $"[UI-358] PASS {_checks} checks, {captures} captures. 오프라인 표시 검사; 실제 연결·멀티플레이 미검증.";
                report.AppendLine(result); File.WriteAllText(Path.Combine(directory, "checks.txt"), report.ToString());
                Debug.Log(result); SessionState.SetBool(Key + "Passed", true);
            }
            catch (Exception exception) { Debug.LogError("[UI-358] FAIL " + exception); }
            finally { Application.logMessageReceived -= log; EditorApplication.ExitPlaymode(); }
        }
        private static GameObject Part(InteractionPromptView hud, string name) => hud.GetComponentsInChildren<Transform>(true).Single(child => child.name == name).gameObject;
        private static string Text(InteractionPromptView hud, string name) => Part(hud, name).GetComponent<TMP_Text>().text;

        private static async Task Capture(InteractionPromptView hud, Camera camera, int width, int height, string path, InteractionPromptSnapshot expected)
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
                bool expectedVisible = expected.State != InteractionPromptState.Hidden;
                bool rescue = hud.GetComponent<InteractionPromptRuntime>()?.Rescue.DisplayAllowed == true;
                string panelName = rescue ? "RescuePrompt" : "InteractionPrompt";
                Check(Part(hud, panelName).activeInHierarchy == expectedVisible, "요청한 가시 상태로 촬영 " + Path.GetFileName(path));
                if (rescue) Check(!Part(hud, "InteractionPrompt").activeInHierarchy, "구조와 일반 안내 단일 표시");
                if (expectedVisible)
                {
                    Check(Text(hud, rescue ? "RescueAction" : "Primary") == expected.Primary && Text(hud, rescue ? "RescueHelper" : "Secondary") == expected.Secondary, "요청 상태·언어 문구로 촬영 " + Path.GetFileName(path));
                    bool expectedTrack = (expected.State == InteractionPromptState.Hold || expected.State == InteractionPromptState.Interrupted) && expected.Progress01.HasValue;
                    Check(Part(hud, rescue ? "RescueTrack" : "HoldTrack").activeInHierarchy == expectedTrack, "진행률 미수신/표시 구분 " + Path.GetFileName(path));
                    if (expectedTrack) Check(Mathf.Abs(Part(hud, rescue ? "RescueFill" : "HoldFill").GetComponent<RectTransform>().anchorMax.x - expected.Progress01.Value) < .001f, "공급된 진행률과 실제 Fill 폭 일치 " + Path.GetFileName(path));
                }
                foreach (var label in hud.GetComponentsInChildren<TMP_Text>())
                {
                    label.ForceMeshUpdate();
                    Check(!label.isTextOverflowing && label.preferredWidth <= label.rectTransform.rect.width,
                        $"문구 영역 초과 없음 {Path.GetFileName(path)}/{label.name}");
                }
                // 제품의 Overlay 순서를 재현한다. 색보정 완료된 맵을 배경으로 놓고 제품 HUD를 마지막에 렌더한다.
                camera.Render();
                overlay.Render();
                RenderTexture.active = target;
                pixels = new Texture2D(width, height, TextureFormat.RGBA32, false);
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                pixels.Apply();
                if (Part(hud, panelName).activeInHierarchy)
                {
                    var panel = Part(hud, panelName).GetComponent<RectTransform>();
                    var corners = new Vector3[4]; panel.GetWorldCorners(corners);
                    var bottomLeft = overlay.WorldToScreenPoint(corners[0]);
                    var topRight = overlay.WorldToScreenPoint(corners[2]);
                    Check(bottomLeft.x >= 0 && bottomLeft.y >= 0 && topRight.x <= width && topRight.y <= height, "Prompt 화면 경계 " + Path.GetFileName(path));
                    Check(Mathf.Abs(topRight.y - (height / 2f - 68)) < 2, "조준점 아래 96px 행 위치 " + Path.GetFileName(path));
                    bool bright = false;
                    for (int y = (int)bottomLeft.y + 4; y < (int)topRight.y - 4 && !bright; y++)
                    for (int x = (int)bottomLeft.x + 4; x < (int)topRight.x - 4; x++)
                    {
                        Color pixel = pixels.GetPixel(x, y);
                        if (pixel.r > .75f && pixel.g > .72f && pixel.b > .6f) { bright = true; break; }
                    }
                    // Complete는 녹색 글리프만 있으므로 동일 영역의 녹색도 검사한다.
                    if (!bright)
                    for (int y = (int)bottomLeft.y + 4; y < (int)topRight.y - 4 && !bright; y++)
                    for (int x = (int)bottomLeft.x + 4; x < (int)topRight.x - 4; x++)
                    {
                        Color pixel = pixels.GetPixel(x, y);
                        if (pixel.g > .6f && pixel.r < .6f && pixel.b < .6f) { bright = true; break; }
                    }
                    Check(bright, "Prompt 실제 글리프 픽셀 " + Path.GetFileName(path));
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





        private static async Task Until(Func<bool> ready, string name)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 45;
            while (!ready()) { if (Time.realtimeSinceStartupAsDouble > deadline) throw new TimeoutException(name); await Task.Yield(); }
            Check(true, name);
        }
        private static void Check(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException(name);
            _checks++;
        }
    }
}
