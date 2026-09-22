using System;
using System.Linq;
using GetOut.Network;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GetOut.UI.Editor
{
    /// <summary>기본 검사는 오프라인이다. RunHostBatch만 명시적으로 임시 온라인 방을 생성한다.</summary>
    [InitializeOnLoad]
    public static class BootstrapLobbySmokeCheck
    {
        private const string Prefix = "GetOut.BootstrapSmoke.";
        private static int _stableFrames;

        static BootstrapLobbySmokeCheck()
        {
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            Application.logMessageReceived += OnLog;
        }

        // -executeMethod와 함께 사용한다. Play Mode 완료 전에 종료되지 않도록 -quit은 제외한다.
        public static void RunBatch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("전용 배치 검증 진입점입니다.");
            BootstrapSceneSetup.ValidateEntryScene();
            SessionState.SetString(Prefix + "PreviousStart", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath, OpenSceneMode.Single);
            SessionState.SetBool(Prefix + "Active", true);
            SessionState.SetBool(Prefix + "Passed", false);
            SessionState.SetBool(Prefix + "Stopping", false);
            SessionState.SetString(Prefix + "Error", "");
            SessionState.SetString(Prefix + "Deadline", DateTime.UtcNow.AddSeconds(90).Ticks.ToString());
            // executeMethod는 에디터 시작 지연 콜백보다 먼저 실행될 수 있다.
            // 검색 인덱싱 등 초기화가 진행 중인 프레임에 도메인 리로드를 겹치지 않는다.
            SessionState.SetString(Prefix + "ReadyAfter", DateTime.UtcNow.AddSeconds(3).Ticks.ToString());
            SessionState.SetBool(Prefix + "PendingPlay", true);
            SessionState.SetBool(Prefix + "OnlineHost", false);
            SessionState.SetInt(Prefix + "HostPhase", 0);
        }

        // 명시적으로 호출했을 때만 실제 네트워크를 사용한다. 게임 씬/카운트다운은 실행하지 않는다.
        public static void RunHostBatch()
        {
            RunBatch();
            SessionState.SetBool(Prefix + "OnlineHost", true);
            SessionState.SetString(Prefix + "Deadline", DateTime.UtcNow.AddSeconds(150).Ticks.ToString());
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(Prefix + "Active", false)) return;
            if (DateTime.UtcNow.Ticks > long.Parse(SessionState.GetString(Prefix + "Deadline", "0")))
            {
                if (SessionState.GetBool(Prefix + "Stopping", false)) { ExitBatch(); return; }
                Finish("Bootstrap 검증 제한 시간을 넘겼습니다.");
                return;
            }
            if (SessionState.GetBool(Prefix + "PendingPlay", false))
            {
                if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
                    DateTime.UtcNow.Ticks < long.Parse(SessionState.GetString(Prefix + "ReadyAfter", "0"))) return;
                SessionState.SetBool(Prefix + "PendingPlay", false);
                EditorApplication.EnterPlaymode();
                return;
            }
            if (SessionState.GetBool(Prefix + "Stopping", false) || !EditorApplication.isPlaying) return;

            string error = SessionState.GetString(Prefix + "Error", "");
            if (error.Length > 0) { Finish(error); return; }
            if (SessionState.GetInt(Prefix + "HostPhase", 0) > 0)
            {
                try { CheckHostProgress(); }
                catch (Exception exception) { Finish("온라인 Host 검사: " + exception.Message); }
                return;
            }
            if (SceneManager.GetActiveScene().path != BootstrapSceneSetup.LobbyPath) return;
            // 로더의 씬 교체뿐 아니라 로비의 Awake/Start와 UI 상태 반영까지 기다린다.
            if (++_stableFrames < 10) return;

            var services = UnityEngine.Object.FindObjectsByType<NetworkServices>(FindObjectsSortMode.None);
            var controllers = UnityEngine.Object.FindObjectsByType<LobbyUiController>(FindObjectsSortMode.None);
            var binders = UnityEngine.Object.FindObjectsByType<LobbyNetworkBinder>(FindObjectsSortMode.None);
            if (services.Length != 1 || services[0] != NetworkServices.Instance)
                error = "영구 NetworkServices 인스턴스가 정확히 하나가 아닙니다.";
            else if (services[0].gameObject.scene.name != "DontDestroyOnLoad")
                error = "NetworkServices가 씬 전환 이후 유지되지 않았습니다.";
            else if (services[0].Session == null || !services[0].Session.CanCreateRoom || !services[0].Session.CanRequestJoin)
                error = "메인 메뉴에서 세션 생성/참가가 준비되지 않았습니다.";
            else if (controllers.Length != 1 || binders.Length != 1 || controllers[0].LocalPreviewEnabled)
                error = "로비 UI 또는 바인더가 없거나 로컬 미리보기가 해제되지 않았습니다.";
            else if (binders[0].GetComponent<LobbyUiIntegrationSlot>().Controller != controllers[0])
                error = "바인더의 Controller 연결이 다릅니다.";
            else if (EventSystem.current == null || EventSystem.current.currentInputModule == null)
                error = "메인 메뉴 EventSystem 또는 입력 모듈이 없습니다.";
            else if (!controllers[0].GetComponentsInChildren<Canvas>(false).Any(canvas => canvas.enabled))
                error = "활성 로비 Canvas가 없습니다.";
            else if (SceneManager.GetSceneByPath(BootstrapSceneSetup.BootstrapPath).isLoaded)
                error = "Bootstrap 씬이 로비 전환 후에도 남아 있습니다.";
            if (error.Length == 0)
            {
                var buttons = controllers[0].GetComponentsInChildren<Button>(false);
                var create = buttons.SingleOrDefault(button => button.name == "Button_CreateRoom");
                var join = buttons.SingleOrDefault(button => button.name == "Button_JoinRoom");
                if (create == null || join == null || !create.IsInteractable() || !join.IsInteractable())
                    error = "메인 메뉴 생성/참가 버튼이 없거나 활성화되지 않았습니다.";
                else
                {
                    Debug.Log("[BootstrapSmoke] ENTRY PASS: Lobby 진입, 영구 서비스 1개, 세션 준비, 바인더 연결, Preview 해제, Canvas/입력 모듈, 생성/참가 버튼 활성, Bootstrap 언로드");
                    if (EventSystem.current.currentSelectedGameObject != create.gameObject)
                        error = "메인 메뉴 초기 입력 포커스가 방 만들기 버튼에 없습니다.";
                    else
                    {
                        try { CheckFocusRegression(controllers[0]); }
                        catch (Exception exception) { error = "포커스 회귀 검사: " + exception.Message; }
                    }
                }
            }
            if (error.Length == 0) error = SessionState.GetString(Prefix + "Error", "");
            if (error.Length == 0 && SessionState.GetBool(Prefix + "OnlineHost", false))
            {
                SessionState.SetInt(Prefix + "HostPhase", 1);
                _stableFrames = 0;
                controllers[0].GetComponentsInChildren<Button>(false)
                    .Single(button => button.name == "Button_CreateRoom").onClick.Invoke();
                Debug.Log("[BootstrapSmoke] HOST: UI 버튼으로 임시 방 생성을 요청했습니다. 방 코드/계정 설정은 기록하지 않습니다.");
                return;
            }
            Finish(error);
        }

        private static void CheckHostProgress()
        {
            var service = NetworkServices.Instance;
            if (service == null) throw new InvalidOperationException("영구 서비스를 잃었습니다.");
            if (SessionState.GetInt(Prefix + "HostPhase", 0) == 1)
            {
                if (service.Session.CreateRoomState == AsyncOperationState.Error)
                    throw new InvalidOperationException("방 생성 실패: " + service.Session.LastCreateRoomFailure);
                var lobby = service.Lobby;
                if (lobby == null) return;
                if (++_stableFrames < 10) return;
                if (service.Session.CreateRoomState != AsyncOperationState.Success ||
                    lobby.Room.CurrentPlayerCount != 1 || lobby.Players.Count != 1 ||
                    !lobby.Players[0].IsHost || !lobby.Players[0].IsSelf ||
                    string.IsNullOrEmpty(lobby.Room.RoomCode))
                    throw new InvalidOperationException("Host 1인 로비의 세션/방/참가자 데이터가 올바르지 않습니다.");

                var controllers = UnityEngine.Object.FindObjectsByType<LobbyUiController>(FindObjectsSortMode.None);
                if (controllers.Length != 1)
                    throw new InvalidOperationException("방 생성 후 활성 UI Controller 수가 하나가 아닙니다: " + controllers.Length);
                var texts = controllers[0].GetComponentsInChildren<TMP_Text>(false);
                if (!texts.Any(label => label.name == "RoomCode" && label.text == lobby.Room.RoomCode))
                    throw new InvalidOperationException("UI에 실제 방 코드가 반영되지 않았습니다.");
                if (lobby.Permissions.CanStartGame)
                    throw new InvalidOperationException("1인 로비에서 경기 시작이 허용됐습니다.");
                // 함정 수량은 보지 않는다 — 로비는 함정을 싣지 않는다(LobbyLoadoutCatalog.TrapIds 가 비었다,
                // 2026-09-20). 빈 목록이 정상이므로 여기서 0을 실패로 보면 이 검사가 거짓 경보를 낸다.
                if (service.LobbyLoadout == null || service.LobbyLoadout.Weapons.Count == 0)
                    throw new InvalidOperationException("온라인 로드아웃 데이터가 없습니다.");
                // Hud_SelectedTrap 도 같은 이유로 빠진다 — 빈 목록을 받으면 컨트롤러가 함정 HUD·휠을 숨긴다.
                foreach (string hud in new[] { "Hud_Weapon" })
                    if (!controllers[0].GetComponentsInChildren<RawImage>().Any(icon =>
                        icon.name == "Icon" && icon.transform.parent.name == hud && icon.texture != null))
                        throw new InvalidOperationException("온라인 로드아웃 HUD 연결 누락: " + hud);
                Debug.Log("[BootstrapSmoke] HOST DATA PASS: 세션 성공, Host 1인, 실제 방 코드 UI 반영, 시작 제한 확인");
                // 실제 키 홀드와 구분하는 누락 KeyUp 회귀 검사: G가 눌리지 않은 상태에서 휠을 주입한다.
                typeof(LobbyUiController).GetMethod("SetRadialVisible", System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance).Invoke(controllers[0], new object[] { true });
                SessionState.SetInt(Prefix + "HostPhase", 3);
                _stableFrames = 0;
                return;
            }

            if (SessionState.GetInt(Prefix + "HostPhase", 0) == 3)
            {
                if (++_stableFrames < 10) return;
                var controller = UnityEngine.Object.FindFirstObjectByType<LobbyUiController>();
                var markerSource = (ILobbyPlayerMarkerSource)typeof(LobbyUiController).GetField("_playerMarkerSource",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(controller);
                if (markerSource == null || markerSource.ViewCamera == null ||
                    !markerSource.TryGetHeadPosition(service.Lobby.Players[0].Id, out Vector3 head) || !float.IsFinite(head.y))
                    throw new InvalidOperationException("S342 실제 Host 아바타/카메라/머리 위치 조회 실패");
                if (controller.GetComponentsInChildren<RectTransform>().Any(rect => rect.name.StartsWith("Marker_Player")))
                    throw new InvalidOperationException("S342 1인칭 본인 머리 마커가 표시됨");
                Debug.Log("[BootstrapSmoke] S342 PASS: 실제 Host PlayerId→아바타·카메라·머리 위치 조회, 본인 마커 숨김. 원격 이동은 별도.");
                if (controller.GetComponentsInChildren<RectTransform>().Any(rect => rect.name == "Overlay_TrapRadialWheel"))
                    throw new InvalidOperationException("G가 해제된 뒤 휠이 남았습니다.");
                Debug.Log("[BootstrapSmoke] S297 PASS: 실제 온라인 장비 HUD, KeyUp 누락 시 홀드 정리. 실제 장시간 키 홀드는 별도.");
                SessionState.SetInt(Prefix + "HostPhase", 2);
                _stableFrames = 0;
                SessionState.SetString(Prefix + "LeaveCheckAfter", DateTime.UtcNow.AddSeconds(5).Ticks.ToString());
                controller.GetComponentsInChildren<Button>(false)
                    .Single(button => button.name == "Button_Leave").onClick.Invoke();
                return;
            }

            if (service.Lobby != null || !service.Session.CanCreateRoom || !service.Session.CanRequestJoin) return;
            // 서비스 상태 복구보다 Fusion 씬 정리가 늦을 수 있어 종료 완료 후의 화면을 확인한다.
            if (DateTime.UtcNow.Ticks < long.Parse(SessionState.GetString(Prefix + "LeaveCheckAfter", "0"))) return;
            var menu = UnityEngine.Object.FindObjectsByType<LobbyUiController>(FindObjectsSortMode.None);
            if (menu.Length != 1 || !menu[0].GetComponentsInChildren<Button>(false)
                    .Any(button => button.name == "Button_CreateRoom" && button.IsInteractable()))
            {
                var allUi = UnityEngine.Object.FindObjectsByType<LobbyUiController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                var scenePaths = Enumerable.Range(0, SceneManager.sceneCount)
                    .Select(index => SceneManager.GetSceneAt(index).path)
                    .Select(path => string.IsNullOrEmpty(path) ? "<runtime>" : path);
                Debug.Log("[BootstrapSmoke] HOST LEAVE STATE: activeUi=" + menu.Length +
                    ", totalUi=" + allUi.Length + ", scenePaths=" + string.Join(",", scenePaths) +
                    ", lobby=null, sessionReady=true");
                throw new InvalidOperationException("방 종료 후 메인 메뉴가 복구되지 않았습니다.");
            }
            Debug.Log("[BootstrapSmoke] HOST LEAVE PASS: 임시 방 종료, 메인 메뉴 복귀, 세션 재시도 가능 확인");
            Finish(SessionState.GetString(Prefix + "Error", ""));
        }

        private static void CheckFocusRegression(LobbyUiController controller)
        {
            var buttons = controller.GetComponentsInChildren<Button>(true);
            Button Button(string name) => buttons.Single(button => button.name == name && button.gameObject.activeInHierarchy);
            var create = Button("Button_CreateRoom");
            var join = Button("Button_JoinRoom");
            var settings = Button("Button_Settings");
            var input = controller.GetComponentsInChildren<TMP_InputField>(true).Single();
            var events = EventSystem.current;

            void Expect(GameObject expected, string reason)
            {
                if (events.currentSelectedGameObject != expected) throw new InvalidOperationException(reason);
            }

            controller.PresentSessionAvailability(false, false);
            Expect(null, "비활성화된 생성 버튼에 포커스가 남았습니다.");
            controller.PresentSessionAvailability(true, true);
            Expect(create.gameObject, "생성 버튼 재활성화 시 복원되지 않았습니다.");

            events.SetSelectedGameObject(join.gameObject);
            controller.PresentSessionAvailability(false, false);
            controller.PresentSessionAvailability(true, false);
            Expect(null, "참가 버튼이 비활성인데 다른 버튼으로 포커스를 옮겼습니다.");
            controller.PresentSessionAvailability(true, true);
            Expect(join.gameObject, "참가 버튼 선택을 복원하지 못했습니다.");

            events.SetSelectedGameObject(settings.gameObject);
            controller.PresentSessionAvailability(false, false);
            controller.PresentSessionAvailability(true, true);
            Expect(settings.gameObject, "기존 설정 버튼 포커스를 빼앗았습니다.");

            events.SetSelectedGameObject(create.gameObject);
            controller.PresentSessionAvailability(false, false);
            events.SetSelectedGameObject(settings.gameObject);
            controller.PresentSessionAvailability(true, true);
            Expect(settings.gameObject, "대기 중 사용자가 바꾼 선택을 덮어썼습니다.");
            events.SetSelectedGameObject(null);
            controller.PresentSessionAvailability(true, true);
            Expect(null, "이미 해제한 선택을 불필요하게 되살렸습니다.");

            events.SetSelectedGameObject(create.gameObject);
            controller.PresentSessionAvailability(false, false);
            Button("Button_Exit").onClick.Invoke();
            controller.PresentSessionAvailability(true, true);
            Expect(Button("Button_Cancel").gameObject, "종료 팝업의 안전한 취소 선택을 빼앗았습니다.");
            events.SetSelectedGameObject(null);
            controller.PresentSessionAvailability(true, true);
            Expect(null, "팝업 뒤의 메뉴로 포커스가 빠져나갔습니다.");
            Button("Button_Cancel").onClick.Invoke();

            events.SetSelectedGameObject(create.gameObject);
            controller.PresentSessionAvailability(false, true);
            join.onClick.Invoke();
            controller.PresentSessionAvailability(true, true);
            Expect(input.gameObject, "방 코드 입력창 포커스를 빼앗았습니다.");
            Button("Button_Back").onClick.Invoke();
            Expect(create.gameObject, "메인 메뉴 복귀 포커스가 올바르지 않습니다.");

            controller.PresentCreateRoomState(AsyncOperationState.Loading, CreateRoomFailure.None);
            Expect(null, "생성 요청 중인 버튼에 포커스가 남았습니다.");
            controller.PresentCreateRoomState(AsyncOperationState.Idle, CreateRoomFailure.None);
            Expect(create.gameObject, "생성 요청 종료 후 포커스가 복원되지 않았습니다.");
            Debug.Log("[BootstrapSmoke] FOCUS PASS: 생성/참가 복원, 비활성 유지, 다른 선택/선택 해제 보존, 팝업/입력창 보호, 메뉴 복귀, 요청 상태 전환");
        }

        private static void OnLog(string message, string stackTrace, LogType type)
        {
            if (!SessionState.GetBool(Prefix + "Active", false) || SessionState.GetBool(Prefix + "Stopping", false)) return;
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                SessionState.SetString(Prefix + "Error", message);
        }

        private static void Finish(string error)
        {
            if (SessionState.GetBool(Prefix + "Stopping", false)) return;
            SessionState.SetBool(Prefix + "Passed", error.Length == 0);
            SessionState.SetBool(Prefix + "Stopping", true);
            // 오류로 조기 종료하는 경우에도 확보한 로비는 정상 이탈 경로로 정리한다.
            if (error.Length > 0 && SessionState.GetBool(Prefix + "OnlineHost", false))
                NetworkServices.Instance?.Lobby?.RequestLeaveLobby();
            if (error.Length == 0)
                Debug.Log("[BootstrapSmoke] PASS: Lobby 진입, 서비스 1개 유지, 세션 준비, 바인더 연결, Preview 해제, Canvas/포커스 확인");
            else
                Debug.LogError("[BootstrapSmoke] FAIL: " + error);
            if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
            else ExitBatch();
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Prefix + "Active", false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode) _stableFrames = 0;
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                if (!SessionState.GetBool(Prefix + "Stopping", false))
                    Debug.LogError("[BootstrapSmoke] FAIL: 검증 완료 전에 Play Mode가 종료됐습니다.");
                EditorApplication.delayCall += ExitBatch;
            }
        }

        private static void ExitBatch()
        {
            bool passed = SessionState.GetBool(Prefix + "Passed", false);
            string previous = SessionState.GetString(Prefix + "PreviousStart", "");
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous)
                ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
            SessionState.SetBool(Prefix + "Active", false);
            EditorApplication.Exit(passed ? 0 : 1);
        }
    }
}
