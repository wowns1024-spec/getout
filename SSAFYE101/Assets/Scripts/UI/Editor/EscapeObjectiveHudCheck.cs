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
    public static class EscapeObjectiveHudCheck
    {
        private const string Key = "GetOut.UI370.Check.";
        private static int _checks, _id;
        private sealed class Source : IEscapeObjectiveHudSource
        {
            private Action _changed;
            public EscapeObjectiveHudSnapshot CurrentSnapshot { get; private set; }
            public event Action Changed { add => _changed += value; remove => _changed -= value; }
            public int Subscribers => _changed?.GetInvocationList().Length ?? 0;
            public void Publish(EscapeObjectiveHudSnapshot snapshot) { CurrentSnapshot = snapshot; _changed?.Invoke(); }
        }
        static EscapeObjectiveHudCheck()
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
            var importer = AssetImporter.GetAtPath("Assets/UI/Resources/UI/Icons/escape-hud-exit.png") as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Figma 출구 아이콘 누락");
            importer.textureType = TextureImporterType.Default; importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true; importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp; importer.SaveAndReimport();
            BootstrapSceneSetup.ValidateEntryScene();
            SessionState.SetString(Key + "PreviousStart", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath, OpenSceneMode.Single);
            SessionState.SetBool(Key + "Active", true); SessionState.SetBool(Key + "Passed", false);
            EditorApplication.EnterPlaymode();
        }
        // 아래 문구·국면 예시는 Editor 고정 상태다. 실제 역할/탈출 개방/돈보따리 소유를 판정하지 않는다.
        private static EscapeObjectiveHudSnapshot State(string name, bool ko = true)
        {
            string Copy(string korean, string english) => ko ? korean : english;
            var s = new EscapeObjectiveHudSnapshot {
                Visible = name != "hidden", ContextId = "offline-match", EscapeNoticeId = "escape-" + ++_id,
                ObjectiveLabel = Copy("현재 목표", "CURRENT OBJECTIVE"),
                ObjectiveText = Copy("역할 목표를 수행하세요", "Work toward your role objective."),
                ObjectiveDuringNotice = Copy("역할 목표를 수행하세요", "Work toward your role objective."),
                NoticeCategory = Copy("안내", "NOTICE"), NoticeTitle = Copy("탈출 경로 활성화", "ESCAPE ROUTES ACTIVE"),
                NoticeDetail = Copy("위치는 직접 찾아야 합니다.", "Find the routes yourself.")
            };
            switch (name)
            {
                case "notice": case "reduced": case "wide":
                    s.RequestEscapeNotice = true; s.ReduceMotion = name == "reduced";
                    s.ObjectiveText = Copy("돈보따리 반출을 막으세요", "Stop the Money Bag from escaping.");
                    if (name == "wide") s.NoticeTitle = Copy("탈출 경로 활성화 · 직접 찾아 이동하세요", "ESCAPE ROUTES ARE ACTIVE — FIND A WAY OUT");
                    break;
                case "homeowner": s.ObjectiveText = Copy("돈보따리 반출을 막으세요", "Stop the Money Bag from escaping."); break;
                case "no-bag": s.ObjectiveText = Copy("돈보따리를 확보하고 탈출하세요", "Secure the Money Bag and escape."); break;
                case "carrying": s.ObjectiveText = Copy("돈보따리를 들고 탈출 지점으로 이동하세요", "Carry the Money Bag to an escape route."); break;
                case "dropped": s.ObjectiveText = Copy("돈보따리를 다시 확보하고 탈출하세요", "Recover the Money Bag and escape."); break;
                case "unknown": s.ObjectiveText = Copy("목표 정보를 확인하고 있습니다", "Awaiting objective information"); break;
                case "missing": s.ObjectiveText = ""; break;
                case "long": s.ObjectiveText = Copy("아주 긴 목표 문구의 전체 원문은 유지하면서 화면에서 다른 HUD를 덮지 않도록 안전한 폭 안에서 표시합니다", "A very long objective description keeps its original text while using a bounded display width that protects the other gameplay HUD."); break;
            }
            return s;
        }
        private static void MotionChecks()
        {
            foreach (bool reduced in new[] { false, true })
            {
                float enter = EscapeNoticeMotion.EnterSeconds(reduced), outAt = EscapeNoticeMotion.FadeOutAt(reduced);
                Check(Mathf.Abs(outAt - enter - 2.5f) < .0001f, "완전 표시 유지 2.5초");
                Check(EscapeNoticeMotion.Alpha(0, reduced) == 0 && Mathf.Abs(EscapeNoticeMotion.Alpha(enter / 2, reduced) - .5f) < .001f, "진입 중 Fade");
                Check(EscapeNoticeMotion.Alpha(enter + 1, reduced) == 1, "유지 중 Alpha 1");
                Check(EscapeNoticeMotion.ObjectiveBlend(outAt - .001, reduced) == 0, "퇴장 전 이전 목표 유지");
                Check(Mathf.Abs(EscapeNoticeMotion.ObjectiveBlend(outAt + .08, reduced) - .5f) < .001f, "퇴장과 함께 160ms 교차 전환");
                Check(EscapeNoticeMotion.ObjectiveBlend(EscapeNoticeMotion.EndAt(reduced), reduced) == 1, "목표 전환 완료");
                Check(EscapeNoticeMotion.Alpha(EscapeNoticeMotion.BannerEndAt(reduced), reduced) == 0, "배너 완전 퇴장");
                Check(EscapeNoticeMotion.Slide(0, reduced) == (reduced ? 0 : 16), "동작 줄이기 위치 이동 제거");
            }
            Check(EscapeNoticeMotion.Alpha(double.NaN, false) == 0, "비유효 경과 표시 숨김");
        }
        private static async void RunChecks()
        {
            _checks = 0; string error = null;
            Application.LogCallback log = (message, stack, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error ??= message; };
            Application.logMessageReceived += log;
            try
            {
                MotionChecks();
                await Until(() => SceneManager.GetActiveScene().path == BootstrapSceneSetup.LobbyPath, "실제 Bootstrap Play → Lobby");
                var load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath, LoadSceneMode.Single);
                await Until(() => load.isDone, "오프라인 Game Main");
                var product = UnityEngine.Object.FindObjectsByType<EscapeObjectiveRuntime>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                Check(product.Length == 1 && !product[0].CurrentSnapshot.Visible, "제품 설치·실데이터 미수신 숨김");
                product[0].enabled = false;
                var camera = Camera.main; Check(camera != null, "실제 맵 카메라");
                var hud = new GameObject("OfflineEscapeObjectiveFixture").AddComponent<EscapeObjectiveHudView>();
                var source = new Source(); hud.Bind(source); var initial = State("base"); source.Publish(initial);
                await Until(() => Part(hud, "EscapeObjectiveHud").activeInHierarchy && Text(hud, "CurrentObjectiveText") == initial.ObjectiveText, "현재 목표 공급값 표시");
                Check(source.Subscribers == 1 && !hud.NoticeVisible, "기본 목표·공지 미요청");
                float previousScale = Time.timeScale;
                try
                {
                    Time.timeScale = 0; var notice = State("notice"); source.Publish(notice);
                    await Until(() => hud.NoticeVisible && hud.NoticeAge >= .25, "시간 정지 중 승인 진입·유지");
                    Check(hud.NoticeAlpha == 1 && hud.ObjectiveBlend == 0, "유지 중 완전 표시·이전 목표");
                    double age = hud.NoticeAge; source.Publish(notice); hud.Bind(source);
                    await Task.Yield(); Check(hud.NoticeAge >= age, "중복 요청/Bind가 시간을 초기화하지 않음");
                    var translated = State("notice", false); translated.EscapeNoticeId = notice.EscapeNoticeId; source.Publish(translated);
                    await Task.Yield(); await Task.Yield();
                    Check(Text(hud, "EscapeNoticeTitle") == translated.NoticeTitle && hud.NoticeAge >= age, "언어 전환·동일 ID 재시작 없음");
                    await Until(() => hud.ObjectiveBlend > 0 && hud.NoticeVisible, "배너 퇴장과 목표 교체 동시 진행");
                    Check(Part(hud, "CurrentObjectiveText").activeInHierarchy, "공지와 지속 정보 사이 공백 없음");
                    await Until(() => !hud.NoticeVisible && hud.ObjectiveBlend == 1, "전환 완료·배너 숨김");
                    source.Publish(translated); await Task.Yield(); Check(!hud.NoticeVisible, "완료된 같은 공지 재생 없음");
                    var next = State("notice"); next.ContextId = "next-match"; next.EscapeNoticeId = translated.EscapeNoticeId; source.Publish(next);
                    await Until(() => hud.NoticeVisible, "다음 경기에서 같은 공지 ID 허용");
                    next.Visible = false; source.Publish(next); Check(!Part(hud, "EscapeObjectiveHud").activeSelf, "종료가 전환보다 우선");
                    next.Visible = true; source.Publish(next); await Task.Yield(); await Task.Yield(); Check(!hud.NoticeVisible, "종료 후 과거 공지 재생 없음");
                    var late = State("homeowner"); source.Publish(late); await Task.Yield(); late.RequestEscapeNotice = true; source.Publish(late);
                    await Task.Yield(); Check(!hud.NoticeVisible, "늦은 구독에서 소비한 현재값은 공지로 재생하지 않음");
                }
                finally { Time.timeScale = previousScale; }
                hud.enabled = false; Check(source.Subscribers == 0 && hud.AccessibleText == "", "비활성 구독·표시 해제");
                source.Publish(State("carrying", false)); hud.enabled = true;
                await Until(() => Text(hud, "CurrentObjectiveText") == "Carry the Money Bag to an escape route.", "재활성 최신 목표 복원");
                var old = source; source = new Source(); source.Publish(State("no-bag")); hud.Bind(source); hud.Bind(source);
                Check(old.Subscribers == 0 && source.Subscribers == 1, "공급자 교체·단일 구독");
                Check(hud.GetComponentsInChildren<Graphic>(true).All(g => !g.raycastTarget) && hud.GetComponentsInChildren<GraphicRaycaster>(true).Length == 0, "입력·게임 권한에 관여하지 않음");
                string directory = Path.GetFullPath("../docs/ui_ux/S370_review/captures"); Directory.CreateDirectory(directory);
                var report = new StringBuilder("S370 실제 Bootstrap Play → Lobby → 오프라인 Game Main + Editor 고정 상태. 실데이터/실제 플레이어 시점/네트워크 검증 아님.\n");
                int captures = 0;
                foreach (bool ko in new[] { true, false })
                foreach (string name in new[] { "base", "notice", "reduced", "wide", "homeowner", "no-bag", "carrying", "dropped", "unknown", "missing", "long", "hidden" })
                foreach (int width in new[] { 1920, 1728, 1440 })
                {
                    var s = State(name, ko); source.Publish(s); await Task.Yield(); await Task.Yield();
                    if (s.RequestEscapeNotice) await Until(() => hud.NoticeAge >= .25 && hud.NoticeVisible, "캡처 유지 구간");
                    string file = $"{(ko ? "ko" : "en")}-{name}-{width}.png";
                    await Capture(hud, camera, width, 1080, Path.Combine(directory, file), s);
                    report.AppendLine(file); captures++; await Task.Yield();
                }
                source.Publish(null); await Task.Yield(); Check(!Part(hud, "EscapeObjectiveHud").activeInHierarchy, "미수신 전체 숨김");
                hud.Bind(null); Check(source.Subscribers == 0, "명시적 공급 해제");
                hud.Bind(source); UnityEngine.Object.Destroy(hud.gameObject); await Task.Yield(); await Task.Yield();
                Check(source.Subscribers == 0, "파괴 구독 해제"); Check(error == null, "실행 오류 없음: " + error);
                string result = $"[UI-370] PASS {_checks} checks, {captures} captures. 표시·오프라인 검사이며 실제 연결·멀티플레이 미검증.";
                report.AppendLine(result); File.WriteAllText(Path.Combine(directory, "checks.txt"), report.ToString()); Debug.Log(result);
                SessionState.SetBool(Key + "Passed", true);
            }
            catch (Exception exception) { Debug.LogError("[UI-370] FAIL " + exception); }
            finally { Application.logMessageReceived -= log; EditorApplication.ExitPlaymode(); }
        }
        private static GameObject Part(EscapeObjectiveHudView hud, string name) => hud.GetComponentsInChildren<Transform>(true).Single(t => t.name == name).gameObject;
        private static string Text(EscapeObjectiveHudView hud, string name) => Part(hud, name).GetComponent<TMP_Text>().text;
        private static void Check(bool condition, string name) { if (!condition) throw new InvalidOperationException(name); _checks++; }
        private static async Task Until(Func<bool> ready, string name)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 45;
            while (!ready()) { if (Time.realtimeSinceStartupAsDouble > deadline) throw new TimeoutException(name); await Task.Yield(); }
            Check(true, name);
        }
        private static async Task Capture(EscapeObjectiveHudView hud, Camera camera, int width, int height, string path, EscapeObjectiveHudSnapshot expected)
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
                Check(Part(hud, "EscapeObjectiveHud").activeInHierarchy == expected.Visible, "가시 상태 " + Path.GetFileName(path));
                if (expected.Visible)
                {
                    Check(hud.NoticeVisible == expected.RequestEscapeNotice, "요청된 배너만 표시: " + Path.GetFileName(path) + "/age=" + hud.NoticeAge);
                    Check(Part(hud, "CurrentObjective").activeInHierarchy == (expected.ShowObjective && !string.IsNullOrWhiteSpace(expected.ObjectiveText)), "미수신 목표를 조작하지 않음");
                    Check(Text(hud, "CurrentObjectiveText") == expected.ObjectiveText, "목표 원문 보존");
                    Check(hud.ObjectiveBlend == (expected.RequestEscapeNotice ? 0 : 1), "전환 전후 목표 상태");
                }
                foreach (var label in hud.GetComponentsInChildren<TMP_Text>())
                {
                    label.ForceMeshUpdate();
                    bool intentional = Path.GetFileName(path).Contains("-long-") && label.name == "CurrentObjectiveText";
                    Check(intentional || !label.isTextOverflowing, $"문구 영역 {Path.GetFileName(path)}/{label.name}: {label.rectTransform.rect.size}/{label.preferredWidth},{label.preferredHeight}");
                    Check(label.preferredHeight <= label.rectTransform.rect.height + .1f, "세로 글리프 잘림 없음: " + label.name);
                }
                if (Path.GetFileName(path).Contains("-long-")) Check(hud.AccessibleText.Contains(expected.ObjectiveText), "긴 목표 원문 보존");
                // 제품의 Overlay 순서를 재현한다. 색보정 완료된 맵을 배경으로 놓고 제품 HUD를 마지막에 렌더한다.
                camera.Render();
                overlay.Render();
                RenderTexture.active = target;
                pixels = new Texture2D(width, height, TextureFormat.RGBA32, false);
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                pixels.Apply();
                if (expected.Visible)
                {
                    foreach (string part in new[] { "CurrentObjective", "EscapeNotice" })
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

