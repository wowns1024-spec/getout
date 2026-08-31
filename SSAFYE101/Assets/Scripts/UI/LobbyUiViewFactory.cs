using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GetOut.UI
{
    internal sealed class LobbyPlayerStatusView
    {
        public GameObject Root { get; set; }
        public TMP_Text NameLabel { get; set; }
        public TMP_Text StatusLabel { get; set; }
        public Image RoleAccent { get; set; }
    }

    internal sealed class LobbyUiView
    {
        private readonly List<LocalizedLabel> localizedLabels = new();
        private readonly List<LobbyPlayerStatusView> playerStatuses = new();

        public GameObject MainMenuScreen { get; set; }
        public GameObject JoinRoomScreen { get; set; }
        public GameObject PartyLobbyScreen { get; set; }
        public GameObject ExitModal { get; set; }
        public GameObject CountdownOverlay { get; set; }
        public GameObject TransitionOverlay { get; set; }
        public GameObject RadialWheel { get; set; }
        public GameObject Toast { get; set; }

        public Button CreateRoomButton { get; set; }
        public Button JoinRoomButton { get; set; }
        public Button SettingsButton { get; set; }
        public Button ExitButton { get; set; }
        public Button LanguageButton { get; set; }
        public Button ExitCancelButton { get; set; }
        public Button ExitConfirmButton { get; set; }

        public TMP_Text LanguageLabel { get; set; }
        public TMP_InputField JoinCodeInput { get; set; }
        public Button PasteButton { get; set; }
        public Button JoinSubmitButton { get; set; }
        public Button JoinBackButton { get; set; }
        public TMP_Text JoinStatusTitle { get; set; }
        public TMP_Text JoinStatusBody { get; set; }

        public Button CopyCodeButton { get; set; }
        public Button LobbySettingsButton { get; set; }
        public Button LobbyLeaveButton { get; set; }
        public Button RoleButton { get; set; }
        public Button ReadyButton { get; set; }
        public Button StartButton { get; set; }
        public TMP_Text LobbyRoomName { get; set; }
        public TMP_Text LobbyHostName { get; set; }
        public TMP_Text LobbyPlayerCount { get; set; }
        public TMP_Text LobbyRoomCode { get; set; }
        public TMP_Text LobbyNoticeLabel { get; set; }
        public TMP_Text RoleButtonLabel { get; set; }
        public TMP_Text ReadyButtonLabel { get; set; }
        public TMP_Text CurrentRoleLabel { get; set; }
        public TMP_Text StartHelper { get; set; }
        public TMP_Text SelectedTrapLabel { get; set; }
        public IReadOnlyList<LobbyPlayerStatusView> PlayerStatuses => playerStatuses;

        public TMP_Text CountdownNumber { get; set; }
        public TMP_Text CountdownRole { get; set; }
        public TMP_Text TransitionLabel { get; set; }
        public TMP_Text ToastLabel { get; set; }

        public void AddLocalized(TMP_Text label, string korean, string english)
        {
            localizedLabels.Add(new LocalizedLabel(label, korean, english));
        }

        public void AddPlayerStatus(LobbyPlayerStatusView status)
        {
            playerStatuses.Add(status);
        }

        public void SetLanguage(bool korean)
        {
            foreach (LocalizedLabel binding in localizedLabels)
            {
                binding.Label.text = korean ? binding.Korean : binding.English;
            }
        }

        private readonly struct LocalizedLabel
        {
            public TMP_Text Label { get; }
            public string Korean { get; }
            public string English { get; }

            public LocalizedLabel(TMP_Text label, string korean, string english)
            {
                Label = label;
                Korean = korean;
                English = english;
            }
        }
    }

    internal static class LobbyUiViewFactory
    {
        private const float ReferenceWidth = 1920f;
        private const float ReferenceHeight = 1080f;

        private static TMP_FontAsset _font;
        private static Sprite _roundedSprite;

        public static LobbyUiView Build(Transform owner)
        {
            // TMP 컴포넌트의 Awake보다 먼저 리소스를 검사한다.
            if (!LobbyUiResources.TryLoad(out _font, out _roundedSprite))
            {
                return null;
            }

            LobbyUiView view = new LobbyUiView();
            Canvas canvas = CreateCanvas(owner);
            EnsureEventSystem(owner);

            RectTransform canvasRoot = canvas.transform as RectTransform;
            BuildBackdrop(canvasRoot);
            view.MainMenuScreen = BuildMainMenu(canvasRoot, view);
            view.JoinRoomScreen = BuildJoinRoom(canvasRoot, view);
            view.PartyLobbyScreen = BuildPartyLobby(canvasRoot, view);
            BuildOverlays(canvasRoot, view);

            return view;
        }

        private static Canvas CreateCanvas(Transform owner)
        {
            GameObject go = new GameObject("Canvas_Lobby", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(owner, false);
            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;

            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            Stretch(go.GetComponent<RectTransform>());
            return canvas;
        }

        private static void EnsureEventSystem(Transform owner)
        {
            if (EventSystem.current != null)
            {
                return;
            }

            GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            eventSystem.transform.SetParent(owner, false);
        }

        private static void BuildBackdrop(RectTransform parent)
        {
            RectTransform background = Panel(parent, "Background_SunsetHouse", FullRect(), LobbyUiTokens.SunsetSky);
            Panel(background, "SunsetGlow", new Rect(0, 0, 1920, 410), LobbyUiTokens.SunsetGlow);
            Panel(background, "DistantHill", new Rect(-80, 310, 2100, 300), LobbyUiTokens.DistantHill);
            Panel(background, "Yard", new Rect(0, 560, 1920, 520), LobbyUiTokens.EveningYard);

            RectTransform house = Panel(background, "House", new Rect(1020, 250, 650, 440), LobbyUiTokens.WarmIvory);
            RectTransform roof = Panel(background, "Roof", new Rect(965, 175, 760, 140), LobbyUiTokens.InkNavy);
            roof.localRotation = Quaternion.Euler(0, 0, -2.5f);
            Panel(house, "Door", new Rect(285, 235, 96, 205), LobbyUiTokens.InkNavy);
            Panel(house, "WindowLeft", new Rect(78, 100, 112, 92), LobbyUiTokens.PlayfulYellow);
            Panel(house, "WindowRight", new Rect(455, 100, 112, 92), LobbyUiTokens.PlayfulYellow);
            Panel(background, "Path", new Rect(1265, 690, 190, 390), LobbyUiTokens.WithAlpha(LobbyUiTokens.WarmIvory, 0.55f));

            RectTransform tape = Panel(background, "PlayfulTape", new Rect(1550, 170, 210, 48), LobbyUiTokens.PlayfulYellow);
            tape.localRotation = Quaternion.Euler(0, 0, 4f);
            Text(null, tape, "TapeNote", "오늘의 작전", "TODAY'S PLAN", new Rect(12, 8, 186, 32), 18, LobbyUiTokens.InkNavy, TextAlignmentOptions.Center, FontStyles.Bold);
        }

        private static GameObject BuildMainMenu(RectTransform parent, LobbyUiView view)
        {
            RectTransform screen = Panel(parent, "Screen_MainMenu", FullRect(), Color.clear, false);
            RectTransform veil = Panel(screen, "LeftVeil", new Rect(0, 0, 650, 1080), LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, 0.86f));

            TMP_Text logo = Text(view, veil, "Logo", "GETOUT", "GETOUT", new Rect(80, 72, 480, 92), 64, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left, FontStyles.Bold);
            FitLargeLabel(logo, 48, 64);
            Text(view, veil, "Tagline", "웃음은 계획대로 되지 않는다.", "The laughs never go according to plan.", new Rect(84, 160, 480, 36), 18, LobbyUiTokens.PlayfulYellow, TextAlignmentOptions.Left);
            Text(view, veil, "Prompt", "친구들과 한 판 벌여볼까요?", "Ready to make some trouble?", new Rect(84, 255, 470, 40), 22, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left, FontStyles.Bold);

            view.CreateRoomButton = Button(view, veil, "Button_CreateRoom", "방 만들기", "Create Room", new Rect(80, 320, 440, 64), ButtonKind.Menu, out _);
            view.JoinRoomButton = Button(view, veil, "Button_JoinRoom", "방 참가", "Join Room", new Rect(80, 400, 440, 64), ButtonKind.Menu, out _);
            view.SettingsButton = Button(view, veil, "Button_Settings", "설정", "Settings", new Rect(80, 480, 440, 64), ButtonKind.Menu, out _);
            view.ExitButton = Button(view, veil, "Button_Exit", "게임 종료", "Exit Game", new Rect(80, 560, 440, 64), ButtonKind.Secondary, out _);
            view.LanguageButton = Button(null, veil, "Button_Language", string.Empty, string.Empty, new Rect(80, 800, 440, 56), ButtonKind.Secondary, out TMP_Text languageLabel);
            view.LanguageLabel = languageLabel;

            Text(view, veil, "InputHint", "클릭 또는 방향키로 선택  ·  Enter 확인", "Click or use arrow keys  ·  Enter to confirm", new Rect(80, 982, 500, 32), 14, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left);
            return screen.gameObject;
        }

        private static GameObject BuildJoinRoom(RectTransform parent, LobbyUiView view)
        {
            RectTransform screen = Panel(parent, "Screen_JoinRoom", FullRect(), Color.clear, false);
            RectTransform panel = Panel(screen, "Panel_JoinRoom", new Rect(80, 150, 620, 760), LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, 0.92f));

            Text(view, panel, "Title", "방 참가", "Join Room", new Rect(32, 28, 556, 48), 32, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left, FontStyles.Bold);
            Text(view, panel, "Description", "친구에게 받은 방 코드를 입력하세요.", "Enter the room code from your friend.", new Rect(32, 80, 556, 32), 16, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left);
            Text(view, panel, "InputLabel", "방 코드", "Room code", new Rect(32, 134, 360, 28), 16, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left, FontStyles.Bold);

            view.JoinCodeInput = InputField(view, panel, "Input_RoomCode", new Rect(32, 170, 360, 56), "예: A7K9Q", "e.g. A7K9Q");
            view.PasteButton = Button(view, panel, "Button_Paste", "붙여넣기", "Paste", new Rect(408, 170, 180, 56), ButtonKind.Secondary, out _);

            RectTransform status = Panel(panel, "Status_Join", new Rect(32, 260, 556, 150), LobbyUiTokens.WithAlpha(Color.black, 0.3f));
            Image accent = Panel(status, "Accent", new Rect(0, 0, 6, 150), LobbyUiTokens.PlayfulYellow).GetComponent<Image>();
            accent.raycastTarget = false;
            view.JoinStatusTitle = Text(null, status, "StatusTitle", string.Empty, string.Empty, new Rect(24, 20, 500, 32), 18, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left, FontStyles.Bold);
            view.JoinStatusBody = Text(null, status, "StatusBody", string.Empty, string.Empty, new Rect(24, 62, 500, 56), 14, LobbyUiTokens.WarmIvory, TextAlignmentOptions.TopLeft);

            view.JoinSubmitButton = Button(view, panel, "Button_Join", "참가", "Join", new Rect(32, 442, 556, 64), ButtonKind.Primary, out _);
            view.JoinBackButton = Button(view, panel, "Button_Back", "시작 화면으로", "Back to Main Menu", new Rect(32, 522, 556, 64), ButtonKind.Secondary, out _);
            Text(view, panel, "Policy", "빈 입력에서는 참가할 수 없습니다.", "A room code is required.", new Rect(32, 610, 556, 28), 14, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left);
            Text(view, screen, "InputHint", "Tab 이동  ·  Enter 참가  ·  Esc 시작 화면", "Tab to move  ·  Enter to join  ·  Esc to return", new Rect(80, 982, 760, 32), 14, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left);
            return screen.gameObject;
        }

        private static GameObject BuildPartyLobby(RectTransform parent, LobbyUiView view)
        {
            RectTransform screen = Panel(parent, "Screen_PartyLobby", FullRect(), Color.clear, false);

            RectTransform roomInfo = Panel(screen, "Panel_RoomInfo", new Rect(32, 32, 340, 120), LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, 0.84f));
            TMP_Text gameName = Text(view, roomInfo, "GameName", "GETOUT", "GETOUT", new Rect(16, 10, 308, 34), 28, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left, FontStyles.Bold);
            FitLargeLabel(gameName, 20, 28);
            view.LobbyRoomName = Text(null, roomInfo, "RoomName", string.Empty, string.Empty, new Rect(16, 50, 218, 24), 14, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left);
            view.LobbyPlayerCount = Text(null, roomInfo, "PlayerCount", string.Empty, string.Empty, new Rect(236, 50, 88, 24), 14, LobbyUiTokens.PlayfulYellow, TextAlignmentOptions.Right, FontStyles.Bold);
            view.LobbyHostName = Text(null, roomInfo, "HostName", string.Empty, string.Empty, new Rect(16, 80, 308, 24), 14, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left);

            RectTransform objective = Panel(screen, "Bar_Objective", new Rect(555, 32, 810, 56), LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, 0.84f));
            view.LobbyNoticeLabel = Text(null, objective, "Objective", string.Empty, string.Empty, new Rect(24, 12, 762, 32), 16, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Center);

            RectTransform controls = Panel(screen, "Panel_RoomControls", new Rect(1368, 32, 520, 64), LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, 0.84f));
            Text(view, controls, "RoomCodePrefix", "방 코드", "Code", new Rect(12, 16, 68, 32), 14, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left);
            view.LobbyRoomCode = Text(null, controls, "RoomCode", "A7K9Q", "A7K9Q", new Rect(78, 16, 84, 32), 16, LobbyUiTokens.PlayfulYellow, TextAlignmentOptions.Left, FontStyles.Bold);
            view.CopyCodeButton = Button(view, controls, "Button_Copy", "복사", "Copy", new Rect(170, 8, 88, 48), ButtonKind.Accent, out _);
            view.LobbySettingsButton = Button(view, controls, "Button_Settings", "설정", "Settings", new Rect(266, 8, 96, 48), ButtonKind.Secondary, out _);
            view.LobbyLeaveButton = Button(view, controls, "Button_Leave", "나가기", "Leave", new Rect(370, 8, 138, 48), ButtonKind.Secondary, out _);

            BuildWorldStatusMarkers(screen, view);

            RectTransform actionBar = Panel(screen, "Bar_LobbyActions", new Rect(360, 908, 1200, 140), LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, 0.9f));
            view.CurrentRoleLabel = Text(null, actionBar, "CurrentRole", string.Empty, string.Empty, new Rect(24, 18, 310, 56), 18, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left, FontStyles.Bold);
            view.RoleButton = Button(null, actionBar, "Button_Role", string.Empty, string.Empty, new Rect(344, 16, 250, 56), ButtonKind.Secondary, out TMP_Text roleLabel);
            view.RoleButtonLabel = roleLabel;
            view.ReadyButton = Button(null, actionBar, "Button_Ready", string.Empty, string.Empty, new Rect(606, 16, 220, 56), ButtonKind.Accent, out TMP_Text readyLabel);
            view.ReadyButtonLabel = readyLabel;
            view.StartButton = Button(view, actionBar, "Button_Start", "게임 시작", "Start Match", new Rect(838, 16, 330, 56), ButtonKind.Primary, out _);
            view.StartHelper = Text(null, actionBar, "StartHelper", string.Empty, string.Empty, new Rect(24, 84, 1144, 32), 14, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left);

            RectTransform trapHint = Panel(screen, "Hint_TrapWheel", new Rect(1540, 800, 348, 88), LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, 0.86f));
            Text(view, trapHint, "Key", "G 길게 누르기", "Hold G", new Rect(16, 10, 316, 28), 18, LobbyUiTokens.PlayfulYellow, TextAlignmentOptions.Left, FontStyles.Bold);
            view.SelectedTrapLabel = Text(null, trapHint, "SelectedTrap", "선택된 함정  ·  미끄럼 함정", "Selected trap  ·  Slip trap", new Rect(16, 44, 316, 28), 14, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left);

            view.RadialWheel = BuildRadialWheel(screen, view).gameObject;
            view.RadialWheel.SetActive(false);
            return screen.gameObject;
        }

        private static void BuildWorldStatusMarkers(RectTransform parent, LobbyUiView view)
        {
            CreateStatusMarker(parent, "Marker_Player1", new Rect(560, 530, 250, 60), view);
            CreateStatusMarker(parent, "Marker_Player2", new Rect(820, 680, 280, 60), view);
            CreateStatusMarker(parent, "Marker_Player3", new Rect(1140, 500, 250, 60), view);
            CreateStatusMarker(parent, "Marker_Player4", new Rect(1350, 650, 250, 60), view);
            CreateStatusMarker(parent, "Marker_Player5", new Rect(940, 400, 250, 60), view);
        }

        private static void CreateStatusMarker(
            RectTransform parent,
            string name,
            Rect rect,
            LobbyUiView view)
        {
            RectTransform marker = Panel(parent, name, rect, LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, 0.86f));
            LobbyPlayerStatusView status = new LobbyPlayerStatusView
            {
                Root = marker.gameObject,
                RoleAccent = Panel(marker, "RoleAccent", new Rect(0, 0, 8, rect.height), LobbyUiTokens.DisabledLabel).GetComponent<Image>(),
                NameLabel = Text(null, marker, "Name", string.Empty, string.Empty, new Rect(18, 6, rect.width - 34, 22), 14, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left, FontStyles.Bold),
                StatusLabel = Text(null, marker, "Status", string.Empty, string.Empty, new Rect(18, 30, rect.width - 34, 22), 13, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left)
            };
            view.AddPlayerStatus(status);
        }

        private static RectTransform BuildRadialWheel(RectTransform parent, LobbyUiView view)
        {
            RectTransform wheel = Panel(parent, "Overlay_TrapRadialWheel", new Rect(710, 250, 500, 500), LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, 0.9f));
            Text(view, wheel, "Title", "마우스로 함정 선택  ·  G를 놓아 확정", "Aim with the mouse  ·  Release G to select", new Rect(50, 34, 400, 36), 18, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Center, FontStyles.Bold);
            RadialSlot(wheel, "Slot_Top", new Rect(175, 88, 150, 78), "양동이", "Bucket");
            RadialSlot(wheel, "Slot_Right", new Rect(326, 210, 150, 78), "미끄럼", "Slip");
            RadialSlot(wheel, "Slot_Bottom", new Rect(175, 334, 150, 78), "스프링", "Spring");
            RadialSlot(wheel, "Slot_Left", new Rect(24, 210, 150, 78), "소음", "Noise");
            RectTransform center = Panel(wheel, "Center", new Rect(190, 205, 120, 90), LobbyUiTokens.PlayfulYellow);
            Text(view, center, "Key", "G", "G", new Rect(0, 5, 120, 48), 36, LobbyUiTokens.InkNavy, TextAlignmentOptions.Center, FontStyles.Bold);
            Text(view, center, "Hint", "놓아 선택", "Release", new Rect(0, 52, 120, 26), 13, LobbyUiTokens.InkNavy, TextAlignmentOptions.Center);
            return wheel;

            void RadialSlot(RectTransform slotParent, string name, Rect rect, string ko, string en)
            {
                RectTransform slot = Panel(slotParent, name, rect, LobbyUiTokens.WarmIvory);
                Text(view, slot, "Icon", "◆", "◆", new Rect(8, 8, 38, 62), 24, LobbyUiTokens.InkNavy, TextAlignmentOptions.Center);
                Text(view, slot, "Label", ko, en, new Rect(46, 10, 94, 58), 16, LobbyUiTokens.InkNavy, TextAlignmentOptions.Center, FontStyles.Bold);
            }
        }

        private static void BuildOverlays(RectTransform parent, LobbyUiView view)
        {
            view.ExitModal = BuildExitModal(parent, view).gameObject;
            view.CountdownOverlay = BuildCountdownOverlay(parent, view).gameObject;
            view.TransitionOverlay = BuildTransitionOverlay(parent, view).gameObject;

            RectTransform toast = Panel(parent, "Toast", new Rect(1488, 116, 400, 88), LobbyUiTokens.InkNavy);
            Panel(toast, "Accent", new Rect(0, 0, 6, 88), LobbyUiTokens.PlayfulYellow);
            view.ToastLabel = Text(null, toast, "ToastLabel", string.Empty, string.Empty, new Rect(24, 16, 352, 56), 16, LobbyUiTokens.WarmIvory, TextAlignmentOptions.MidlineLeft);
            view.Toast = toast.gameObject;

            view.ExitModal.SetActive(false);
            view.CountdownOverlay.SetActive(false);
            view.TransitionOverlay.SetActive(false);
            view.Toast.SetActive(false);
        }

        private static RectTransform BuildExitModal(RectTransform parent, LobbyUiView view)
        {
            RectTransform overlay = Panel(parent, "Modal_ExitConfirm", FullRect(), LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, 0.6f), true);
            RectTransform card = Panel(overlay, "Card", new Rect(640, 340, 640, 360), LobbyUiTokens.WarmIvory);
            Text(view, card, "Title", "정말 게임을 종료할까요?", "Exit the game?", new Rect(32, 32, 576, 52), 28, LobbyUiTokens.InkNavy, TextAlignmentOptions.Left, FontStyles.Bold);
            Text(view, card, "Body", "현재 로비에서 나가고 게임을 종료합니다.", "You will leave the current lobby and close the game.", new Rect(32, 104, 576, 72), 16, LobbyUiTokens.InkNavy, TextAlignmentOptions.TopLeft);
            view.ExitCancelButton = Button(view, card, "Button_Cancel", "취소", "Cancel", new Rect(208, 256, 160, 56), ButtonKind.Secondary, out _);
            view.ExitConfirmButton = Button(view, card, "Button_ConfirmExit", "종료", "Exit", new Rect(384, 256, 224, 56), ButtonKind.Danger, out _);
            return overlay;
        }

        private static RectTransform BuildCountdownOverlay(RectTransform parent, LobbyUiView view)
        {
            RectTransform overlay = Panel(parent, "Overlay_Countdown", FullRect(), LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, 0.34f), true);
            RectTransform card = Panel(overlay, "CountdownCard", new Rect(590, 210, 740, 464), LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, 0.95f));
            Text(view, card, "Heading", "경기가 곧 시작됩니다.", "The match is about to begin.", new Rect(32, 28, 676, 44), 28, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Center, FontStyles.Bold);
            RectTransform numberBox = Panel(card, "NumberBox", new Rect(260, 86, 220, 220), LobbyUiTokens.PlayfulYellow);
            view.CountdownNumber = Text(null, numberBox, "Number", "5", "5", new Rect(0, 0, 220, 220), 160, LobbyUiTokens.InkNavy, TextAlignmentOptions.Center, FontStyles.Bold);
            FitLargeLabel(view.CountdownNumber, 128, 160);
            view.CountdownRole = Text(null, card, "FinalRole", string.Empty, string.Empty, new Rect(32, 314, 676, 36), 20, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Center, FontStyles.Bold);
            Text(view, card, "LockHint", "모든 로비 조작과 연습 행동이 잠깁니다.", "All lobby controls and practice actions are locked.", new Rect(32, 360, 676, 30), 14, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Center);
            Text(view, card, "TransitionHint", "5초 후 본게임으로 자동 전환", "The match loads automatically after 5 seconds.", new Rect(32, 404, 676, 30), 16, LobbyUiTokens.PlayfulYellow, TextAlignmentOptions.Center);
            return overlay;
        }

        private static RectTransform BuildTransitionOverlay(RectTransform parent, LobbyUiView view)
        {
            RectTransform overlay = Panel(parent, "Overlay_TransitionLoading", FullRect(), LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, 0.94f), true);
            RectTransform card = Panel(overlay, "LoadingCard", new Rect(610, 390, 700, 300), LobbyUiTokens.WarmIvory);
            Text(view, card, "Tape", "작전 개시!", "PLAN IN MOTION!", new Rect(190, 42, 320, 52), 28, LobbyUiTokens.InkNavy, TextAlignmentOptions.Center, FontStyles.Bold);
            RectTransform track = Panel(card, "ProgressTrack", new Rect(190, 126, 320, 16), LobbyUiTokens.DisabledSurface);
            Panel(track, "ProgressFill", new Rect(0, 0, 230, 16), LobbyUiTokens.PlayfulYellow);
            view.TransitionLabel = Text(null, card, "LoadingLabel", string.Empty, string.Empty, new Rect(60, 172, 580, 70), 18, LobbyUiTokens.InkNavy, TextAlignmentOptions.Center);
            return overlay;
        }

        private static TMP_InputField InputField(LobbyUiView view, RectTransform parent, string name, Rect rect, string koreanPlaceholder, string englishPlaceholder)
        {
            RectTransform root = Panel(parent, name, rect, LobbyUiTokens.WarmIvory);
            Outline outline = root.gameObject.AddComponent<Outline>();
            outline.effectColor = LobbyUiTokens.InkNavy;
            outline.effectDistance = new Vector2(2, -2);

            TMP_InputField input = root.gameObject.AddComponent<TMP_InputField>();
            input.characterLimit = 12;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.contentType = TMP_InputField.ContentType.Alphanumeric;
            input.caretColor = LobbyUiTokens.InkNavy;
            input.selectionColor = LobbyUiTokens.WithAlpha(LobbyUiTokens.PlayfulYellow, 0.55f);

            RectTransform viewport = Panel(root, "Viewport", new Rect(16, 0, rect.width - 32, rect.height), Color.clear, false);
            viewport.gameObject.AddComponent<RectMask2D>();
            TMP_Text text = Text(null, viewport, "Text", string.Empty, string.Empty, new Rect(0, 0, rect.width - 32, rect.height), 18, LobbyUiTokens.InkNavy, TextAlignmentOptions.MidlineLeft);
            TMP_Text placeholder = Text(view, viewport, "Placeholder", koreanPlaceholder, englishPlaceholder, new Rect(0, 0, rect.width - 32, rect.height), 18, LobbyUiTokens.DisabledLabel, TextAlignmentOptions.MidlineLeft);
            placeholder.fontStyle = FontStyles.Italic;
            input.textViewport = viewport;
            input.textComponent = text;
            input.placeholder = placeholder;
            return input;
        }

        private enum ButtonKind
        {
            Primary,
            Secondary,
            Accent,
            Danger,
            Menu
        }

        private static Button Button(
            LobbyUiView view,
            RectTransform parent,
            string name,
            string korean,
            string english,
            Rect rect,
            ButtonKind kind,
            out TMP_Text label)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(Button));
            root.transform.SetParent(parent, false);
            SetRect(root.GetComponent<RectTransform>(), rect);

            RectTransform visual = Panel(root.GetComponent<RectTransform>(), "Visual", new Rect(0, 0, rect.width, rect.height), ButtonFill(kind));
            Image target = visual.GetComponent<Image>();
            target.raycastTarget = true;
            Outline outline = visual.gameObject.AddComponent<Outline>();
            outline.effectColor = kind == ButtonKind.Danger ? LobbyUiTokens.Error : LobbyUiTokens.InkNavy;
            outline.effectDistance = new Vector2(2, -2);

            RectTransform mark = Panel(visual, "FocusMark", new Rect(10, 10, 8, rect.height - 20), LobbyUiTokens.PlayfulYellow);
            // 짧은 상단 버튼도 영문 Copy/Settings가 글자 중간에서 줄바꿈되지 않게 한다.
            float labelPadding = rect.width < 160 ? 16 : 24;
            label = Text(view, visual, "Label", korean, english, new Rect(labelPadding, 0, rect.width - labelPadding * 2, rect.height), kind == ButtonKind.Menu ? 22 : 16, ButtonLabel(kind), TextAlignmentOptions.Center, FontStyles.Bold);
            if (rect.width < 160)
            {
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.enableAutoSizing = true;
                label.fontSizeMin = 13;
                label.fontSizeMax = 16;
            }

            Button button = root.GetComponent<Button>();
            button.targetGraphic = target;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = kind == ButtonKind.Danger ? new Color(1f, 0.92f, 0.92f) : new Color(1f, 0.98f, 0.82f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(0.9f, 0.9f, 0.9f);
            colors.disabledColor = LobbyUiTokens.DisabledSurface;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.12f;
            button.colors = colors;

            LobbyUiButtonFeedback feedback = root.AddComponent<LobbyUiButtonFeedback>();
            feedback.Configure(visual, mark.GetComponent<Image>(), button);
            return button;
        }

        private static Color ButtonFill(ButtonKind kind)
        {
            return kind switch
            {
                ButtonKind.Primary => LobbyUiTokens.InkNavy,
                ButtonKind.Accent => LobbyUiTokens.PlayfulYellow,
                ButtonKind.Danger => LobbyUiTokens.Error,
                _ => LobbyUiTokens.WarmIvory
            };
        }

        private static Color ButtonLabel(ButtonKind kind)
        {
            return kind == ButtonKind.Primary ? LobbyUiTokens.WarmIvory : LobbyUiTokens.InkNavy;
        }

        private static TMP_Text Text(
            LobbyUiView view,
            RectTransform parent,
            string name,
            string korean,
            string english,
            Rect rect,
            float size,
            Color color,
            TextAlignmentOptions alignment,
            FontStyles style = FontStyles.Normal)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            SetRect(go.GetComponent<RectTransform>(), rect);

            TextMeshProUGUI label = go.GetComponent<TextMeshProUGUI>();
            label.text = korean;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.fontStyle = style;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.raycastTarget = false;
            label.font = _font;

            if (view != null)
            {
                view.AddLocalized(label, korean, english);
            }

            return label;
        }

        private static void FitLargeLabel(TMP_Text label, float minimum, float maximum)
        {
            // CJK 폰트의 큰 행 높이 때문에 로고/숫자 전체가 Ellipsis 처리되는 것을 방지한다.
            label.enableAutoSizing = true;
            label.fontSizeMin = minimum;
            label.fontSizeMax = maximum;
        }

        private static RectTransform Panel(RectTransform parent, string name, Rect rect, Color color, bool raycast = false)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform transform = go.GetComponent<RectTransform>();
            if (rect.width < 0 || rect.height < 0)
            {
                Stretch(transform);
            }
            else
            {
                SetRect(transform, rect);
            }

            Image image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            if (_roundedSprite != null)
            {
                image.sprite = _roundedSprite;
                image.type = Image.Type.Sliced;
            }

            return transform;
        }

        private static Rect FullRect() => new Rect(0, 0, -1, -1);

        private static void Stretch(RectTransform transform)
        {
            transform.anchorMin = Vector2.zero;
            transform.anchorMax = Vector2.one;
            transform.pivot = new Vector2(0.5f, 0.5f);
            transform.offsetMin = Vector2.zero;
            transform.offsetMax = Vector2.zero;
        }

        private static void SetRect(RectTransform transform, Rect rect)
        {
            transform.anchorMin = new Vector2(0, 1);
            transform.anchorMax = new Vector2(0, 1);
            transform.pivot = new Vector2(0, 1);
            transform.anchoredPosition = new Vector2(rect.x, -rect.y);
            transform.sizeDelta = new Vector2(rect.width, rect.height);
        }
    }
}
