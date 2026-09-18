using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static GetOut.UI.LobbyUiTokens;

namespace GetOut.UI
{
    internal sealed class LobbyPlayerStatusView
    {
        public Vector2 PreviewPosition { get; set; }
        public GameObject Root { get; set; }
        public TMP_Text NameLabel { get; set; }
        public TMP_Text StatusLabel { get; set; }
        public Image RoleAccent { get; set; }
        public RawImage RoleIcon { get; set; }
        public RawImage ReadyIcon { get; set; }
    }

    internal sealed class LobbyLoadoutItemView
    {
        public GameObject Root { get; set; }
        public RawImage Icon { get; set; }
        public TMP_Text FallbackIcon { get; set; }
        public TMP_Text NameLabel { get; set; }
        public TMP_Text CountLabel { get; set; }
        public TMP_Text AvailabilityLabel { get; set; }
        public GameObject KeyHint { get; set; }
    }

    internal sealed class LobbyRadialSlotView
    {
        public GameObject Root { get; set; }
        public LobbyRadialSegmentGraphic Border { get; set; }
        public LobbyRadialSegmentGraphic Fill { get; set; }
        public RectTransform Content { get; set; }
        public RawImage Icon { get; set; }
        public TMP_Text FallbackIcon { get; set; }
        public TMP_Text NameLabel { get; set; }
        public TMP_Text CountLabel { get; set; }
        public GameObject SelectionArrow { get; set; }
        public Vector2 Direction { get; set; }
    }

    internal sealed class LobbyUiView
    {
        private readonly List<LocalizedLabel> localizedLabels = new();
        private readonly List<LobbyPlayerStatusView> playerStatuses = new();
        private readonly List<LobbyRadialSlotView> radialSlots = new();

        public GameObject MainMenuScreen { get; set; }
        public GameObject JoinRoomScreen { get; set; }
        public GameObject PartyLobbyScreen { get; set; }
        public GameObject LobbyInteractiveHud { get; set; }
        public GameObject ExitModal { get; set; }
        public GameObject CountdownOverlay { get; set; }
        public GameObject TransitionOverlay { get; set; }
        public GameObject RadialWheel { get; set; }
        public RectTransform RadialWheelHitArea { get; set; }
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
        public RawImage CurrentRoleIcon { get; set; }
        public TMP_Text StartHelper { get; set; }
        public TMP_Text SelectedTrapLabel { get; set; }
        public LobbyLoadoutItemView WeaponHud { get; set; }
        public LobbyLoadoutItemView SelectedTrapHud { get; set; }
        public GameObject TrapHintRoot { get; set; }
        public TMP_Text RadialCenterName { get; set; }
        public TMP_Text RadialCenterCount { get; set; }
        public TMP_Text RadialCenterAvailability { get; set; }
        public IReadOnlyList<LobbyRadialSlotView> RadialSlots => radialSlots;
        public IReadOnlyList<LobbyPlayerStatusView> PlayerStatuses => playerStatuses;

        public TMP_Text CountdownNumber { get; set; }
        public TMP_Text CountdownRole { get; set; }
        public TMP_Text CountdownObjective { get; set; }
        public TMP_Text CountdownAssignmentHint { get; set; }
        public Image CountdownRolePanel { get; set; }
        public RawImage CountdownRoleIcon { get; set; }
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

        public void AddRadialSlot(LobbyRadialSlotView slot)
        {
            radialSlots.Add(slot);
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

        public static LobbyUiView Build(Transform owner) => BuildWithSceneEnvironment(owner, false);

        public static LobbyUiView BuildWithSceneEnvironment(Transform owner, bool useSceneEnvironment)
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
            // 씬이 환경 카메라를 명시적으로 공급할 때만 불투명한 미리보기 배경을 생략한다.
            // UI Prefab 단독 검증과 기존 호출자의 배경은 그대로 유지한다.
            if (!useSceneEnvironment) BuildBackdrop(canvasRoot, view);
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
            // 로비 HUD는 상·하단 안전 영역을 기준으로 배치한다. 높이에 맞추면 울트라와이드에서도
            // 1080 기준 세로 구성이 잘리지 않고 좌우 HUD는 각 화면 가장자리에 고정된다.
            scaler.matchWidthOrHeight = 1f;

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

        private static void BuildBackdrop(RectTransform parent, LobbyUiView view)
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

            RectTransform tape = Panel(background, "PlayfulTape", new Rect(1550, 170, 250, 48), LobbyUiTokens.PlayfulYellow);
            tape.localRotation = Quaternion.Euler(0, 0, 4f);
            Text(view, tape, "TapeNote", "오늘의 작전", "TODAY'S PLAN", new Rect(12, 4, 226, 40), BodyM, LobbyUiTokens.InkNavy, TextAlignmentOptions.Center);
        }

        private static GameObject BuildMainMenu(RectTransform parent, LobbyUiView view)
        {
            RectTransform screen = Panel(parent, "Screen_MainMenu", FullRect(), Color.clear, false);
            RectTransform veil = Panel(screen, "LeftVeil", new Rect(0, 0, 650, 1080), LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, 0.86f));

            TMP_Text logo = Text(view, veil, "Logo", "GETOUT", "GETOUT", new Rect(80, 60, 480, 108), DisplayXL, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left);
            Text(view, veil, "Tagline", "웃음은 계획대로 되지 않는다.", "The laughs never go according to plan.", new Rect(84, 176, 480, 56), BodyM, LobbyUiTokens.PlayfulYellow, TextAlignmentOptions.Left);
            Text(view, veil, "Prompt", "친구들과 한 판 벌여볼까요?", "Ready to make some trouble?", new Rect(84, 248, 480, 44), LabelL, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left);

            view.CreateRoomButton = Button(view, veil, "Button_CreateRoom", "방 만들기", "Create Room", new Rect(80, 320, 440, 64), ButtonKind.Menu, out _);
            view.JoinRoomButton = Button(view, veil, "Button_JoinRoom", "방 참가", "Join Room", new Rect(80, 400, 440, 64), ButtonKind.Menu, out _);
            view.SettingsButton = Button(view, veil, "Button_Settings", "설정", "Settings", new Rect(80, 480, 440, 64), ButtonKind.Menu, out _);
            view.ExitButton = Button(view, veil, "Button_Exit", "게임 종료", "Exit game", new Rect(80, 580, 440, 56), ButtonKind.Secondary, out _);
            view.LanguageButton = Button(null, veil, "Button_Language", string.Empty, string.Empty, new Rect(80, 800, 440, 56), ButtonKind.Secondary, out TMP_Text languageLabel);
            view.LanguageLabel = languageLabel;

            Text(view, veil, "InputHint", "클릭 또는 방향키로 선택  ·  Enter 확인", "Click or use arrow keys  ·  Enter to confirm", new Rect(80, 960, 500, 56), CaptionS, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left);
            return screen.gameObject;
        }

        private static GameObject BuildJoinRoom(RectTransform parent, LobbyUiView view)
        {
            RectTransform screen = Panel(parent, "Screen_JoinRoom", FullRect(), Color.clear, false);
            RectTransform panel = Panel(screen, "Panel_JoinRoom", new Rect(80, 150, 620, 760), LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, 0.92f));

            Text(view, panel, "Title", "방 참가", "Join Room", new Rect(32, 18, 556, 64), DisplayL, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left);
            Text(view, panel, "Description", "친구에게 받은 방 코드를 입력하세요.", "Enter the room code from your friend.", new Rect(32, 90, 556, 36), BodyM, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left);
            Text(view, panel, "InputLabel", "방 코드", "Room code", new Rect(32, 126, 360, 40), LabelL, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left);

            view.JoinCodeInput = InputField(view, panel, "Input_RoomCode", new Rect(32, 170, 360, 56), "예: A7K9Q", "e.g. A7K9Q");
            view.PasteButton = Button(view, panel, "Button_Paste", "붙여넣기", "Paste", new Rect(408, 170, 180, 56), ButtonKind.Secondary, out _);

            RectTransform status = Panel(panel, "Status_Join", new Rect(32, 250, 556, 176), LobbyUiTokens.WithAlpha(Color.black, 0.3f));
            Image accent = Panel(status, "Accent", new Rect(0, 0, 6, 176), LobbyUiTokens.PlayfulYellow).GetComponent<Image>();
            accent.raycastTarget = false;
            view.JoinStatusTitle = Text(null, status, "StatusTitle", string.Empty, string.Empty, new Rect(24, 16, 508, 44), LabelL, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left);
            view.JoinStatusBody = Text(null, status, "StatusBody", string.Empty, string.Empty, new Rect(24, 66, 508, 88), BodyM, LobbyUiTokens.WarmIvory, TextAlignmentOptions.TopLeft);

            view.JoinSubmitButton = Button(view, panel, "Button_Join", "참가", "Join", new Rect(32, 452, 556, 56), ButtonKind.Primary, out _);
            view.JoinBackButton = Button(view, panel, "Button_Back", "시작 화면으로", "Back to main menu", new Rect(32, 528, 556, 56), ButtonKind.Secondary, out _);
            UiSfxButtonHook.MarkBack(view.JoinBackButton);
            Text(view, panel, "Policy", "빈 입력에서는 참가할 수 없습니다.", "A room code is required.", new Rect(32, 610, 556, 28), CaptionS, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left);
            Text(view, screen, "InputHint", "Tab 이동  ·  Enter 참가  ·  Esc 시작 화면", "Tab to move  ·  Enter to join  ·  Esc to return", new Rect(80, 982, 760, 32), CaptionS, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left);
            return screen.gameObject;
        }

        private static GameObject BuildPartyLobby(RectTransform parent, LobbyUiView view)
        {
            RectTransform screen = Panel(parent, "Screen_PartyLobby", FullRect(), Color.clear, false);

            RectTransform roomInfo = AnchoredPanel(screen, "Panel_RoomInfo", new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(24, -24), new Vector2(176, 98), LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, 0.72f));
            Text(view, roomInfo, "GameName", "GETOUT", "GETOUT", new Rect(12, 4, 152, 32), LabelL,
                LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left);
            view.LobbyRoomName = Text(null, roomInfo, "RoomName", string.Empty, string.Empty,
                new Rect(12, 34, 152, 24), CaptionS, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left);
            view.LobbyPlayerCount = Text(null, roomInfo, "PlayerCount", string.Empty, string.Empty,
                new Rect(12, 62, 152, 24), CaptionS, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left);
            view.LobbyHostName = Text(null, roomInfo, "HostName", string.Empty, string.Empty,
                new Rect(12, 84, 152, 20), CaptionS, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left);
            view.LobbyHostName.gameObject.SetActive(false);
            foreach (TMP_Text userText in new[] { view.LobbyRoomName, view.LobbyHostName })
            {
                userText.textWrappingMode = TextWrappingModes.NoWrap;
                userText.overflowMode = TextOverflowModes.Ellipsis;
            }

            RectTransform objective = AnchoredPanel(screen, "Bar_Objective", new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(0, -24), new Vector2(520, 48), LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, 0.80f));
            view.LobbyNoticeLabel = Text(null, objective, "Objective", string.Empty, string.Empty,
                new Rect(18, 0, 484, 48), CaptionS, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Center);

            RectTransform controls = AnchoredPanel(screen, "Panel_RoomControls", Vector2.one, Vector2.one,
                new Vector2(-24, -24), new Vector2(384, 48), Color.clear);
            Text(view, controls, "RoomCodePrefix", "방 코드", "Code", new Rect(12, 0, 68, 48), CaptionS,
                LobbyUiTokens.DisabledSurface, TextAlignmentOptions.Center);
            view.LobbyRoomCode = Text(null, controls, "RoomCode", "A7K9Q", "A7K9Q", new Rect(80, 0, 110, 48),
                CaptionS, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Center);
            view.CopyCodeButton = IconButton(view, controls, "Button_Copy", "action-copy", "복사", "Copy", new Rect(208, 0, 48, 48));
            view.LobbySettingsButton = IconButton(view, controls, "Button_Settings", "action-settings", "설정", "Settings", new Rect(272, 0, 48, 48));
            view.LobbyLeaveButton = IconButton(view, controls, "Button_Leave", "action-leave", "나가기", "Leave", new Rect(336, 0, 48, 48));

            BuildWorldStatusMarkers(screen, view);

            RectTransform interactive = Panel(screen, "Layer_InteractiveHud", FullRect(), Color.clear, false);
            view.LobbyInteractiveHud = interactive.gameObject;

            RectTransform actionBar = AnchoredPanel(interactive, "Bar_LobbyActions", new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                new Vector2(0, 24), new Vector2(840, 72), Color.clear, false);
            RectTransform roleCard = Panel(actionBar, "RoleCard", new Rect(0, 4, 302, 64),
                LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, 0.86f));
            view.CurrentRoleIcon = RawIcon(roleCard, "RoleIcon", new Rect(8, 8, 48, 48));
            view.CurrentRoleIcon.texture = LobbyUiResources.LoadRoleIcon(true);
            view.CurrentRoleLabel = Text(null, roleCard, "CurrentRole", string.Empty, string.Empty,
                new Rect(58, 4, 232, 56), CaptionS, LobbyUiTokens.WarmIvory, TextAlignmentOptions.MidlineLeft);
            view.RoleButton = Button(null, actionBar, "Button_Role", string.Empty, string.Empty,
                new Rect(316, 8, 160, 56), ButtonKind.Primary, out TMP_Text roleLabel);
            view.RoleButtonLabel = roleLabel;
            view.ReadyButton = Button(null, actionBar, "Button_Ready", string.Empty, string.Empty,
                new Rect(488, 8, 168, 56), ButtonKind.Secondary, out TMP_Text readyLabel);
            view.ReadyButtonLabel = readyLabel;
            view.StartButton = Button(view, actionBar, "Button_Start", "게임 시작", "Start match",
                new Rect(668, 8, 168, 56), ButtonKind.Primary, out _);
            view.StartHelper = Text(null, actionBar, "StartHelper", string.Empty, string.Empty,
                new Rect(0, 72, 840, 28), CaptionS, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Center);
            view.StartHelper.gameObject.SetActive(false);

            view.WeaponHud = BuildLoadoutHud(interactive, "Hud_Weapon", new Vector2(0, 0), new Vector2(0, 0),
                new Vector2(48, 44), new Vector2(300, 80), false, view);
            view.SelectedTrapHud = BuildLoadoutHud(interactive, "Hud_SelectedTrap", new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-48, 44), new Vector2(320, 80), true, view);
            view.TrapHintRoot = view.SelectedTrapHud.Root;
            view.SelectedTrapLabel = view.SelectedTrapHud.NameLabel;

            view.RadialWheel = BuildRadialWheel(interactive, view).gameObject;
            view.RadialWheel.SetActive(false);
            return screen.gameObject;
        }

        private static void BuildWorldStatusMarkers(RectTransform parent, LobbyUiView view)
        {
            CreateStatusMarker(parent, "Marker_Player1", new Vector2(-500, 150), view);
            CreateStatusMarker(parent, "Marker_Player2", new Vector2(-170, -120), view);
            CreateStatusMarker(parent, "Marker_Player3", new Vector2(170, 165), view);
            CreateStatusMarker(parent, "Marker_Player4", new Vector2(500, -10), view);
            CreateStatusMarker(parent, "Marker_Player5", new Vector2(0, 300), view);
        }

        private static void CreateStatusMarker(
            RectTransform parent,
            string name,
            Vector2 offset,
            LobbyUiView view)
        {
            RectTransform marker = AnchoredPanel(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                offset, new Vector2(220, 40), Color.clear);
            LobbyPlayerStatusView status = new LobbyPlayerStatusView
            {
                PreviewPosition = offset,
                Root = marker.gameObject,
                RoleAccent = Panel(marker, "RoleAccent", new Rect(0, 0, 5, 82), LobbyUiTokens.DisabledLabel).GetComponent<Image>(),
                RoleIcon = RawIcon(marker, "RoleIcon", new Rect(0, 0, 40, 40)),
                ReadyIcon = RawIcon(marker, "ReadyIcon", new Rect(196, 8, 24, 24)),
                NameLabel = Text(null, marker, "Name", string.Empty, string.Empty, new Rect(48, 8, 140, 24), CaptionS, Color.white, TextAlignmentOptions.Left),
                StatusLabel = Text(null, marker, "Status", string.Empty, string.Empty, new Rect(56, 30, 176, 48), CaptionS, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left)
            };
            status.NameLabel.overflowMode = TextOverflowModes.Ellipsis;
            status.NameLabel.textWrappingMode = TextWrappingModes.NoWrap;
            status.NameLabel.richText = false;
            // 승인 World Marker는 역할·닉네임·준비 아이콘 한 행이다. 중복 상태 문구는 화면에서 숨긴다.
            status.StatusLabel.gameObject.SetActive(false);
            status.RoleAccent.gameObject.SetActive(false);
            view.AddPlayerStatus(status);
        }

        private static RectTransform BuildRadialWheel(RectTransform parent, LobbyUiView view)
        {
            RectTransform overlay = Panel(parent, "Overlay_TrapRadialWheel", FullRect(),
                LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, 0.48f), true);
            RectTransform wheel = AnchoredPanel(overlay, "Wheel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, 20), new Vector2(636, 636), Color.clear, false);
            view.RadialWheelHitArea = wheel;

            RectTransform center = AnchoredEmpty(wheel, "Center", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(210, 112));
            view.RadialCenterName = Text(null, center, "Name", string.Empty, string.Empty, new Rect(0, -3, 210, 47),
                HeadingM, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Center);
            view.RadialCenterCount = Text(null, center, "Count", string.Empty, string.Empty, new Rect(0, 46, 210, 32),
                LabelL, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Center);
            view.RadialCenterAvailability = Text(null, center, "Availability", string.Empty, string.Empty,
                new Rect(0, 84, 210, 28), BodyM, LobbyUiTokens.DisabledSurface, TextAlignmentOptions.Center);

            RectTransform footer = AnchoredPanel(overlay, "Footer", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1),
                new Vector2(0, -302), new Vector2(360, 84), Color.clear, false);
            RectTransform keycap = Panel(footer, "Keycap", new Rect(24, 0, 40, 40), Color.clear);
            AddFrame(keycap, new Vector2(40, 40), WarmIvory, 2);
            Text(view, keycap, "Key", "G", "G", new Rect(0, 0, 40, 40), CaptionS, WarmIvory, TextAlignmentOptions.Center);
            Text(view, footer, "ReleaseHint", "키를 놓아 선택", "Release to select", new Rect(76, 0, 260, 40),
                BodyM, LobbyUiTokens.WarmIvory, TextAlignmentOptions.MidlineLeft);
            Text(view, footer, "CancelHint", "중앙으로 이동해 취소", "Move to center to cancel", new Rect(24, 44, 312, 30),
                CaptionS, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Center);
            return overlay;
        }

        internal static void ConfigureRadialSlots(LobbyUiView view, int count, int selectedIndex, int anchorIndex = 0)
        {
            int visibleCount = Mathf.Max(0, count);
            EnsureRadialSlotCapacity(view, visibleCount);
            for (int index = 0; index < view.RadialSlots.Count; index++)
            {
                LobbyRadialSlotView slot = view.RadialSlots[index];
                bool visible = index < visibleCount;
                slot.Root.SetActive(visible);
                if (!visible) continue;

                LobbyRadialLayout.GetAngles(visibleCount, anchorIndex, index, out float centerAngle, out float span);
                float half = span * 0.5f;
                bool selected = index == selectedIndex;
                float radians = centerAngle * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
                slot.Direction = direction;
                slot.Border.Configure(centerAngle - half, centerAngle + half,
                    126f, 290f, selected ? LobbyUiTokens.WithAlpha(LobbyUiTokens.PlayfulYellow, 0.9f) :
                    LobbyUiTokens.WithAlpha(LobbyUiTokens.WarmIvory, 0.78f), true, !selected);
                slot.Fill.Configure(centerAngle - half, centerAngle + half,
                    128f, 288f, LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, 0.81f));
                (slot.Root.transform as RectTransform).anchoredPosition = selected ? direction * 24f : Vector2.zero;
                slot.Content.anchoredPosition = direction * 220f;
                slot.NameLabel.color = selected ? LobbyUiTokens.PlayfulYellow : LobbyUiTokens.WarmIvory;
                slot.SelectionArrow.SetActive(selected);
                (slot.SelectionArrow.transform as RectTransform).anchoredPosition = direction * 94f;
                slot.SelectionArrow.transform.localRotation = Quaternion.Euler(0, 0, centerAngle - 90f);
            }
        }

        internal static void EnsureRadialSlotCapacity(LobbyUiView view, int requiredCount)
        {
            for (int index = view.RadialSlots.Count; index < requiredCount; index++)
            {
                RectTransform slot = EmptyRect(view.RadialWheelHitArea, $"Slot_{index + 1}");
                // 재사용 슬롯은 중앙 안내보다 뒤에 그려져야 한다.
                slot.SetSiblingIndex(index);
                Stretch(slot);
                LobbyRadialSegmentGraphic border = RadialGraphic(slot, "Border");
                LobbyRadialSegmentGraphic fill = RadialGraphic(slot, "Fill");
                RectTransform content = AnchoredEmpty(slot, "Content", new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(180, 144));
                RawImage icon = RawIcon(content, "Icon", new Rect(54, 0, 72, 72));
                TMP_Text fallback = Text(null, content, "FallbackIcon", "?", "?", new Rect(54, 0, 72, 72),
                    HeadingM, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Center);
                TMP_Text name = Text(null, content, "Name", string.Empty, string.Empty, new Rect(0, 78, 180, 32),
                    LabelL, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Center);
                TMP_Text count = Text(null, content, "Count", string.Empty, string.Empty, new Rect(0, 116, 180, 56),
                    LabelL, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Top);
                RectTransform arrow = AnchoredEmpty(slot, "SelectionArrow", new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24, 40));
                RawIcon(arrow, "Artwork", new Rect(0, 0, 24, 40)).texture = LobbyUiResources.LoadUiIcon("radial-selection-arrow");
                view.AddRadialSlot(new LobbyRadialSlotView
                {
                    Root = slot.gameObject,
                    Border = border,
                    Fill = fill,
                    Content = content,
                    Icon = icon,
                    FallbackIcon = fallback,
                    NameLabel = name,
                    CountLabel = count,
                    SelectionArrow = arrow.gameObject
                });
            }
        }

        private static void BuildOverlays(RectTransform parent, LobbyUiView view)
        {
            view.ExitModal = BuildExitModal(parent, view).gameObject;
            view.CountdownOverlay = BuildCountdownOverlay(parent, view).gameObject;
            view.TransitionOverlay = BuildTransitionOverlay(parent, view).gameObject;

            RectTransform toast = Panel(parent, "Toast", new Rect(1448, 196, 440, 136), LobbyUiTokens.InkNavy);
            Panel(toast, "Accent", new Rect(0, 0, 6, 136), LobbyUiTokens.PlayfulYellow);
            view.ToastLabel = Text(null, toast, "ToastLabel", string.Empty, string.Empty, new Rect(24, 16, 392, 104), BodyM, LobbyUiTokens.WarmIvory, TextAlignmentOptions.MidlineLeft);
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
            Text(view, card, "Title", "정말 게임을 종료할까요?", "Exit the game?", new Rect(32, 24, 576, 60), HeadingM, LobbyUiTokens.InkNavy, TextAlignmentOptions.Left);
            Text(view, card, "Body", "현재 로비에서 나가고 게임을 종료합니다.", "You will leave the current lobby and close the game.", new Rect(32, 104, 576, 96), BodyM, LobbyUiTokens.InkNavy, TextAlignmentOptions.TopLeft);
            view.ExitCancelButton = Button(view, card, "Button_Cancel", "취소", "Cancel", new Rect(144, 256, 224, 56), ButtonKind.Secondary, out _);
            UiSfxButtonHook.MarkBack(view.ExitCancelButton);
            view.ExitConfirmButton = Button(view, card, "Button_ConfirmExit", "종료", "Exit", new Rect(384, 256, 224, 56), ButtonKind.Primary, out _, danger: true);
            Navigation cancelNavigation = new Navigation { mode = Navigation.Mode.Explicit,
                selectOnRight = view.ExitConfirmButton, selectOnDown = view.ExitConfirmButton };
            Navigation confirmNavigation = new Navigation { mode = Navigation.Mode.Explicit,
                selectOnLeft = view.ExitCancelButton, selectOnUp = view.ExitCancelButton };
            view.ExitCancelButton.navigation = cancelNavigation;
            view.ExitConfirmButton.navigation = confirmNavigation;
            return overlay;
        }

        private static RectTransform BuildCountdownOverlay(RectTransform parent, LobbyUiView view)
        {
            RectTransform overlay = Panel(parent, "Overlay_Countdown", FullRect(),
                LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, 0.68f), true);
            RectTransform card = AnchoredPanel(overlay, "CountdownCard", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0, 54), new Vector2(1216, 590),
                LobbyUiTokens.WarmIvory);

            RectTransform rolePanel = Panel(card, "RolePanel", new Rect(0, 0, 372, 590), LobbyUiTokens.ThiefTeal);
            view.CountdownRolePanel = rolePanel.GetComponent<Image>();
            // 역할 타일 — 승인 시안(RoleIntro StyleFrame v1)의 142px 타일 자리. 사각형 셋으로 그리던 가면 자리표시자를
            // 실제 역할 아이콘(role-*-standard, 144px 원본)으로 바꿨다(2026-09-18 팀 테스트: "시작하고 아이콘 깨짐").
            view.CountdownRoleIcon = RawIcon(rolePanel, "RoleIcon", new Rect(115, 88, 142, 142));
            view.CountdownRoleIcon.texture = LobbyUiResources.LoadRoleIcon(false);
            Text(view, rolePanel, "Assigned", "당신의 역할", "YOUR ROLE", new Rect(42, 282, 288, 32),
                CaptionS, LobbyUiTokens.InkNavy, TextAlignmentOptions.Center);
            view.CountdownRole = Text(null, rolePanel, "FinalRole", string.Empty, string.Empty,
                new Rect(28, 320, 316, 76), DisplayXL, LobbyUiTokens.InkNavy, TextAlignmentOptions.Center);
            view.CountdownAssignmentHint = Text(null, rolePanel, "RoleHint", string.Empty, string.Empty,
                new Rect(42, 430, 288, 74), CaptionS, LobbyUiTokens.InkNavy, TextAlignmentOptions.Center);

            RectTransform details = Panel(card, "Details", new Rect(372, 0, 844, 590), LobbyUiTokens.WarmIvory);
            Text(view, details, "ObjectiveLabel", "핵심 목표", "PRIMARY OBJECTIVE", new Rect(48, 36, 520, 30),
                CaptionS, LobbyUiTokens.DisabledLabel, TextAlignmentOptions.Left);
            view.CountdownObjective = Text(null, details, "Objective", string.Empty, string.Empty,
                new Rect(48, 70, 600, 76), HeadingM, LobbyUiTokens.InkNavy, TextAlignmentOptions.Left);
            RectTransform countdownBadge = Panel(details, "CountdownBadge", new Rect(658, 40, 138, 72), LobbyUiTokens.InkNavy);
            Text(view, countdownBadge, "BadgeLabel", "경기\n시작까지", "STARTS\nIN", new Rect(12, 8, 72, 56),
                CaptionS, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Center);
            view.CountdownNumber = Text(null, countdownBadge, "Number", "5", "5", new Rect(84, 4, 44, 64),
                HeadingM, LobbyUiTokens.PlayfulYellow, TextAlignmentOptions.Center);

            RectTransform plan = Panel(details, "Plan", new Rect(48, 168, 748, 210), Color.white);
            Outline planOutline = plan.gameObject.AddComponent<Outline>();
            planOutline.effectColor = LobbyUiTokens.DisabledSurface;
            planOutline.effectDistance = new Vector2(1, -1);
            Text(view, plan, "PlanTitle", "먼저 침입을 계획하세요", "PLAN YOUR APPROACH", new Rect(24, 16, 700, 34),
                LabelL, LobbyUiTokens.InkNavy, TextAlignmentOptions.Left);
            Text(view, plan, "Step1", "1  침입 경로 선택", "1  Choose route", new Rect(24, 66, 210, 40),
                CaptionS, LobbyUiTokens.InkNavy, TextAlignmentOptions.Left);
            Text(view, plan, "Step2", "2  역할 분담", "2  Assign roles", new Rect(268, 66, 190, 40),
                CaptionS, LobbyUiTokens.InkNavy, TextAlignmentOptions.Left);
            Text(view, plan, "Step3", "3  준비 구역 대기", "3  Wait in zone", new Rect(492, 66, 220, 40),
                CaptionS, LobbyUiTokens.InkNavy, TextAlignmentOptions.Left);
            RectTransform autoStart = Panel(plan, "AutoStart", new Rect(24, 136, 700, 48), LobbyUiTokens.InkNavy);
            Text(view, autoStart, "AutoStartText", "준비 시간이 끝나면 본게임이 시작됩니다.",
                "The match starts when preparation ends.", new Rect(16, 0, 668, 48), CaptionS,
                LobbyUiTokens.WarmIvory, TextAlignmentOptions.MidlineLeft);

            Text(view, details, "WeaponLabel", "기본 무기", "STARTING WEAPON", new Rect(48, 414, 250, 28),
                CaptionS, LobbyUiTokens.DisabledLabel, TextAlignmentOptions.Left);
            Text(view, details, "Weapon", "마취총", "Tranquilizer", new Rect(48, 448, 250, 40),
                LabelL, LobbyUiTokens.InkNavy, TextAlignmentOptions.Left);
            Text(view, details, "ControlsLabel", "핵심 조작", "CONTROLS", new Rect(350, 414, 250, 28),
                CaptionS, LobbyUiTokens.DisabledLabel, TextAlignmentOptions.Left);
            Text(view, details, "Controls", "WASD 이동   E 상호작용   Mouse 시점",
                "WASD Move   E Interact   Mouse Look", new Rect(350, 448, 446, 40), CaptionS,
                LobbyUiTokens.InkNavy, TextAlignmentOptions.Left);

            RectTransform lockBar = AnchoredPanel(overlay, "InputLockBar", new Vector2(0.5f, 0),
                new Vector2(0.5f, 0), Vector2.zero, new Vector2(1920, 148), LobbyUiTokens.InkNavy);
            Text(view, lockBar, "LockHint", "입력이 잠겼습니다 · 5초 뒤 자동으로 시작합니다",
                "Input locked · The match starts automatically in 5 seconds", new Rect(0, 44, 1920, 60),
                BodyM, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Center);
            return overlay;
        }

        private static RectTransform BuildTransitionOverlay(RectTransform parent, LobbyUiView view)
        {
            RectTransform overlay = Panel(parent, "Overlay_TransitionLoading", FullRect(), LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, 0.94f), true);
            RectTransform card = Panel(overlay, "LoadingCard", new Rect(610, 390, 700, 300), LobbyUiTokens.WarmIvory);
            Text(view, card, "Tape", "작전 개시!", "Plan in motion!", new Rect(100, 34, 500, 64), HeadingM, LobbyUiTokens.InkNavy, TextAlignmentOptions.Center);
            RectTransform track = Panel(card, "ProgressTrack", new Rect(190, 126, 320, 16), LobbyUiTokens.DisabledSurface);
            Panel(track, "ProgressFill", new Rect(0, 0, 230, 16), LobbyUiTokens.PlayfulYellow);
            view.TransitionLabel = Text(null, card, "LoadingLabel", string.Empty, string.Empty, new Rect(60, 172, 580, 70), BodyM, LobbyUiTokens.InkNavy, TextAlignmentOptions.Center);
            return overlay;
        }

        private static LobbyLoadoutItemView BuildLoadoutHud(
            RectTransform parent,
            string name,
            Vector2 anchor,
            Vector2 pivot,
            Vector2 position,
            Vector2 size,
            bool showKeyHint,
            LobbyUiView view)
        {
            RectTransform root = AnchoredPanel(parent, name, anchor, pivot, position, size,
                Color.clear);
            float iconX = showKeyHint ? 136f : 0f;
            float contentX = iconX + 64f;
            RectTransform hint = null;

            if (showKeyHint)
            {
                hint = EmptyRect(root, "KeyHint");
                SetRect(hint, new Rect(0, 20, 124, 40));
                RectTransform keycap = Panel(hint, "Keycap", new Rect(0, 0, 40, 40), Color.clear);
                AddFrame(keycap, new Vector2(40, 40), WarmIvory, 2);
                Text(view, keycap, "Key", "G", "G", new Rect(0, 0, 40, 40), CaptionS,
                    WarmIvory, TextAlignmentOptions.Center);
                Text(view, hint, "Action", "함정 선택", "Select trap", new Rect(48, -4, 80, 48), CaptionS,
                    WarmIvory, TextAlignmentOptions.MidlineLeft);
            }

            RawImage icon = RawIcon(root, "Icon", new Rect(iconX, 12, 56, 56));
            TMP_Text fallback = Text(null, root, "FallbackIcon", "?", "?", new Rect(iconX, 12, 56, 56),
                HeadingM, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Center);
            TMP_Text itemName = Text(null, root, "Name", string.Empty, string.Empty,
                new Rect(contentX, -1, size.x - contentX, 24), CaptionS,
                LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left);
            TMP_Text count = Text(null, root, "Count", string.Empty, string.Empty,
                new Rect(contentX, 24, size.x - contentX, 32), LabelL, LobbyUiTokens.WarmIvory, TextAlignmentOptions.Left);
            TMP_Text availability = Text(null, root, "Availability", string.Empty, string.Empty,
                new Rect(contentX, 57, size.x - contentX, 24), CaptionS,
                LobbyUiTokens.DisabledSurface, TextAlignmentOptions.Left);
            itemName.textWrappingMode = TextWrappingModes.NoWrap;
            itemName.overflowMode = TextOverflowModes.Ellipsis;
            count.textWrappingMode = TextWrappingModes.NoWrap;

            return new LobbyLoadoutItemView
            {
                Root = root.gameObject,
                KeyHint = hint != null ? hint.gameObject : null,
                Icon = icon,
                FallbackIcon = fallback,
                NameLabel = itemName,
                CountLabel = count,
                AvailabilityLabel = availability
            };
        }

        private static Button IconButton(
            LobbyUiView view,
            RectTransform parent,
            string name,
            string iconName,
            string korean,
            string english,
            Rect rect)
        {
            RectTransform root = EmptyRect(parent, name);
            SetRect(root, rect);
            bool danger = iconName == "action-leave";
            RectTransform visual = Panel(root, "Visual", new Rect(0, 0, 48, 48), danger ? Error : WarmIvory, true);
            Outline border = visual.gameObject.AddComponent<Outline>();
            border.effectDistance = new Vector2(2, -2);
            border.effectColor = InkNavy;
            border.enabled = !danger;
            Button button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = visual.GetComponent<Image>();
            button.transition = Selectable.Transition.None;
            RawImage icon = RawIcon(visual, "Icon", new Rect(12, 12, 24, 24));
            icon.texture = iconName != null ? LobbyUiResources.LoadUiIcon(iconName) : null;
            icon.material = LobbyUiResources.LoadIconSilhouetteMaterial();
            icon.color = InkNavy;
            icon.gameObject.SetActive(icon.texture != null);
            TMP_Text label = Text(null, visual, "Glyph", "", "",
                new Rect(0, 0, 48, 48), LabelL, InkNavy, TextAlignmentOptions.Center);
            RectTransform focus = Panel(root, "FocusRing", new Rect(-6, -6, 60, 60), Color.clear);
            AddFrame(focus, new Vector2(60, 60), InkNavy, 4);
            AddFrame(focus, new Vector2(60, 60), PlayfulYellow, 2);
            RectTransform tip = Panel(root, "Tooltip", new Rect(-80, 60, 160, 32), InkNavy);
            Text(view, tip, "AccessibleName", korean, english, new Rect(8, 0, 144, 32), CaptionS, WarmIvory, TextAlignmentOptions.Center);
            var feedback = root.gameObject.AddComponent<LobbyUiButtonFeedback>();
            feedback.Configure(visual, focus.GetComponent<Image>(), null, button, label, border);
            feedback.ConfigureIcon(icon, tip.gameObject, danger);
            UiSfxButtonHook.Attach(button);
            return button;
        }

        /// <summary>테두리. <b>입력을 먹지 않는다</b> — 버튼 위에 얹히므로 켜 두면 클릭이 막힌다.</summary>
        private static void AddEdge(RectTransform parent, Vector2 size, Color color, float stroke)
        {
            AddFrame(parent, size, color, stroke);
            foreach (Image edge in parent.GetComponentsInChildren<Image>())
                if (edge.transform.parent == parent) edge.raycastTarget = false;
        }

        /// <summary>버튼 뒤에 실제로 깔린 색. 투명한 칸은 건너뛰고, 못 찾으면 <c>clear</c>(3D 위)다.</summary>
        private static Color BackdropOf(RectTransform parent)
        {
            for (Transform node = parent; node != null; node = node.parent)
            {
                Image image = node.GetComponent<Image>();
                if (image != null && image.color.a > 0.05f) return image.color;
            }

            return Color.clear;
        }

        /// <summary>두 색이 눈으로 갈리지 않을 만큼 가까운가. <c>clear</c> 쪽은 판단하지 않는다.</summary>
        private static bool Blends(Color fill, Color backdrop)
        {
            if (fill.a < 0.05f || backdrop.a < 0.05f) return false;
            return Mathf.Abs(fill.r - backdrop.r)
                 + Mathf.Abs(fill.g - backdrop.g)
                 + Mathf.Abs(fill.b - backdrop.b) < 0.15f;
        }

        private static void AddFrame(RectTransform parent, Vector2 size, Color color, float stroke)
        {
            Panel(parent, "Top", new Rect(0, 0, size.x, stroke), color);
            Panel(parent, "Bottom", new Rect(0, size.y - stroke, size.x, stroke), color);
            Panel(parent, "Left", new Rect(0, 0, stroke, size.y), color);
            Panel(parent, "Right", new Rect(size.x - stroke, 0, stroke, size.y), color);
        }

        internal static void RefreshLoadoutLayout(LobbyLoadoutItemView item)
        {
            float width = Mathf.Min(280f, Mathf.Max(64f, item.NameLabel.preferredWidth,
                item.CountLabel.preferredWidth, item.AvailabilityLabel.preferredWidth));
            float x = item.NameLabel.rectTransform.anchoredPosition.x;
            RectTransform root = (RectTransform)item.Root.transform;
            root.sizeDelta = new Vector2(x + width, 80);
            foreach (TMP_Text text in new[] { item.NameLabel, item.CountLabel, item.AvailabilityLabel })
                text.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        }

        internal static void RefreshLobbyLayout(LobbyUiView view)
        {
            RectTransform screen = (RectTransform)view.PartyLobbyScreen.transform;
            RectTransform actions = (RectTransform)view.RoleButton.transform.parent;
            // 좁은 화면비에서는 가장자리 HUD 위에 액션 행을 올려 조작 영역 겹침을 막는다.
            float needed = actions.rect.width + 2 * Mathf.Max(((RectTransform)view.WeaponHud.Root.transform).rect.width,
                ((RectTransform)view.SelectedTrapHud.Root.transform).rect.width) + 120;
            actions.anchoredPosition = new Vector2(0, screen.rect.width < needed ? 148 : 24);
        }

        private static RawImage RawIcon(RectTransform parent, string name, Rect rect)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            SetRect(go.GetComponent<RectTransform>(), rect);
            RawImage image = go.GetComponent<RawImage>();
            image.raycastTarget = false;
            return image;
        }

        private static LobbyRadialSegmentGraphic RadialGraphic(RectTransform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(LobbyRadialSegmentGraphic));
            go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>());
            return go.GetComponent<LobbyRadialSegmentGraphic>();
        }

        private static RectTransform EmptyRect(RectTransform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static RectTransform AnchoredEmpty(
            RectTransform parent,
            string name,
            Vector2 anchor,
            Vector2 pivot,
            Vector2 position,
            Vector2 size)
        {
            RectTransform transform = EmptyRect(parent, name);
            SetAnchoredRect(transform, anchor, pivot, position, size);
            return transform;
        }

        private static RectTransform AnchoredPanel(
            RectTransform parent,
            string name,
            Vector2 anchor,
            Vector2 pivot,
            Vector2 position,
            Vector2 size,
            Color color,
            bool raycast = false)
        {
            RectTransform transform = Panel(parent, name, new Rect(0, 0, size.x, size.y), color, raycast);
            SetAnchoredRect(transform, anchor, pivot, position, size);
            return transform;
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
            TMP_Text text = Text(null, viewport, "Text", string.Empty, string.Empty, new Rect(0, 0, rect.width - 32, rect.height), BodyM, LobbyUiTokens.InkNavy, TextAlignmentOptions.MidlineLeft);
            TMP_Text placeholder = Text(view, viewport, "Placeholder", koreanPlaceholder, englishPlaceholder, new Rect(0, 0, rect.width - 32, rect.height), BodyM, LobbyUiTokens.DisabledLabel, TextAlignmentOptions.MidlineLeft);
            placeholder.fontStyle = FontStyles.Normal;
            input.textViewport = viewport;
            input.textComponent = text;
            input.placeholder = placeholder;
            return input;
        }

        // Menu는 큰 텍스트 전용 Component이며 일반 Button의 계층이 아니다.
        private enum ButtonKind { Primary, Secondary, Text, Menu }

        private static Button Button(
            LobbyUiView view, RectTransform parent, string name, string korean, string english,
            Rect rect, ButtonKind kind, out TMP_Text label, bool danger = false)
        {
            bool menu = kind == ButtonKind.Menu;
            if (!menu && (rect.height != ButtonHeight || rect.width < ButtonMinWidth))
                throw new ArgumentException("일반 Button은 높이 56, 최소 너비 160을 사용합니다: " + name);

            GameObject root = new GameObject(name, typeof(RectTransform), typeof(Button));
            root.transform.SetParent(parent, false);
            RectTransform rootRect = root.GetComponent<RectTransform>();
            SetRect(rootRect, rect);
            Color fill = danger ? Error : kind == ButtonKind.Primary ? InkNavy :
                kind == ButtonKind.Secondary ? WarmIvory : Color.clear;
            Color labelColor = danger ? InkNavy :
                menu || kind == ButtonKind.Primary ? WarmIvory : InkNavy;
            RectTransform visual = Panel(rootRect, "Visual", new Rect(0, 0, rect.width, rect.height), fill, true);
            Outline outline = visual.gameObject.AddComponent<Outline>();
            outline.effectColor = InkNavy;
            outline.effectDistance = new Vector2(2, -2);
            outline.enabled = kind == ButtonKind.Secondary;

            // 채움이 부모 배경과 비슷하면 가장자리가 사라져 버튼으로 보이지 않는다.
            // Panel_JoinRoom(InkNavy 92%) 위의 Primary(InkNavy)가 그랬다 —
            // 「참가」가 채움 없는 맨 글자로 떠서, 아이보리로 꽉 찬 「시작 화면으로」(Secondary)보다
            // 주 행동이 약해 보였다. 승인 시안은 같은 남색 버튼을 아이보리 카드 위에 올려 대비를 얻는데,
            // 배경만 바뀌고 버튼 색이 그대로 왔다.
            //
            // 색을 바꾸면 다른 자리의 Primary 까지 흔들린다. 라벨과 같은 색 테두리를 둘러
            // 어디에 놓이든 버튼 모양이 남게 하고, 섞이지 않는 자리는 건드리지 않는다.
            if (Blends(fill, BackdropOf(parent)))
                AddEdge(visual, new Vector2(rect.width, rect.height), labelColor, 2);

            // Ring과 화살표는 독립 Layer이며 입력과 Layout에 관여하지 않는다.
            RectTransform focus = Panel(rootRect, "FocusRing", new Rect(-6, -6, rect.width + 12, rect.height + 12), Color.clear);
            Color ringColor = danger ? InkNavy : PlayfulYellow;
            if (parent.name == "Bar_LobbyActions") AddFrame(focus, new Vector2(rect.width + 12, rect.height + 12), InkNavy, 4);
            Panel(focus, "Top", new Rect(0, 0, rect.width + 12, 2), ringColor);
            Panel(focus, "Bottom", new Rect(0, rect.height + 10, rect.width + 12, 2), ringColor);
            Panel(focus, "Left", new Rect(0, 0, 2, rect.height + 12), ringColor);
            Panel(focus, "Right", new Rect(rect.width + 10, 0, 2, rect.height + 12), ringColor);

            RectTransform hover = null;
            if (!danger)
            {
                hover = Panel(visual, "HoverArrow", new Rect(6, rect.height / 2 - 6, 12, 12), Color.clear);
                if (parent.name == "Bar_LobbyActions")
                    RawIcon(hover, "Artwork", new Rect(0, 0, 12, 12)).texture = LobbyUiResources.LoadUiIcon("button-hover-arrow");
                else
                {
                    RectTransform upper = Panel(hover, "Upper", new Rect(1, 0, 9, 3), PlayfulYellow);
                    upper.localRotation = Quaternion.Euler(0, 0, -35);
                    RectTransform lower = Panel(hover, "Lower", new Rect(1, 10, 9, 3), PlayfulYellow);
                    lower.localRotation = Quaternion.Euler(0, 0, 35);
                }
            }
            label = Text(view, visual, "Label", korean, english,
                new Rect(ButtonPadding, 0, rect.width - ButtonPadding * 2, rect.height),
                menu ? DisplayL : LabelL, labelColor, menu ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Midline);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            Button button = root.GetComponent<Button>();
            button.targetGraphic = visual.GetComponent<Image>();
            // 기본 Tint와 중복 적용하지 않고 Disabled의 글자·면·테두리 색을 각각 제어한다.
            button.transition = Selectable.Transition.None;
            root.AddComponent<LobbyUiButtonFeedback>().Configure(visual, focus.GetComponent<Image>(),
                hover != null ? hover.GetComponent<Image>() : null, button, label, outline);
            UiSfxButtonHook.Attach(button);
            return button;
        }

        private static TMP_Text Text(
            LobbyUiView view,
            RectTransform parent,
            string name,
            string korean,
            string english,
            Rect rect,
            TypeStyle typography,
            Color color,
            TextAlignmentOptions alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            SetRect(go.GetComponent<RectTransform>(), rect);

            TextMeshProUGUI label = go.GetComponent<TextMeshProUGUI>();
            label.text = korean;
            label.fontSize = typography.Size;
            label.enableAutoSizing = false;
            label.color = color;
            label.alignment = alignment;
            label.fontStyle = FontStyles.Normal;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            label.font = LobbyUiResources.LoadFont(typography.Face);
            // 별도의 실제 Weight 파일을 사용하므로 TMP의 합성 Bold를 적용하지 않는다.
            label.fontWeight = (FontWeight)typography.Weight;
            float scale = typography.Size / label.font.faceInfo.pointSize * label.font.faceInfo.scale;
            // TMP lineSpacing은 em 백분율 보정값이다. 설계 행 높이를 그대로 넣지 않는다.
            label.lineSpacing = (typography.LineHeight - label.font.faceInfo.lineHeight * scale)
                / (typography.Size * 0.01f);
            label.paragraphSpacing = 0;
            label.richText = false;

            if (view != null)
            {
                view.AddLocalized(label, korean, english);
            }

            return label;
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

        private static void SetAnchoredRect(
            RectTransform transform,
            Vector2 anchor,
            Vector2 pivot,
            Vector2 position,
            Vector2 size)
        {
            transform.anchorMin = anchor;
            transform.anchorMax = anchor;
            transform.pivot = pivot;
            transform.anchoredPosition = position;
            transform.sizeDelta = size;
        }
    }
}
