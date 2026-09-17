using System;
using System.IO;
using System.Linq;
using System.Reflection;
using GetOut.Network;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GetOut.UI.Editor
{
    /// <summary>실제 온라인 실행과 구분하는 S297 로비 단독 시각 회귀 검사. Scene은 저장하지 않는다.</summary>
    [InitializeOnLoad]
    public static class LobbyUiReviewCheck
    {
        private const string Key = "GetOut.S297.Review.";
        private static int _frames;
        private static readonly string Output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../docs/ui_ux/S297_review"));

        static LobbyUiReviewCheck()
        {
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Key + "Stop", false)) return;
                SessionState.SetBool(Key + "Active", false);
                SessionState.SetBool(Key + "Stop", false);
                string previous = SessionState.GetString(Key + "PreviousStart", "");
                EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
                if (Application.isBatchMode) EditorApplication.Exit(SessionState.GetBool(Key + "Passed", false) ? 0 : 1);
            };
        }

        [MenuItem("GetOut/UI/S297/Open Bootstrap")]
        public static void OpenBootstrap()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Play를 종료한 뒤 Bootstrap을 여세요.");
            EditorSceneManager.OpenScene("Assets/Scenes/Bootstrap.unity", OpenSceneMode.Single);
        }

        [MenuItem("GetOut/UI/S297/Capture Current Game View")]
        public static void CaptureCurrentGameView()
        {
            if (!EditorApplication.isPlaying) throw new InvalidOperationException("Play 중에 캡처하세요.");
            Directory.CreateDirectory(Output);
            string path = Path.Combine(Output, "online-game-" + DateTime.Now.ToString("HHmmss") + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[S297] 실제 Game View 캡처 요청: " + path);
        }

        public static void RunBatch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("전용 배치 진입점입니다.");
            // 🔴 -nographics 로 띄우면 Renderer 가 Null Device 라 아무것도 래스터화되지 않는다.
            // 아이콘·타이포·휠 검사는 개체 그래프만 보므로 그대로 PASS 가 찍히고,
            // 캡처만 전부 같은 빈 회색으로 남는다 — 눈으로 열어보기 전에는 아무도 모른다.
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                throw new InvalidOperationException(
                    "그래픽 장치가 없습니다(-nographics). 이대로 두면 빈 화면이 PASS 로 저장됩니다.");
            foreach (string name in new[] { "action-copy", "action-settings", "action-leave", "role-homeowner-standard",
                "role-thief-standard", "role-homeowner-compact", "role-thief-compact", "ready-off", "ready-on",
                "button-hover-arrow", "radial-selection-arrow" })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath("Assets/UI/Resources/UI/Icons/" + name + ".png");
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            LobbyUiTypographyValidator.Validate();
            CheckRadialGeometry();
            Directory.CreateDirectory(Output);
            SessionState.SetString(Key + "PreviousStart", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/UI/Lobby.unity");
            EditorSceneManager.OpenScene("Assets/Scenes/UI/Lobby.unity", OpenSceneMode.Single);
            SessionState.SetBool(Key + "Active", true);
            SessionState.SetBool(Key + "Pending", true);
            SessionState.SetBool(Key + "Stop", false);
            SessionState.SetInt(Key + "Step", 0);
            SessionState.SetString(Key + "SettleUntil", "0");
            SessionState.SetString(Key + "Deadline", DateTime.UtcNow.AddMinutes(4).Ticks.ToString());
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(Key + "Active", false) || SessionState.GetBool(Key + "Stop", false)) return;
            try
            {
                if (DateTime.UtcNow.Ticks > long.Parse(SessionState.GetString(Key + "Deadline", "0"))) throw new TimeoutException("시각 검사 시간 초과");
                if (DateTime.UtcNow.Ticks < long.Parse(SessionState.GetString(Key + "SettleUntil", "0"))) return;
                if (SessionState.GetBool(Key + "Pending", false))
                {
                    if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
                    SessionState.SetBool(Key + "Pending", false);
                    EditorApplication.EnterPlaymode();
                    return;
                }
                if (!EditorApplication.isPlaying || ++_frames < 45 || ShaderUtil.anythingCompiling) return;
                var ui = UnityEngine.Object.FindFirstObjectByType<LobbyUiController>();
                if (ui == null || !ui.LocalPreviewEnabled) throw new InvalidOperationException("로비 단독 미리보기에서만 검사합니다.");
                int step = SessionState.GetInt(Key + "Step", 0);
                if (step == 0) { Button(ui, "Button_CreateRoom").onClick.Invoke(); Capture(ui, null); }
                else if (step == 1) { CheckIcons(ui); Capture(ui, "offline-homeowner-waiting-ko"); }
                else if (step == 2) { Button(ui, "Button_Ready").onClick.Invoke(); }
                else if (step == 3) Capture(ui, "offline-homeowner-ready-ko");
                else if (step == 4) { Button(ui, "Button_Ready").onClick.Invoke(); Button(ui, "Button_Role").onClick.Invoke(); }
                else if (step == 5) Capture(ui, "offline-thief-waiting-ko");
                else if (step == 6) { /* 실제 G가 눌리지 않은 픽스처는 캡처 직전에만 휠을 연다. */ }
                else if (step == 7)
                {
                    Invoke(ui, "SetRadialVisible", false);
                    Invoke(ui, "SetRadialVisible", true);
                    Capture(ui, "offline-wheel-ko");
                    foreach (var segment in ui.GetComponentsInChildren<LobbyRadialSegmentGraphic>())
                    {
                        var mesh = segment.canvasRenderer.GetMesh();
                        if (mesh == null || mesh.vertexCount < 12 || segment.canvasRenderer.cull)
                            throw new InvalidOperationException("휠 조각 메시 누락: " + segment.transform.parent.name);
                    }
                }
                else if (step == 8)
                {
                    Invoke(ui, "SetRadialVisible", false);
                    Invoke(ui, "SetLanguage", false);
                    // 앞선 선택 토스트의 정상 3초 수명이 끝난 안정 상태를 캡처한다.
                    SessionState.SetString(Key + "SettleUntil", DateTime.UtcNow.AddSeconds(3.2).Ticks.ToString());
                }
                else if (step == 9) Capture(ui, "offline-thief-waiting-en");
                else if (step == 10) Capture(ui, "offline-16x10-en", 1728, 1080);
                else if (step == 11) Capture(ui, "offline-4x3-en", 1440, 1080);
                else if (step == 12)
                {
                    var button = Button(ui, "Button_Copy");
                    EventSystem.current.SetSelectedGameObject(button.gameObject);
                    button.GetComponent<LobbyUiButtonFeedback>().OnPointerEnter(new PointerEventData(EventSystem.current));
                }
                else if (step == 13) Capture(ui, "offline-hover-focus-en");
                else if (step == 14)
                    Button(ui, "Button_Copy").GetComponent<LobbyUiButtonFeedback>().OnPointerDown(new PointerEventData(EventSystem.current));
                else if (step == 15) Capture(ui, "offline-pressed-en");
                else if (step == 16)
                {
                    Button(ui, "Button_Copy").GetComponent<LobbyUiButtonFeedback>().OnPointerUp(new PointerEventData(EventSystem.current));
                    Button(ui, "Button_Copy").GetComponent<LobbyUiButtonFeedback>().OnPointerExit(new PointerEventData(EventSystem.current));
                    EventSystem.current.SetSelectedGameObject(null);
                    ui.PresentCountdownTick(5);
                }
                else if (step == 17) Capture(ui, "offline-countdown-en");
                else { Debug.Log("[S297-REVIEW] PASS: 아이콘 연결, 한영·역할·준비·휠·화면비 표본. 오프라인 주입 검사이며 멀티플레이 완료 아님."); Stop(true); return; }
                SessionState.SetInt(Key + "Step", step + 1);
                _frames = 0;
            }
            catch (Exception exception) { Debug.LogError("[S297-REVIEW] FAIL: " + exception); Stop(false); }
        }

        private static void CheckIcons(LobbyUiController ui)
        {
            foreach (string name in new[] { "Button_Copy", "Button_Settings", "Button_Leave" })
            {
                var button = Button(ui, name);
                var icon = button.GetComponentInChildren<RawImage>(true);
                if (icon == null || icon.texture == null) throw new InvalidOperationException("아이콘 누락: " + name);
                if (button.GetComponentsInChildren<TMP_Text>(true).Any(t => t.name == "Glyph" && t.text.Length > 0))
                    throw new InvalidOperationException("문자 대체 잔여: " + name);
                var source = new Texture2D(2, 2);
                try
                {
                    source.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(icon.texture)));
                    if (source.GetPixel(0, 0).a > 0.01f) throw new InvalidOperationException("원본 아이콘의 투명 배경 누락: " + name);
                }
                finally { UnityEngine.Object.DestroyImmediate(source); }
            }
        }

        private static void CheckRadialGeometry()
        {
            // 사용자 교정 기준: N=3은 모두 120도이며 표시 경계와 입력 경계가 같아야 한다.
            Vector2 Point(float angle) => new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * 200;
            if (LobbyRadialLayout.HitTest(Point(31), 3, 0) != 0 ||
                LobbyRadialLayout.HitTest(Point(29), 3, 0) != 1 ||
                LobbyRadialLayout.HitTest(Point(149), 3, 0) != 0 ||
                LobbyRadialLayout.HitTest(Point(151), 3, 0) != 2 ||
                LobbyRadialLayout.HitTest(new Vector2(0, 125), 3, 0) != -1)
                throw new InvalidOperationException("균등 휠 경계/중앙 취소 판정 불일치");
            LobbyRadialLayout.GetAngles(1, 0, 0, out _, out float singleSpan);
            if (!Mathf.Approximately(singleSpan, 360f))
                throw new InvalidOperationException("단일 슬롯의 전체 원 각도 불일치");
            foreach (int count in new[] { 2, 3, 5, 8, 9, 12 })
                for (int anchor = 0; anchor < count; anchor++)
                    for (int index = 0; index < count; index++)
                    {
                        LobbyRadialLayout.GetAngles(count, anchor, index, out float center, out float span);
                        if (!Mathf.Approximately(span, 360f / count))
                            throw new InvalidOperationException("휠 조각의 균등 비율 불일치");
                        if (LobbyRadialLayout.HitTest(Point(center), count, anchor) != index)
                            throw new InvalidOperationException("휠 표시/입력 인덱스 불일치");
                        if (LobbyRadialLayout.HitTest(Point(center - span * 0.5f + 0.1f), count, anchor) != index ||
                            LobbyRadialLayout.HitTest(Point(center + span * 0.5f - 0.1f), count, anchor) != index ||
                            LobbyRadialLayout.HitTest(Point(center - span * 0.5f - 0.1f), count, anchor) != (index + 1) % count ||
                            LobbyRadialLayout.HitTest(Point(center + span * 0.5f + 0.1f), count, anchor) != (index + count - 1) % count)
                            throw new InvalidOperationException("균등 휠 경계 양쪽의 선택 판정 불일치");
                    }
            Debug.Log("[S297-REVIEW] PASS: 3종 120도 균등 분할·126px 중앙 취소, N=2/3/5/8/9/12 모든 기준 슬롯·경계 양쪽의 표시/입력 일치.");
        }

        private static Button Button(LobbyUiController ui, string name) => ui.GetComponentsInChildren<Button>().Single(b => b.name == name);
        private static void Invoke(LobbyUiController ui, string name, params object[] args) =>
            typeof(LobbyUiController).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ui, args);

        private static void Capture(LobbyUiController ui, string name, int width = 1920, int height = 1080)
        {
            Camera camera = Camera.allCameras.Single();
            Canvas canvas = ui.GetComponentsInChildren<Canvas>(true).Single();
            RenderMode mode = canvas.renderMode;
            Camera oldCamera = canvas.worldCamera;
            float oldDistance = canvas.planeDistance;
            RenderTexture oldTarget = camera.targetTexture;
            RenderTexture oldActive = RenderTexture.active;
            RenderTexture target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            Texture2D pixels = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = camera.nearClipPlane + 1;
                camera.targetTexture = target;
                Canvas.ForceUpdateCanvases();
                Invoke(ui, "LateUpdate");
                foreach (var feedback in ui.GetComponentsInChildren<LobbyUiButtonFeedback>())
                    typeof(LobbyUiButtonFeedback).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance)
                        .Invoke(feedback, null);
                Canvas.ForceUpdateCanvases();
                camera.Render();
                if (name == null) return;
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                pixels.Apply();
                File.WriteAllBytes(Path.Combine(Output, name + ".png"), pixels.EncodeToPNG());
                Debug.Log($"[S297-REVIEW] CAPTURE {name} {width}x{height}");
            }
            finally
            {
                camera.targetTexture = oldTarget;
                canvas.renderMode = mode;
                canvas.worldCamera = oldCamera;
                canvas.planeDistance = oldDistance;
                RenderTexture.active = oldActive;
                UnityEngine.Object.DestroyImmediate(pixels);
                RenderTexture.ReleaseTemporary(target);
            }
        }

        private static void Stop(bool passed)
        {
            SessionState.SetBool(Key + "Passed", passed);
            SessionState.SetBool(Key + "Stop", true);
            EditorApplication.ExitPlaymode();
        }
    }
}
