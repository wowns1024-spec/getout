using System;
using System.Collections;
using System.Collections.Generic;
using GetOut.Core;
using GetOut.Network;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GetOut.UI
{
    /// <summary>
    /// Lobby 씬의 정적 UI 프로토타입을 소유한다.
    /// 네트워크 사실을 만들거나 추론하지 않으며, 현재 버튼 동작은 화면 검증용 로컬 흐름이다.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class LobbyUiController : MonoBehaviour
    {
        [Header("Network Integration")]
        [SerializeField, Tooltip("Network 없이 화면 흐름을 검증할 때만 사용합니다. 실제 바인더 연결 시 해제합니다.")]
        private bool localPreviewEnabled = true;

        [Header("Scene Environment")]
        [SerializeField, Tooltip("UI 로비에 조립한 환경 카메라입니다. 미지정 시 기존 2D 미리보기 배경을 유지합니다.")]
        private Camera sceneEnvironmentCamera;

        private enum ScreenId
        {
            MainMenu,
            JoinRoom,
            PartyLobby
        }

        private LobbyUiView view;
        private ScreenId currentScreen;
        private bool isKorean = true;
        private bool isReady;
        private bool prefersHomeowner = true;
        private bool isCountdownRunning;
        private bool canCreateRoom = true;
        private bool canRequestJoin = true;
        private bool hasPresentedRoom;
        private bool hasPresentedPermissions;
        private bool hasJoinRoomResult;
        private LobbyRoomInfo presentedRoom;
        private LobbyPermissions presentedPermissions;
        private LobbyPlayerInfo[] presentedPlayers = Array.Empty<LobbyPlayerInfo>();
        private WeaponSlotState[] presentedWeapons = Array.Empty<WeaponSlotState>();
        private TrapSlotState[] presentedTraps = Array.Empty<TrapSlotState>();
        private AsyncOperationState createRoomState = AsyncOperationState.Idle;
        private AsyncOperationState joinRoomState = AsyncOperationState.Idle;
        private JoinRoomResult presentedJoinRoomResult;
        private FinalRole presentedFinalRole = FinalRole.Unassigned;
        private bool wasFinalRoleRandomlyAssigned;
        private int selectedTrapIndex;
        private int radialHoverIndex = -1;
        private Selectable _pendingSessionFocus;
        private bool _lobbyUiMode;
        private int _focusSceneHandle;
        private bool _hasInputFocus;
        private CanvasGroup _partyInputGroup;
        private AudioListener _environmentListener;
        private ILobbyPlayerMarkerSource _playerMarkerSource;
        // 메인메뉴 설정 — 본게임 메뉴가 쓰는 설정 패널을 메뉴 없이(standalone) 띄운다. 값·저장은 같은 UiPreferencesService 다.
        private InGameSettingsRuntimeSource _settingsSource;
        private InGameSettingsView _settingsView;
        private bool _applicationFocused = true;

        private static readonly WeaponSlotState[] PreviewWeapons =
        {
            new WeaponSlotState(0, "TranquilizerGun", 6, 6, false)
        };

        private static readonly TrapSlotState[] PreviewTraps =
        {
            new TrapSlotState(0, "Lego", 4, 4, false),
            new TrapSlotState(1, "Banana", 4, 4, false),
            new TrapSlotState(2, "Slime", 4, 4, false)
        };

        // 아바타가 없는 메뉴/미리보기에서도 버튼을 조작할 수 있어야 한다.
        private bool CanUseLobbyButtons => _lobbyUiMode ||
            !LocalAvatarCamera.IsReady(gameObject.scene.handle);

        public bool LocalPreviewEnabled => localPreviewEnabled;

        public event Action CreateRoomRequested;
        public event Action<string> JoinRoomRequested;
        public event Action<RolePreference> PreferredRoleRequested;
        public event Action<bool> ReadyStateRequested;
        public event Action StartGameRequested;
        public event Action LeaveLobbyRequested;

        private void Awake()
        {
            view = LobbyUiViewFactory.BuildWithSceneEnvironment(transform, sceneEnvironmentCamera != null);
            if (view == null)
            {
                // 불완전한 UI를 바인더가 갱신하거나 Update가 반복 호출하지 않도록 중단한다.
                // 구체적인 누락 리소스와 복구 방법은 리소스 검사에서 한 번 기록한다.
                gameObject.SetActive(false);
                return;
            }

            WireActions();
            InstallSettings();
            SetLanguage(UiLanguage.IsKorean);
            ShowScreen(ScreenId.MainMenu);
        }

        private void OnEnable()
        {
            if (view == null) return;
            UiLanguage.Changed += HandleLanguageChanged;
            HandleLanguageChanged(UiLanguage.IsKorean);
            _environmentListener = sceneEnvironmentCamera != null
                ? sceneEnvironmentCamera.GetComponent<AudioListener>() : null;
            LocalAvatarCamera.Ready += HandleAvatarCameraChanged;
            LocalAvatarCamera.Lost += HandleAvatarCameraChanged;
            // 구독 전에 Spawned가 끝난 경우도 현재값으로 복원한다.
            RefreshEnvironmentCamera();
            RefreshInputFocus();
        }

        private void OnDisable()
        {
            UiLanguage.Changed -= HandleLanguageChanged;
            _playerMarkerSource?.Clear();
            LocalAvatarCamera.Ready -= HandleAvatarCameraChanged;
            LocalAvatarCamera.Lost -= HandleAvatarCameraChanged;
            _settingsSource?.CloseSession();
            // 비활성 중 G를 놓으면 KeyUp을 받지 못하므로 일시적인 휠은 닫는다.
            if (view != null) view.RadialWheel.SetActive(false);
            ReleaseInputFocus();
            // UI만 비활성화되어도 준비된 아바타와 카메라가 중복되지 않게 한다.
            RefreshEnvironmentCamera();
        }

        private void OnDestroy()
        {
            if (_settingsView != null) _settingsView.ReturnedToMenu -= HandleSettingsReturned;
            _settingsSource?.Dispose();
            _settingsSource = null;
            ReleaseInputFocus();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            _applicationFocused = hasFocus;
            _settingsView?.SetApplicationFocused(hasFocus);
            _settingsSource?.Refresh();
            if (!hasFocus && view != null) SetRadialVisible(false);
        }

        private void LateUpdate()
        {
            // Fusion의 씬 처리 순서가 카메라 상태를 다시 켜더라도 프레임 끝에 UI 계약을 복구한다.
            RefreshEnvironmentCamera();
            if (view != null) LobbyUiViewFactory.RefreshLobbyLayout(view);
            RefreshPlayerMarkerPositions();
        }

        private void RefreshPlayerMarkerPositions()
        {
            if (view == null || localPreviewEnabled) return;
            if (_playerMarkerSource == null)
                _playerMarkerSource = new LobbyPlayerMarkerSource(gameObject, sceneEnvironmentCamera);
            bool inLobby = currentScreen == ScreenId.PartyLobby;
            Camera camera = inLobby ? _playerMarkerSource.ViewCamera : null;
            if (!inLobby) _playerMarkerSource.Clear();
            for (int index = 0; index < view.PlayerStatuses.Count; index++)
            {
                GameObject root = view.PlayerStatuses[index].Root;
                var marker = (RectTransform)root.transform;
                marker.pivot = new Vector2(0.5f, 0);
                Vector2 point = default;
                bool visible = camera != null && index < presentedPlayers.Length && !presentedPlayers[index].IsSelf &&
                    _playerMarkerSource.TryGetHeadPosition(presentedPlayers[index].Id, out Vector3 head) &&
                    LobbyPlayerMarkerProjection.TryProject(marker, camera, head, out point);
                if (visible) marker.anchoredPosition = point;
                root.SetActive(visible);
            }
        }

        private void HandleAvatarCameraChanged(int sceneHandle)
        {
            if (sceneHandle != gameObject.scene.handle) return;
            RefreshEnvironmentCamera();
            RefreshInputFocus();
        }

        private void RefreshEnvironmentCamera()
        {
            if (sceneEnvironmentCamera == null) return;
            bool useEnvironment = !LocalAvatarCamera.IsReady(gameObject.scene.handle);
            // 환경 루트 전체가 아니라 UI가 소유한 두 컴포넌트만 전환한다.
            if (sceneEnvironmentCamera.enabled != useEnvironment)
                sceneEnvironmentCamera.enabled = useEnvironment;
            if (_environmentListener != null && _environmentListener.enabled != useEnvironment)
                _environmentListener.enabled = useEnvironment;
        }

        private void InstallSettings()
        {
            _applicationFocused = Application.isFocused;
            // Service 는 Bootstrap 씬이 만든다. 로비 씬을 바로 재생하면 null 이라 Ready 가 거짓으로 남고, 버튼은 토스트로 답한다.
            _settingsSource = new InGameSettingsRuntimeSource(UiPreferencesBootstrap.Service,
                () => currentScreen == ScreenId.MainMenu && !view.ExitModal.activeSelf && !view.TransitionOverlay.activeSelf,
                () => _applicationFocused, gameObject.scene.handle, "main-menu");
            _settingsView = gameObject.AddComponent<InGameSettingsView>();
            _settingsView.Bind(_settingsSource);
            _settingsView.SetApplicationFocused(_applicationFocused);
            _settingsView.ReturnedToMenu += HandleSettingsReturned;
        }

        private bool SettingsOpen => _settingsView != null && _settingsView.IsOpen;

        private void OpenSettings()
        {
            if (_settingsSource == null || _settingsView == null || SettingsOpen) return;
            _settingsSource.OpenSession();
            _settingsView.Open();
            if (_settingsView.IsOpen) return;
            // 서비스 미준비(설정 파일 복원 전·Bootstrap 미경유) 또는 창 비활성 — 열리지 않은 세션은 바로 접는다.
            _settingsSource.CloseSession();
            ShowToast("설정을 아직 불러오지 못했습니다.", "Settings are not available yet.");
        }

        private void HandleSettingsReturned()
        {
            _settingsSource?.CloseSession();
            if (view != null && currentScreen == ScreenId.MainMenu)
                EventSystem.current?.SetSelectedGameObject(view.SettingsButton.gameObject);
        }

        private void RefreshInputFocus()
        {
            if (view == null || !isActiveAndEnabled) return;
            bool wantsFocus = currentScreen != ScreenId.PartyLobby || CanUseLobbyButtons ||
                view.ExitModal.activeSelf || view.RadialWheel.activeSelf ||
                isCountdownRunning || view.TransitionOverlay.activeSelf;
            int sceneHandle = gameObject.scene.handle;
            if (_hasInputFocus && _focusSceneHandle != sceneHandle) ReleaseInputFocus();
            if (wantsFocus && !_hasInputFocus)
            {
                _focusSceneHandle = sceneHandle;
                _hasInputFocus = true;
                InputFocus.Acquire(sceneHandle, this);
            }
            else if (!wantsFocus)
            {
                ReleaseInputFocus();
            }

            // HUD 표시와 버튼 조작을 분리해 Space/Enter로 요청이 잘못 전송되지 않게 한다.
            if (_partyInputGroup == null)
            {
                _partyInputGroup = view.PartyLobbyScreen.GetComponent<CanvasGroup>();
                if (_partyInputGroup == null) _partyInputGroup = view.PartyLobbyScreen.AddComponent<CanvasGroup>();
            }
            bool canInteract = CanUseLobbyButtons && !isCountdownRunning &&
                !view.TransitionOverlay.activeSelf && !view.ExitModal.activeSelf && !view.RadialWheel.activeSelf;
            _partyInputGroup.interactable = canInteract;
            _partyInputGroup.blocksRaycasts = canInteract;
            if (currentScreen == ScreenId.PartyLobby && !canInteract)
                EventSystem.current?.SetSelectedGameObject(null);
        }

        private void ReleaseInputFocus()
        {
            if (!_hasInputFocus) return;
            _hasInputFocus = false;
            // 다른 모달/Player가 취득한 요청은 해제하지 않는다.
            InputFocus.Release(_focusSceneHandle, this);
        }

        private void SetRadialVisible(bool visible)
        {
            if (visible)
            {
                TrapSlotState[] traps = DisplayedTraps;
                if (traps.Length < 2)
                {
                    return;
                }

                radialHoverIndex = Mathf.Clamp(selectedTrapIndex, 0, traps.Length - 1);
                LobbyUiViewFactory.ConfigureRadialSlots(view, traps.Length, radialHoverIndex, selectedTrapIndex);
                RefreshRadialCenter(traps[radialHoverIndex]);
            }
            else
            {
                radialHoverIndex = -1;
            }

            view.RadialWheel.SetActive(visible);
            RefreshInputFocus();
        }

        private void Update()
        {
            if (view == null) return;
            if (SettingsOpen)
            {
                // 설정 패널이 열린 동안 메뉴 단축키(G·Tab·Enter)는 패널이 소비한다.
                if (Input.GetKeyDown(KeyCode.Escape)) _settingsView.HandleBack();
                else if (Input.GetKeyDown(KeyCode.Tab))
                    _settingsView.MoveTab(Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                HandleBackInput();
                return;
            }

            if (view.RadialWheel.activeSelf)
            {
                UpdateRadialHoverFromPointer();

                // 같은 프레임의 Tab보다 홀드 해제를 먼저 처리해 휠 포커스가 남지 않게 한다.
                if (Input.GetKeyUp(KeyCode.G) || !Input.GetKey(KeyCode.G))
                {
                    CommitRadialSelection();
                    SetRadialVisible(false);
                    return;
                }
            }

            if (Input.GetKeyDown(KeyCode.Tab))
            {
                MoveTabFocus(Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
                return;
            }

            if (currentScreen == ScreenId.JoinRoom && view.JoinCodeInput.isFocused &&
                (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) &&
                view.JoinSubmitButton.interactable)
            {
                HandleJoinRoomRequested();
                return;
            }

            if (currentScreen != ScreenId.PartyLobby || isCountdownRunning || view.ExitModal.activeSelf)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.G))
            {
                if (DisplayedTraps.Length == 1)
                {
                    selectedTrapIndex = 0;
                    RefreshSelectedTrap();
                }
                else
                {
                    SetRadialVisible(true);
                }
            }
        }

        private void MoveTabFocus(bool backwards)
        {
            if (currentScreen == ScreenId.PartyLobby && !CanUseLobbyButtons && !view.ExitModal.activeSelf) return;
            if (EventSystem.current == null || isCountdownRunning || view.TransitionOverlay.activeSelf ||
                view.RadialWheel.activeSelf) return;
            Selectable[] order = view.ExitModal.activeSelf
                ? new Selectable[] { view.ExitCancelButton, view.ExitConfirmButton }
                : currentScreen switch
                {
                    ScreenId.MainMenu => new Selectable[] { view.CreateRoomButton, view.JoinRoomButton,
                        view.SettingsButton, view.ExitButton, view.LanguageButton },
                    ScreenId.JoinRoom => new Selectable[] { view.JoinCodeInput, view.PasteButton,
                        view.JoinSubmitButton, view.JoinBackButton },
                    _ => new Selectable[] { view.CopyCodeButton, view.LobbySettingsButton,
                        view.LobbyLeaveButton, view.RoleButton, view.ReadyButton, view.StartButton }
                };
            int current = Array.FindIndex(order, item => item.gameObject == EventSystem.current.currentSelectedGameObject);
            if (current < 0) current = backwards ? 0 : -1;
            for (int offset = 1; offset <= order.Length; offset++)
            {
                int index = (current + (backwards ? -offset : offset) + order.Length) % order.Length;
                Selectable next = order[index];
                if (!next.IsActive() || !next.IsInteractable()) continue;
                EventSystem.current.SetSelectedGameObject(next.gameObject);
                UiSfxPlayer.Play(UiSfxCue.Hover); // Tab 이동은 훅이 못 듣는다
                if (next is TMP_InputField input) input.ActivateInputField();
                return;
            }
        }

        private void HandleBackInput()
        {
            if (view.ExitModal.activeSelf)
            {
                UiSfxPlayer.Play(UiSfxCue.Back);
                CloseExitModal();
                return;
            }

            if (view.RadialWheel.activeSelf)
            {
                UiSfxPlayer.Play(UiSfxCue.Back);
                SetRadialVisible(false);
                return;
            }

            if (currentScreen == ScreenId.JoinRoom)
            {
                UiSfxPlayer.Play(UiSfxCue.Back);
                ShowScreen(ScreenId.MainMenu);
                return;
            }

            if (currentScreen == ScreenId.MainMenu)
            {
                UiSfxPlayer.Play(UiSfxCue.Back);
                OpenExitModal();
                return;
            }

            if (currentScreen == ScreenId.PartyLobby && !isCountdownRunning && !view.TransitionOverlay.activeSelf)
            {
                UiSfxPlayer.Play(UiSfxCue.Back);
                _lobbyUiMode = !_lobbyUiMode;
                RefreshInputFocus();
                if (CanUseLobbyButtons)
                    EventSystem.current?.SetSelectedGameObject(view.RoleButton.gameObject);
            }
        }

        private void WireActions()
        {
            view.CreateRoomButton.onClick.AddListener(HandleCreateRoomRequested);
            view.JoinRoomButton.onClick.AddListener(() => ShowScreen(ScreenId.JoinRoom));
            view.SettingsButton.onClick.AddListener(OpenSettings);

            view.ExitButton.onClick.AddListener(OpenExitModal);
            view.ExitCancelButton.onClick.AddListener(CloseExitModal);
            view.ExitConfirmButton.onClick.AddListener(QuitGame);
            view.LanguageButton.onClick.AddListener(() => SetLanguage(!isKorean));

            view.JoinBackButton.onClick.AddListener(() => ShowScreen(ScreenId.MainMenu));
            view.PasteButton.onClick.AddListener(PasteRoomCode);
            view.JoinCodeInput.onValueChanged.AddListener(OnRoomCodeChanged);
            view.JoinSubmitButton.onClick.AddListener(HandleJoinRoomRequested);

            view.LobbyLeaveButton.onClick.AddListener(HandleLeaveLobbyRequested);
            view.CopyCodeButton.onClick.AddListener(CopyRoomCode);
            view.LobbySettingsButton.onClick.AddListener(() => ShowToast(
                "로비 설정은 아직 연결되지 않았습니다.",
                "Lobby settings are not connected yet."));
            view.RoleButton.onClick.AddListener(HandlePreferredRoleRequested);
            view.ReadyButton.onClick.AddListener(HandleReadyStateRequested);
            view.StartButton.onClick.AddListener(HandleStartGameRequested);
        }

        private void OpenExitModal()
        {
            _pendingSessionFocus = null;
            view.ExitModal.SetActive(true);
            RefreshInputFocus();
            // 마우스로 열 때도 안전한 취소에 Focus를 두고 배경의 키보드 탐색을 차단한다.
            var group = view.MainMenuScreen.GetComponent<CanvasGroup>();
            if (group == null) group = view.MainMenuScreen.AddComponent<CanvasGroup>();
            group.interactable = false;
            EventSystem.current?.SetSelectedGameObject(view.ExitCancelButton.gameObject);
        }

        private void CloseExitModal()
        {
            view.ExitModal.SetActive(false);
            RefreshInputFocus();
            var group = view.MainMenuScreen.GetComponent<CanvasGroup>();
            if (group != null) group.interactable = true;
            GameObject nextSelection = currentScreen == ScreenId.MainMenu ? view.ExitButton.gameObject :
                currentScreen == ScreenId.PartyLobby && CanUseLobbyButtons ? view.RoleButton.gameObject : null;
            EventSystem.current?.SetSelectedGameObject(nextSelection);
        }

        public void SetLocalPreviewEnabled(bool enabled)
        {
            localPreviewEnabled = enabled;
            if (!enabled)
            {
                canCreateRoom = false;
                canRequestJoin = false;
            }

            RefreshSessionActions();
            RefreshJoinStatus();
            RefreshLobbyRoom();
            RefreshPlayers();
            RefreshLobbyActions();
            RefreshLoadout();
        }

        public void PresentRoom(LobbyRoomInfo room)
        {
            presentedRoom = room;
            hasPresentedRoom = true;
            RefreshLobbyRoom();
        }

        public void PresentPlayers(IReadOnlyList<LobbyPlayerInfo> players)
        {
            _playerMarkerSource?.Clear();
            int count = players?.Count ?? 0;
            presentedPlayers = new LobbyPlayerInfo[count];
            for (int index = 0; index < count; index++)
            {
                // ILobbyService가 StableOrder 기준으로 정렬해 전달하므로 UI는 순서를 바꾸지 않는다.
                presentedPlayers[index] = players[index];
                if (!players[index].IsSelf)
                {
                    continue;
                }

                prefersHomeowner = players[index].PreferredRole == RolePreference.Homeowner;
                isReady = players[index].Ready == ReadyState.Ready;
                if (players[index].FinalRole != FinalRole.Unassigned)
                {
                    presentedFinalRole = players[index].FinalRole;
                    wasFinalRoleRandomlyAssigned = players[index].WasRandomlyAssigned;
                }
            }

            RefreshPlayers();
            RefreshLobbyRoom();
            RefreshLobbyActions();
        }

        public void PresentPermissions(LobbyPermissions permissions)
        {
            presentedPermissions = permissions;
            hasPresentedPermissions = true;
            SetLobbyInteractable(!permissions.IsInputLocked && !isCountdownRunning);
            RefreshLobbyRoom();
        }

        public void PresentLoadout(
            IReadOnlyList<WeaponSlotState> weapons,
            IReadOnlyList<TrapSlotState> traps)
        {
            presentedWeapons = Copy(weapons);
            presentedTraps = Copy(traps);
            if (presentedTraps.Length == 0)
            {
                selectedTrapIndex = 0;
            }
            else
            {
                selectedTrapIndex = Mathf.Clamp(selectedTrapIndex, 0, presentedTraps.Length - 1);
            }

            RefreshLoadout();

            static T[] Copy<T>(IReadOnlyList<T> source)
            {
                int count = source?.Count ?? 0;
                T[] values = new T[count];
                for (int index = 0; index < count; index++) values[index] = source[index];
                return values;
            }
        }

        public void PresentFinalRole(FinalRole role, bool wasRandomlyAssigned)
        {
            presentedFinalRole = role;
            wasFinalRoleRandomlyAssigned = wasRandomlyAssigned;
            RefreshFinalRole();
        }

        public void PresentRequestRejected(LobbyRequestRejection rejection)
        {
            (string korean, string english) = GetRequestRejectedMessage(rejection);
            ShowToast(korean, english);
        }

        public void PresentLobbyExited(LobbyExitReason reason)
        {
            ShowScreen(ScreenId.MainMenu);
            (string korean, string english) = GetLobbyExitMessage(reason);
            ShowToast(korean, english);
        }

        public void PresentSessionAvailability(bool createAvailable, bool joinAvailable)
        {
            canCreateRoom = createAvailable;
            canRequestJoin = joinAvailable;
            RefreshSessionActions();
            RefreshJoinStatus();
        }

        public void PresentCreateRoomState(AsyncOperationState state, CreateRoomFailure failure)
        {
            createRoomState = state;
            RefreshSessionActions();

            if (state == AsyncOperationState.Loading)
            {
                ShowToast("방을 만드는 중입니다…", "Creating a room…");
            }
            else if (state == AsyncOperationState.Error)
            {
                (string korean, string english) = GetCreateRoomFailureMessage(failure);
                ShowToast(korean, english);
            }
        }

        public void PresentJoinRoomState(AsyncOperationState state)
        {
            joinRoomState = state;
            if (state == AsyncOperationState.Loading)
            {
                hasJoinRoomResult = false;
            }

            RefreshSessionActions();
            RefreshJoinStatus();
        }

        public void PresentJoinRoomCompleted(JoinRoomResult result)
        {
            presentedJoinRoomResult = result;
            hasJoinRoomResult = true;
            joinRoomState = result.IsSuccess ? AsyncOperationState.Success : AsyncOperationState.Error;
            if (!result.PreserveRoomCode)
            {
                view.JoinCodeInput.SetTextWithoutNotify(string.Empty);
            }

            RefreshSessionActions();
            RefreshJoinStatus();
        }

        public void PresentLobbyEntered()
        {
            createRoomState = AsyncOperationState.Idle;
            joinRoomState = AsyncOperationState.Idle;
            hasJoinRoomResult = false;
            ShowScreen(ScreenId.PartyLobby);
        }

        public void PresentCountdownTick(int remainingSeconds)
        {
            isCountdownRunning = true;
            view.CountdownOverlay.SetActive(true);
            view.RadialWheel.SetActive(false);
            view.LobbyInteractiveHud.SetActive(false);
            SetLobbyInteractable(false);
            RefreshInputFocus();
            view.CountdownNumber.text = Mathf.Max(0, remainingSeconds).ToString();
            RefreshFinalRole();
        }

        public void PresentCountdownAborted(CountdownAbortReason reason)
        {
            isCountdownRunning = false;
            view.CountdownOverlay.SetActive(false);

            // 전환 오버레이도 내린다 (S15P21E101-459 후속).
            //
            // 카운트다운이 끝까지 가면 PresentGameSceneTransitionRequested 가 이 오버레이를 켠다.
            // 그 뒤 Host 의 경기 씬 전환이 실패하면 Network 가 카운트다운 중단을 보내 로비를
            // 대기로 되돌리는데, 여기서 안 내리면 로비는 대기인데 화면에는 「본게임으로 이동 중…」이
            // 남는다. 이 오버레이를 끄는 자리가 ShowScreen 하나뿐이라 그 경로로는 닿지 않는다.
            //
            // ★ RefreshInputFocus 보다 앞이어야 한다. 포커스 판정이 이 오버레이의 activeSelf 를
            // 보므로, 뒤에 끄면 조작 복귀가 한 프레임 늦는다.
            view.TransitionOverlay.SetActive(false);

            view.LobbyInteractiveHud.SetActive(true);
            SetLobbyInteractable(true);
            RefreshInputFocus();
            (string koreanReason, string englishReason) = GetCountdownAbortMessage(reason);
            ShowToast(koreanReason, englishReason);
        }

        public void PresentGameSceneTransitionRequested()
        {
            isCountdownRunning = true;
            view.CountdownOverlay.SetActive(false);
            view.TransitionOverlay.SetActive(true);
            view.LobbyInteractiveHud.SetActive(false);
            SetRadialVisible(false);
            view.TransitionLabel.text = Localize("본게임으로 이동 중…", "Moving to the match…");
        }

        public void PresentNetworkMessage(string korean, string english)
        {
            ShowToast(korean, english);
        }

        private void ShowScreen(ScreenId screen)
        {
            StopAllCoroutines();
            _pendingSessionFocus = null;
            isCountdownRunning = false;
            currentScreen = screen;
            _lobbyUiMode = false;
            // 설정은 메인메뉴에서만 열린다 — 화면이 바뀌면 소스가 닫힘을 알린다.
            _settingsSource?.Refresh();

            view.MainMenuScreen.SetActive(screen == ScreenId.MainMenu);
            view.JoinRoomScreen.SetActive(screen == ScreenId.JoinRoom);
            view.PartyLobbyScreen.SetActive(screen == ScreenId.PartyLobby);
            view.LobbyInteractiveHud.SetActive(screen == ScreenId.PartyLobby);
            view.CountdownOverlay.SetActive(false);
            view.TransitionOverlay.SetActive(false);
            view.ExitModal.SetActive(false);
            view.RadialWheel.SetActive(false);
            view.Toast.SetActive(false);
            var menuGroup = view.MainMenuScreen.GetComponent<CanvasGroup>();
            if (menuGroup != null) menuGroup.interactable = true;

            if (screen == ScreenId.MainMenu)
            {
                EventSystem.current?.SetSelectedGameObject(view.CreateRoomButton.gameObject);
            }
            else if (screen == ScreenId.JoinRoom)
            {
                view.JoinCodeInput.Select();
                view.JoinCodeInput.ActivateInputField();
            }
            else
            {
                if (localPreviewEnabled)
                {
                    ResetLobbyPreview();
                }
                else
                {
                    RefreshLobbyRoom();
                    RefreshPlayers();
                    RefreshLobbyActions();
                }

                EventSystem.current?.SetSelectedGameObject(view.RoleButton.gameObject);
            }
            RefreshInputFocus();
        }

        private void SetLanguage(bool korean)
        {
            isKorean = korean;
            UiLanguage.SetKorean(korean);
            view.SetLanguage(korean);
            view.LanguageLabel.text = korean ? "언어  한국어  ▼" : "Language  English  ▼";
            RefreshSelectedTrap();
            RefreshLoadout();
            RefreshSessionActions();
            RefreshJoinStatus();
            RefreshLobbyRoom();
            RefreshPlayers();
            RefreshLobbyActions();
            RefreshFinalRole();
        }

        private void HandleLanguageChanged(bool korean)
        {
            if (view != null && isKorean != korean) SetLanguage(korean);
        }

        private void OnRoomCodeChanged(string value)
        {
            string normalized = value.ToUpperInvariant();
            if (normalized != value)
            {
                view.JoinCodeInput.SetTextWithoutNotify(normalized);
            }

            if (joinRoomState != AsyncOperationState.Loading)
            {
                joinRoomState = AsyncOperationState.Idle;
                hasJoinRoomResult = false;
            }

            RefreshJoinStatus();
        }

        private void RefreshJoinStatus()
        {
            if (view == null)
            {
                return;
            }

            bool hasCode = !string.IsNullOrWhiteSpace(view.JoinCodeInput.text);
            bool loading = joinRoomState == AsyncOperationState.Loading;
            bool retryAllowed = !hasJoinRoomResult ||
                                (!presentedJoinRoomResult.IsSuccess && presentedJoinRoomResult.CanRetry);
            view.JoinCodeInput.interactable = !loading;
            view.PasteButton.interactable = !loading;
            view.JoinSubmitButton.interactable = canRequestJoin && hasCode && !loading && retryAllowed;

            if (loading)
            {
                view.JoinStatusTitle.text = Localize("방을 확인하는 중입니다…", "Checking the room…");
                view.JoinStatusBody.text = Localize("잠시만 기다려 주세요.", "Please wait a moment.");
                return;
            }

            if (hasJoinRoomResult && !presentedJoinRoomResult.IsSuccess)
            {
                (string korean, string english) = GetJoinRoomFailureMessage(presentedJoinRoomResult);
                view.JoinStatusTitle.text = Localize("방에 참가하지 못했습니다.", "Could not join the room.");
                view.JoinStatusBody.text = Localize(korean, english);
                return;
            }

            if (hasJoinRoomResult && presentedJoinRoomResult.IsSuccess)
            {
                view.JoinStatusTitle.text = Localize("방 참가가 확인되었습니다.", "Room join confirmed.");
                view.JoinStatusBody.text = Localize("파티 로비를 불러오는 중입니다…", "Loading the party lobby…");
                return;
            }

            if (!canRequestJoin)
            {
                view.JoinStatusTitle.text = Localize("네트워크를 준비하는 중입니다.", "Network is getting ready.");
                view.JoinStatusBody.text = Localize("연결이 준비되면 참가할 수 있습니다.", "You can join when the connection is ready.");
                return;
            }

            view.JoinStatusTitle.text = hasCode
                ? Localize("참가할 준비가 되었습니다.", "Ready to join.")
                : Localize("아직 방 코드가 없습니다.", "No room code yet.");
            view.JoinStatusBody.text = hasCode
                ? Localize("참가를 누르면 방을 확인합니다.", "Select Join to check the room.")
                : Localize("친구에게 받은 방 코드를 입력하세요.", "Enter the room code from your friend.");
        }

        private void PasteRoomCode()
        {
            view.JoinCodeInput.text = GUIUtility.systemCopyBuffer;
            view.JoinCodeInput.ActivateInputField();
        }

        private void HandleCreateRoomRequested()
        {
            CreateRoomRequested?.Invoke();
            if (localPreviewEnabled)
            {
                ShowScreen(ScreenId.PartyLobby);
            }
        }

        private void HandleJoinRoomRequested()
        {
            if (!view.JoinSubmitButton.interactable)
            {
                return;
            }

            JoinRoomRequested?.Invoke(view.JoinCodeInput.text);
            if (localPreviewEnabled)
            {
                BeginJoinPreview();
            }
        }

        private void HandlePreferredRoleRequested()
        {
            RolePreference requested = prefersHomeowner
                ? RolePreference.Thief
                : RolePreference.Homeowner;
            PreferredRoleRequested?.Invoke(requested);
            if (localPreviewEnabled)
            {
                TogglePreferredRole();
            }
        }

        private void HandleReadyStateRequested()
        {
            ReadyStateRequested?.Invoke(!isReady);
            if (localPreviewEnabled)
            {
                ToggleReady();
            }
        }

        private void HandleStartGameRequested()
        {
            StartGameRequested?.Invoke();
            if (localPreviewEnabled)
            {
                StartCoroutine(CountdownPreview());
            }
        }

        private void HandleLeaveLobbyRequested()
        {
            LeaveLobbyRequested?.Invoke();
            if (localPreviewEnabled)
            {
                ShowScreen(ScreenId.MainMenu);
            }
        }

        private void BeginJoinPreview()
        {
            if (!view.JoinSubmitButton.interactable)
            {
                return;
            }

            StartCoroutine(JoinPreview());
        }

        private IEnumerator JoinPreview()
        {
            view.JoinSubmitButton.interactable = false;
            view.JoinCodeInput.interactable = false;
            view.PasteButton.interactable = false;
            view.JoinStatusTitle.text = Localize("방을 확인하는 중입니다…", "Checking the room…");
            view.JoinStatusBody.text = Localize("잠시만 기다려 주세요.", "Please wait a moment.");
            yield return new WaitForSecondsRealtime(0.65f);
            view.JoinCodeInput.interactable = true;
            view.PasteButton.interactable = true;
            ShowScreen(ScreenId.PartyLobby);
        }

        private void ResetLobbyPreview()
        {
            isReady = false;
            prefersHomeowner = true;
            presentedFinalRole = FinalRole.Unassigned;
            wasFinalRoleRandomlyAssigned = false;
            hasPresentedRoom = false;
            hasPresentedPermissions = false;
            presentedPlayers = Array.Empty<LobbyPlayerInfo>();
            RefreshLobbyRoom();
            RefreshPlayers();
            RefreshLobbyActions();
        }

        private void TogglePreferredRole()
        {
            if (isReady)
            {
                ShowToast(
                    "준비를 해제한 뒤 역할을 바꿀 수 있습니다.",
                    "Unready before changing your role.");
                return;
            }

            prefersHomeowner = !prefersHomeowner;
            RefreshPlayers();
            RefreshLobbyActions();
        }

        private void ToggleReady()
        {
            isReady = !isReady;
            RefreshPlayers();
            RefreshLobbyActions();
        }

        private void RefreshLobbyActions()
        {
            if (view == null)
            {
                return;
            }

            string roleKo = prefersHomeowner ? "집주인" : "도둑";
            string roleEn = prefersHomeowner ? "Homeowner" : "Thief";
            view.CurrentRoleLabel.text = Localize($"현재 희망 역할\n{roleKo}", $"Preferred role\n{roleEn}");
            view.CurrentRoleIcon.texture = LobbyUiResources.LoadRoleIcon(prefersHomeowner);
            view.RoleButtonLabel.text = Localize("역할 전환", "Switch");
            view.ReadyButtonLabel.text = isReady ? Localize("준비 해제", "Unready") : Localize("준비", "Ready");

            bool inputLocked = isCountdownRunning ||
                               (hasPresentedPermissions && presentedPermissions.IsInputLocked);
            if (inputLocked)
            {
                view.RoleButton.interactable = false;
                view.ReadyButton.interactable = false;
                view.StartButton.interactable = false;
                return;
            }

            if (!localPreviewEnabled && !hasPresentedPermissions)
            {
                view.RoleButton.interactable = false;
                view.ReadyButton.interactable = false;
                view.StartButton.interactable = false;
                view.StartHelper.text = Localize(
                    "로비 권한 정보를 불러오는 중입니다…",
                    "Loading lobby permissions…");
                return;
            }

            if (!localPreviewEnabled && hasPresentedPermissions)
            {
                view.RoleButton.interactable = presentedPermissions.CanChangePreferredRole;
                view.ReadyButton.interactable = isReady
                    ? presentedPermissions.CanUnsetReady
                    : presentedPermissions.CanSetReady;
                view.StartButton.interactable = presentedPermissions.CanStartGame;
                (string korean, string english) = GetStartBlockedMessage(presentedPermissions);
                view.StartHelper.text = Localize(korean, english);
                return;
            }

            view.RoleButton.interactable = !isReady;
            view.ReadyButton.interactable = true;
            view.StartButton.interactable = isReady;
            view.StartHelper.text = isReady
                ? Localize("모두 준비되었습니다. 경기를 시작할 수 있습니다.", "Everyone is ready. You can start the match.")
                : Localize("모든 플레이어가 준비해야 시작할 수 있습니다.", "All players must be ready before starting.");
        }

        private void RefreshSessionActions()
        {
            if (view == null)
            {
                return;
            }

            bool createEnabled = canCreateRoom && createRoomState != AsyncOperationState.Loading;
            bool joinEnabled = canRequestJoin && joinRoomState != AsyncOperationState.Loading;
            var selected = EventSystem.current?.currentSelectedGameObject;

            // uGUI는 선택 중인 버튼을 비활성화하면 선택을 해제한다.
            // 우리가 비활성화하는 선택만 기억해, 세션 준비 후 되살린다.
            if (selected == view.CreateRoomButton.gameObject && !createEnabled)
                _pendingSessionFocus = view.CreateRoomButton;
            else if (selected == view.JoinRoomButton.gameObject && !joinEnabled)
                _pendingSessionFocus = view.JoinRoomButton;
            else if (selected != null)
                _pendingSessionFocus = null;

            view.CreateRoomButton.interactable = createEnabled;
            view.JoinRoomButton.interactable = joinEnabled;
            RestorePendingSessionFocus();
        }

        private void RestorePendingSessionFocus()
        {
            if (_pendingSessionFocus == null || EventSystem.current == null ||
                EventSystem.current.currentSelectedGameObject != null) return;

            // 입력창/팝업/전환 화면으로 옮긴 뒤 도착한 네트워크 알림이 포커스를 빼앗지 않는다.
            if (currentScreen != ScreenId.MainMenu || !view.MainMenuScreen.activeInHierarchy ||
                view.ExitModal.activeSelf || view.TransitionOverlay.activeSelf ||
                view.CountdownOverlay.activeSelf || view.RadialWheel.activeSelf) return;
            if (!_pendingSessionFocus.IsActive() || !_pendingSessionFocus.IsInteractable()) return;

            EventSystem.current.SetSelectedGameObject(_pendingSessionFocus.gameObject);
            _pendingSessionFocus = null;
        }

        private void RefreshLobbyRoom()
        {
            if (view == null)
            {
                return;
            }

            if (!hasPresentedRoom)
            {
                if (!localPreviewEnabled)
                {
                    view.LobbyRoomCode.text = "-----";
                    view.LobbyRoomName.text = Localize("방 정보 확인 중", "Loading room");
                    view.LobbyPlayerCount.text = "- / -";
                    view.LobbyHostName.text = Localize("방장  ·  확인 중", "Room Host  ·  Checking");
                    view.LobbyNoticeLabel.text = Localize(
                        "Network에서 로비 정보를 기다리고 있습니다.",
                        "Waiting for lobby data from Network.");
                    return;
                }

                view.LobbyRoomCode.text = "A7K9Q";
                view.LobbyRoomName.text = Localize("앞마당 연습방", "Front Yard Practice");
                view.LobbyPlayerCount.text = "5 / 5";
                view.LobbyHostName.text = Localize("방장  ·  Player1", "Room Host  ·  Player1");
                view.LobbyNoticeLabel.text = Localize(
                    "준비를 마치고 친구들과 자유롭게 연습하세요.",
                    "Ready up and practice freely with your friends.");
                return;
            }

            view.LobbyRoomCode.text = string.IsNullOrWhiteSpace(presentedRoom.RoomCode)
                ? "-----"
                : presentedRoom.RoomCode;
            view.LobbyRoomName.text = string.IsNullOrWhiteSpace(presentedRoom.RoomName)
                ? Localize("이름 없는 방", "Unnamed Room")
                : presentedRoom.RoomName;
            view.LobbyPlayerCount.text = $"{presentedRoom.CurrentPlayerCount} / {presentedRoom.MaxPlayerCount}";

            string hostName = FindHostDisplayName();
            view.LobbyHostName.text = Localize($"방장  ·  {hostName}", $"Room Host  ·  {hostName}");

            if (presentedRoom.HasDuplicatedHomeownerPreference)
            {
                view.LobbyNoticeLabel.text = Localize(
                    "집주인 희망자가 여러 명입니다. 최종 역할은 무작위로 정해질 수 있습니다.",
                    "Multiple players prefer Homeowner. Final roles may be randomized.");
            }
            else if (presentedRoom.Phase == LobbyPhase.Countdown)
            {
                view.LobbyNoticeLabel.text = Localize(
                    "최종 역할을 확인하세요. 경기가 곧 시작됩니다.",
                    "Check your final role. The match is about to begin.");
            }
            else if (presentedRoom.Phase == LobbyPhase.TransitionToGame)
            {
                view.LobbyNoticeLabel.text = Localize(
                    "모든 플레이어가 본게임으로 이동하고 있습니다.",
                    "All players are moving to the match.");
            }
            else if (presentedRoom.AllPlayersReady)
            {
                if (hasPresentedPermissions && presentedPermissions.StartBlockedReason == StartBlockedReason.NotEnoughPlayers)
                {
                    (string korean, string english) = GetStartBlockedMessage(presentedPermissions);
                    view.LobbyNoticeLabel.text = Localize(korean, english);
                }
                else view.LobbyNoticeLabel.text = Localize(
                    "모두 준비되었습니다. 방장의 시작을 기다립니다.",
                    "Everyone is ready. Waiting for the host.");
            }
            else
            {
                view.LobbyNoticeLabel.text = Localize(
                    "희망 역할을 고르고 준비를 완료하세요.",
                    "Choose a preferred role and ready up.");
            }
        }

        private void RefreshPlayers()
        {
            if (view == null)
            {
                return;
            }

            if (localPreviewEnabled && presentedPlayers.Length == 0)
            {
                RefreshPreviewPlayers();
                return;
            }

            IReadOnlyList<LobbyPlayerStatusView> slots = view.PlayerStatuses;
            for (int index = 0; index < slots.Count; index++)
            {
                if (index >= presentedPlayers.Length)
                {
                    slots[index].Root.SetActive(false);
                    continue;
                }

                LobbyPlayerInfo player = presentedPlayers[index];
                slots[index].Root.SetActive(true);
                slots[index].NameLabel.text = player.IsSelf
                    ? Localize($"{player.DisplayName} (나)", $"{player.DisplayName} (You)")
                    : player.DisplayName;
                slots[index].StatusLabel.text = BuildPlayerStatus(player);
                slots[index].RoleAccent.color = GetRoleColor(player);
                slots[index].RoleIcon.texture = LobbyUiResources.LoadRoleIcon(
                    player.FinalRole != FinalRole.Unassigned ? player.FinalRole == FinalRole.Homeowner :
                    player.PreferredRole == RolePreference.Homeowner, true);
                slots[index].ReadyIcon.texture = LobbyUiResources.LoadUiIcon(player.Ready == ReadyState.Ready ? "ready-on" : "ready-off");
            }
        }

        private void RefreshPreviewPlayers()
        {
            IReadOnlyList<LobbyPlayerStatusView> slots = view.PlayerStatuses;
            string[] names = { "Player1", Localize("나", "You"), "Player3", "Player4", "Player5" };
            string homeownerStatus = Localize("집주인 희망\n방장  ·  준비", "Homeowner\nHost  ·  Ready");
            string selfRoleKo = prefersHomeowner ? "집주인" : "도둑";
            string selfRoleEn = prefersHomeowner ? "Homeowner" : "Thief";
            string selfStatus = isReady
                ? Localize($"{selfRoleKo} 희망\n준비", $"{selfRoleEn}\nReady")
                : Localize($"{selfRoleKo} 희망\n대기", $"{selfRoleEn}\nWaiting");
            string thiefStatus = Localize("도둑 희망\n준비", "Thief\nReady");

            for (int index = 0; index < slots.Count; index++)
            {
                var marker = (RectTransform)slots[index].Root.transform;
                marker.pivot = new Vector2(0.5f, 0.5f);
                marker.anchoredPosition = slots[index].PreviewPosition;
                slots[index].Root.SetActive(true);
                slots[index].NameLabel.text = names[index];
                slots[index].RoleIcon.texture = LobbyUiResources.LoadRoleIcon(index == 0 || index == 1 && prefersHomeowner, true);
                slots[index].ReadyIcon.texture = LobbyUiResources.LoadUiIcon(index == 1 && !isReady ? "ready-off" : "ready-on");
                slots[index].StatusLabel.text = index switch
                {
                    0 => homeownerStatus,
                    1 => selfStatus,
                    _ => thiefStatus
                };
                slots[index].RoleAccent.color = index switch
                {
                    0 => LobbyUiTokens.HomeownerAmber,
                    1 => prefersHomeowner ? LobbyUiTokens.HomeownerAmber : LobbyUiTokens.ThiefTeal,
                    _ => LobbyUiTokens.ThiefTeal
                };
            }
        }

        private string BuildPlayerStatus(LobbyPlayerInfo player)
        {
            string hostKo = player.IsHost ? "방장  ·  " : string.Empty;
            string hostEn = player.IsHost ? "Host  ·  " : string.Empty;
            bool hasFinalRole = player.FinalRole != FinalRole.Unassigned;
            string roleKo = hasFinalRole
                ? GetFinalRoleName(player.FinalRole, true)
                : GetPreferredRoleName(player.PreferredRole, true) + " 희망";
            string roleEn = hasFinalRole
                ? GetFinalRoleName(player.FinalRole, false)
                : "Pref: " + GetPreferredRoleName(player.PreferredRole, false);
            string randomKo = hasFinalRole && player.WasRandomlyAssigned ? "무작위  ·  " : string.Empty;
            string randomEn = hasFinalRole && player.WasRandomlyAssigned ? "Random  ·  " : string.Empty;
            string readyKo = player.Ready == ReadyState.Ready ? "준비" : "대기";
            string readyEn = player.Ready == ReadyState.Ready ? "Ready" : "Waiting";
            return Localize(
                $"{roleKo}\n{hostKo}{randomKo}{readyKo}",
                $"{roleEn}\n{hostEn}{randomEn}{readyEn}");
        }

        private Color GetRoleColor(LobbyPlayerInfo player)
        {
            bool homeowner = player.FinalRole != FinalRole.Unassigned
                ? player.FinalRole == FinalRole.Homeowner
                : player.PreferredRole == RolePreference.Homeowner;
            return homeowner ? LobbyUiTokens.HomeownerAmber : LobbyUiTokens.ThiefTeal;
        }

        private string FindHostDisplayName()
        {
            foreach (LobbyPlayerInfo player in presentedPlayers)
            {
                if (player.IsHost)
                {
                    return player.DisplayName;
                }
            }

            return Localize("확인 중", "Checking");
        }

        private void RefreshFinalRole()
        {
            if (view == null)
            {
                return;
            }

            if (presentedFinalRole == FinalRole.Unassigned)
            {
                view.CountdownRole.text = Localize("확인 중", "Checking");
                view.CountdownRolePanel.color = LobbyUiTokens.ThiefTeal;
                view.CountdownRoleIcon.texture = LobbyUiResources.LoadRoleIcon(false);
                view.CountdownAssignmentHint.text = Localize("최종 역할을 확인하고 있습니다.", "Checking your final role.");
                view.CountdownObjective.text = Localize(
                    "최종 역할과 목표를 확인하세요",
                    "Check your final role and objective");
                return;
            }

            string roleKo = GetFinalRoleName(presentedFinalRole, true);
            string roleEn = GetFinalRoleName(presentedFinalRole, false);
            view.CountdownRole.text = Localize(roleKo, roleEn);
            view.CountdownRolePanel.color = presentedFinalRole == FinalRole.Homeowner
                ? LobbyUiTokens.HomeownerAmber
                : LobbyUiTokens.ThiefTeal;
            view.CountdownRoleIcon.texture = LobbyUiResources.LoadRoleIcon(presentedFinalRole == FinalRole.Homeowner);
            view.CountdownAssignmentHint.text = wasFinalRoleRandomlyAssigned
                ? Localize("최종 역할이 무작위로\n배정되었습니다.", "Your final role was\nassigned randomly.")
                : Localize("희망한 역할로\n배정되었습니다.", "Your preferred role\nwas assigned.");
            view.CountdownObjective.text = presentedFinalRole == FinalRole.Homeowner
                ? Localize("도둑을 막고 돈보따리를 지키세요", "Stop the thieves and protect the money bag")
                : Localize("돈보따리를 가지고 탈출하세요", "Escape with the money bag");
        }

        private IEnumerator CountdownPreview()
        {
            if (!view.StartButton.interactable)
            {
                yield break;
            }

            isCountdownRunning = true;
            presentedFinalRole = prefersHomeowner ? FinalRole.Homeowner : FinalRole.Thief;
            wasFinalRoleRandomlyAssigned = false;
            view.CountdownOverlay.SetActive(true);
            view.RadialWheel.SetActive(false);
            view.LobbyInteractiveHud.SetActive(false);
            SetLobbyInteractable(false);
            RefreshInputFocus();

            for (int remaining = 5; remaining >= 1; remaining--)
            {
                view.CountdownNumber.text = remaining.ToString();
                RefreshFinalRole();
                yield return new WaitForSecondsRealtime(1f);
            }

            view.CountdownOverlay.SetActive(false);
            view.TransitionOverlay.SetActive(true);
            view.TransitionLabel.text = Localize("본게임으로 이동 중…", "Moving to the match…");
            yield return new WaitForSecondsRealtime(1.2f);
            view.TransitionLabel.text = Localize(
                "Network의 씬 전환 신호를 기다립니다.",
                "Waiting for the Network scene transition signal.");
        }

        private void SetLobbyInteractable(bool value)
        {
            view.CopyCodeButton.interactable = value;
            view.LobbySettingsButton.interactable = value;
            view.LobbyLeaveButton.interactable = value;
            if (value)
            {
                RefreshLobbyActions();
                return;
            }

            view.RoleButton.interactable = false;
            view.ReadyButton.interactable = false;
            view.StartButton.interactable = false;
        }

        private void CopyRoomCode()
        {
            GUIUtility.systemCopyBuffer = view.LobbyRoomCode.text;
            ShowToast("방 코드를 복사했습니다.", "Room code copied.");
        }

        private WeaponSlotState[] DisplayedWeapons =>
            localPreviewEnabled && presentedWeapons.Length == 0 ? PreviewWeapons : presentedWeapons;

        private TrapSlotState[] DisplayedTraps =>
            localPreviewEnabled && presentedTraps.Length == 0 ? PreviewTraps : presentedTraps;

        private void RefreshLoadout()
        {
            if (view == null) return;

            WeaponSlotState[] weapons = DisplayedWeapons;
            view.WeaponHud.Root.SetActive(weapons.Length > 0);
            if (weapons.Length > 0)
            {
                WeaponSlotState weapon = weapons[0];
                view.WeaponHud.NameLabel.text = GetWeaponName(weapon.WeaponId);
                view.WeaponHud.CountLabel.text = $"{weapon.CurrentAmmo} / {weapon.MaxAmmo}";
                view.WeaponHud.AvailabilityLabel.text = weapon.CanUse
                    ? Localize("사용 가능", "Available")
                    : Localize("사용 불가", "Unavailable");
                view.WeaponHud.AvailabilityLabel.color = weapon.CanUse
                    ? LobbyUiTokens.Success
                    : LobbyUiTokens.DisabledSurface;
                SetIcon(view.WeaponHud.Icon, view.WeaponHud.FallbackIcon,
                    LobbyUiResources.LoadWeaponIcon(weapon.WeaponId));
                LobbyUiViewFactory.RefreshLoadoutLayout(view.WeaponHud);
            }

            TrapSlotState[] traps = DisplayedTraps;
            view.SelectedTrapHud.KeyHint.SetActive(traps.Length > 1);
            view.TrapHintRoot.SetActive(traps.Length > 0);
            // 선택지가 사라지면 화면뿐 아니라 이 휠이 취득한 입력 포커스도 정리한다.
            if (traps.Length < 2) SetRadialVisible(false);
            if (traps.Length == 0)
            {
                LobbyUiViewFactory.ConfigureRadialSlots(view, 0, -1);
                return;
            }

            selectedTrapIndex = Mathf.Clamp(selectedTrapIndex, 0, traps.Length - 1);
            int visibleCount = traps.Length;
            LobbyUiViewFactory.EnsureRadialSlotCapacity(view, visibleCount);
            if (radialHoverIndex >= visibleCount) radialHoverIndex = -1;
            for (int index = 0; index < visibleCount; index++)
            {
                TrapSlotState trap = traps[index];
                LobbyRadialSlotView slot = view.RadialSlots[index];
                slot.NameLabel.text = GetTrapName(trap.TrapId);
                slot.CountLabel.text = $"{trap.RemainingCount} / {trap.MaxCount}";
                SetIcon(slot.Icon, slot.FallbackIcon, LobbyUiResources.LoadTrapIcon(trap.TrapId));
            }

            LobbyUiViewFactory.ConfigureRadialSlots(view, visibleCount,
                view.RadialWheel.activeSelf ? radialHoverIndex : selectedTrapIndex, selectedTrapIndex);
            RefreshSelectedTrap();
            if (view.RadialWheel.activeSelf) RefreshRadialHoverContent();
        }

        private string RefreshSelectedTrap()
        {
            TrapSlotState[] traps = DisplayedTraps;
            if (traps.Length == 0)
            {
                view.TrapHintRoot.SetActive(false);
                return Localize("함정 정보 없음", "No trap data");
            }

            selectedTrapIndex = Mathf.Clamp(selectedTrapIndex, 0, traps.Length - 1);
            TrapSlotState selected = traps[selectedTrapIndex];
            string trapName = GetTrapName(selected.TrapId);
            view.SelectedTrapHud.NameLabel.text = trapName;
            view.SelectedTrapHud.CountLabel.text = $"{selected.RemainingCount} / {selected.MaxCount}";
            view.SelectedTrapHud.AvailabilityLabel.text = selected.CanPlace
                ? Localize("설치 가능", "Available")
                : Localize("설치 불가", "Unavailable");
            view.SelectedTrapHud.AvailabilityLabel.color = selected.CanPlace
                ? LobbyUiTokens.Success
                : LobbyUiTokens.DisabledSurface;
            SetIcon(view.SelectedTrapHud.Icon, view.SelectedTrapHud.FallbackIcon,
                LobbyUiResources.LoadTrapIcon(selected.TrapId));
            LobbyUiViewFactory.RefreshLoadoutLayout(view.SelectedTrapHud);
            RefreshRadialCenter(selected);
            return trapName;
        }

        private void UpdateRadialHoverFromPointer()
        {
            TrapSlotState[] traps = DisplayedTraps;
            int count = traps.Length;
            if (count < 2) return;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                view.RadialWheelHitArea,
                Input.mousePosition,
                null,
                out Vector2 localPoint);

            int nextIndex = LobbyRadialLayout.HitTest(localPoint, count, selectedTrapIndex);

            if (nextIndex == radialHoverIndex) return;
            radialHoverIndex = nextIndex;
            LobbyUiViewFactory.ConfigureRadialSlots(view, count, radialHoverIndex, selectedTrapIndex);
            RefreshRadialHoverContent();
        }

        private void RefreshRadialHoverContent()
        {
            TrapSlotState[] traps = DisplayedTraps;
            if (radialHoverIndex >= 0)
            {
                RefreshRadialCenter(traps[radialHoverIndex]);
            }
            else
            {
                view.RadialCenterName.text = Localize("선택 취소", "Cancel");
                view.RadialCenterCount.text = string.Empty;
                view.RadialCenterAvailability.text = Localize("중앙에서 놓기", "Release in center");
            }
        }

        private void CommitRadialSelection()
        {
            if (radialHoverIndex < 0) return;

            TrapSlotState[] traps = DisplayedTraps;
            if (radialHoverIndex >= traps.Length) return;
            selectedTrapIndex = radialHoverIndex;
            string trap = RefreshSelectedTrap();
            ShowToast(Localize($"{trap} 선택!", $"{trap} selected!"),
                Localize($"{trap} 선택!", $"{trap} selected!"));
        }

        private void RefreshRadialCenter(TrapSlotState trap)
        {
            view.RadialCenterName.text = GetTrapName(trap.TrapId);
            view.RadialCenterCount.text = Localize(
                $"보유 {trap.RemainingCount} / {trap.MaxCount}",
                $"Owned {trap.RemainingCount} / {trap.MaxCount}");
            view.RadialCenterAvailability.text = trap.CanPlace
                ? Localize("설치 가능", "Available")
                : Localize("설치 불가", "Unavailable");
            view.RadialCenterAvailability.color = trap.CanPlace
                ? LobbyUiTokens.Success
                : LobbyUiTokens.DisabledSurface;
        }

        private string GetWeaponName(string weaponId)
        {
            return weaponId switch
            {
                "TranquilizerGun" => Localize("마취총", "Tranquilizer"),
                "TaserGun" => Localize("테이저건", "Taser"),
                _ => Localize("알 수 없는 무기", "Unknown weapon")
            };
        }

        private string GetTrapName(string trapId)
        {
            return trapId switch
            {
                "Lego" => Localize("레고 함정", "Lego"),
                "Banana" => Localize("바나나", "Banana"),
                "Slime" => Localize("슬라임", "Slime"),
                _ => Localize("알 수 없는 함정", "Unknown trap")
            };
        }

        private static void SetIcon(RawImage image, TMP_Text fallback, Texture2D texture)
        {
            image.texture = texture;
            image.gameObject.SetActive(texture != null);
            fallback.gameObject.SetActive(texture == null);
        }

        private static string GetPreferredRoleName(RolePreference role, bool korean)
        {
            return role == RolePreference.Homeowner
                ? korean ? "집주인" : "Homeowner"
                : korean ? "도둑" : "Thief";
        }

        private static string GetFinalRoleName(FinalRole role, bool korean)
        {
            return role switch
            {
                FinalRole.Homeowner => korean ? "집주인" : "Homeowner",
                FinalRole.Thief => korean ? "도둑" : "Thief",
                _ => korean ? "미정" : "Unassigned"
            };
        }

        private static (string Korean, string English) GetStartBlockedMessage(LobbyPermissions permissions)
        {
            if (permissions.CanStartGame)
            {
                return ("경기를 시작할 수 있습니다.", "You can start the match.");
            }

            return permissions.StartBlockedReason switch
            {
                // 숫자를 적지 않는다 (S15P21E101-459 후속). 시작 최소 인원이 5 에서 2 로 내려가면서
                // 「5명이 모여야」가 거짓이 됐다. 최소 인원의 주인은 Network 의 LobbyRules 라 여기 숫자를
                // 박으면 규칙이 바뀔 때마다 이 줄이 썩는다. 숫자를 보여 주려면 동기화 뒤
                // LobbyRules.MinPlayersToStart 를 읽어 만든다 — UX/UI/dev 에는 아직 그 상수가 없다.
                StartBlockedReason.NotEnoughPlayers =>
                    ("인원이 부족해 아직 경기를 시작할 수 없습니다.", "Not enough players to start the match yet."),
                StartBlockedReason.PlayersNotReady =>
                    ("모든 플레이어가 준비해야 시작할 수 있습니다.", "All players must be ready before starting."),
                StartBlockedReason.NotHost =>
                    ("방장만 경기를 시작할 수 있습니다.", "Only the host can start the match."),
                StartBlockedReason.PhaseNotAllowed =>
                    ("현재 로비 단계에서는 경기를 시작할 수 없습니다.", "The match cannot start during this lobby phase."),
                _ =>
                    ("아직 경기를 시작할 수 없습니다.", "The match cannot start yet.")
            };
        }

        private static (string Korean, string English) GetCreateRoomFailureMessage(CreateRoomFailure failure)
        {
            return failure switch
            {
                CreateRoomFailure.ServiceCapacityReached =>
                    ("현재 생성 가능한 방 수가 가득 찼습니다. 잠시 후 다시 시도해주세요.",
                        "Room capacity is currently full. Please try again shortly."),
                CreateRoomFailure.NetworkError =>
                    ("네트워크 문제로 방을 만들지 못했습니다.", "A network error prevented room creation."),
                _ =>
                    ("방을 만들지 못했습니다. 다시 시도해주세요.", "Could not create the room. Please try again.")
            };
        }

        /// <summary>
        /// 참가 실패 안내. <b>원인만 말하지 않고 다음에 무엇을 할지까지 한 문장 안에서 말한다</b>
        /// (승인 사양의 검토 기준: 「원인과 다음 행동을 한 문맥에서 설명하는가」).
        ///
        /// <para>
        /// <b><c>CanRetry</c> 로 문구를 바꾸지 않는다.</b> 전에는 <c>CanRetry</c> 면 「같은 코드로 다시
        /// 시도할 수 있습니다.」를 덧붙였는데, <c>RoomFull</c> 은 승인 Payload 가 <c>CanRetry=true</c> 이면서
        /// 문구는 「다른 방 코드를 입력해 주세요」다 — <b>꽉 찬 방에 같은 코드를 다시 넣으라고 권하게 됐다.</b>
        /// <c>CanRetry</c> 는 <c>참가</c> 버튼을 살릴지만 정하고, 무엇을 할지는 사유가 정한다.
        /// </para>
        /// </summary>
        private static (string Korean, string English) GetJoinRoomFailureMessage(JoinRoomResult result)
        {
            return result.Failure switch
            {
                JoinRoomFailure.InvalidCode =>
                    ("방 코드 형식이 올바르지 않습니다. 코드를 다시 확인해 주세요.",
                        "That room code is not valid. Please check the code and try again."),
                JoinRoomFailure.NotFound =>
                    ("방을 찾을 수 없습니다. 코드를 다시 확인해 주세요.",
                        "We could not find that room. Please check the code and try again."),
                JoinRoomFailure.RoomFull =>
                    ("방이 가득 찼습니다. 다른 방 코드를 입력해 주세요.",
                        "That room is full. Please enter a different room code."),
                JoinRoomFailure.MatchInProgress =>
                    ("이미 경기가 시작되었습니다. 다른 방 코드를 입력해 주세요.",
                        "That match has already started. Please enter a different room code."),
                JoinRoomFailure.NetworkError =>
                    ("연결에 실패했습니다. 네트워크 상태를 확인한 뒤 다시 시도해 주세요.",
                        "The connection failed. Check your network and try again."),
                JoinRoomFailure.ServiceCapacityReached =>
                    ("현재 접속 인원이 많습니다. 잠시 후 다시 시도해 주세요.",
                        "The service is busy right now. Please try again in a moment."),
                // 서버가 사유를 가르지 못한 경우. 원인을 단정하지 않고 다음 행동만 말한다.
                _ =>
                    ("방에 참가하지 못했습니다. 잠시 후 다시 시도해 주세요.",
                        "Could not join the room. Please try again in a moment.")
            };
        }

        private static (string Korean, string English) GetCountdownAbortMessage(CountdownAbortReason reason)
        {
            return reason switch
            {
                CountdownAbortReason.NotEnoughPlayers =>
                    ("플레이어가 나가서 카운트다운이 취소되었습니다.",
                        "The countdown was cancelled because a player left."),
                _ =>
                    ("경기 시작 카운트다운이 취소되었습니다.", "The match countdown was cancelled.")
            };
        }

        private static (string Korean, string English) GetLobbyExitMessage(LobbyExitReason reason)
        {
            return reason switch
            {
                LobbyExitReason.SelfLeft =>
                    ("파티 로비에서 나왔습니다.", "You left the party lobby."),
                LobbyExitReason.HostLeft =>
                    ("방장이 나가서 파티가 종료되었습니다.", "The party ended because the host left."),
                LobbyExitReason.NetworkError =>
                    ("네트워크 연결이 끊겨 파티 로비를 나왔습니다.",
                        "You left the party lobby because the connection was lost."),
                _ =>
                    ("파티 로비에서 나왔습니다.", "You left the party lobby.")
            };
        }

        private static (string Korean, string English) GetRequestRejectedMessage(LobbyRequestRejection rejection)
        {
            string kindKo = rejection.Kind switch
            {
                LobbyRequestKind.ChangePreferredRole => "희망 역할 변경",
                LobbyRequestKind.SetReady => "준비",
                LobbyRequestKind.UnsetReady => "준비 해제",
                LobbyRequestKind.StartGame => "경기 시작",
                LobbyRequestKind.LeaveLobby => "로비 나가기",
                _ => "요청"
            };
            string kindEn = rejection.Kind switch
            {
                LobbyRequestKind.ChangePreferredRole => "Preferred role change",
                LobbyRequestKind.SetReady => "Ready",
                LobbyRequestKind.UnsetReady => "Unready",
                LobbyRequestKind.StartGame => "Start match",
                LobbyRequestKind.LeaveLobby => "Leave lobby",
                _ => "Request"
            };
            string reasonKo = rejection.Reason switch
            {
                RequestRejectionReason.NotInLobby => "현재 로비에 참가한 상태가 아닙니다.",
                RequestRejectionReason.PhaseNotAllowed => "현재 로비 단계에서는 수행할 수 없습니다.",
                RequestRejectionReason.AlreadyReady => "이미 준비가 완료되었습니다.",
                RequestRejectionReason.NotReady => "아직 준비 상태가 아닙니다.",
                RequestRejectionReason.NotHost => "방장 권한이 필요합니다.",
                RequestRejectionReason.ConditionNotMet => "필요한 조건이 충족되지 않았습니다.",
                _ => "요청을 수행할 수 없습니다."
            };
            string reasonEn = rejection.Reason switch
            {
                RequestRejectionReason.NotInLobby => "You are not currently in the lobby.",
                RequestRejectionReason.PhaseNotAllowed => "This is unavailable during the current lobby phase.",
                RequestRejectionReason.AlreadyReady => "You are already ready.",
                RequestRejectionReason.NotReady => "You are not currently ready.",
                RequestRejectionReason.NotHost => "Host permission is required.",
                RequestRejectionReason.ConditionNotMet => "The required conditions are not met.",
                _ => "The request could not be completed."
            };
            return ($"{kindKo} 요청이 거절되었습니다. {reasonKo}", $"{kindEn} was rejected. {reasonEn}");
        }

        private void ShowToast(string korean, string english)
        {
            StopCoroutine(nameof(HideToastAfterDelay));
            view.ToastLabel.text = Localize(korean, english);
            view.Toast.SetActive(true);
            StartCoroutine(nameof(HideToastAfterDelay));
        }

        private IEnumerator HideToastAfterDelay()
        {
            yield return new WaitForSecondsRealtime(3f);
            view.Toast.SetActive(false);
        }

        private string Localize(string korean, string english) => isKorean ? korean : english;

        private static void QuitGame()
        {
            Application.Quit();
        }
    }
}
