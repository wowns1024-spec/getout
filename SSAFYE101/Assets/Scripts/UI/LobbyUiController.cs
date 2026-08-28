using System;
using System.Collections;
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
    public sealed class LobbyUiController : MonoBehaviour
    {
        [Header("Network Integration")]
        [SerializeField, Tooltip("Network 없이 화면 흐름을 검증할 때만 사용합니다. 실제 바인더 연결 시 해제합니다.")]
        private bool localPreviewEnabled = true;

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

        public bool LocalPreviewEnabled => localPreviewEnabled;

        public event Action CreateRoomRequested;
        public event Action<string> JoinRoomRequested;
        public event Action<RolePreference> PreferredRoleRequested;
        public event Action<bool> ReadyStateRequested;
        public event Action StartGameRequested;
        public event Action LeaveLobbyRequested;

        private void Awake()
        {
            view = LobbyUiViewFactory.Build(transform);
            WireActions();
            SetLanguage(true);
            ShowScreen(ScreenId.MainMenu);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                HandleBackInput();
                return;
            }

            if (currentScreen == ScreenId.JoinRoom &&
                (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) &&
                view.JoinSubmitButton.interactable)
            {
                HandleJoinRoomRequested();
                return;
            }

            if (currentScreen != ScreenId.PartyLobby || isCountdownRunning)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.G))
            {
                view.RadialWheel.SetActive(true);
            }

            if (Input.GetKeyUp(KeyCode.G) && view.RadialWheel.activeSelf)
            {
                SelectTrapFromPointer();
                view.RadialWheel.SetActive(false);
            }
        }

        private void HandleBackInput()
        {
            if (view.ExitModal.activeSelf)
            {
                view.ExitModal.SetActive(false);
                EventSystem.current?.SetSelectedGameObject(view.ExitButton.gameObject);
                return;
            }

            if (view.RadialWheel.activeSelf)
            {
                view.RadialWheel.SetActive(false);
                return;
            }

            if (currentScreen == ScreenId.JoinRoom)
            {
                ShowScreen(ScreenId.MainMenu);
                return;
            }

            if (currentScreen == ScreenId.MainMenu)
            {
                view.ExitModal.SetActive(true);
                EventSystem.current?.SetSelectedGameObject(view.ExitCancelButton.gameObject);
            }
        }

        private void WireActions()
        {
            view.CreateRoomButton.onClick.AddListener(HandleCreateRoomRequested);
            view.JoinRoomButton.onClick.AddListener(() => ShowScreen(ScreenId.JoinRoom));
            view.SettingsButton.onClick.AddListener(() => ShowToast(
                "설정 화면은 다음 구현 범위입니다.",
                "Settings are coming in the next implementation pass."));
            view.ExitButton.onClick.AddListener(() => view.ExitModal.SetActive(true));
            view.ExitCancelButton.onClick.AddListener(() => view.ExitModal.SetActive(false));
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

        public void SetLocalPreviewEnabled(bool enabled)
        {
            localPreviewEnabled = enabled;
        }

        public void PresentLobbyEntered()
        {
            ShowScreen(ScreenId.PartyLobby);
        }

        public void PresentCountdownTick(int remainingSeconds)
        {
            isCountdownRunning = true;
            view.CountdownOverlay.SetActive(true);
            view.RadialWheel.SetActive(false);
            SetLobbyInteractable(false);
            view.CountdownNumber.text = Mathf.Max(0, remainingSeconds).ToString();
            view.CountdownRole.text = Localize("최종 역할을 확인하세요.", "Check your final role.");
        }

        public void PresentCountdownAborted(string koreanReason, string englishReason)
        {
            isCountdownRunning = false;
            view.CountdownOverlay.SetActive(false);
            SetLobbyInteractable(true);
            ShowToast(koreanReason, englishReason);
        }

        public void PresentGameSceneTransitionRequested()
        {
            isCountdownRunning = true;
            view.CountdownOverlay.SetActive(false);
            view.TransitionOverlay.SetActive(true);
            view.TransitionLabel.text = Localize("본게임으로 이동 중…", "Moving to the match…");
        }

        public void PresentNetworkMessage(string korean, string english)
        {
            ShowToast(korean, english);
        }

        private void ShowScreen(ScreenId screen)
        {
            StopAllCoroutines();
            isCountdownRunning = false;
            currentScreen = screen;

            view.MainMenuScreen.SetActive(screen == ScreenId.MainMenu);
            view.JoinRoomScreen.SetActive(screen == ScreenId.JoinRoom);
            view.PartyLobbyScreen.SetActive(screen == ScreenId.PartyLobby);
            view.CountdownOverlay.SetActive(false);
            view.TransitionOverlay.SetActive(false);
            view.ExitModal.SetActive(false);
            view.RadialWheel.SetActive(false);
            view.Toast.SetActive(false);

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
                ResetLobbyPreview();
                EventSystem.current?.SetSelectedGameObject(view.RoleButton.gameObject);
            }
        }

        private void SetLanguage(bool korean)
        {
            isKorean = korean;
            view.SetLanguage(korean);
            view.LanguageLabel.text = korean ? "언어  한국어  ▾" : "Language  English  ▾";
            RefreshJoinStatus();
            RefreshLobbyActions();
        }

        private void OnRoomCodeChanged(string value)
        {
            string normalized = value.ToUpperInvariant();
            if (normalized != value)
            {
                view.JoinCodeInput.SetTextWithoutNotify(normalized);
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
            view.JoinSubmitButton.interactable = hasCode;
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
            view.LobbyRoomCode.text = "A7K9Q";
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
            RefreshLobbyActions();
        }

        private void ToggleReady()
        {
            isReady = !isReady;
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
            view.CurrentRoleLabel.text = Localize($"현재 희망 역할  ·  {roleKo}", $"Preferred role  ·  {roleEn}");
            view.RoleButtonLabel.text = Localize("희망 역할 전환", "Switch preferred role");
            view.ReadyButtonLabel.text = isReady ? Localize("준비 해제", "Unready") : Localize("준비", "Ready");
            view.StartButton.interactable = isReady;
            view.StartHelper.text = isReady
                ? Localize("모두 준비되었습니다. 경기를 시작할 수 있습니다.", "Everyone is ready. You can start the match.")
                : Localize("모든 플레이어가 준비해야 시작할 수 있습니다.", "All players must be ready before starting.");
            view.SelfStatusLabel.text = isReady
                ? Localize($"나  ·  {roleKo}  ·  ✓ 준비 완료", $"You  ·  {roleEn}  ·  ✓ Ready")
                : Localize($"나  ·  {roleKo}  ·  ○ 대기 중", $"You  ·  {roleEn}  ·  ○ Waiting");
            view.SelfStatusAccent.color = prefersHomeowner
                ? LobbyUiTokens.HomeownerAmber
                : LobbyUiTokens.ThiefTeal;
        }

        private IEnumerator CountdownPreview()
        {
            if (!view.StartButton.interactable)
            {
                yield break;
            }

            isCountdownRunning = true;
            view.CountdownOverlay.SetActive(true);
            view.RadialWheel.SetActive(false);
            SetLobbyInteractable(false);

            for (int remaining = 5; remaining >= 1; remaining--)
            {
                view.CountdownNumber.text = remaining.ToString();
                view.CountdownRole.text = Localize(
                    $"당신의 역할  ·  {(prefersHomeowner ? "집주인" : "도둑")}",
                    $"Your role  ·  {(prefersHomeowner ? "Homeowner" : "Thief")}");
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
            view.RoleButton.interactable = value;
            view.ReadyButton.interactable = value;
            view.StartButton.interactable = value && isReady;
            view.CopyCodeButton.interactable = value;
            view.LobbySettingsButton.interactable = value;
            view.LobbyLeaveButton.interactable = value;
        }

        private void CopyRoomCode()
        {
            GUIUtility.systemCopyBuffer = view.LobbyRoomCode.text;
            ShowToast("방 코드를 복사했습니다.", "Room code copied.");
        }

        private void SelectTrapFromPointer()
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                view.RadialWheel.transform as RectTransform,
                Input.mousePosition,
                null,
                out Vector2 localPoint);

            float angle = Mathf.Atan2(localPoint.y, localPoint.x) * Mathf.Rad2Deg;
            string trap = angle switch
            {
                >= -45f and < 45f => Localize("미끄럼 함정", "Slip trap"),
                >= 45f and < 135f => Localize("양동이 함정", "Bucket trap"),
                >= -135f and < -45f => Localize("스프링 함정", "Spring trap"),
                _ => Localize("소음 함정", "Noise trap")
            };

            view.SelectedTrapLabel.text = Localize($"선택된 함정  ·  {trap}", $"Selected trap  ·  {trap}");
            ShowToast(Localize($"{trap} 선택!", $"{trap} selected!"), Localize($"{trap} 선택!", $"{trap} selected!"));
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
