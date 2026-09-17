using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using GetOut.Interaction;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GetOut.UI.Editor
{
    /// <summary>
    /// 금고 미니게임 1~3단계 화면의 오프라인 캡처 검사.
    ///
    /// <para>
    /// Bootstrap → Lobby → 오프라인 Game Main 을 실제로 띄우고, <b>제품 View 와 제품 Source 에
    /// 공개 피드를 주입해</b> 한영 화면을 찍는다. 네트워크·실제 조작·Host 승인은 검증하지 않는다.
    /// </para>
    /// </summary>
    [InitializeOnLoad]
    public static class SafeMinigameCheck
    {
        private const string Key = "GetOut.UISafe.Check.";
        private static int _checks, _captures;
        private static double _clock = 1000;

        private static readonly string Output = Path.GetFullPath(
            Environment.GetEnvironmentVariable("GETOUT_UI_SAFE_REVIEW") ??
            Path.Combine(Application.dataPath, "../../docs/ui_ux/safe_minigame_review"));

        static SafeMinigameCheck()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (!SessionState.GetBool(Key + "Active", false)) return;
                if (state == PlayModeStateChange.EnteredPlayMode) Run();
                if (state != PlayModeStateChange.EnteredEditMode) return;
                string previous = SessionState.GetString(Key + "Previous", "");
                EditorSceneManager.playModeStartScene =
                    string.IsNullOrEmpty(previous) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
                SessionState.SetBool(Key + "Active", false);
                EditorApplication.Exit(SessionState.GetBool(Key + "Passed", false) ? 0 : 1);
            };
        }

        public static void RunBatch()
        {
            if (!Application.isBatchMode || Application.isPlaying)
                throw new InvalidOperationException("전용 배치에서 실행하세요.");
            SafeMinigameLocalizationSetup.Prepare();
            BootstrapSceneSetup.ValidateEntryScene();
            Directory.CreateDirectory(Output);
            SessionState.SetString(Key + "Previous", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene =
                AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath, OpenSceneMode.Single);
            SessionState.SetBool(Key + "Active", true);
            SessionState.SetBool(Key + "Passed", false);
            // 새 작업 폴더의 Editor Search 초기화가 Play 전환과 겹치지 않게 시작 큐를 먼저 비운다.
            double readyAt = EditorApplication.timeSinceStartup + 3;
            void BeginWhenReady()
            {
                if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
                    EditorApplication.timeSinceStartup < readyAt) return;
                EditorApplication.update -= BeginWhenReady;
                EditorApplication.EnterPlaymode();
            }
            EditorApplication.update += BeginWhenReady;
        }

        private static void Check(bool value, string name)
        {
            if (!value) throw new InvalidOperationException(name);
            _checks++;
            Debug.Log("[UI-SAFE CHECK] " + name);
        }

        private static async Task Until(Func<bool> value, string name)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 50;
            while (!value())
            {
                if (Time.realtimeSinceStartupAsDouble > deadline) throw new TimeoutException(name);
                await Task.Yield();
            }
            _checks++;
            Debug.Log("[UI-SAFE CHECK] " + name);
        }

        private static async void Run()
        {
            string error = null;
            Application.LogCallback log = (condition, _, type) =>
            {
                if (error == null && (type == LogType.Error || type == LogType.Exception)) error = condition;
            };
            Application.logMessageReceived += log;

            SafeMinigameView view = null;
            SafeMinigameSource source = null;
            try
            {
                await Until(() => SceneManager.GetActiveScene().path == BootstrapSceneSetup.LobbyPath, "Bootstrap → Lobby");
                var load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath, LoadSceneMode.Single);
                await Until(() => load.isDone && UiLanguage.IsReady, "오프라인 Game Main·언어 준비");

                int scene = SceneManager.GetActiveScene().handle;
                var camera = Camera.main;
                Check(camera != null, "게임 씬 카메라 확보");

                var ko = Resources.Load<StringTable>(SafeMinigameTextKeys.KoTable);
                var en = Resources.Load<StringTable>(SafeMinigameTextKeys.EnTable);
                Check(ko != null && en != null, "한영 표 로드");

                var host = new GameObject("SafeMinigameOfflineView", typeof(RectTransform));
                view = host.AddComponent<SafeMinigameView>();
                source = new SafeMinigameSource(scene, () => _clock);
                source.SetPresentationAllowed(true);
                view.Bind(source);

                // 잠금 상태가 실제로 걸리는지 한 번만 본다. 촬영은 아래에서 한다.
                Publish(scene, source, SafeStage.Dial);
                source.AppendDigit(3); source.AppendDigit(7);
                Check(view.Digit(3) != null && !view.Digit(3).interactable, "이미 쓴 숫자 버튼 잠금");
                Check(view.Digit(1).interactable, "안 쓴 숫자 버튼 유지");
                Check(!view.SubmitButton.interactable, "네 자리 전에는 제출 잠금");
                source.AppendDigit(1); source.AppendDigit(9);
                await Task.Yield();
                Check(view.SubmitButton.interactable, "네 자리에서 제출 해제");
                source.ClearEntry();

                var directory = Path.Combine(Output, "captures");
                Directory.CreateDirectory(directory);
                var report = new StringBuilder();
                report.AppendLine("금고 미니게임 1~3단계 오프라인 PlayMode 캡처.");
                report.AppendLine("Bootstrap → Lobby → 오프라인 Game Main. 제품 View + 제품 Source 에 공개 피드 주입.");
                report.AppendLine("네트워크·실제 금고 조작·Host 승인·스페이스바 판정은 검증하지 않는다.");
                report.AppendLine($"Camera: {camera.name} pos={camera.transform.position} rot={camera.transform.eulerAngles}");
                report.AppendLine();

                foreach (bool korean in new[] { true, false })
                {
                    source.SetCopy(korean ? ko : en);
                    foreach (string state in new[]
                             { "dial-empty", "dial-typing", "dial-records", "dial-truncated",
                               "lock", "lock-streak3", "lock-edge", "open", "open-full", "deny" })
                    {
                        Apply(scene, source, state);
                        view.Bind(null);
                        view.Bind(source);
                        await Task.Yield();
                        await Task.Yield();
                        CheckGeometry(view, source.CurrentSnapshot, state);

                        foreach (int width in new[] { 1920, 1440 })
                        {
                            string name = $"{(korean ? "ko" : "en")}-{state}-{width}.png";
                            await Capture(view, camera, width, 1080, Path.Combine(directory, name), state);
                            report.AppendLine($"{name} | {view.AccessibleText}");
                            _captures++;
                            await Task.Yield();
                        }
                    }
                }

                view.Bind(null);
                Check(error == null, "오류·예외 없음: " + error);
                string result = $"[UI-SAFE] PASS {_checks} checks, {_captures} captures. 오프라인 표시 검사; 실제 연결·멀티플레이 미검증.";
                report.AppendLine();
                report.AppendLine(result);
                File.WriteAllText(Path.Combine(directory, "checks.txt"), report.ToString());
                Debug.Log(result);
                SessionState.SetBool(Key + "Passed", true);
            }
            catch (Exception exception) { Debug.LogError("[UI-SAFE] FAIL " + exception); }
            finally
            {
                source?.Dispose();
                Application.logMessageReceived -= log;
                EditorApplication.ExitPlaymode();
            }
        }

        private static void Publish(int scene, SafeMinigameSource source, SafeStage stage,
            IReadOnlyList<SafeDialGuessRecord> records = null, int total = 0, int miss = 0, int beep = 0,
            bool shown = true, float bar = .62f, float zone = .5f, float half = .08f, int streak = 2, float open = .4f)
        {
            // 옛 12인자 생성자 — 입력 형식 3값(S435)은 main 승격 전이라 아직 싣지 않는다.
            SafeMinigameFeed.Publish(scene, new SafeMinigameState(
                shown, stage, 7, records, total, miss, bar, zone, half, streak, open, beep));
            source.Refresh();
        }

        /// <summary>
        /// 2·3단계 기하가 피드 값과 맞는지 본다. 존 = [중심 − 반폭, 중심 + 반폭] × 트랙 폭, 마커 = 위치 × 트랙 폭,
        /// 채움 = 진행 × 트랙 폭. 점은 연속 수만큼만 채워진다. 값을 캐시하지 않았다면 상태마다 다르게 나온다.
        /// </summary>
        private static void CheckGeometry(SafeMinigameView view, SafeMinigameSnapshot s, string state)
        {
            if (s == null || !s.IsShown) return;
            float w = view.TrackPixelWidth;
            bool lockShown = Part(view, "LockBody").activeSelf, openShown = Part(view, "OpenBody").activeSelf;
            Check(lockShown == (s.Stage == SafeStage.Lock), "2단계 몸통은 Lock 에서만 " + state);
            Check(openShown == (s.Stage == SafeStage.Open), "3단계 몸통은 Open 에서만 " + state);
            if (s.Stage == SafeStage.Lock)
            {
                float left = Mathf.Clamp01(s.ZoneCenter01 - s.ZoneHalfWidth01) * w;
                float right = Mathf.Clamp01(s.ZoneCenter01 + s.ZoneHalfWidth01) * w;
                Check(Mathf.Abs(view.LockZone.anchoredPosition.x - left) < .5f &&
                      Mathf.Abs(view.LockZone.sizeDelta.x - (right - left)) < .5f,
                      $"존 위치·폭이 피드 값과 일치 {state} ({left:F1}~{right:F1})");
                Check(Mathf.Abs(view.LockMarker.anchoredPosition.x + 4 - Mathf.Clamp01(s.BarPosition01) * w) < .5f,
                      $"마커 위치가 피드 값과 일치 {state} ({s.BarPosition01:F2})");
                for (int i = 0; i < SafeDialRules.LockRequiredStreak; i++)
                    Check(view.StreakDotFilled(i) == (i < s.LockStreak), $"연속 점 {i} 채움 상태 {state}");
                Check(view.LockMarker.gameObject.activeInHierarchy && view.LockZone.gameObject.activeInHierarchy, "마커·존 표시 " + state);
            }
            if (s.Stage == SafeStage.Open)
                Check(Mathf.Abs(view.OpenFill.sizeDelta.x - Mathf.Clamp01(s.OpenProgress01) * w) < .5f,
                      $"게이지 채움이 피드 값과 일치 {state} ({s.OpenProgress01:P0})");
        }

        private static void Apply(int scene, SafeMinigameSource source, string state)
        {
            source.ClearEntry();
            // 거부 문구는 공급자가 시간으로 지운다. 시계를 밀어 두지 않으면 앞 상태의 문구가
            // 다음 장까지 남아 촬영본에 섞인다.
            _clock += 10;
            switch (state)
            {
                case "dial-typing":
                    Publish(scene, source, SafeStage.Dial, miss: 2, beep: 0);
                    source.AppendDigit(3); source.AppendDigit(7);
                    break;
                case "dial-records":
                    Publish(scene, source, SafeStage.Dial, Records(5), total: 5, miss: 4, beep: 1);
                    break;
                case "dial-truncated":
                    // 32줄 상한을 넘긴 뒤. 총계는 누적되고 목록만 잘린다.
                    Publish(scene, source, SafeStage.Dial, Records(32), total: 41, miss: 12, beep: 4);
                    break;
                case "lock":
                    Publish(scene, source, SafeStage.Lock, Records(5), total: 5, miss: 4, beep: 1,
                        bar: .62f, zone: .5f, half: .08f, streak: 2);
                    break;
                case "lock-streak3":
                    // 연속 3회: 존이 가장 좁고(반폭 .045) 마커는 존 안. 점 4개 중 3개 채움.
                    Publish(scene, source, SafeStage.Lock, Records(5), total: 5, miss: 4, beep: 1,
                        bar: .31f, zone: .3f, half: .045f, streak: 3);
                    break;
                case "lock-edge":
                    // 미스 직후: 연속 0, 존은 넓고(반폭 .10) 바 오른쪽 끝 근처, 마커는 존 밖.
                    Publish(scene, source, SafeStage.Lock, Records(5), total: 5, miss: 4, beep: 2,
                        bar: .12f, zone: .85f, half: .10f, streak: 0);
                    break;
                case "open":
                    Publish(scene, source, SafeStage.Open, Records(5), total: 5, miss: 4, beep: 1, open: .4f);
                    break;
                case "open-full":
                    Publish(scene, source, SafeStage.Open, Records(5), total: 5, miss: 4, beep: 1, open: 1f);
                    break;
                case "deny":
                    // 시작 거부 시점에는 조작 권한이 없다 — 패널이 닫힌 채로 문구만 떠야 한다.
                    Publish(scene, source, SafeStage.Dial, shown: false);
                    InteractionDenialFeed.Publish(scene,
                        InteractionDenial.SafeOperation(SafeOperationDenyReason.ActorRestrained));
                    source.Refresh();
                    break;
                default:
                    Publish(scene, source, SafeStage.Dial);
                    break;
            }
        }

        private static SafeDialGuessRecord[] Records(int count)
        {
            var records = new SafeDialGuessRecord[count];
            for (int i = 0; i < count; i++)
            {
                int a = 1 + i % 9, b = 1 + (i + 3) % 9, c = 1 + (i + 5) % 9, d = 1 + (i + 7) % 9;
                records[i] = new SafeDialGuessRecord($"{a}{b}{c}{d}", i % 3, (i + 1) % 3);
            }
            return records;
        }

        private static async Task Capture(SafeMinigameView view, Camera camera, int width, int height,
            string path, string state)
        {
            var canvas = view.HudCanvas;
            var previousMode = canvas.renderMode;
            var previousCamera = canvas.worldCamera;
            float previousPlane = canvas.planeDistance;
            var previousTarget = camera.targetTexture;
            float previousAspect = camera.aspect;
            int previousMask = camera.cullingMask;

            Transform[] transforms = null;
            int[] layers = null;

            var overlayObject = new GameObject("SafeOfflineCaptureCamera", typeof(Camera));
            var overlay = overlayObject.GetComponent<Camera>();
            overlay.transform.SetPositionAndRotation(camera.transform.position, camera.transform.rotation);
            overlay.enabled = false;
            overlay.clearFlags = CameraClearFlags.SolidColor;
            overlay.cullingMask = 1 << 31;
            overlay.nearClipPlane = .1f;
            // 직교로 둔다. 원근 카메라에 붙이면 캔버스가 거리에 따라 스케일되고, 그 스케일에서
            // TMP 의 SDF 가 무효가 되어 <b>스프라이트만 남고 문구가 통째로 사라진다.</b>
            overlay.orthographic = true;
            overlay.orthographicSize = height / 2f;

            var previousActive = RenderTexture.active;
            var target = RenderTexture.GetTemporary(width, height, 24);
            var mapTarget = RenderTexture.GetTemporary(width, height, 24);

            var backgroundObject = new GameObject("SafeOfflineMapRender", typeof(RectTransform), typeof(RawImage));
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
                overlay.targetTexture = target;
                overlay.aspect = camera.aspect;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = overlay;
                canvas.planeDistance = 1;
                typeof(CanvasScaler).GetMethod("Handle", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.Invoke(canvas.GetComponent<CanvasScaler>(), null);
                Canvas.ForceUpdateCanvases();
                await Task.Yield();
                await Task.Yield();
                Canvas.ForceUpdateCanvases();

                string shot = Path.GetFileName(path);
                bool panelExpected = state != "deny";
                var panel = Part(view, "Panel");
                Check(panel.GetComponent<CanvasGroup>().alpha == (panelExpected ? 1 : 0),
                    "요청한 패널 가시 상태로 촬영 " + shot);
                if (state == "deny")
                    Check(Part(view, "Deny").GetComponent<CanvasGroup>().alpha == 1,
                        "패널이 닫힌 채로도 거부 문구 표시 " + shot);

                foreach (var label in view.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (!label.gameObject.activeInHierarchy || string.IsNullOrEmpty(label.text)) continue;
                    label.ForceMeshUpdate();
                    var box = label.rectTransform.rect;
                    Check(label.preferredWidth <= box.width + .5f,
                        $"문구 가로 초과 없음 {shot}/{label.name} ({label.preferredWidth:F0} > {box.width:F0}) \"{label.text}\"");
                    // 세로가 모자라면 Ellipsis 가 그 줄을 통째로 버린다 — 배경만 남고 글자가 사라진다.
                    // 눈으로만 보면 「글씨가 안 나온다」로 보여서 원인을 못 찾는다. 여기서 잡는다.
                    Check(label.preferredHeight <= box.height + .5f,
                        $"문구 세로 초과 없음 {shot}/{label.name} ({label.preferredHeight:F1} > {box.height:F0}) \"{label.text}\"");
                }

                // 레이어는 여기서 지정한다. TMP 가 문구를 다시 조판하면서 만든 자식(폴백 서브메시)이
                // 앞선 검사 도중에 생기는데, 그 전에 한 번만 칠해 두면 새로 생긴 것들이 31 밖에 남아
                // 오버레이 카메라 컬링에서 통째로 빠진다 — 화면에는 갱신된 문구만 사라져 보인다.
                // 캔버스 모드를 바꾼 뒤 문구를 다시 조판한다. 화면 공간이 바뀌면 SDF 파라미터가
                // 갱신돼야 하는데, 글자가 안 바뀐 라벨은 스스로 다시 만들지 않는다.
                foreach (var label in view.GetComponentsInChildren<TMP_Text>(true))
                {
                    label.SetAllDirty();
                    label.ForceMeshUpdate(true, true);
                }
                Canvas.ForceUpdateCanvases();
                await Task.Yield();
                transforms = view.GetComponentsInChildren<Transform>(true);
                layers = new int[transforms.Length];
                for (int i = 0; i < transforms.Length; i++)
                {
                    layers[i] = transforms[i].gameObject.layer;
                    transforms[i].gameObject.layer = 31;
                }
                Canvas.ForceUpdateCanvases();
                await Task.Yield();

                // 제품의 Overlay 순서를 재현한다. 배경 맵을 먼저 놓고 제품 화면을 마지막에 렌더한다.
                camera.Render();
                overlay.Render();
                RenderTexture.active = target;
                pixels = new Texture2D(width, height, TextureFormat.RGBA32, false);
                pixels.ReadPixels(new UnityEngine.Rect(0, 0, width, height), 0, 0);
                pixels.Apply();
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previousActive;
                overlay.targetTexture = null;
                background.texture = null;
                UnityEngine.Object.DestroyImmediate(backgroundObject);
                UnityEngine.Object.DestroyImmediate(overlayObject);
                if (pixels != null) UnityEngine.Object.DestroyImmediate(pixels);
                camera.targetTexture = previousTarget;
                camera.aspect = previousAspect;
                camera.cullingMask = previousMask;
                canvas.renderMode = previousMode;
                canvas.worldCamera = previousCamera;
                canvas.planeDistance = previousPlane;
                if (transforms != null && layers != null)
                    for (int i = 0; i < transforms.Length; i++)
                        if (transforms[i] != null) transforms[i].gameObject.layer = layers[i];
                RenderTexture.ReleaseTemporary(target);
                RenderTexture.ReleaseTemporary(mapTarget);
            }
        }

        private static GameObject Part(SafeMinigameView view, string name)
        {
            foreach (var child in view.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child.gameObject;
            throw new InvalidOperationException("화면 요소를 찾지 못했다: " + name);
        }
    }
}
