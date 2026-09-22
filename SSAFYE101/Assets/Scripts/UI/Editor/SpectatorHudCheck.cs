using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;
using GetOut.Core;
using GetOut.Network;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GetOut.UI.Editor
{
    [InitializeOnLoad]
    public static class SpectatorHudCheck
    {
        private const string Key = "GetOut.UI378.Check.";
        private static int _checks;
        private sealed class Source : ISpectatorHudSource
        {
            private Action _changed;
            public SpectatorHudSnapshot CurrentSnapshot { get; private set; }
            public event Action Changed { add => _changed += value; remove => _changed -= value; }
            public int Subscribers => _changed?.GetInvocationList().Length ?? 0;
            public int Requests { get; private set; }
            public SpectatorSwitchDirection LastDirection { get; private set; }
            public void Publish(SpectatorHudSnapshot snapshot, bool notify = true) { CurrentSnapshot = snapshot; if (notify) _changed?.Invoke(); }
            public void RequestSwitch(SpectatorSwitchDirection direction) { Requests++; LastDirection = direction; }
        }
        static SpectatorHudCheck()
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
            SpectatorBindingSetup.Prepare();
            foreach (string name in new[] { "spectator-eye", "spectator-chevron" })
            {
                var importer = AssetImporter.GetAtPath("Assets/UI/Resources/UI/Icons/" + name + ".png") as TextureImporter;
                if (importer == null) throw new InvalidOperationException("아이콘 누락: " + name);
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
        // 대상 적격성·문구는 Editor 예시 공급값이다. 실제 대상 판정·카메라 전환은 실행하지 않는다.
        private static SpectatorHudSnapshot State(string name, bool ko = true)
        {
            var s = new SpectatorHudSnapshot {
                Active = name != "hidden", RailVisible = name != "priority", InputEnabled = name != "input-off",
                ContextId = "offline-match", TargetId = "target-3", Nickname = "Player3",
                Availability = SpectatorTargetAvailability.Ready, CanPrevious = true, CanNext = true,
                WatchingLabel = ko ? "관전 중" : "SPECTATING", PreviousLabel = ko ? "이전" : "Previous", NextLabel = ko ? "다음" : "Next"
            };
            if (name == "single") s.CanPrevious = s.CanNext = false;
            if (name == "unready" || name == "none")
            {
                s.Availability = name == "unready" ? SpectatorTargetAvailability.Unready : SpectatorTargetAvailability.NoTargets;
                s.TargetId = s.Nickname = "";
                s.WatchingLabel = name == "unready" ? (ko ? "관전 준비 중" : "NOT READY") : (ko ? "관전 대상 없음" : "NO TARGETS");
            }
            if (name == "missing") s.Nickname = "";
            if (name == "long") s.Nickname = ko ? "아주긴플레이어닉네임의전체원문은보존합니다" : "AnExtremelyLongPlayerNicknameKeepsItsOriginalText";
            if (name == "reduced") s.ReduceMotion = true;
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
                var load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath, LoadSceneMode.Single);
                await Until(() => load.isDone, "오프라인 Game Main");
                Check(UnityEngine.Object.FindObjectsByType<SpectatorHudView>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 0, "제품 가짜 공급값·자동 생성 없음");
                var camera = Camera.main; Check(camera != null, "맵 카메라");
                var hud = new GameObject("OfflineSpectatorFixture").AddComponent<SpectatorHudView>();
                var source = new Source(); source.Publish(State("base")); hud.Bind(source);
                Check(source.Subscribers == 1 && Text(hud, "SpectatorNickname") == "Player3", "구독 즉시 최신 이름");
                await Until(() => hud.TargetBlend == 1, "120ms 진입 종료");
                hud.Bind(source); source.Publish(source.CurrentSnapshot); Check(hud.TargetBlend == 1 && source.Subscribers == 1, "같은 Bind·반복 알림은 재시작하지 않음");
                hud.RequestNext(); Check(source.Requests == 1 && source.LastDirection == SpectatorSwitchDirection.Next, "다음 요청 전달");
                hud.PreviousButton.onClick.Invoke(); Check(source.Requests == 2 && source.LastDirection == SpectatorSwitchDirection.Previous, "이전 버튼 요청 전달");
                foreach (string state in new[] { "input-off", "single", "unready", "none", "hidden", "priority" })
                {
                    source.Publish(State(state)); int requests = source.Requests; hud.RequestNext(); hud.RequestPrevious();
                    Check(source.Requests == requests, "비허용 요청 차단: " + state);
                    Check(Text(hud, "SpectatorOldNickname") == "", "숨김·무효화 잔여 이름 없음: " + state);
                }
                source.Publish(State("base")); var next = State("base"); next.TargetId = "target-4"; next.Nickname = "Player4";
                source.Publish(next, false); int oldCount = source.Requests; hud.RequestNext(); Check(source.Requests == oldCount, "알림 누락 시 최신 대상 불일치 요청 차단");
                next.TargetId = ""; source.Publish(next); hud.RequestNext(); Check(source.Requests == oldCount && Text(hud, "SpectatorNickname") == "", "Ready여도 대상 ID 누락 시 비활성");
                source.Publish(State("base")); await Until(() => hud.TargetBlend == 1, "전환 전 안정");
                float previousScale = Time.timeScale;
                try
                {
                    Time.timeScale = 0;
                    next = State("base"); next.TargetId = "target-4"; next.Nickname = "Player4"; next.PreviousTargetStillValid = true;
                    source.Publish(next); Check(Text(hud, "SpectatorOldNickname") == "Player3" && hud.TargetBlend == 0, "유효 대상 간 이름 교차 전환");
                    next.PreviousTargetStillValid = false; source.Publish(next); Check(Text(hud, "SpectatorOldNickname") == "", "전환 중 이전 대상 무효화 즉시 제거");
                    await Until(() => hud.TargetBlend == 1, "시간 정지 중 unscaled 전환 완료");
                    next.TargetId = "target-5"; next.Nickname = "Player5"; next.ReduceMotion = true; source.Publish(next);
                    Check(hud.TargetBlend == 1 && Text(hud, "SpectatorOldNickname") == "", "동작 줄이기 즉시 전환");
                    next.ContextId = "new-match"; next.TargetId = "target-3"; next.PreviousTargetStillValid = true; next.ReduceMotion = false; source.Publish(next);
                    Check(Text(hud, "SpectatorOldNickname") == "", "경기 경계 이전 이름 제거");
                }
                finally { Time.timeScale = previousScale; }
                foreach (string state in new[] { "unready", "none" })
                {
                    var s = State(state); source.Publish(s);
                    Check(hud.Availability == s.Availability && Text(hud, "SpectatorNickname") == "", "준비·대상 없음 구분: " + state);
                    Check(SceneManager.GetActiveScene().path == BootstrapSceneSetup.GamePath, "관전 대상 없음이 씬 종료 아님");
                }
                var unsafeName = State("base"); unsafeName.Nickname = "<b>Player</b>\n\t"; source.Publish(unsafeName);
                Check(Text(hud, "SpectatorNickname") == "<b>Player</b>" && !Part(hud, "SpectatorNickname").GetComponent<TMP_Text>().richText, "닉네임 태그 미해석·제어문자 제거");
                source.Publish(State("base"));
                // ⚠️ 여기서 만드는 것은 뷰만 떼어 시험하기 위한 받침대다. 뷰는 EventSystem 을
                // 만들지 않고 남이 세운 것을 읽기만 하므로 이 자리에는 받침대가 필요하다.
                // ★ 다만 이것이 「런타임에도 EventSystem 이 있다」를 뜻하지는 않는다 —
                // 실제로 없었고, 도구가 이 줄로 그 조건을 대신 공급해 2026-09-21 까지 안 드러났다
                // (Network 조사 보고). 런타임이 세우는지는 아래 S379 구간에서 따로 검사한다.
                var eventSystem = EventSystem.current;
                GameObject fixtureEvents = null;
                if (eventSystem == null) { fixtureEvents = new GameObject("OfflineSpectatorEvents", typeof(EventSystem)); eventSystem = fixtureEvents.GetComponent<EventSystem>(); }
                eventSystem.SetSelectedGameObject(hud.PreviousButton.gameObject);
                var partial = State("base"); partial.CanPrevious = false; source.Publish(partial);
                Check(eventSystem.currentSelectedGameObject == null && hud.NextButton.interactable, "선택된 한쪽 비활성 시 포커스 해제");
                source.Publish(State("base")); oldCount = source.Requests;
                ExecuteEvents.Execute(hud.NextButton.gameObject, new BaseEventData(eventSystem), ExecuteEvents.submitHandler);
                Check(source.Requests == oldCount + 1, "EventSystem Submit 요청 전달");
                hud.enabled = false; Check(source.Subscribers == 0 && hud.AccessibleText == "", "비활성 구독·표시 해제");
                source.Publish(State("none", false)); hud.enabled = true; Check(hud.Availability == SpectatorTargetAvailability.NoTargets && source.Subscribers == 1, "재활성 최신 상태");
                var old = source; source = new Source(); source.Publish(State("base")); hud.Bind(source); hud.Bind(source);
                Check(old.Subscribers == 0 && source.Subscribers == 1, "공급자 교체 단일 구독");
                Check(hud.GetComponentsInChildren<Graphic>(true).Count(g => g.raycastTarget) == 2, "전환 버튼 두 곳만 입력 영역");
                Check(hud.GetComponentsInChildren<RawImage>(true).All(g => g.texture != null), "눈·화살표 실 에셋 연결");
                Check(Part(hud, "SpectatorBar").GetComponent<CanvasRenderer>() != null, "관전 패널 렌더러 연결");
                Check(hud.PreviousBinding == "" && hud.NextBinding == "", "미수신 키 임의 표기 없음");
                string directory = Path.GetFullPath("../docs/ui_ux/S378_review/captures"); Directory.CreateDirectory(directory);
                var report = new StringBuilder("S378 실제 Bootstrap Play → Lobby → 오프라인 Game Main + Editor 고정 상태. 실데이터/실제 플레이어 시점/네트워크 검증 아님.\n");
                int captures = 0;
                foreach (bool ko in new[] { true, false })
                foreach (string name in new[] { "base", "hover", "focus", "pressed", "input-off", "single", "unready", "none", "missing", "long", "reduced", "priority" })
                foreach (int width in new[] { 1920, 1728, 1440 })
                {
                    eventSystem.SetSelectedGameObject(null);
                    ExecuteEvents.Execute(hud.PreviousButton.gameObject, new PointerEventData(eventSystem), ExecuteEvents.pointerExitHandler);
                    var s = State(name, ko); source.Publish(s); await Until(() => hud.TargetBlend == 1, "캡처 전환 종료");
                    if (name == "hover" || name == "pressed") ExecuteEvents.Execute(hud.PreviousButton.gameObject, new PointerEventData(eventSystem), ExecuteEvents.pointerEnterHandler);
                    if (name == "pressed") ExecuteEvents.Execute(hud.PreviousButton.gameObject, new PointerEventData(eventSystem), ExecuteEvents.pointerDownHandler);
                    if (name == "focus") eventSystem.SetSelectedGameObject(hud.PreviousButton.gameObject);
                    double settle = Time.unscaledTimeAsDouble + .22;
                    await Until(() => Time.unscaledTimeAsDouble >= settle, "공통 버튼 피드백 안정");
                    if (name == "focus") Check(Part(hud, "SpectatorPreviousFocus").GetComponent<CanvasGroup>().alpha == 1, "포커스 링");
                    if (name == "hover" || name == "pressed") Check(Mathf.Abs(Part(hud, "SpectatorPreviousVisual").GetComponent<RectTransform>().anchoredPosition.y - (name == "hover" ? 2 : -2)) < .01, "Hover/Pressed 2px");
                    string file = $"{(ko ? "ko" : "en")}-{name}-{width}.png";
                    await Capture(hud, camera, width, 1080, Path.Combine(directory, file), s);
                    report.AppendLine(file); captures++;
                }
                hud.Bind(null); Check(source.Subscribers == 0 && !Part(hud, "SpectatorBar").activeInHierarchy, "공급 해제 전체 숨김");
                hud.Bind(source); UnityEngine.Object.Destroy(hud.gameObject); await Task.Yield(); await Task.Yield();
                if (fixtureEvents != null) UnityEngine.Object.Destroy(fixtureEvents);
                Check(source.Subscribers == 0, "파괴 구독 해제");
                captures += await CheckBindings(camera);
                Check(error == null, "실행 오류 없음: " + error);
                string result = $"[UI-378] PASS {_checks} checks, {captures} captures. 표시·오프라인 검사이며 실제 관전 카메라·입력 연결·멀티플레이 미검증.";
                report.AppendLine(result); File.WriteAllText(Path.Combine(directory, "checks.txt"), report.ToString()); Debug.Log(result);
                SessionState.SetBool(Key + "Passed", true);
            }
            catch (Exception exception) { Debug.LogError("[UI-378] FAIL " + exception); }
            finally { Application.logMessageReceived -= log; EditorApplication.ExitPlaymode(); }
        }
        private static GameObject Part(SpectatorHudView hud, string name) => hud.GetComponentsInChildren<Transform>(true).Single(t => t.name == name).gameObject;
        private static async Task<int> CheckBindings(Camera camera)
        {
            var services = NetworkServices.Instance;
            Check(services != null, "실제 Bootstrap NetworkServices 존재");
            var rosterField = typeof(NetworkServices).GetField("_participants", BindingFlags.Instance | BindingFlags.NonPublic);
            var checkField = typeof(NetworkServices).GetField("_spectatorTargetCheck", BindingFlags.Instance | BindingFlags.NonPublic);
            var previousRoster = rosterField.GetValue(services);
            var previousCheck = (Func<PlayerId, bool>)checkField.GetValue(services);
            int Subscribers() => ((Delegate)typeof(NetworkServices).GetField("SpectatorTargetsChanged", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(services))?.GetInvocationList().Length ?? 0;
            int before = Subscribers(), captures = 0;
            int scene = SceneManager.GetActiveScene().handle;
            var focusOwner = new object();
            var allowed = new HashSet<int> { 1, 2, 3, 4, 5 };
            Func<PlayerId, bool> predicate = id => allowed.Contains(id.Value);
            MatchParticipant Member(int id, FinalRole role = FinalRole.Thief, bool self = false, string name = null) => new(new PlayerId(id), name ?? "Player" + id, id == 5, self, role);
            void Roster(params MatchParticipant[] entries) { rosterField.SetValue(services, entries); services.NotifySpectatorTargetsChanged(); }
            SpectatorHudRuntime runtime = null;
            try
            {
                // 명부만 Editor에서 주입하고 공개 등록/조회/변경 알림과 제품 Source를 실제로 사용한다.
                Roster(Member(1, self: true), Member(2), Member(3), Member(4), Member(5, FinalRole.Homeowner));
                services.RegisterSpectatorTargetCheck(null);
                runtime = new GameObject("S379OfflineBindingFixture").AddComponent<SpectatorHudRuntime>();
                runtime.Initialize(services, "offline-match-379");
                int selections = 0; runtime.SelectionChanged += _ => selections++;
                Check(!runtime.CurrentSnapshot.Active && !runtime.SelectedTarget.IsValid, "관전 진입 미공급시 자동 활성화하지 않음");
                runtime.SetPresentation(true, true, true, true);
                Check(runtime.CurrentSnapshot.Availability == SpectatorTargetAvailability.Unready, "판정 미등록은 대상 없음과 구별");
                services.RegisterSpectatorTargetCheck(predicate);
                Check(runtime.SelectedTarget.Value == 2 && Subscribers() == before + 1, "등록 알림 즉시 재조회·본인/집주인 제외·명부 순서 첫 후보");

                // ★ 관전 카메라(-444)가 읽는 게시판에 대상이 올라가는가 (S15P21E101-495 게시자).
                // 이 검사가 없던 동안 그 자리가 비어 있었다 — HUD 는 대상을 골랐는데 게시자가 없어
                // 카메라가 따라가지 못하고 고정 시점이 남았다(Player 보고 2026-09-22).
                Check(LocalSpectatorTarget.Get(scene) == runtime.SelectedTarget, "고른 대상이 관전 게시판에 올라간다");

                // ★ 런타임이 제 EventSystem 을 세우는지 (S15P21E101-397 후속).
                // 이 검사가 없던 동안 그 자리가 비어 있었다 — 관전 진입 직후 EventSystem.current 가
                // null 이라 버튼 값이 전부 살아 있는데도 「다음 ▶」이 눌리지 않았다(Network 보고 2026-09-21).
                var runtimeEvents = runtime.GetComponentInChildren<EventSystem>(true);
                Check(runtimeEvents != null && runtimeEvents.gameObject.activeInHierarchy && EventSystem.current == runtimeEvents,
                    "관전 진입이 제 EventSystem 을 세운다");
                Check(runtimeEvents.GetComponent<InputSystemUIInputModule>() != null, "관전 EventSystem 에 입력 모듈이 붙는다");
                Check(runtimeEvents.currentSelectedGameObject == runtime.View.NextButton.gameObject, "대상이 서면 다음 버튼에 포커스");

                // 남이 쥔 동안에는 갱신이 도로 빼앗지 않는다 (ESC 메뉴가 열려 있는 상황).
                // 결과 화면·메뉴와 달리 관전의 Refresh 는 언어 전환·명부 갱신마다 불린다.
                var borrowedEvents = new GameObject("OfflineBorrowedEvents", typeof(EventSystem)).GetComponent<EventSystem>();
                runtimeEvents.enabled = false; EventSystem.current = borrowedEvents; borrowedEvents.SetSelectedGameObject(null);
                runtime.SetPresentation(true, true, true, true);
                Check(EventSystem.current == borrowedEvents && borrowedEvents.currentSelectedGameObject == null,
                    "남이 쥔 EventSystem 과 그 포커스를 갱신이 빼앗지 않음");
                UnityEngine.Object.DestroyImmediate(borrowedEvents.gameObject);
                runtimeEvents.enabled = true; EventSystem.current = runtimeEvents;

                int unchanged = selections; services.NotifySpectatorTargetsChanged();
                Check(selections == unchanged, "동일 알림에 선택 사건 중복 없음");
                runtime.View.NextButton.onClick.Invoke(); Check(runtime.SelectedTarget.Value == 3, "실제 다음 버튼→Source→새 선택");
                runtime.View.RequestPrevious(); Check(runtime.SelectedTarget.Value == 2, "이전 요청");
                runtime.View.RequestPrevious(); Check(runtime.SelectedTarget.Value == 4, "이전 순환");
                runtime.View.RequestNext(); Check(runtime.SelectedTarget.Value == 2, "다음 순환");
                Check(LocalSpectatorTarget.Get(scene) == runtime.SelectedTarget, "전환한 대상이 게시판에 따라온다");
                allowed.Remove(2); services.NotifySpectatorTargetsChanged();
                Check(runtime.SelectedTarget.Value == 3 && !runtime.CurrentSnapshot.PreviousTargetStillValid && Text(runtime.View, "SpectatorOldNickname") == "",
                    "현재 부적격이면 다음 유효 대상·옛 이름 즉시 제거");
                allowed.Remove(3); // 선택 순간 재검사: 일부러 변경 알림을 생략한다.
                runtime.View.RequestNext(); Check(runtime.SelectedTarget.Value == 4, "클릭 직전 자격 변화 재조회·자동 대체 뒤 추가 건너뛰기 없음");
                Check(!runtime.View.NextButton.interactable && !runtime.View.PreviousButton.interactable, "후보 하나는 전환 비활성");
                allowed.Remove(4); services.NotifySpectatorTargetsChanged();
                Check(runtime.CurrentSnapshot.Availability == SpectatorTargetAvailability.NoTargets && !runtime.SelectedTarget.IsValid && runtime.CurrentSnapshot.Active,
                    "후보 없음은 관전 대상만 비우며 경기 종료/로비 전환 아님");
                // 대상이 없어진 것은 게시 취소다 — 게시판의 지우는 문은 Clear 하나이고, 안 거두면
                // 카메라가 사라진 사람을 계속 따라간다.
                Check(!LocalSpectatorTarget.Get(scene).IsValid, "후보가 없어지면 게시도 거둔다");
                services.UnregisterSpectatorTargetCheck(predicate);
                Check(runtime.CurrentSnapshot.Availability == SpectatorTargetAvailability.Unready, "판정 해제 즉시 준비 전");
                allowed.Add(2); allowed.Add(3); services.RegisterSpectatorTargetCheck(predicate);
                InputFocus.Acquire(scene, focusOwner); runtime.View.RequestNext();
                Check(!runtime.View.NextButton.interactable && runtime.SelectedTarget.Value == 2, "메뉴 포커스 중 선택 차단");
                InputFocus.Release(scene, focusOwner);
                Roster(Member(1, self: true), Member(3), Member(2, name: "<b>Player2</b>\n"));
                Check(runtime.SelectedTarget.Value == 2, "명부 순서 변경에도 현재 유효 대상 유지");
                Check(Text(runtime.View, "SpectatorNickname") == "<b>Player2</b>" && !Part(runtime.View, "SpectatorNickname").GetComponent<TMP_Text>().richText,
                    "실제 명부 이름 제어문자 제거·리치텍스트 해석 차단");
                Roster(Member(1, self: true), Member(3));
                Check(runtime.SelectedTarget.Value == 3, "명부에서 사라진 대상 제거");
                Roster(Member(2), Member(3));
                Check(runtime.CurrentSnapshot.Availability == SpectatorTargetAvailability.Unready, "본인 명부 누락을 다른 사람으로 대체하지 않음");
                Roster(Member(1, self: true), Member(2, self: true), Member(3));
                Check(runtime.CurrentSnapshot.Availability == SpectatorTargetAvailability.Unready, "본인 중복 명부 차단");
                Roster(Member(1, FinalRole.Unassigned, true), Member(2), Member(3));
                Check(runtime.CurrentSnapshot.Availability == SpectatorTargetAvailability.Unready, "본인 역할 미정은 준비 전");
                Roster(Member(1, self: true), Member(2), Member(3));
                string directory = Path.GetFullPath("../docs/ui_ux/S379_review"); Directory.CreateDirectory(directory);
                foreach (bool ko in new[] { true, false })
                foreach (string state in new[] { "ready", "unready", "none", "single" })
                {
                    UiLanguage.SetKorean(ko); allowed.Clear();
                    if (state is "ready" or "single") allowed.Add(2);
                    if (state == "ready") allowed.Add(3);
                    if (state == "unready") services.UnregisterSpectatorTargetCheck(predicate);
                    else services.RegisterSpectatorTargetCheck(predicate);
                    services.NotifySpectatorTargetsChanged();
                    foreach (int width in new[] { 1920, 1440 })
                    {
                        await Task.Yield(); await Task.Yield();
                        await Capture(runtime.View, camera, width, 1080, Path.Combine(directory, $"{(ko ? "ko" : "en")}-{state}-{width}.png"), runtime.CurrentSnapshot); captures++;
                    }
                }
                Check(runtime.View.PreviousBinding == "" && runtime.View.NextBinding == "", "미제공 관전 키를 임의 지정하지 않음");
                int selectedBefore = runtime.SelectedTarget.Value;
                InputFocus.Acquire(scene + 10000, focusOwner);
                Check(runtime.CurrentSnapshot.InputEnabled && runtime.SelectedTarget.Value == selectedBefore, "다른 씬 포커스는 현재 관전 입력에 영향 없음");
                InputFocus.Release(scene + 10000, focusOwner);
                // 전체 Network 상태를 바꾸지 않고 등록된 제품 소비자에 종료 알림만 전달한다.
                var phaseEvent = (Delegate)typeof(NetworkServices).GetField("MatchPhaseChanged", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(services);
                var phaseHandler = phaseEvent.GetInvocationList().Single(x => x.Target is SpectatorHudSource);
                phaseHandler.DynamicInvoke(MatchPhase.Ended);
                Check(!runtime.SelectedTarget.IsValid && !runtime.CurrentSnapshot.Active, "Host 종료 알림은 선택·관전 화면을 즉시 비움");
                services.NotifySpectatorTargetsChanged();
                Check(!runtime.SelectedTarget.IsValid && !runtime.CurrentSnapshot.Active, "종료 뒤 후보 알림으로 관전 재진입하지 않음");
                runtime.enabled = false;
                Check(Subscribers() == before && !runtime.SelectedTarget.IsValid && !Part(runtime.View, "SpectatorBar").activeInHierarchy, "비활성 구독/선택/표시 정리");
                Check(!LocalSpectatorTarget.Get(scene).IsValid, "비활성 시 게시도 남기지 않는다");
                // 화면을 접을 때 EventSystem 도 같이 내린다. 안 내리면 관전이 끝난 뒤에도
                // 우리 것이 current 로 남아 결과 화면이 그것을 「직전 것」으로 저장한다.
                Check(!runtimeEvents.gameObject.activeSelf, "비활성 시 제 EventSystem 도 내린다");
                runtime.enabled = true; Check(Subscribers() == before + 1, "재활성 구독 한 번·현재값 재조회");
                Check(runtimeEvents.gameObject.activeSelf, "재활성 시 제 EventSystem 을 되세운다");
                UnityEngine.Object.Destroy(runtime.gameObject); runtime = null; await Task.Yield(); await Task.Yield();
                Check(Subscribers() == before, "Runtime 파괴 시 서비스 구독 완전 해제");
                File.WriteAllText(Path.Combine(directory, "checks.txt"), "B6 실제 NetworkServices 공개 등록/알림/조회 + Editor 명부 주입 + 제품 Source/Runtime, 16 captures. 실제 관전 진입/카메라/키 입력/네트워크 실기 아님.\n");
            }
            finally
            {
                if (runtime != null) UnityEngine.Object.DestroyImmediate(runtime.gameObject);
                InputFocus.Release(scene, focusOwner);
                rosterField.SetValue(services, previousRoster);
                services.RegisterSpectatorTargetCheck(previousCheck); services.NotifySpectatorTargetsChanged();
            }
            return captures;
        }
        private static string Text(SpectatorHudView hud, string name) => Part(hud, name).GetComponent<TMP_Text>().text;
        private static void Check(bool condition, string name) { if (!condition) throw new InvalidOperationException(name); _checks++; }
        private static async Task Until(Func<bool> ready, string name)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 45;
            while (!ready()) { if (Time.realtimeSinceStartupAsDouble > deadline) throw new TimeoutException(name); await Task.Yield(); }
            Check(true, name);
        }
        private static async Task Capture(SpectatorHudView hud, Camera camera, int width, int height, string path, SpectatorHudSnapshot expected)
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
                Check(Part(hud, "SpectatorBar").activeInHierarchy == (expected.Active && expected.RailVisible), "가시 상태 " + Path.GetFileName(path));
                Check(Text(hud, "SpectatorNickname") == (expected.Active && expected.RailVisible && expected.HasTarget ? expected.Nickname : ""), "현재 대상 이름");
                Check(hud.PreviousButton.interactable == (expected.Active && expected.RailVisible && expected.InputEnabled && expected.HasTarget && expected.CanPrevious), "이전 활성 상태");
                Check(hud.NextButton.interactable == (expected.Active && expected.RailVisible && expected.InputEnabled && expected.HasTarget && expected.CanNext), "다음 활성 상태");
                foreach (var label in hud.GetComponentsInChildren<TMP_Text>())
                {
                    label.ForceMeshUpdate();
                    bool intentional = Path.GetFileName(path).Contains("-long-") && label.name == "SpectatorNickname";
                    Check(intentional || !label.isTextOverflowing, $"문구 영역 {Path.GetFileName(path)}/{label.name}: {label.rectTransform.rect.size}/{label.preferredWidth},{label.preferredHeight}");
                    Check(label.preferredHeight <= label.rectTransform.rect.height + .1f, "세로 글리프 잘림 없음: " + label.name);
                }
                if (Path.GetFileName(path).Contains("-long-")) Check(hud.AccessibleText.Contains(expected.Nickname), "긴 닉네임 원문 보존");
                // 제품의 Overlay 순서를 재현한다. 색보정 완료된 맵을 배경으로 놓고 제품 HUD를 마지막에 렌더한다.
                camera.Render();
                overlay.Render();
                RenderTexture.active = target;
                pixels = new Texture2D(width, height, TextureFormat.RGBA32, false);
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                pixels.Apply();
                if ((expected.Active && expected.RailVisible))
                {
                    foreach (string part in new[] { "SpectatorBar" })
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
