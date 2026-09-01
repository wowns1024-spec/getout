// 검증 전용 소스. 격리 Unity 프로젝트의 Assets/Editor에 복사해 실행한다.
using System;
using System.Reflection;
using GetOut.UI;
using GetOut.UI.Editor;
using GetOut.Network;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[InitializeOnLoad]
public static class TypeButtonsPlayCheck
{
    private const string Active = "UI103.Play.Active";
    private const string Finished = "UI103.Play.Finished";
    private static LobbyUiController _controller;
    private static object _view;
    private static int _stage;
    private static double _next;
    private static int _checks;
    static TypeButtonsPlayCheck() { if (SessionState.GetBool(Active, false)) EditorApplication.update += Tick; }
    public static void Begin()
    {
        SessionState.SetBool(Active, true);
        SessionState.SetInt(Finished, -1);
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }
    private static void Tick()
    {
        if (SessionState.GetInt(Finished, -1) >= 0 && !EditorApplication.isPlayingOrWillChangePlaymode)
        {
            int exit = SessionState.GetInt(Finished, 1);
            SessionState.SetBool(Active, false);
            EditorApplication.update -= Tick;
            EditorApplication.Exit(exit);
            return;
        }
        if (!Application.isPlaying || SessionState.GetInt(Finished, -1) >= 0 || EditorApplication.timeSinceStartup < _next) return;
        _next = EditorApplication.timeSinceStartup + 0.3;
        try
        {
            switch (_stage++)
            {
                case 0:
                    _controller = new GameObject("UI103Play").AddComponent<LobbyUiController>();
                    _view = typeof(LobbyUiController).GetField("view", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(_controller);
                    Require(_view != null, "Awake 생성");
                    EventSystem.current.GetComponent<BaseInputModule>().enabled = false;
                    break;
                case 1:
                    ExecuteEvents.Execute(B("SettingsButton").gameObject, Pointer(), ExecuteEvents.pointerEnterHandler);
                    break;
                case 2:
                    Require(Visible(B("CreateRoomButton"), "FocusRing"), "기존 키보드 Focus 유지");
                    Require(Visible(B("SettingsButton"), "Visual/HoverArrow"), "다른 항목 Hover 표시");
                    Require(!Visible(B("SettingsButton"), "FocusRing"), "Hover는 Focus가 아님");
                    EventSystem.current.SetSelectedGameObject(B("SettingsButton").gameObject);
                    break;
                case 3:
                    Require(Visible(B("SettingsButton"), "FocusRing") && Visible(B("SettingsButton"), "Visual/HoverArrow"), "동일 항목 Hover/Focus 공존");
                    ExecuteEvents.Execute(B("SettingsButton").gameObject, Pointer(), ExecuteEvents.pointerDownHandler);
                    break;
                case 4:
                    Require(!Visible(B("SettingsButton"), "Visual/HoverArrow"), "Pressed 화살표 숨김");
                    Require(Mathf.Abs(((RectTransform)B("SettingsButton").transform.Find("Visual")).anchoredPosition.y + 2) < .1f, "Pressed +2px 깊이");
                    ExecuteEvents.Execute(B("SettingsButton").gameObject, Pointer(), ExecuteEvents.pointerUpHandler);
                    B("SettingsButton").interactable = false;
                    break;
                case 5:
                    CheckDisabled(B("SettingsButton"));
                    B("SettingsButton").interactable = true;
                    var group = S("MainMenuScreen").AddComponent<CanvasGroup>();
                    group.interactable = false;
                    break;
                case 6:
                    CheckDisabled(B("SettingsButton"));
                    S("MainMenuScreen").GetComponent<CanvasGroup>().interactable = true;
                    B("ExitButton").onClick.Invoke();
                    break;
                case 7:
                    Require(EventSystem.current.currentSelectedGameObject == B("ExitCancelButton").gameObject, "마우스 종료 창도 안전 Focus");
                    Require(!B("CreateRoomButton").IsInteractable(), "Modal 배경 조작 잠금");
                    Require(B("ExitConfirmButton").transform.Find("Visual/HoverArrow") == null, "Danger 장난 화살표 없음");
                    Require(B("ExitConfirmButton").transform.Find("FocusRing/Top").GetComponent<Image>().color == LobbyUiTokens.InkNavy, "Danger Navy Focus");
                    Invoke("MoveTabFocus", true);
                    Require(EventSystem.current.currentSelectedGameObject == B("ExitConfirmButton").gameObject, "Modal 역 Tab 순환");
                    Invoke("MoveTabFocus", false);
                    Require(EventSystem.current.currentSelectedGameObject == B("ExitCancelButton").gameObject, "Modal 밖으로 Focus 이탈 금지");
                    ExecuteEvents.Execute(B("ExitCancelButton").gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
                    Require(!S("ExitModal").activeSelf && B("CreateRoomButton").IsInteractable(), "취소 후 복구");
                    Require(EventSystem.current.currentSelectedGameObject == B("ExitButton").gameObject, "호출 항목 Focus 복원");
                    B("JoinRoomButton").onClick.Invoke();
                    break;
                case 8:
                    Invoke("MoveTabFocus", false);
                    Require(EventSystem.current.currentSelectedGameObject == B("PasteButton").gameObject, "Input 다음 Paste");
                    Invoke("MoveTabFocus", false);
                    Require(EventSystem.current.currentSelectedGameObject == B("JoinBackButton").gameObject, "Disabled 참가 건너뛰기");
                    Get<TMP_InputField>("JoinCodeInput").text = "a7k9q";
                    Require(Get<TMP_InputField>("JoinCodeInput").text == "A7K9Q", "코드 정규화 유지");
                    CheckContractText();
                    break;
                case 9:
                    B("JoinBackButton").onClick.Invoke();
                    B("CreateRoomButton").onClick.Invoke();
                    _controller.SetLocalPreviewEnabled(false);
                    CheckPartyText();
                    break;
                case 10:
                    foreach (bool ko in new[] { true, false })
                    {
                        Invoke("SetLanguage", ko);
                        _controller.PresentFinalRole(FinalRole.Homeowner, true);
                        _controller.PresentCountdownTick(5);
                        Validate();
                        _controller.PresentCountdownAborted(CountdownAbortReason.NotEnoughPlayers);
                        Validate();
                    }
                    _controller.PresentGameSceneTransitionRequested();
                    Validate();
                    Debug.Log($"[UI-103-PLAY] PASS: {_checks}건, 실제 프레임 Hover/Focus/Pressed/Disabled/CanvasGroup, Modal/Tab, 한영 계약 오류·역할·카운트다운. 접속 통합 제외.");
                    SessionState.SetInt(Finished, 0);
                    EditorApplication.ExitPlaymode();
                    break;
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            SessionState.SetInt(Finished, 1);
            EditorApplication.ExitPlaymode();
        }
    }
    private static void CheckContractText()
    {
        foreach (bool ko in new[] { true, false })
        {
            Invoke("SetLanguage", ko);
            foreach (JoinRoomFailure failure in Enum.GetValues(typeof(JoinRoomFailure)))
            {
                Get<TMP_InputField>("JoinCodeInput").text = "A7K9Q";
                _controller.PresentJoinRoomCompleted(new JoinRoomResult(failure, true, true));
                Require(Get<TMP_InputField>("JoinCodeInput").text == "A7K9Q", "실패 후 코드 유지");
                Validate();
            }
            foreach (CreateRoomFailure failure in Enum.GetValues(typeof(CreateRoomFailure)))
            {
                _controller.PresentCreateRoomState(AsyncOperationState.Error, failure);
                Validate();
            }
            foreach (LobbyRequestKind kind in Enum.GetValues(typeof(LobbyRequestKind)))
            foreach (RequestRejectionReason reason in Enum.GetValues(typeof(RequestRejectionReason)))
            {
                _controller.PresentRequestRejected(new LobbyRequestRejection(kind, reason));
                Validate();
            }
        }
        _controller.PresentJoinRoomState(AsyncOperationState.Idle);
        _controller.PresentCreateRoomState(AsyncOperationState.Idle, CreateRoomFailure.None);
    }
    private static void CheckPartyText()
    {
        foreach (bool ko in new[] { true, false })
        {
            Invoke("SetLanguage", ko);
            _controller.PresentRoom(new LobbyRoomInfo("ABCDEFGHIJKL", "A very long room name " + new string('A', 100), default, 5, 5, LobbyPhase.Waiting, false, true));
            var players = new LobbyPlayerInfo[5];
            for (int i = 0; i < 5; i++) players[i] = new LobbyPlayerInfo(default, "<b>Player</b>" + new string('W', 80), i == 0, i == 1,
                RolePreference.Homeowner, ReadyState.Ready, FinalRole.Homeowner, true, i);
            _controller.PresentPlayers(players);
            foreach (StartBlockedReason reason in Enum.GetValues(typeof(StartBlockedReason)))
            {
                _controller.PresentPermissions(new LobbyPermissions(true, true, true, false, reason, true, true, true, false));
                Validate();
            }
        }
    }
    private static void CheckDisabled(Button button)
    {
        Require(!Visible(button, "FocusRing") && !Visible(button, "Visual/HoverArrow"), "Disabled 장식 없음");
        Require(button.targetGraphic.color == LobbyUiTokens.DisabledSurface, "Disabled Surface");
        Require(button.GetComponentInChildren<TMP_Text>().color == LobbyUiTokens.DisabledLabel, "Disabled Label 대비");
        Require(((RectTransform)button.transform.Find("Visual")).anchoredPosition.y == 0, "Disabled 이동 없음");
    }
    private static bool Visible(Button b, string path)
    {
        Transform item = b.transform.Find(path);
        return item != null && item.gameObject.activeSelf && item.GetComponent<CanvasGroup>().alpha > .99f;
    }
    private static void Validate() { LobbyUiTypographyValidator.ValidateVisible(_controller.gameObject); _checks++; }
    private static PointerEventData Pointer() => new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
    private static T Get<T>(string name) => (T)_view.GetType().GetProperty(name).GetValue(_view);
    private static Button B(string name) => Get<Button>(name);
    private static GameObject S(string name) => Get<GameObject>(name);
    private static void Invoke(string name, object value) => typeof(LobbyUiController).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(_controller, new[] { value });
    private static void Require(bool ok, string message) { _checks++; if (!ok) throw new Exception("[UI-103-PLAY] " + message); }
}
