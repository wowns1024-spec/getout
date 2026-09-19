using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using GetOut.Network;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GetOut.UI.Editor
{
    [InitializeOnLoad]
    public static class MatchPhaseHudCheck
    {
        private const string Key = "GetOut.UI325.Hud.";
        private static int _checks;

        private sealed class Source : IMatchHudSource
        {
            public MatchPhaseSnapshot Snapshot = MatchPhaseSnapshot.NotReady;
            public int Reads;
            public int Listeners;
            private event Action<MatchPhase> Changed;
            public MatchPhaseSnapshot CurrentSnapshot { get { Reads++; return Snapshot; } }
            public event Action<MatchPhase> PhaseChanged
            {
                add { Changed += value; Listeners++; }
                remove { Changed -= value; Listeners--; }
            }
            public void Publish(MatchPhase phase, bool clock, float seconds)
            {
                Snapshot = new MatchPhaseSnapshot(phase, clock, seconds);
                Changed?.Invoke(phase);
            }
        }

        static MatchPhaseHudCheck()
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
            StartBatch(false);
        }

        public static void RunPreviewSceneBatch()
        {
            MatchHudPreviewSetup.Validate();
            StartBatch(true);
        }

        private static void StartBatch(bool previewScene)
        {
            if (!Application.isBatchMode || Application.isPlaying) throw new InvalidOperationException("전용 배치에서 실행하세요.");
            string path = previewScene ? MatchHudPreviewSetup.ScenePath : LobbyEnvironmentIntegrator.LobbyPath;
            SessionState.SetBool(Key + "PreviewScene", previewScene);
            SessionState.SetString(Key + "PreviousStart", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            if (previewScene)
            {
                var instance = scene.GetRootGameObjects().Single(root => root.GetComponent<MatchPhaseHud>() != null);
                if (PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(instance) != MatchHudPreviewSetup.PrefabPath)
                    throw new InvalidOperationException("검증 Scene에 실제 HUD Prefab 인스턴스가 연결되어야 합니다.");
            }
            SessionState.SetBool(Key + "Passed", false);
            SessionState.SetBool(Key + "Active", true);
            EditorApplication.EnterPlaymode();
        }

        private static async void RunChecks()
        {
            _checks = 0;
            string error = null;
            Application.LogCallback capture = (message, stack, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error ??= message;
            };
            Application.logMessageReceived += capture;
            GameObject root = null;
            try
            {
                CheckModelAndBinding();
                bool previewScene = SessionState.GetBool(Key + "PreviewScene", false);
                MatchPhaseHud hud;
                if (previewScene)
                {
                    hud = UnityEngine.Object.FindObjectsByType<MatchPhaseHud>(FindObjectsSortMode.None).Single();
                    root = hud.gameObject;
                }
                else
                {
                    var lobby = UnityEngine.Object.FindFirstObjectByType<LobbyUiController>();
                    foreach (var canvas in lobby.GetComponentsInChildren<Canvas>(true)) canvas.enabled = false;
                    root = new GameObject("MatchHudCheck");
                    hud = root.AddComponent<MatchPhaseHud>();
                }
                var source = new Source();
                hud.Bind(source);
                var timer = hud.HudCanvas.transform.Find("SafeArea/Timer").gameObject;
                var labels = hud.GetComponentsInChildren<TMP_Text>(true);
                var number = labels.Single(t => t.name == "Time");
                var phase = labels.Single(t => t.name == "Phase");
                Check(!timer.activeSelf, "미준비는 타이머 숨김");
                Check(hud.GetComponentInChildren<GraphicRaycaster>() == null, "표시 전용 입력 비차단");
                foreach (bool korean in new[] { true, false })
                {
                    UiLanguage.SetKorean(korean);
                    source.Publish(MatchPhase.Escape, true, 60);
                    await Until(() => phase.text == (korean ? "본게임" : "MATCH"), "한영 실제 테이블 표시");
                    Check(number.text == "01:00", "공급된 시간 표시");
                    foreach (int width in new[] { 1920, 1728, 1440 })
                        Capture(hud, width, 1080, (korean ? "ko" : "en") + "-" + width);
                }
                source.Publish(MatchPhase.Ended, true, 127);
                Check(!timer.activeSelf && number.text == "", "양수 남은 시간에도 종료 즉시 숨김");
                source.Publish(MatchPhase.Preparation, false, 0);
                Check(!timer.activeSelf, "다음 경기 시계 미준비");
                source.Publish(MatchPhase.Preparation, true, 59.2f);
                await Until(() => phase.text == "PREPARATION", "다음 경기 국면 초기화");
                Check(number.text == "01:00", "양수 소수 올림 표시");
                Capture(hud, 1440, 1080, "preparation-en-1440");
                hud.enabled = false;
                Check(source.Listeners == 0 && !timer.activeSelf, "비활성 구독 해제");
                source.Publish(MatchPhase.Intrusion, true, 123);
                hud.enabled = true;
                Check(source.Listeners == 1 && number.text == "02:03", "재활성 최신값 및 구독 하나");
                Check(hud.GetComponentsInChildren<Canvas>(true).Length == 1, "Canvas 중복 생성 없음");
                hud.Bind(null);
                Check(source.Listeners == 0 && !timer.activeSelf, "서비스 분리 즉시 숨김");
                if (previewScene)
                {
                    hud.Bind(source);
                    var oldHud = hud;
                    EditorSceneManager.LoadSceneInPlayMode(MatchHudPreviewSetup.ScenePath,
                        new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
                    await Until(() => oldHud == null, "Scene 재로드로 이전 HUD 제거");
                    Check(source.Listeners == 0, "Scene 파괴 시 이전 구독 해제");
                    hud = UnityEngine.Object.FindObjectsByType<MatchPhaseHud>(FindObjectsSortMode.None).Single();
                    root = hud.gameObject;
                    await Until(() => hud.HudCanvas != null, "새 Scene HUD 초기화");
                    Check(!hud.HudCanvas.transform.Find("SafeArea/Timer").gameObject.activeSelf, "재로드 후 이전 시간 잔류 없음");
                    hud.Bind(source);
                    Check(source.Listeners == 1 && hud.GetComponentsInChildren<Canvas>(true).Length == 1,
                        "Scene 재로드 후 현재값 연결 및 중복 없음");
                }
                Check(error == null, "오류·예외 없음: " + error);
                SessionState.SetBool(Key + "Passed", true);
                Debug.Log($"[UI-325-HUD] PASS {_checks} checks. 가짜 공급값·오프라인 PlayMode이며 Host+Client 검증은 별도.");
            }
            catch (Exception exception) { Debug.LogError("[UI-325-HUD] FAIL " + exception); }
            finally
            {
                Application.logMessageReceived -= capture;
                if (root != null) UnityEngine.Object.Destroy(root);
                EditorApplication.ExitPlaymode();
            }
        }

        private static void CheckModelAndBinding()
        {
            Check(!MatchHudState.FromSnapshot(MatchPhaseSnapshot.NotReady).Visible, "기본값 미준비");
            foreach (float invalid in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity, -2f, -.1f, float.MaxValue })
                Check(!MatchHudState.FromSnapshot(new MatchPhaseSnapshot(MatchPhase.Intrusion, true, invalid)).Visible, "잘못된 시간 숨김");
            Check(!MatchHudState.FromSnapshot(new MatchPhaseSnapshot((MatchPhase)999, true, 20)).Visible, "알 수 없는 국면 숨김");
            Check(MatchHudState.FromSnapshot(new MatchPhaseSnapshot(MatchPhase.Intrusion, true, 0)).Visible, "0초 자체로 종료 추론 안 함");
            Check(MatchHudState.FromSnapshot(new MatchPhaseSnapshot(MatchPhase.Intrusion, true, 6000)).TimeText == "100:00", "분 자릿수 제한 없음");
            var first = new Source();
            first.Publish(MatchPhase.Intrusion, true, 120);
            var second = new Source();
            MatchHudState last = default;
            int presents = 0;
            var binding = new MatchHudBinding(state => { last = state; presents++; });
            binding.Bind(first);
            Check(last.TimeText == "02:00" && first.Reads == 1, "늦은 구독 현재값 한 번 읽기");
            binding.Tick();
            Check(first.Reads == 2 && presents == 1, "동일 표시 중복 쓰기 없음");
            first.Publish(MatchPhase.Escape, true, 57);
            Check(last.IsEscape && last.TimeText == "00:57", "국면 이벤트 즉시 갱신");
            first.Snapshot = new MatchPhaseSnapshot(MatchPhase.Escape, true, 56);
            binding.Tick();
            Check(last.TimeText == "00:56", "시간 주기 조회");
            binding.Bind(second);
            Check(first.Listeners == 0 && second.Listeners == 1 && !last.Visible, "공급자 교체 초기화");
            first.Publish(MatchPhase.Intrusion, true, 999);
            Check(!last.Visible, "이전 공급자 알림 차단");
            binding.Dispose();
            Check(second.Listeners == 0, "정리 후 구독 없음");
        }

        private static void Capture(MatchPhaseHud hud, int width, int height, string name)
        {
            var cameraObject = new GameObject("HudCaptureCamera", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = LobbyUiTokens.InkNavy;
            camera.cullingMask = 1 << 31;
            camera.enabled = false;
            foreach (var child in hud.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 31;
            var canvas = hud.HudCanvas;
            var target = RenderTexture.GetTemporary(width, height, 24);
            var previous = RenderTexture.active;
            Texture2D pixels = null;
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1;
                camera.targetTexture = target;
                typeof(CanvasScaler).GetMethod("Handle", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(canvas.GetComponent<CanvasScaler>(), null);
                Canvas.ForceUpdateCanvases();
                foreach (var label in hud.GetComponentsInChildren<TMP_Text>())
                {
                    label.ForceMeshUpdate();
                    Check(!label.isTextOverflowing && label.preferredWidth <= label.rectTransform.rect.width,
                        $"문구 영역 {name}/{label.name}: preferred={label.preferredWidth}x{label.preferredHeight}, rect={label.rectTransform.rect.size}");
                }
                camera.Render();
                RenderTexture.active = target;
                pixels = new Texture2D(width, height, TextureFormat.RGBA32, false);
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                pixels.Apply();
                string directory = Path.GetFullPath("../docs/ui_ux/S325_review");
                Directory.CreateDirectory(directory);
                File.WriteAllBytes(Path.Combine(directory, name + ".png"), pixels.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                if (pixels != null) UnityEngine.Object.Destroy(pixels);
                UnityEngine.Object.Destroy(cameraObject);
            }
        }

        private static async Task Until(Func<bool> ready, string name)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 30;
            while (!ready())
            {
                if (Time.realtimeSinceStartupAsDouble > deadline) throw new TimeoutException(name);
                await Task.Yield();
            }
            Check(true, name);
        }
        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            _checks++;
        }
    }
}
