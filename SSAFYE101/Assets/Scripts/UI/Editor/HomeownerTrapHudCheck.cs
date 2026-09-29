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
    public static class HomeownerTrapHudCheck
    {
        private const string Key = "GetOut.UI361.Check.";
        private static int _checks;
        private static long _feedbackId;
        private sealed class Source : IHomeownerTrapHudSource
        {
            private Action _changed;
            public HomeownerTrapHudSnapshot CurrentSnapshot { get; private set; }
            public event Action Changed { add => _changed += value; remove => _changed -= value; }
            public int Subscribers => _changed?.GetInvocationList().Length ?? 0;
            public void Publish(HomeownerTrapHudSnapshot snapshot) { CurrentSnapshot = snapshot; _changed?.Invoke(); }
        }
        static HomeownerTrapHudCheck()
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
            foreach (string name in new[] { "cable-tie", "success", "warning", "unknown" })
            {
                var importer = AssetImporter.GetAtPath("Assets/UI/Resources/UI/Icons/trap-hud-" + name + ".png") as TextureImporter;
                if (importer == null) throw new InvalidOperationException("승인 아이콘 누락: " + name);
                importer.textureType = TextureImporterType.Default; importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true; importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = TextureWrapMode.Clamp; importer.SaveAndReimport();
            }
            BootstrapSceneSetup.ValidateEntryScene();
            SessionState.SetString(Key + "PreviousStart", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath, OpenSceneMode.Single);
            SessionState.SetBool(Key + "Active", true); SessionState.SetBool(Key + "Passed", false);
            EditorApplication.EnterPlaymode();
        }
        // 상태·수량·키·언어 문구는 Editor 예시다. 제품 공급자는 S362에서 연결한다.
        private static HomeownerTrapHudSnapshot State(string name, bool ko = true)
        {
            var items = new[] {
                new HomeownerTrapHudItem("Lego", ko ? "블록 함정" : "Block trap", "4 / 4", ko ? "설치 가능" : "Can place"),
                new HomeownerTrapHudItem("Banana", ko ? "바나나" : "Banana", "0 / 4", ko ? "수량 부족" : "No stock"),
                new HomeownerTrapHudItem("Slime", ko ? "슬라임" : "Slime", "2 / 4", ko ? "설치 가능" : "Can place") };
            var s = new HomeownerTrapHudSnapshot {
                Visible = name != "hidden", Items = items, SelectedIndex = 0,
                SelectionBinding = "G", SelectionHint = ko ? "함정 선택" : "Select trap",
                ReleaseHint = ko ? "키를 놓아 선택" : "Release to select", CancelHint = ko ? "중앙으로 이동해 취소" : "Move to center to cancel",
                RoleLabel = ko ? "집주인" : "Homeowner", CableTieQuantity = "4", CableTieLabel = ko ? "케이블타이" : "Cable ties",
                EmptyLabel = ko ? "함정 정보 없음" : "No trap information", AccessibleText = ko ? "집주인 함정 정보" : "Homeowner trap information",
                ActionBinding = "F", ActionLabel = ko ? "설치 가능" : "Can place", DetailLabel = ko ? "길게 눌러 설치" : "Hold to place",
                FeedbackId = ++_feedbackId, FeedbackDurationSeconds = 10
            };
            s.State = name switch {
                "available" => HomeownerTrapHudState.PlacementAvailable,
                "blocked" => HomeownerTrapHudState.PlacementBlocked,
                "placing" or "unknown" => HomeownerTrapHudState.Placing,
                "cancelled" => HomeownerTrapHudState.Cancelled,
                "placed" => HomeownerTrapHudState.PlacementComplete,
                "recovery" => HomeownerTrapHudState.RecoveryAvailable,
                "full" => HomeownerTrapHudState.RecoveryBlocked,
                "recovering" => HomeownerTrapHudState.Recovering,
                "recovered" => HomeownerTrapHudState.RecoveryComplete,
                _ => HomeownerTrapHudState.Idle };
            switch (name)
            {
                case "wheel": case "wheel-hover": case "cancel": s.WheelOpen = true; s.CandidateIndex = name == "wheel" ? 0 : name == "wheel-hover" ? 1 : -1; break;
                case "empty": s.Items = Array.Empty<HomeownerTrapHudItem>(); s.SelectedIndex = -1; s.WheelOpen = true; break;
                case "single": s.Items = new[] { items[1] }; s.SelectedIndex = 0; s.WheelOpen = true; break;
                case "blocked": s.ActionLabel = ko ? "설치 불가" : "Cannot place"; s.DetailLabel = ko ? "물체와 겹쳐 있습니다" : "Overlaps another object"; break;
                case "placing": case "recovering":
                    s.Progress01 = .6f; s.ProgressLabel = "60%";
                    s.ActionLabel = ko ? (name == "placing" ? "설치 중" : "회수 중") : (name == "placing" ? "Placing" : "Recovering");
                    s.DetailLabel = ko ? "키를 놓으면 취소" : "Release to cancel"; break;
                case "unknown": s.ActionLabel = ko ? "진행 확인 중" : "Awaiting progress"; s.DetailLabel = ko ? "키를 놓으면 취소" : "Release to cancel"; break;
                case "cancelled": s.ActionLabel = ko ? "중단됨" : "Interrupted"; s.DetailLabel = ko ? "진행 초기화" : "Progress reset"; s.ActionBinding = ""; break;
                case "placed": s.ActionLabel = ko ? "함정 설치 완료" : "Trap placed"; s.DetailLabel = ko ? "1초 후 활성화됩니다" : "Activates in 1 second"; s.Items = new[] { new HomeownerTrapHudItem("Lego", items[0].Name, "3 / 4", items[0].Availability), items[1], items[2] }; break;
                case "recovery": s.ActionLabel = ko ? "함정 회수" : "Recover trap"; s.DetailLabel = ko ? "1초 동안 유지" : "Hold for 1 second"; break;
                case "full": s.ActionLabel = ko ? "회수 불가" : "Cannot recover"; s.DetailLabel = ko ? "함정 슬롯이 가득 찼습니다" : "Trap inventory is full"; break;
                case "recovered": s.ActionLabel = ko ? "함정 회수 완료" : "Trap recovered"; s.DetailLabel = ko ? "보유 수량 4 / 4" : "Inventory 4 / 4"; break;
                case "long": s.SelectionBinding = "Left Shift"; s.Items = new[] { new HomeownerTrapHudItem("Lego", ko ? "정원 창고의 블록 함정" : "Block trap from garden storage", "2147483647 / 2147483647", ko ? "설치 가능" : "Can place"), items[1], items[2] }; break;
                case "five": s.WheelOpen = true; s.CandidateIndex = 4; s.Items = items.Concat(new[] {new HomeownerTrapHudItem("Unknown1", ko ? "알 수 없는 함정" : "Unknown trap", "8 / 12", ""), new HomeownerTrapHudItem("Unknown2", ko ? "알 수 없는 함정" : "Unknown trap", "0 / 125", "")}).ToArray(); break;
            }
            return s;
        }
        private static void GeometryChecks()
        {
            for (int anchor = 0; anchor < 3; anchor++)
            {
                float total = 0;
                for (int i = 0; i < 3; i++)
                {
                    HomeownerTrapRadialLayout.GetAngles(3, anchor, i, out float center, out float span);
                    Check(span == 120, "9월 12일 확정 N3 균등 120도"); total += span;
                    LobbyRadialLayout.GetAngles(3, anchor, i, out float lobbyCenter, out float lobbySpan);
                    Check(center == lobbyCenter && span == lobbySpan, "기존 로비와 본게임 조각 위치·비율 일치");
                    foreach (float offset in new[] { -span / 2 + .01f, 0, span / 2 - .01f })
                    {
                        float angle = (center + offset) * Mathf.Deg2Rad;
                        Check(HomeownerTrapRadialLayout.HitTest(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 220, 3, anchor) == i, "조각 내부와 양쪽 경계 입력 일치");
                    }
                }
                Check(total == 360, "전체 원 분할");
                Check(HomeownerTrapRadialLayout.HitTest(Vector2.zero, 3, anchor) == -1, "중앙 취소");
            }
            Check(HomeownerTrapRadialLayout.HitTest(Vector2.up * 200, 1, 0) == -1, "단일 목록 휠 없음");
            Check(HomeownerTrapRadialLayout.HitTest(new Vector2(float.NaN, 1), 3, 0) == -1, "비유효 포인터 취소");
            var hold = State("placing"); hold.Progress01 = 1;
            Check(hold.State == HomeownerTrapHudState.Placing && hold.Items[0].Quantity == "4 / 4", "100%가 성공·재고 변경을 판정하지 않음");
            hold.Progress01 = float.NaN; Check(hold.DisplayProgress == null, "비유효 진행률 미수신 처리");
            hold.Progress01 = 7; Check(hold.DisplayProgress == 1, "표시 범위만 제한");
        }
        private static async void RunChecks()
        {
            _checks = 0; string error = null;
            Application.LogCallback log = (message, stack, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error ??= message; };
            Application.logMessageReceived += log;
            try
            {
                GeometryChecks();
                await Until(() => SceneManager.GetActiveScene().path == BootstrapSceneSetup.LobbyPath, "Bootstrap → Lobby");
                var load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath, LoadSceneMode.Single);
                await Until(() => load.isDone, "오프라인 Game Main");
                Check(UnityEngine.Object.FindObjectsByType<HomeownerTrapHudView>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 0, "제품 자동 생성·가짜 데이터 없음");
                var camera = Camera.main; Check(camera != null, "실제 맵 카메라");
                var hud = new GameObject("OfflineHomeownerTrapFixture").AddComponent<HomeownerTrapHudView>();
                var source = new Source(); hud.Bind(source); source.Publish(State("placing"));
                await Until(() => Text(hud, "ActionLabel") == "설치 중" && Part(hud, "TrapMicroFeedback").activeInHierarchy, "공급된 설치 진행 상태 표시");
                Check(source.Subscribers == 1, "단일 구독");
                Check(Text(hud, "SelectedQuantity") == "4 / 4", "진행 중 재고 유지");
                hud.enabled = false; Check(source.Subscribers == 0 && !Part(hud, "HomeownerHud").activeSelf, "비활성 구독·화면 해제");
                source.Publish(State("recovered", false)); hud.enabled = true;
                await Until(() => Text(hud, "NoticeTitle") == "Trap recovered", "재활성 최신값·언어");
                var old = source; source = new Source(); source.Publish(State("wheel")); hud.Bind(source); hud.Bind(source);
                await Until(() => hud.WheelVisible, "휠 공급값 표시");
                Check(old.Subscribers == 0 && source.Subscribers == 1, "공급자 교체·중복 구독 없음");
                Check(hud.SuppressCrosshair && hud.NonessentialHudAlpha == .45f, "통합용 조준점·비필수 HUD 표시 신호");
                Check(hud.CandidateAt(Vector2.up * 220) == 0 && hud.CandidateAt(Vector2.zero) == -1, "같은 기하 판정·중앙 취소");
                source.Publish(State("placing")); await Task.Yield(); await Task.Yield();
                Check(hud.GetComponentsInChildren<Graphic>(true).All(g => !g.raycastTarget) && hud.GetComponentsInChildren<GraphicRaycaster>(true).Length == 0, "입력 가로채기 없음");
                float previousScale = Time.timeScale;
                try
                {
                    Time.timeScale = 0; source.Publish(State("full")); await Until(() => Text(hud, "ActionLabel") == "회수 불가", "시간 정지와 무관한 표시 갱신");
                    var notice = State("recovered"); notice.FeedbackDurationSeconds = .15f; source.Publish(notice);
                    await Until(() => Part(hud, "TrapNotice").activeInHierarchy, "승인 완료 안내 표시");
                    await Until(() => !Part(hud, "TrapNotice").activeInHierarchy, "공급된 안내 시간 뒤 숨김");
                    source.Publish(notice); await Task.Yield(); await Task.Yield();
                    Check(!Part(hud, "TrapNotice").activeInHierarchy, "같은 완료 ID가 언어·재전송으로 재생되지 않음");
                    Check(Text(hud, "SelectedQuantity") == "4 / 4", "안내 만료가 재고를 바꾸지 않음");
                }
                finally { Time.timeScale = previousScale; }
                string directory = Path.GetFullPath("../docs/ui_ux/S361_review/equal-sectors"); Directory.CreateDirectory(directory);
                var report = new StringBuilder("S361 실제 Game Main 배경 + Editor 고정 상태 표시. 실제 게임 연결·플레이어 시점·네트워크 검증 아님.\n");
                int captures = 0;
                foreach (bool ko in new[] { true, false })
                foreach (string name in new[] { "base", "available", "blocked", "placing", "unknown", "cancelled", "placed", "recovery", "full", "recovering", "recovered", "wheel", "wheel-hover", "cancel", "empty", "single", "long", "five", "hidden" })
                foreach (int width in new[] { 1920, 1728, 1440 })
                {
                    var s = State(name, ko); source.Publish(s); await Task.Yield(); await Task.Yield();
                    string file = $"{(ko ? "ko" : "en")}-{name}-{width}.png";
                    await Capture(hud, camera, width, 1080, Path.Combine(directory, file), s);
                    report.AppendLine(file + " | " + s.State); captures++; await Task.Yield();
                }
                source.Publish(null); await Task.Yield(); Check(!Part(hud, "HomeownerHud").activeInHierarchy, "미수신 숨김");
                hud.Bind(null); Check(source.Subscribers == 0 && hud.CandidateAt(Vector2.up * 220) == -1, "해제 시 구독·판정 해제");
                hud.Bind(source); UnityEngine.Object.Destroy(hud.gameObject); await Task.Yield(); await Task.Yield();
                Check(source.Subscribers == 0, "파괴 시 해제"); Check(error == null, "실행 오류 없음: " + error);
                string result = $"[UI-361] PASS {_checks} checks, {captures} captures. 오프라인 표시 검사; 실제 데이터·멀티플레이 미검증.";
                report.AppendLine(result); File.WriteAllText(Path.Combine(directory, "checks.txt"), report.ToString()); Debug.Log(result);
                SessionState.SetBool(Key + "Passed", true);
            }
            catch (Exception exception) { Debug.LogError("[UI-361] FAIL " + exception); }
            finally { Application.logMessageReceived -= log; EditorApplication.ExitPlaymode(); }
        }
        private static GameObject Part(HomeownerTrapHudView hud, string name) => hud.GetComponentsInChildren<Transform>(true).Single(t => t.name == name).gameObject;
        private static string Text(HomeownerTrapHudView hud, string name) => Part(hud, name).GetComponent<TMP_Text>().text;
        private static async Task Capture(HomeownerTrapHudView hud, Camera camera, int width, int height, string path, HomeownerTrapHudSnapshot expected)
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
                Check(Part(hud, "HomeownerHud").activeInHierarchy == expected.Visible, "가시 상태 " + Path.GetFileName(path));
                Check(Part(hud, "WheelOverlay").activeInHierarchy == expected.ShowWheel, "N=0/1 휠 숨김·N개 휠 표시 " + Path.GetFileName(path));
                if (expected.Visible)
                {
                    bool hold = expected.State == HomeownerTrapHudState.Placing || expected.State == HomeownerTrapHudState.Recovering;
                    Check(Part(hud, "ProgressTrack").activeInHierarchy == (hold && expected.DisplayProgress.HasValue && !expected.ShowWheel), "진행률 미수신·차단 상태 숨김 " + Path.GetFileName(path));
                    if (expected.SelectedIndex >= 0 && expected.SelectedIndex < expected.Items.Count)
                        Check(Text(hud, "SelectedQuantity") == expected.Items[expected.SelectedIndex].Quantity, "수량 원문 보존 " + Path.GetFileName(path));
                    if (expected.ShowWheel)
                        Check(hud.GetComponentsInChildren<Transform>().Count(t => t.name.StartsWith("TrapSlot")) == expected.Items.Count, "동적 슬롯 수 일치 " + Path.GetFileName(path));
                }
                foreach (var label in hud.GetComponentsInChildren<TMP_Text>())
                {
                    label.ForceMeshUpdate();
                    Check(!label.isTextOverflowing,
                        $"문구 영역 초과 없음 {Path.GetFileName(path)}/{label.name}: rect={label.rectTransform.rect.size}, preferred={label.preferredWidth},{label.preferredHeight}");
                }
                // 제품의 Overlay 순서를 재현한다. 색보정 완료된 맵을 배경으로 놓고 제품 HUD를 마지막에 렌더한다.
                camera.Render();
                overlay.Render();
                RenderTexture.active = target;
                pixels = new Texture2D(width, height, TextureFormat.RGBA32, false);
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                pixels.Apply();
                if (expected.Visible)
                {
                    foreach (string part in new[] { "UtilityStrip", "TrapMicroFeedback", "TrapNotice" })
                    {
                        var obj = Part(hud, part); if (!obj.activeInHierarchy) continue;
                        var corners = new Vector3[4]; obj.GetComponent<RectTransform>().GetWorldCorners(corners);
                        var bottomLeft = overlay.WorldToScreenPoint(corners[0]); var topRight = overlay.WorldToScreenPoint(corners[2]);
                        Check(bottomLeft.x >= 0 && bottomLeft.y >= 0 && topRight.x <= width && topRight.y <= height, "화면 경계 " + part + "/" + Path.GetFileName(path));
                    }
                    bool bright = false;
                    for (int y = 48; y < 190 && !bright; y++)
                    for (int x = width / 2; x < width - 32; x++)
                    {
                        var pixel = pixels.GetPixel(x, y);
                        if (pixel.r > .75f && pixel.g > .72f && pixel.b > .6f) { bright = true; break; }
                    }
                    Check(bright || expected.ShowWheel, "HUD 실제 글리프 픽셀 " + Path.GetFileName(path));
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
        private static void Check(bool condition, string name) { if (!condition) throw new InvalidOperationException(name); _checks++; }
    }
}

