using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using GetOut.Interaction;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GetOut.UI.Editor
{
    [InitializeOnLoad]
    public static class PersonalStatusHudCheck
    {
        private const string Key = "GetOut.UI373.Check.";
        private static int _checks, _id;
        private sealed class Source : IPersonalStatusHudSource
        {
            private Action _changed;
            public PersonalStatusHudSnapshot CurrentSnapshot { get; private set; }
            public event Action Changed { add => _changed += value; remove => _changed -= value; }
            public int Subscribers => _changed?.GetInvocationList().Length ?? 0;
            public void Publish(PersonalStatusHudSnapshot s) { CurrentSnapshot = s; _changed?.Invoke(); }
        }
        private sealed class RescueSource : IInteractionPromptSource
        {
            private Action _changed;
            private Action<InteractionPromptSnapshot> _feedback;
            public InteractionPromptSnapshot CurrentSnapshot { get; private set; }
            public event Action Changed { add => _changed += value; remove => _changed -= value; }
            public event Action<InteractionPromptSnapshot> Feedback { add => _feedback += value; remove => _feedback -= value; }
            public int Subscribers => (_changed?.GetInvocationList().Length ?? 0) + (_feedback?.GetInvocationList().Length ?? 0);
            public void Publish(InteractionPromptSnapshot s) { CurrentSnapshot = s; _changed?.Invoke(); }
            public void Emit(InteractionPromptSnapshot s) => _feedback?.Invoke(s);
        }
        static PersonalStatusHudCheck()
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
            if (!Application.isBatchMode || Application.isPlaying) throw new InvalidOperationException("전용 배치로 실행하세요.");
            foreach (string name in new[] { "status-taser", "status-vfx-sleep-z", "status-vfx-star", "status-vfx-electric", "status-vfx-cable-tie", "status-vfx-impact" })
            {
                var importer = AssetImporter.GetAtPath("Assets/UI/Resources/UI/Icons/" + name + ".png") as TextureImporter;
                if (importer == null) throw new InvalidOperationException("아이콘 누락 " + name);
                importer.textureType = TextureImporterType.Default; importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed; importer.wrapMode = TextureWrapMode.Clamp; importer.SaveAndReimport();
            }
            // 함정별 알약 아이콘 — 설치 바퀴가 이미 쓰는 것이라 임포트 설정은 건드리지 않고 존재만 본다.
            foreach (string name in new[] { "trap-lego-blocks-v6", "trap-punch-model", "trap-flour-model", "trap-bounce-model" })
            {
                if (AssetImporter.GetAtPath("Assets/UI/Resources/UI/Icons/" + name + ".png") == null)
                    throw new InvalidOperationException("함정 아이콘 누락 " + name);
            }
            BootstrapSceneSetup.ValidateEntryScene();
            SessionState.SetString(Key + "PreviousStart", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath, OpenSceneMode.Single);
            SessionState.SetBool(Key + "Active", true); SessionState.SetBool(Key + "Passed", false); EditorApplication.EnterPlaymode();
        }
        private static PersonalStatusHudSnapshot State(string name, bool ko = true)
        {
            var s = new PersonalStatusHudSnapshot { Active = name != "hidden", ContextId = "offline-" + ++_id, ReduceMotion = name == "reduced" };
            // 행동 불가는 다섯 갈래로 온다 — 원인 칸이 화면을 가르는 유일한 값이라 상태마다 같이 싣는다.
            var cause = IncapacitationCause.Unknown;
            switch (name)
            {
                case "sleep-entry": s.Effect = PersonalStatusEffect.Sleep; s.ShowSleepEntry = true; cause = IncapacitationCause.TranquilizerGun; break;
                case "sleep": case "reduced": case "unknown": case "zero": case "long": s.Effect = PersonalStatusEffect.Sleep; break;
                case "taser": s.Effect = PersonalStatusEffect.Taser; break;
                case "taser-cause": s.Effect = PersonalStatusEffect.Taser; s.ShowCause = true; cause = IncapacitationCause.TaserGun; break;
                case "trap-lego": s.Effect = PersonalStatusEffect.Taser; s.ShowCause = true; cause = IncapacitationCause.TrapLego; break;
                case "trap-punch": s.Effect = PersonalStatusEffect.Taser; s.ShowCause = true; cause = IncapacitationCause.TrapPunch; break;
                case "trap-flour": s.Effect = PersonalStatusEffect.Taser; s.ShowCause = true; cause = IncapacitationCause.TrapFlour; break;
                case "trap-bounce": s.Effect = PersonalStatusEffect.Taser; s.ShowCause = true; cause = IncapacitationCause.TrapBounce; break;
                // 칸을 내지 않은 함정이 떨어지는 자리 — 전기 아이콘에 「함정 작동」이다.
                case "trap-unknown": s.Effect = PersonalStatusEffect.Taser; s.ShowCause = true; cause = IncapacitationCause.Trap; break;
                case "knockdown": s.Effect = PersonalStatusEffect.Knockdown; break;
                case "bound": s.Effect = PersonalStatusEffect.Bound; break;
            }
            s.Cause = cause switch
            {
                IncapacitationCause.TranquilizerGun => ko ? "마취총 피격" : "Tranquilizer hit",
                IncapacitationCause.TaserGun => ko ? "테이저건 피격" : "Taser hit",
                IncapacitationCause.TrapLego => ko ? "블록 밟음" : "Stepped on bricks",
                IncapacitationCause.TrapPunch => ko ? "주먹 기계 작동" : "Punched by a wall trap",
                IncapacitationCause.TrapFlour => ko ? "밀가루 포대 명중" : "Hit by a flour sack",
                IncapacitationCause.TrapBounce => ko ? "천장에 부딪힘" : "Slammed into the ceiling",
                IncapacitationCause.Trap => ko ? "함정 작동" : "Trap triggered",
                _ => "",
            };
            // 제품과 같은 표를 쓴다 — 하네스가 제 아이콘을 고르면 검수한 그림과 제품이 갈린다.
            s.IconName = s.Active ? PersonalStatusIcons.Resource(s.Effect, cause) : string.Empty;
            s.Label = s.Effect switch { PersonalStatusEffect.Sleep => ko ? "수면" : "Asleep", PersonalStatusEffect.Taser => ko ? "행동 불가" : "Actions disabled", PersonalStatusEffect.Knockdown => ko ? "기절" : "Knocked down", PersonalStatusEffect.Bound => ko ? "포박" : "Bound", _ => "" };
            // 남은 시간은 <b>실제 기획 값</b>을 쓴다. 전에는 행동 불가 전부가 "1.8초" 한 값이라
            // 캡처만 보면 레고 0.3초와 테이저 3.0초가 같아 보였다 — 검수가 거짓을 통과시킨다.
            // 값의 정본은 InteractionSystems.prefab 의 직렬화 값과 WeaponSettings 다(2026-09-21 대조).
            string seconds = cause switch
            {
                IncapacitationCause.TaserGun => "3.0",        // WeaponSettings.disableSeconds
                IncapacitationCause.TrapLego => "0.3",        // _trapStumbleSeconds
                IncapacitationCause.TrapPunch => "0.9",       // _punchStunSeconds
                IncapacitationCause.TrapFlour => "1.0",       // _trapStaggerSeconds
                IncapacitationCause.TrapBounce => "1.0",      // _bounceStunSeconds
                IncapacitationCause.Trap => "1.0",            // 칸 없는 함정 — 대표값
                _ => s.Effect == PersonalStatusEffect.Taser ? "1.8"
                    : s.Effect == PersonalStatusEffect.Knockdown ? "12.8"
                    : "3.4",                                  // 수면 5.0초가 흐르는 중
            };
            s.RemainingText = name == "unknown" ? "" : name == "zero" ? (ko ? "0.0초" : "0.0s")
                : ko ? seconds + "초" : seconds + "s";
            if (name == "long") s.Label = ko ? "매우 긴 상태 설명이 들어와도 다른 HUD를 가리지 않고 전체 원문을 보존합니다" : "An unusually long localized status description preserves the original copy without covering other gameplay HUD elements";
            return s;
        }
        private static InteractionPromptSnapshot RescueState(string name, bool ko, string operation)
        {
            string C(string kr, string en) => ko ? kr : en;
            var state = name switch { "rescue-blocked" => InteractionPromptState.Disabled, "rescue-hold" or "rescue-unknown" => InteractionPromptState.Hold, "rescue-cancel" => InteractionPromptState.Interrupted, "rescue-complete" => InteractionPromptState.Complete, _ => InteractionPromptState.Hidden };
            string primary = state == InteractionPromptState.Complete ? C("구조 완료", "Rescue complete") : state == InteractionPromptState.Disabled ? C("구조 불가 · 가위 필요", "Cannot rescue · Scissors required") : state == InteractionPromptState.Interrupted ? C("동료 구조", "Rescue teammate") : C("길게 누르기 · 동료 구조", "Hold · Rescue teammate");
            string helper = state == InteractionPromptState.Hold ? C("3초 동안 유지", "Hold for 3 seconds") : state == InteractionPromptState.Interrupted ? C("구조 진행도가 초기화됩니다", "Rescue progress will reset") : "";
            string status = state == InteractionPromptState.Interrupted ? C("중단됨", "Interrupted") : C("구조 중", "Rescuing");
            return new InteractionPromptSnapshot(operation, state, "Mouse 4", primary, helper, name == "rescue-unknown" ? float.NaN : state == InteractionPromptState.Complete ? 1 : .62f, status, primary + " " + helper + " " + status);
        }
        private static async void RunChecks()
        {
            _checks = 0; string error = null;
            Application.LogCallback log = (message, stack, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error ??= message; };
            Application.logMessageReceived += log;
            try
            {
                await Until(() => SceneManager.GetActiveScene().path == BootstrapSceneSetup.LobbyPath, "실제 Bootstrap Play → Lobby");
                var load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath, LoadSceneMode.Single);
                await Until(() => load.isDone, "오프라인 Game Main");
                Check(UnityEngine.Object.FindObjectsByType<PersonalStatusHudView>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 0, "제품 자동 생성·고정 상태 주입 없음");
                var camera = Camera.main; Check(camera != null, "실제 맵 카메라");
                var hud = new GameObject("OfflinePersonalStatusFixture").AddComponent<PersonalStatusHudView>();
                var source = new Source(); var rescue = new RescueSource(); hud.Bind(source);
                // 구조 프롬프트는 이제 개인 상태 뷰가 만들지 않는다 — 제품에서는 InteractionPromptRuntime 이
                // 만들어 넘긴다(둘 다 만들면 화면에 두 개가 된다). 여기서는 그 자리를 픽스처가 맡는다.
                var rescueRoot = new GameObject("RescueHudFixture", typeof(RectTransform));
                rescueRoot.transform.SetParent(hud.HudCanvas.transform, false);
                hud.AttachRescue(rescueRoot.AddComponent<RescueHudView>());
                hud.Rescue.Bind(rescue);
                var s = State("sleep-entry"); source.Publish(s);
                await Until(() => hud.EntryVisible, "수면 진입 단일 표시");
                Check(Part(hud, "PersonalStatusPill").GetComponent<RectTransform>().rect.height == 56, "승인 Entry 높이");
                float previous = Time.timeScale;
                try
                {
                    Time.timeScale = 0;
                    await Until(() => !hud.EntryVisible, "시간 정지에서도 Entry 1.1초 종료");
                    Check(Part(hud, "PersonalStatusPill").GetComponent<RectTransform>().rect.height == 40, "Persistent 높이 40");
                    s.RemainingText = "4.9초"; source.Publish(s); hud.Bind(source); await Task.Yield();
                    Check(!hud.EntryVisible && Text(hud, "PersonalStatusTime") == "4.9초", "재적용/같은 Bind가 Entry를 반복하지 않음");
                }
                finally { Time.timeScale = previous; }
                s.Effect = PersonalStatusEffect.Knockdown; s.Label = "기절"; source.Publish(s); await Task.Yield();
                Check(!Part(hud, "SleepEdgeVfx").activeSelf && Part(hud, "KnockdownEdgeVfx").activeSelf && !hud.EntryVisible, "상위 상태가 이전 Pill/VFX 제거");
                s.Effect = PersonalStatusEffect.Bound; s.Label = "포박"; source.Publish(s); await Task.Yield();
                Check(!Part(hud, "PersonalStatusTime").activeSelf && !Part(hud, "KnockdownEdgeVfx").activeSelf, "속박 타이머·이전 효과 없음");
                rescue.Publish(RescueState("rescue-hold", true, "test-op")); await Task.Yield();
                Check(!Part(hud, "RescuePrompt").activeSelf, "개인 행동 제한 상태에서 구조 프롬프트 차단");
                s.Effect = PersonalStatusEffect.Normal; source.Publish(s); await Task.Yield(); await Task.Yield();
                Check(!Part(hud, "PersonalStatusPill").activeSelf && !Part(hud, "BoundEdgeVfx").activeSelf, "일반 해제·이전 상태 복원 없음");
                await Until(() => hud.Rescue.DisplayedState == InteractionPromptState.Hold, "현재 구조 값 표시");
                var cancelled = RescueState("rescue-cancel", true, "test-op"); rescue.Emit(cancelled);
                await Until(() => hud.Rescue.DisplayedState == InteractionPromptState.Interrupted, "중립 취소 피드백");
                rescue.Publish(RescueState("rescue-hold", true, "test-op").WithProgress(0));
                Check(Mathf.Abs(Part(hud, "RescueFill").GetComponent<RectTransform>().anchorMax.x - .62f) < .001f, "취소 시 현재 62% 고정");
                await Until(() => hud.Rescue.DisplayedState == InteractionPromptState.Hold, "취소 400ms 뒤 최신 Prompt 복귀");
                Check(Part(hud, "RescueFill").GetComponent<RectTransform>().anchorMax.x == 0, "초기화 값은 공급자에서 수신");
                rescue.Emit(cancelled); await Task.Yield(); Check(hud.Rescue.DisplayedState == InteractionPromptState.Hold, "동일 취소 재수신 억제");
                rescue.Emit(RescueState("rescue-complete", true, "test-op")); await Task.Yield(); Check(hud.Rescue.DisplayedState == InteractionPromptState.Hold, "취소된 시도의 늦은 완료 억제");
                rescue.Publish(RescueState("rescue-hold", true, "test-op-2"));
                await Until(() => hud.Rescue.DisplayedState == InteractionPromptState.Hold && Text(hud, "RescuePercent") == "62%", "새 구조 시도");
                var completion = RescueState("rescue-complete", true, "test-op-2"); rescue.Emit(completion);
                await Until(() => hud.Rescue.DisplayedState == InteractionPromptState.Complete, "Host 승인 뒤 완료 Check");
                Check(!Part(hud, "RescueTrack").activeSelf && !Part(hud, "RescueKeycap").activeSelf, "완료시 진행률·키 중복 없음");
                await Until(() => hud.Rescue.DisplayedState == InteractionPromptState.Hidden, "완료 400ms 뒤 숨김");
                rescue.Emit(completion); await Task.Yield(); Check(hud.Rescue.DisplayedState == InteractionPromptState.Hidden, "완료 재생 방지");
                hud.enabled = false; Check(source.Subscribers == 0 && hud.AccessibleText == "", "상태 비활성 구독 해제");
                source.Publish(State("bound", false)); hud.enabled = true; await Task.Yield(); Check(Text(hud, "PersonalStatusLabel") == "Bound", "재활성 최신 상태 복원");
                hud.Rescue.enabled = false; Check(rescue.Subscribers == 0, "구조 비활성 구독 해제"); hud.Rescue.enabled = true;
                Check(source.Subscribers == 1 && rescue.Subscribers == 2, "단일 구독");
                // 함정별 구분의 핵심 — 행동 불가 다섯 갈래가 <b>서로 다른 그림</b>인지. 표를 고쳐 놓고
                // 아이콘 파일을 안 받으면 전부 null 로 같아지는데, 그러면 화면은 구분되지 않는다.
                var disabledIcons = new[] { "taser-cause", "trap-lego", "trap-punch", "trap-flour", "trap-bounce" }
                    .Select(name => LobbyUiResources.LoadUiIcon(State(name).IconName)).ToArray();
                Check(disabledIcons.All(icon => icon != null) && disabledIcons.Distinct().Count() == disabledIcons.Length,
                    "행동 불가 다섯 갈래가 서로 다른 아이콘");
                Check(LobbyUiResources.LoadUiIcon(State("trap-unknown").IconName) == LobbyUiResources.LoadUiIcon(State("taser").IconName),
                    "칸 없는 함정은 전기 그림 — 남의 그림을 붙이지 않는다");
                source.Publish(State("reduced")); await Task.Yield(); await Task.Yield();
                // zzz 그림은 더 이상 만들지 않는다(PersonalStatusVfxView.Build, 2026-09-22) — 있을 때만 정지를 본다.
                var zLeft = hud.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(r => r.name == "SleepZLeft");
                var zRight = hud.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(r => r.name == "SleepZRight");
                Check(zLeft == null || zRight == null || (zLeft.anchoredPosition.y == 0 && zRight.anchoredPosition.y == 0), "동작 줄이기 Z 정지");
                Check(hud.Rescue.ReduceMotion, "공통 구조 전환에도 동작 줄이기 전달");
                var cleared = State("normal"); cleared.ReduceMotion = true; source.Publish(cleared);
                Check(!hud.Vfx.BackdropVisible, "동작 줄이기 수면 해제 즉시 반영");
                Check(hud.GetComponentsInChildren<Graphic>(true).All(g => !g.raycastTarget) && hud.GetComponentsInChildren<GraphicRaycaster>(true).Length == 0, "표시가 입력/권한을 우회하지 않음");
                string directory = Path.GetFullPath("../docs/ui_ux/S373_review/captures"); Directory.CreateDirectory(directory);
                var report = new StringBuilder("실제 Bootstrap Play → Lobby → 오프라인 Game Main + Editor 고정 상태. 실제 플레이어 시점/네트워크/전체 HUD 조립 검증 아님.\n"); int captures = 0;
                foreach (bool ko in new[] { true, false })
                foreach (string name in new[] { "normal", "sleep-entry", "sleep", "taser", "taser-cause", "trap-lego", "trap-punch", "trap-flour", "trap-bounce", "trap-unknown", "knockdown", "bound", "reduced", "unknown", "zero", "long", "rescue-blocked", "rescue-hold", "rescue-unknown", "rescue-cancel", "rescue-complete", "hidden" })
                foreach (int width in new[] { 1920, 1728, 1440 })
                {
                    s = State(name, ko); source.Publish(s); string operation = "capture-" + ++_id;
                    rescue.Publish(RescueState(name.StartsWith("rescue-") ? "rescue-hold" : "hidden", ko, operation));
                    if (name != "rescue-cancel" && name != "rescue-complete") rescue.Publish(RescueState(name, ko, operation));
                    await Task.Yield(); await Task.Yield();
                    if (name == "rescue-cancel" || name == "rescue-complete")
                    { rescue.Emit(RescueState(name, ko, operation)); await Until(() => hud.Rescue.DisplayedState == (name == "rescue-cancel" ? InteractionPromptState.Interrupted : InteractionPromptState.Complete), "피드백 캡처 시점"); }
                    if (s.Effect != PersonalStatusEffect.Normal) await WaitSeconds(.26);
                    string file = $"{(ko ? "ko" : "en")}-{name}-{width}.png";
                    await Capture(hud, camera, width, 1080, Path.Combine(directory, file), s); report.AppendLine(file); captures++; await Task.Yield();
                }
                hud.Bind(null); hud.Rescue.Bind(null); Check(source.Subscribers == 0 && rescue.Subscribers == 0, "명시적 공급 해제");
                hud.Bind(source); hud.Rescue.Bind(rescue); UnityEngine.Object.Destroy(hud.gameObject); await Task.Yield(); await Task.Yield();
                Check(source.Subscribers == 0 && rescue.Subscribers == 0, "파괴 구독 해제"); Check(error == null, "실행 오류 없음: " + error);
                string result = $"[UI-373] PASS {_checks} checks, {captures} captures. 표시·오프라인 검사이며 실데이터/카메라 연결·멀티플레이 미검증.";
                report.AppendLine(result); File.WriteAllText(Path.Combine(directory, "checks.txt"), report.ToString()); Debug.Log(result); SessionState.SetBool(Key + "Passed", true);
            }
            catch (Exception e) { Debug.LogError("[UI-373] FAIL " + e); }
            finally { Application.logMessageReceived -= log; EditorApplication.ExitPlaymode(); }
        }
        private static GameObject Part(PersonalStatusHudView hud, string name) => hud.GetComponentsInChildren<Transform>(true).Single(t => t.name == name).gameObject;
        private static string Text(PersonalStatusHudView hud, string name) => Part(hud, name).GetComponent<TMP_Text>().text;
        private static void Check(bool condition, string name) { if (!condition) throw new InvalidOperationException(name); _checks++; }
        private static async Task Until(Func<bool> ready, string name)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 30;
            while (!ready()) { if (Time.realtimeSinceStartupAsDouble > deadline) throw new TimeoutException(name); await Task.Yield(); }
            Check(true, name);
        }
        private static async Task WaitSeconds(double seconds) { double end = Time.realtimeSinceStartupAsDouble + seconds; while (Time.realtimeSinceStartupAsDouble < end) await Task.Yield(); }
        private static async Task Capture(PersonalStatusHudView hud, Camera camera, int width, int height, string path, PersonalStatusHudSnapshot expected)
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
                hud.Vfx.SetWorldFrame(mapTarget);
                Check(Part(hud, "PersonalStatusPill").activeInHierarchy == (expected.Active && expected.Effect != PersonalStatusEffect.Normal), "표시 상태");
                Check(hud.Vfx.BlurAvailable, "월드 전용 프레임/셰이더 사용 가능");
                if (expected.Active && expected.Effect != PersonalStatusEffect.Normal)
                {
                    Check(Text(hud, "PersonalStatusLabel") == expected.Label, "상태 원문 보존");
                    Check(hud.EntryVisible == expected.ShowSleepEntry, "Entry/Persistent 분리");
                    Check(Part(hud, "PersonalStatusTime").activeSelf == (!expected.ShowSleepEntry && expected.Effect != PersonalStatusEffect.Bound && !string.IsNullOrEmpty(expected.RemainingText)), "제공된 타이머만 표시");
                    // 원인 줄은 공급값이 시킬 때만 선다. 지속 원인(행동 불가)은 타이머와 <b>같이</b> 뜬다.
                    Check(Part(hud, "PersonalStatusCause").activeSelf
                        == ((expected.ShowSleepEntry || expected.ShowCause) && !string.IsNullOrEmpty(expected.Cause)), "제공된 원인만 표시");
                    Check(!expected.ShowCause || Text(hud, "PersonalStatusCause") == expected.Cause, "원인 원문 보존");
                    Check(Part(hud, "PersonalStatusIcon").GetComponent<RawImage>().texture
                        == LobbyUiResources.LoadUiIcon(expected.IconName), "공급된 아이콘 사용: " + expected.IconName);
                }
                foreach (var label in hud.GetComponentsInChildren<TMP_Text>())
                {
                    label.ForceMeshUpdate();
                    bool intentional = Path.GetFileName(path).Contains("-long-") && label.name == "PersonalStatusLabel";
                    Check(intentional || !label.isTextOverflowing, $"문구 영역 {Path.GetFileName(path)}/{label.name}: {label.rectTransform.rect.size}/{label.preferredWidth},{label.preferredHeight}");
                    Check(label.preferredHeight <= label.rectTransform.rect.height + .1f, "세로 글리프 잘림 없음: " + label.name);
                }
                if (Path.GetFileName(path).Contains("-long-")) Check(hud.AccessibleText.Contains(expected.Label), "긴 목표 원문 보존");
                // 제품의 Overlay 순서를 재현한다. 색보정 완료된 맵을 배경으로 놓고 제품 HUD를 마지막에 렌더한다.
                camera.Render();
                hud.Vfx.SetWorldFrame(mapTarget);
                overlay.Render();
                RenderTexture.active = target;
                pixels = new Texture2D(width, height, TextureFormat.RGBA32, false);
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                pixels.Apply();
                if (expected.Active)
                {
                    foreach (string part in new[] { "PersonalStatusPill", "RescuePrompt" })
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
                hud.Vfx.SetWorldFrame(null);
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
