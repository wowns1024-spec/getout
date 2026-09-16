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
    public static class ThiefHudCheck
    {
        private const string Key = "GetOut.UI367.Check.";
        private static int _checks;
        private static long _noticeId;
        private sealed class Source : IThiefHudSource
        {
            private Action _changed;
            public ThiefHudSnapshot CurrentSnapshot { get; private set; }
            public event Action Changed { add => _changed += value; remove => _changed -= value; }
            public int Subscribers => _changed?.GetInvocationList().Length ?? 0;
            public void Publish(ThiefHudSnapshot snapshot) { CurrentSnapshot = snapshot; _changed?.Invoke(); }
        }
        static ThiefHudCheck()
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
            foreach (string path in Directory.GetFiles("Assets/UI/Resources/UI/Icons", "*.png").Where(p => Path.GetFileName(p).StartsWith("thief-hud-") || Path.GetFileName(p).StartsWith("hud-")))
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("아이콘 누락: " + path);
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
        // 테스트 전용 문구·수치. 제품 문구·상태 공급자는 S368에서 연결한다.
        private static ThiefHudSnapshot State(string name, bool ko = true)
        {
            string Copy(string korean, string english) => ko ? korean : english;
            ThiefTeammateSnapshot Member(int index, ThiefTeammateState state, string label) => new() {
                ParticipantId = index.ToString(), DisplayName = "Player " + index, State = state, StatusLabel = label };
            var s = new ThiefHudSnapshot {
                Visible = name != "hidden", CarryingMoneyBag = false,
                RoleLabel = Copy("도둑", "Thief"), MoneyBagLabel = Copy("돈보따리 없음", "No Money Bag"),
                Equipment = new ThiefEquipmentSnapshot { Label = Copy("장비 없음", "No equipment") },
                MissingNameLabel = Copy("이름 없음", "Unnamed"), MissingStatusLabel = Copy("확인 중", "Awaiting state"),
                Teammates = new[] { Member(2, ThiefTeammateState.Normal, Copy("정상", "Normal")), Member(3, ThiefTeammateState.Normal, Copy("정상", "Normal")), Member(4, ThiefTeammateState.Normal, Copy("정상", "Normal")) },
                NoticeId = ++_noticeId, NoticeDurationSeconds = 10
            };
            if (name == "scissors" || name == "blocked" || name == "bound") s.Equipment = new ThiefEquipmentSnapshot {
                Occupied = true, ItemId = "Scissors", Label = Copy("가위 보유", "Scissors owned"), Unavailable = name == "blocked",
                AvailabilityLabel = name == "blocked" ? Copy("사용 불가", "Unavailable") : "" };
            if (name == "crowbar" || name == "lockpick") s.Equipment = new ThiefEquipmentSnapshot {
                Occupied = true, ItemId = name == "crowbar" ? "Crowbar" : "Lockpick", Label = name == "crowbar" ? Copy("빠루 보유", "Crowbar owned") : Copy("락픽 보유", "Lockpick owned") };
            if (name == "carry" || name == "acquired")
            {
                s.CarryingMoneyBag = true; s.MoneyBagLabel = Copy("돈보따리 보유", "Carrying Money Bag");
                s.ShowCarryRestrictions = true; s.SpeedLabel = "-10%"; s.RestrictionLabel = Copy("공격·장비 불가", "Attack/equipment blocked");
                if (name == "acquired") { s.NoticeTitle = Copy("한탕 성공!", "Got the loot!"); s.NoticeDetail = Copy("돈보따리 운반 중", "Carrying the Money Bag"); }
            }
            if (name == "dropped") { s.NoticeCritical = true; s.NoticeTitle = Copy("돈보따리를 떨어뜨렸습니다", "Money Bag dropped"); s.NoticeDetail = Copy("테이저건 피격으로 소유권을 잃었습니다.", "Lost possession after a taser hit."); }
            if (name == "crisis") s.Teammates = new[] { Member(2, ThiefTeammateState.Sleep, Copy("수면", "Asleep")), Member(3, ThiefTeammateState.Knockdown, Copy("기절", "Knocked down")), s.Teammates[2] };
            if (name == "bound")
            {
                s.Teammates = new[] { Member(2, ThiefTeammateState.Bound, Copy("속박 · 구조 필요", "Bound · Rescue needed")), s.Teammates[1], s.Teammates[2] };
                s.NoticeTitle = Copy("동료가 묶였습니다", "Teammate bound"); s.NoticeDetail = Copy("가위가 있어야 구조할 수 있습니다.", "Scissors are required for rescue.");
            }
            if (name == "outcomes") s.Teammates = new[] { Member(2, ThiefTeammateState.Escaped, Copy("탈출함", "Escaped")), Member(3, ThiefTeammateState.Left, Copy("이탈", "Left")), s.Teammates[2] };
            if (name == "unknown") { s.CarryingMoneyBag = null; s.MoneyBagLabel = Copy("소유 확인 중", "Awaiting ownership"); s.Equipment = null; s.Teammates = new[] { new ThiefTeammateSnapshot() }; }
            if (name == "long")
            {
                s.Teammates = new[] { Member(2, ThiefTeammateState.Bound, Copy("속박 · 구조 필요", "Bound · Rescue needed")), s.Teammates[1], s.Teammates[2] };
                s.Teammates[0].DisplayName = Copy("아주 긴 닉네임을 사용하는 우리 팀 도둑 플레이어", "Very long Steam display name for our teammate");
                s.Teammates[1].DisplayName = "<b>Player</b>\n\t3"; s.Teammates[2].DisplayName = "\n\t";
            }
            return s;
        }
        private static async void RunChecks()
        {
            _checks = 0; string error = null;
            Application.LogCallback log = (message, stack, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error ??= message; };
            Application.logMessageReceived += log;
            try
            {
                await Until(() => SceneManager.GetActiveScene().path == BootstrapSceneSetup.LobbyPath, "Bootstrap → Lobby");
                var load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath, LoadSceneMode.Single);
                await Until(() => load.isDone, "오프라인 Game Main");
                var products = UnityEngine.Object.FindObjectsByType<ThiefEquipmentRuntime>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                Check(products.Length == 1 && products[0].CurrentSnapshot?.Visible != true, "제품 자동 생성·실제 상태 미수신 숨김");
                var camera = Camera.main; Check(camera != null, "실제 맵 카메라");
                var hud = new GameObject("OfflineThiefHudFixture").AddComponent<ThiefHudView>();
                var source = new Source(); hud.Bind(source); source.Publish(State("base"));
                await Until(() => Text(hud, "MoneyBagLabel") == "돈보따리 없음" && Part(hud, "ThiefHud").activeInHierarchy, "공급값 표시");
                Check(source.Subscribers == 1, "단일 구독");
                hud.enabled = false; Check(source.Subscribers == 0 && !Part(hud, "ThiefHud").activeSelf, "비활성 구독·화면 해제");
                source.Publish(State("scissors", false)); hud.enabled = true;
                await Until(() => Text(hud, "EquipmentLabel") == "Scissors owned", "재활성 최신값·언어");
                var old = source; source = new Source(); source.Publish(State("carry")); hud.Bind(source); hud.Bind(source);
                await Until(() => Part(hud, "RestrictionSlot").activeInHierarchy, "운반 제한 표시");
                Check(old.Subscribers == 0 && source.Subscribers == 1, "공급자 교체·중복 구독 없음");
                Check(hud.GetComponentsInChildren<Graphic>(true).All(g => !g.raycastTarget) && hud.GetComponentsInChildren<GraphicRaycaster>(true).Length == 0, "게임 입력을 가로채지 않음");
                var unusual = State("carry"); unusual.ShowCarryRestrictions = false; unusual.SpeedLabel = "-7%"; source.Publish(unusual);
                await Task.Yield(); await Task.Yield();
                Check(!Part(hud, "RestrictionSlot").activeInHierarchy && unusual.CarryingMoneyBag == true, "돈보따리 소유에서 권한·속도를 추론하지 않음");
                var restore = State("scissors"); source.Publish(restore); await Task.Yield(); await Task.Yield();
                Check(Part(hud, "EquipmentSlot").activeInHierarchy && !Part(hud, "EquipmentDisabledIcon").activeSelf && restore.Equipment.ItemId == "Scissors", "운반 후 공급된 장비·가용 상태 복구");
                float previousScale = Time.timeScale;
                try
                {
                    Time.timeScale = 0; var notice = State("dropped"); notice.NoticeDurationSeconds = .15f; source.Publish(notice);
                    await Until(() => Part(hud, "ThiefNotice").activeInHierarchy, "시간 정지 중 드롭 안내");
                    await Until(() => !Part(hud, "ThiefNotice").activeInHierarchy, "공급된 시간 뒤 안내 숨김");
                    source.Publish(notice); hud.Bind(source); await Task.Yield(); await Task.Yield();
                    Check(!Part(hud, "ThiefNotice").activeInHierarchy, "같은 ID·중복 Bind가 안내를 재생하지 않음");
                    Check(notice.CarryingMoneyBag == false && !notice.Equipment.Unavailable, "안내 만료가 소유·장비 상태를 변경하지 않음");
                }
                finally { Time.timeScale = previousScale; }
                var extra = State("base"); extra.Teammates = extra.Teammates.Concat(new[] { extra.Teammates[0] }).ToArray(); source.Publish(extra);
                await Task.Yield(); await Task.Yield(); Check(hud.GetComponentsInChildren<Transform>().Count(t => t.name.StartsWith("TeammateRow")) == 3, "최대 3행");
                Check(typeof(ThiefTeammateSnapshot).GetProperties().Select(p => p.Name).OrderBy(n => n).SequenceEqual(new[] { "DisplayName", "ParticipantId", "State", "StatusLabel" }), "위치·거리·체력·상태 타이머를 표시 계약에 포함하지 않음");
                string directory = Path.GetFullPath("../docs/ui_ux/S367_review/captures"); Directory.CreateDirectory(directory);
                var report = new StringBuilder("S367 실제 Bootstrap Play → Lobby → 오프라인 Game Main + Editor 고정 상태. 실제 게임 연결·플레이어 시점·네트워크 검증 아님.\n");
                int captures = 0;
                foreach (bool ko in new[] { true, false })
                foreach (string name in new[] { "base", "scissors", "blocked", "crowbar", "lockpick", "carry", "acquired", "dropped", "crisis", "bound", "outcomes", "unknown", "long", "hidden" })
                foreach (int width in new[] { 1920, 1728, 1440 })
                {
                    var s = State(name, ko); source.Publish(s); await Task.Yield(); await Task.Yield();
                    string file = $"{(ko ? "ko" : "en")}-{name}-{width}.png";
                    await Capture(hud, camera, width, 1080, Path.Combine(directory, file), s);
                    report.AppendLine(file); captures++; await Task.Yield();
                }
                source.Publish(null); await Task.Yield(); Check(!Part(hud, "ThiefHud").activeInHierarchy, "미수신 숨김");
                hud.Bind(null); Check(source.Subscribers == 0 && hud.AccessibleText == "", "공급 해제");
                hud.Bind(source); UnityEngine.Object.Destroy(hud.gameObject); await Task.Yield(); await Task.Yield();
                Check(source.Subscribers == 0, "파괴 구독 해제"); Check(error == null, "실행 오류 없음: " + error);
                string result = $"[UI-367] PASS {_checks} checks, {captures} captures. 오프라인 표시 검사; 실제 연결·멀티플레이 미검증.";
                report.AppendLine(result); File.WriteAllText(Path.Combine(directory, "checks.txt"), report.ToString()); Debug.Log(result);
                SessionState.SetBool(Key + "Passed", true);
            }
            catch (Exception exception) { Debug.LogError("[UI-367] FAIL " + exception); }
            finally { Application.logMessageReceived -= log; EditorApplication.ExitPlaymode(); }
        }
        private static GameObject Part(ThiefHudView hud, string name) => hud.GetComponentsInChildren<Transform>(true).Single(t => t.name == name).gameObject;
        private static string Text(ThiefHudView hud, string name) => Part(hud, name).GetComponent<TMP_Text>().text;
        private static void Check(bool condition, string name) { if (!condition) throw new InvalidOperationException(name); _checks++; }
        private static async Task Until(Func<bool> ready, string name)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 45;
            while (!ready()) { if (Time.realtimeSinceStartupAsDouble > deadline) throw new TimeoutException(name); await Task.Yield(); }
            Check(true, name);
        }
        private static async Task Capture(ThiefHudView hud, Camera camera, int width, int height, string path, ThiefHudSnapshot expected)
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
                Check(Part(hud, "ThiefHud").activeInHierarchy == expected.Visible, "가시 상태 " + Path.GetFileName(path));
                if (expected.Visible)
                {
                    Check(Part(hud, "RestrictionSlot").activeInHierarchy == (expected.ShowCarryRestrictions && !string.IsNullOrEmpty(expected.RestrictionLabel)), "운반 제한 상태 " + Path.GetFileName(path));
                    Check(Part(hud, "EquipmentSlot").activeInHierarchy == (!expected.ShowCarryRestrictions && expected.Equipment != null), "장비 표시 상태 " + Path.GetFileName(path));
                    Check(Text(hud, "MoneyBagLabel") == expected.MoneyBagLabel, "목표물 문구 원문");
                    Check(Part(hud, "MoneyBagIcon").activeInHierarchy == expected.CarryingMoneyBag.HasValue, "미수신 소유권을 없음으로 추정하지 않음");
                    for (int i = 0; i < Math.Min(3, expected.Teammates?.Count ?? 0); i++)
                    {
                        var member = expected.Teammates[i]; if (member == null) continue;
                        Check(Text(hud, "TeammateStatus" + i) == (string.IsNullOrWhiteSpace(member.StatusLabel) ? expected.MissingStatusLabel : member.StatusLabel), "동료 상태 원문 보존");
                        Check(!Part(hud, "TeammateName" + i).GetComponent<TMP_Text>().richText, "이름 태그 실행 금지");
                    }
                }
                foreach (var label in hud.GetComponentsInChildren<TMP_Text>())
                {
                    label.ForceMeshUpdate();
                    bool intentional = Path.GetFileName(path).Contains("-long-") && label.name.StartsWith("TeammateName");
                    Check(intentional || !label.isTextOverflowing, $"문구 영역 {Path.GetFileName(path)}/{label.name}: {label.rectTransform.rect.size}/{label.preferredWidth},{label.preferredHeight}");
                    Check(label.preferredHeight <= label.rectTransform.rect.height + .1f, "세로 글리프 잘림 없음: " + label.name);
                }
                if (Path.GetFileName(path).Contains("-long-"))
                {
                    Check(hud.AccessibleText.Contains(expected.Teammates[0].DisplayName), "생략된 긴 이름의 원문 보존");
                    Check(Text(hud, "TeammateName1") == "<b>Player</b>3", "제어문자 제거·태그를 일반 텍스트로 유지");
                    Check(Text(hud, "TeammateName2") == expected.MissingNameLabel, "빈 닉네임 대체 문구");
                }
                // 제품의 Overlay 순서를 재현한다. 색보정 완료된 맵을 배경으로 놓고 제품 HUD를 마지막에 렌더한다.
                camera.Render();
                overlay.Render();
                RenderTexture.active = target;
                pixels = new Texture2D(width, height, TextureFormat.RGBA32, false);
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                pixels.Apply();
                if (expected.Visible && expected.Equipment?.MonochromeIcon == true)
                {
                    var corners = new Vector3[4];
                    Part(hud, "EquipmentIcon").GetComponent<RectTransform>().GetWorldCorners(corners);
                    var low = overlay.WorldToScreenPoint(corners[0]);
                    var high = overlay.WorldToScreenPoint(corners[2]);
                    int visiblePixels = 0;
                    for (int y = Mathf.Max(0, Mathf.CeilToInt(low.y)); y < Mathf.Min(height, Mathf.FloorToInt(high.y)); y++)
                    for (int x = Mathf.Max(0, Mathf.CeilToInt(low.x)); x < Mathf.Min(width, Mathf.FloorToInt(high.x)); x++)
                    {
                        var pixel = pixels.GetPixel(x, y);
                        if (pixel.r > .75f && pixel.g > .72f && pixel.b > .6f) visiblePixels++;
                    }
                    Check(visiblePixels > 20, "단색 장비 아이콘 실제 픽셀 대비 " + Path.GetFileName(path));
                }
                if (expected.Visible)
                {
                    foreach (string part in new[] { "ThiefUtilityStrip", "TeammateRail", "ThiefNotice" })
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
                    Check(bright, "HUD 실제 글리프 픽셀 " + Path.GetFileName(path));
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

