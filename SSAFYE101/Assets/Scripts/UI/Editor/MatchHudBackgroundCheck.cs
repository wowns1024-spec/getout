using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using GetOut.Network;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GetOut.UI.Editor
{
    /// <summary>제품 맵 배경과 주입 HUD의 오프라인 시각 QA. 실제 네트워크 경기 검사가 아니다.</summary>
    [InitializeOnLoad]
    public static class MatchHudBackgroundCheck
    {
        private const string Key = "GetOut.UI325.Background.";
        private static int _checks;

        private sealed class Source : IMatchHudSource
        {
            public MatchPhaseSnapshot CurrentSnapshot { get; private set; }
            public event Action<MatchPhase> PhaseChanged;
            public void Publish(MatchPhase phase, float seconds)
            {
                CurrentSnapshot = new MatchPhaseSnapshot(phase, true, seconds);
                PhaseChanged?.Invoke(phase);
            }
        }

        static MatchHudBackgroundCheck()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (!SessionState.GetBool(Key + "Active", false)) return;
                if (state == PlayModeStateChange.EnteredPlayMode) RunChecks();
                if (state != PlayModeStateChange.EnteredEditMode) return;
                string previous = SessionState.GetString(Key + "PreviousStart", "");
                EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous)
                    ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
                SessionState.SetBool(Key + "Active", false);
                EditorApplication.Exit(SessionState.GetBool(Key + "Passed", false) ? 0 : 1);
            };
        }

        public static void RunBatch()
        {
            StartBatch("background");
        }

        public static void RunTimerPolishBatch()
        {
            StartBatch("timer-polish");
        }

        private static void StartBatch(string reviewFolder)
        {
            if (!Application.isBatchMode || Application.isPlaying)
                throw new InvalidOperationException("전용 배치에서 실행하세요.");
            BootstrapSceneSetup.ValidateEntryScene();
            if (AssetDatabase.LoadAssetAtPath<MatchHudSceneBinding>(MatchHudIntegrationSetup.BindingPath) == null)
                throw new InvalidOperationException("기존 HUD 연결 에셋이 필요합니다.");
            SessionState.SetString(Key + "PreviousStart", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath, OpenSceneMode.Single);
            SessionState.SetBool(Key + "Active", true);
            SessionState.SetBool(Key + "Passed", false);
            SessionState.SetString(Key + "ReviewFolder", reviewFolder);
            EditorApplication.EnterPlaymode();
        }

        private static async void RunChecks()
        {
            _checks = 0;
            string error = null;
            bool previousKorean = UiLanguage.IsKorean;
            Application.LogCallback log = (message, stack, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error ??= message;
            };
            Application.logMessageReceived += log;
            try
            {
                await Until(() => SceneManager.GetActiveScene().path == BootstrapSceneSetup.LobbyPath, "Bootstrap → Lobby");
                var load = SceneManager.LoadSceneAsync(MatchHudIntegrationSetup.GameScenePath, LoadSceneMode.Single);
                await Until(() => load.isDone, "오프라인 실제 Game Main 로드");
                var huds = UnityEngine.Object.FindObjectsByType<MatchPhaseHud>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                Check(huds.Length == 1, "HUD 자동 생성 하나");
                var hud = huds.Single();
                Check(!NetworkServices.Instance.CurrentMatchSnapshot.HasClock, "실제 경기 시계 없는 오프라인 환경");
                var camera = Camera.main;
                Check(camera != null && camera.gameObject.scene.path == MatchHudIntegrationSetup.GameScenePath,
                    "제품 맵의 Main Camera 사용");
                // 카메라 위치와 맵 원본을 바꾸지 않고, 출력 해상도만 임시 RenderTexture로 지정한다.
                string directory = Path.GetFullPath("../docs/ui_ux/S325_review/" + SessionState.GetString(Key + "ReviewFolder", "background"));
                Directory.CreateDirectory(directory);
                var report = new StringBuilder("오프라인 PlayMode: 실제 Game Main 맵 렌더 + 제품 HUD를 마지막에 합성. 테스트 공급자의 고정 시간. 네트워크 경기/플레이어 시점 검증 아님.\n");
                report.AppendLine($"Scene: {camera.gameObject.scene.path}");
                report.AppendLine($"Camera: {camera.name}, position={camera.transform.position}, rotation={camera.transform.eulerAngles}, FOV={camera.fieldOfView}");
                var source = new Source();
                hud.Bind(source);
                var phaseLabel = hud.GetComponentsInChildren<TMP_Text>(true).Single(label => label.name == "Phase");
                foreach (bool korean in new[] { true, false })
                {
                    UiLanguage.SetKorean(korean);
                    await Until(() => UiLanguage.IsReady, "언어 초기화");
                    foreach (var phase in new[] { MatchPhase.Preparation, MatchPhase.Intrusion, MatchPhase.Escape })
                    {
                        source.Publish(phase, phase == MatchPhase.Preparation ? 59.2f : phase == MatchPhase.Intrusion ? 341.2f : 52.2f);
                        string expected = phase == MatchPhase.Preparation
                            ? (korean ? "준비" : "PREPARATION") : (korean ? "본게임" : "MATCH");
                        await Until(() => phaseLabel.text == expected, "국면 번역 " + expected);
                        foreach (int width in new[] { 1920, 1728, 1440 })
                        {
                            string name = $"{(korean ? "ko" : "en")}-{phase.ToString().ToLowerInvariant()}-{width}";
                            await Capture(hud, camera, width, 1080, Path.Combine(directory, name + ".png"));
                            report.AppendLine($"{name}.png | {expected} | injected={source.CurrentSnapshot.RemainingSeconds}");
                            await Task.Yield();
                        }
                    }
                }
                var number = hud.GetComponentsInChildren<TMP_Text>().Single(label => label.name == "Time");
                bool nativeBold = number.textInfo.characterInfo.Take(number.textInfo.characterCount)
                    .Where(character => character.isVisible)
                    .All(character => character.isUsingAlternateTypeface && character.fontAsset.faceInfo.styleName == "Bold");
                report.AppendLine($"Number: size={number.fontSize}, weight={number.fontWeight}, native Bold glyphs={nativeBold}, position={number.rectTransform.anchoredPosition}");
                Check(error == null, "오류·예외 없음: " + error);
                string result = $"[UI-325-BACKGROUND] PASS {_checks} checks, 18 captures. 오프라인 맵 배경 QA; 실제 멀티플레이 및 이동 시 가독성 미검증.";
                report.AppendLine(result);
                File.WriteAllText(Path.Combine(directory, "checks.txt"), report.ToString());
                SessionState.SetBool(Key + "Passed", true);
                Debug.Log(result);
            }
            catch (Exception exception) { Debug.LogError("[UI-325-BACKGROUND] FAIL " + exception); }
            finally
            {
                UiLanguage.SetKorean(previousKorean);
                Application.logMessageReceived -= log;
                EditorApplication.ExitPlaymode();
            }
        }

        private static async Task Capture(MatchPhaseHud hud, Camera camera, int width, int height, string path)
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
                Color marker = pixels.GetPixel(width / 2, height - 27);
                Color expectedMarker = hud.GetComponentsInChildren<Image>().Single(part => part.name == "TopLine").color;
                Check(Mathf.Abs(marker.r - expectedMarker.r) < .08f &&
                    Mathf.Abs(marker.g - expectedMarker.g) < .08f && Mathf.Abs(marker.b - expectedMarker.b) < .08f,
                    $"HUD 실제 출력·강조색 {Path.GetFileName(path)}: {marker} / {expectedMarker}");
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget;
                camera.aspect = previousAspect;
                camera.cullingMask = previousMask;
                for (int i = 0; i < transforms.Length; i++) transforms[i].gameObject.layer = layers[i];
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
            while (!ready())
            {
                if (Time.realtimeSinceStartupAsDouble > deadline) throw new TimeoutException(name);
                await Task.Yield();
            }
            Check(true, name);
        }

        private static void Check(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException(name);
            _checks++;
        }
    }
}
