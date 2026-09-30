using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static GetOut.UI.PersonalStatusHudElements;

namespace GetOut.UI
{
    /// <summary>
    /// 전체 경기 종료 뒤의 최소 결과 화면. 승인본은
    /// <c>docs/ui_ux/styleframes/GetOut_AlphaResult_v1_spec.md</c> 와 같은 폴더의 시안 8장이다.
    ///
    /// <para>
    /// <b>게임 화면 위에 겹치는 HUD 가 아니라 전용 화면이다.</b> 배경은 Ink Navy 단색이고
    /// 그 위에 Warm Ivory 패널이 놓인다 — 시안이 그렇게 승인됐다.
    /// </para>
    ///
    /// <para>
    /// <b>스스로 닫히거나 행동을 자동 실행하지 않는다</b>(§5). 승패도 계산하지 않는다 —
    /// 생존 인원·관전 목록으로 추론하지 않고 공급된 문구를 그대로 그린다(§2).
    /// </para>
    ///
    /// <para>
    /// <b>비-Host 에게 비활성 복귀 버튼을 보여주지 않는다.</b> 누를 수 없는 버튼 대신 기다림
    /// 문장을 둔다 — 버튼이 보이면 눌러 보게 되고, 안 눌리면 고장으로 읽힌다.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ResultScreenView : MonoBehaviour
    {
        private const float PanelX = 400, PanelY = 180, PanelW = 1120, PanelH = 716, Pad = 32;

        /// 다음 행동 묶음의 세로 위치. 결과가 있으면 개인 카드 아래(-498),
        /// 없으면 <b>개인 카드가 섰을 자리(-300)</b>로 올라온다.
        /// 패널 치수는 승인본 값이라 건드리지 않고, 안에서만 메운다.
        private const float NextBlockY = -498, NextBlockYNoResult = -300;
        private const float CardW = PanelW - Pad * 2, CardH = 140;
        private const float StatisticsHeight = 92;
        // 나가기 확인창. <b>높이는 본문에 따라 갈린다</b> — 승인 QA 기록:
        // 「640px 폭이며 본문에 따라 Host 264px / 참가자 236px 높이로 늘어난다」.
        // Host 에게만 붙는 영향 안내 한 줄만큼 차이가 난다. 고정 높이로 두면 Host 는 본문이 끼고
        // 참가자는 아래가 빈다 — 둘 다 승인본과 다른 화면이다.
        private const float DialogW = 640, DialogHostH = 264, DialogGuestH = 236;

        /// 버튼 아래 여백. <b>창 높이가 갈려도 이 값은 같다</b> — 버튼을 창 아래에서 재어 놓는다.
        private const float DialogFoot = 28, DialogButtonH = 48;

        private IResultScreenSource _source;
        private bool _subscribed, _built;
        private long _painted = -1;

        private RectTransform _root, _panel, _hostBlock, _waitBlock, _dialog, _failureBand, _personalCard;
        private CanvasGroup _screenGroup, _backdropGroup, _dialogGroup;
        private TMP_Text _failureTitle, _failureBody;
        private TMP_Text _contextLabel, _endedLabel, _outcomeLabel, _reasonLabel,
                         _roleCaption, _nicknameLabel, _personalTitle, _personalLabel,
                         _returnTitle, _returnBody, _waitTitle, _waitBody, _leaveNotice,
                         _dialogTitle, _dialogImpact, _dialogBody;
        private RawImage _outcomeEmblem, _roleBadge;
        private RectTransform _statistics;
        private readonly TMP_Text[] _statTitles = new TMP_Text[3], _statValues = new TMP_Text[3];

        public Canvas HudCanvas { get; private set; }
        public Button ReturnButton { get; private set; }
        public Button LeaveButton { get; private set; }
        public Button CancelButton { get; private set; }
        public Button ConfirmButton { get; private set; }

        /// <summary>검사기가 읽는 화면 요약.</summary>
        public string AccessibleText { get; private set; } = string.Empty;

        private void Awake() => Build();
        private void OnEnable() { Build(); Subscribe(); Repaint(true); }
        private void OnDisable() => Unsubscribe();
        private void OnDestroy() => Unsubscribe();

        public void Bind(IResultScreenSource source)
        {
            Build();
            if (ReferenceEquals(_source, source)) { Repaint(true); return; }
            Unsubscribe();
            _source = source;
            Subscribe();
            Repaint(true);
        }

        private void Subscribe()
        {
            if (_subscribed || _source == null || !isActiveAndEnabled) return;
            _source.Changed += OnChanged;
            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _source.Changed -= OnChanged;
            _subscribed = false;
        }

        private void OnChanged() => Repaint(false);
        private void LateUpdate() => Repaint(false);

        // --- 그리기 ---

        private void Repaint(bool force)
        {
            if (!_built) return;
            var s = _source?.CurrentSnapshot;
            if (s == null || !s.IsShown)
            {
                SetVisible(false);
                AccessibleText = "hidden";
                return;
            }
            SetVisible(true);

            long fingerprint = Fingerprint(s);
            if (!force && fingerprint == _painted) return;
            _painted = fingerprint;

            _contextLabel.text = Text(ResultScreenTextKeys.Context) + " · " +
                Text(s.IsHost ? ResultScreenTextKeys.ContextHost : ResultScreenTextKeys.ContextParticipant);
            _endedLabel.text = Text(ResultScreenTextKeys.MatchEnded);

            // 결과가 없으면 승패·이유·상징과 개인 카드를 통째로 내린다.
            // <b>빈 문자열을 큰 제목 자리에 두지 않는다</b> — 비어 보이는 것과 없는 것은 다르다.
            _outcomeLabel.gameObject.SetActive(s.HasResult);
            _outcomeEmblem.gameObject.SetActive(s.HasResult);
            _personalCard.gameObject.SetActive(s.HasResult);
            _outcomeLabel.text = s.Outcome ?? string.Empty;
            _reasonLabel.text = s.Reason ?? string.Empty;
            _reasonLabel.gameObject.SetActive(s.HasResult && !string.IsNullOrEmpty(s.Reason));

            // 실패 배너. 결과가 오면 공급 쪽이 실패를 지우므로 둘이 같이 서지 않는다.
            _failureBand.gameObject.SetActive(s.HasFailure);
            if (s.HasFailure)
            {
                _failureTitle.text = Text(ResultScreenTextKeys.FailureTitle);
                _failureBody.text = s.FailureText;
            }

            // 개인 결과 카드. 역할 뱃지는 Host 여부와 무관하다 — 도둑/집주인만 가른다.
            _roleCaption.text = Text(s.IsThief ? ResultScreenTextKeys.RoleThief : ResultScreenTextKeys.RoleHomeowner)
                                + " · " + Text(ResultScreenTextKeys.RoleYou);

            _roleBadge.texture = LobbyUiResources.LoadUiIcon(s.IsThief ? "role-thief-standard" : "role-homeowner-standard");
            _nicknameLabel.text = s.Nickname ?? string.Empty;
            _personalTitle.text = Text(ResultScreenTextKeys.PersonalTitle);
            _personalLabel.text = s.PersonalOutcome ?? string.Empty;

            bool showStatistics = s.HasResult && s.HasStatistics;
            _statistics.gameObject.SetActive(showStatistics);
            _personalCard.sizeDelta = new Vector2(CardW, CardH + (showStatistics ? StatisticsHeight : 0));
            if (showStatistics)
            {
                _statTitles[0].text = Text(s.IsThief ? ResultScreenTextKeys.StatisticsRestrained : ResultScreenTextKeys.StatisticsRestrain);
                _statValues[0].text = s.RestraintCount ?? string.Empty;
                _statTitles[1].text = Text(ResultScreenTextKeys.StatisticsRescue);
                _statValues[1].text = s.RescueCount ?? string.Empty;
                _statTitles[2].text = Text(ResultScreenTextKeys.StatisticsAtEnd);
                _statValues[2].text = s.RestrainedAtEnd ?? string.Empty;
                for (int i = 1; i < 3; i++)
                {
                    _statTitles[i].gameObject.SetActive(s.IsThief);
                    _statValues[i].gameObject.SetActive(s.IsThief);
                }
            }

            // Host 만 전원 복귀 묶음을 갖는다. 비-Host 는 기다림 문장으로 대체한다.
            _hostBlock.gameObject.SetActive(s.IsHost);
            _waitBlock.gameObject.SetActive(!s.IsHost);
            // 결과가 없으면 개인 카드가 빠져 가운데가 통째로 빈다. 묶음을 그 자리로 올려 메운다.
            float nextY = s.HasResult ? NextBlockY : NextBlockYNoResult;
            if (showStatistics) { nextY -= StatisticsHeight; }
            Place(_hostBlock, Pad, nextY, CardW, 120);
            Place(_waitBlock, Pad, nextY, CardW, 120);
            if (s.IsHost)
            {
                _returnTitle.text = Text(ResultScreenTextKeys.ReturnTitle);
                _returnBody.text = Text(ResultScreenTextKeys.ReturnBody);
                InGameMenuElements.ButtonLabel(ReturnButton).text = Text(ResultScreenTextKeys.ReturnAction);
            }
            else
            {
                _waitTitle.text = Text(ResultScreenTextKeys.WaitingTitle);
                _waitBody.text = Text(ResultScreenTextKeys.WaitingBody);
            }

            _leaveNotice.text = Text(ResultScreenTextKeys.LeaveNotice);
            InGameMenuElements.ButtonLabel(LeaveButton).text = Text(ResultScreenTextKeys.LeaveAction);

            // 확인창이 열린 동안 배경 버튼은 입력을 받지 않는다(§5).
            ReturnButton.interactable = s.IsHost && s.CanReturnParty && !s.ConfirmOpen;
            LeaveButton.interactable = s.CanLeave && !s.ConfirmOpen;

            PaintDialog(s);
            BuildAccessible(s);
        }

        private void PaintDialog(ResultScreenSnapshot s)
        {
            _backdropGroup.alpha = s.ConfirmOpen ? 1 : 0;
            _backdropGroup.blocksRaycasts = s.ConfirmOpen;
            _dialogGroup.alpha = s.ConfirmOpen ? 1 : 0;
            _dialogGroup.interactable = s.ConfirmOpen;
            _dialogGroup.blocksRaycasts = s.ConfirmOpen;
            if (!s.ConfirmOpen) return;

            _dialogTitle.text = Text(ResultScreenTextKeys.ConfirmTitle);
            // Host 에게만 영향 안내를 덧붙이고, 공통 본문은 둘 다 본다(§4).
            _dialogImpact.gameObject.SetActive(s.IsHost);
            if (s.IsHost) _dialogImpact.text = Text(ResultScreenTextKeys.ConfirmHostImpact);
            _dialogBody.text = Text(ResultScreenTextKeys.ConfirmBody);
            // 영향 안내가 없으면 공통 본문이 그 자리로 올라오고, 창도 그만큼 줄어든다(승인 QA 264/236).
            Place(_dialogBody.rectTransform, Pad, s.IsHost ? -136 : -104, DialogW - Pad * 2, Box(18));
            _dialog.sizeDelta = new Vector2(DialogW, s.IsHost ? DialogHostH : DialogGuestH);
            PlaceDialogButtons(s.IsHost);
            InGameMenuElements.ButtonLabel(CancelButton).text = Text(ResultScreenTextKeys.ConfirmCancel);
            InGameMenuElements.ButtonLabel(ConfirmButton).text = Text(ResultScreenTextKeys.LeaveAction);
        }

        /// <summary>
        /// 확인 버튼 둘을 창 아래에서 재어 놓는다.
        ///
        /// <para>
        /// <b>창 높이가 갈리므로 버튼을 고정 y 로 둘 수 없다.</b> 고정해 두면 참가자 창에서
        /// 버튼이 창 밖으로 28px 밀려난다 — 잘린 채로 눌리지 않는 버튼이 된다.
        /// 영문 라벨(Leave match 132px)이 들어가야 하고 Action 라벨은 좌우 24px 여백을 쓴다.
        /// </para>
        /// </summary>
        private void PlaceDialogButtons(bool isHost)
        {
            float y = -((isHost ? DialogHostH : DialogGuestH) - DialogFoot - DialogButtonH);
            Place((RectTransform)CancelButton.transform, DialogW - Pad - 416, y, 200, DialogButtonH);
            Place((RectTransform)ConfirmButton.transform, DialogW - Pad - 200, y, 200, DialogButtonH);
        }

        private void SetVisible(bool shown)
        {
            _screenGroup.alpha = shown ? 1 : 0;
            _screenGroup.interactable = shown;
            _screenGroup.blocksRaycasts = shown;
            if (!shown) _painted = -1;
        }

        private void BuildAccessible(ResultScreenSnapshot s)
        {
            if (s.ConfirmOpen)
            {
                AccessibleText = $"confirm | {_dialogTitle.text} | impact={s.IsHost}";
                return;
            }

            // 결과가 없는 화면은 결과가 있는 화면과 요약이 달라야 한다 —
            // 같으면 검사 보고가 「빈 결과를 그렸다」와 「결과가 없어 안 그렸다」를 못 가른다.
            string head = s.HasResult
                ? $"{s.Outcome} | {s.Reason} | {_roleCaption.text} {s.Nickname} · {s.PersonalOutcome}"
                : "no-result";
            // 실패 종류·시도 횟수는 화면에 없고 여기에만 남는다.
            string failure = s.HasFailure ? $" | failure={s.FailureDetail}" : string.Empty;
            if (s.HasResult && s.HasStatistics)
            {
                head += $" | {_statTitles[0].text}: {s.RestraintCount}";
                if (s.IsThief) { head += $" | {_statTitles[1].text}: {s.RescueCount} | {_statTitles[2].text}: {s.RestrainedAtEnd}"; }
            }

            AccessibleText = $"{_contextLabel.text} | {_endedLabel.text} | {head}{failure} | " +
                             (s.IsHost ? $"return={ReturnButton.interactable}" : "waiting") +
                             $" | leave={LeaveButton.interactable}";
        }

        private static long Fingerprint(ResultScreenSnapshot s)
        {
            unchecked
            {
                long hash = 17;
                hash = hash * 31 + (s.Outcome?.GetHashCode() ?? 0);
                hash = hash * 31 + (s.Reason?.GetHashCode() ?? 0);
                hash = hash * 31 + (s.Nickname?.GetHashCode() ?? 0);
                hash = hash * 31 + (s.PersonalOutcome?.GetHashCode() ?? 0);
                hash = hash * 31 + (s.HasStatistics ? 1 : 0);
                hash = hash * 31 + (s.RestraintCount?.GetHashCode() ?? 0);
                hash = hash * 31 + (s.RescueCount?.GetHashCode() ?? 0);
                hash = hash * 31 + (s.RestrainedAtEnd?.GetHashCode() ?? 0);
                hash = hash * 31 + (s.IsThief ? 1 : 0);
                hash = hash * 31 + (s.IsHost ? 1 : 0);
                hash = hash * 31 + (s.CanReturnParty ? 1 : 0);
                hash = hash * 31 + (s.CanLeave ? 1 : 0);
                hash = hash * 31 + (s.ConfirmOpen ? 1 : 0);
                hash = hash * 31 + (s.HasResult ? 1 : 0);
                hash = hash * 31 + (s.FailureText?.GetHashCode() ?? 0);
                hash = hash * 31 + (s.FailureDetail?.GetHashCode() ?? 0);
                return hash;
            }
        }

        private string Text(string key) => _source?.Format(key) ?? string.Empty;

        // --- 구성 ---

        /// <summary>
        /// 글꼴 줄 높이를 담는 칸 높이. <b>승인 행간을 그대로 칸 높이로 쓰면 글자가 사라진다</b> —
        /// TMP 가 세로가 모자란 줄을 Ellipsis 로 통째로 버려서 배경만 남는다. 행간은 그대로 두고 칸만 키운다.
        /// </summary>
        private static float Box(int fontSize) => Mathf.Ceil(fontSize * 1.6f);

        private static TMP_Text Line(string name, Transform parent, int size, LobbyUiTokens.FontFace face,
            Color color, float lineHeight, float x, float y, float w,
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var label = InGameMenuElements.Text(name, parent, size, face, color, lineHeight);
            Place(label.rectTransform, x, y, w, Box(size));
            label.alignment = align;
            return label;
        }

        private void Build()
        {
            if (_built) return;
            _built = true;

            var canvasObject = new GameObject("ResultScreenCanvas", typeof(RectTransform));
            canvasObject.transform.SetParent(transform, false);
            HudCanvas = canvasObject.AddComponent<Canvas>();
            HudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // 인게임 메뉴(60)보다 위. 경기가 끝난 전용 화면이라 메뉴가 덮으면 안 된다.
            HudCanvas.sortingOrder = 70;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            canvasObject.AddComponent<GraphicRaycaster>();

            _root = (RectTransform)canvasObject.transform;
            _screenGroup = _root.gameObject.AddComponent<CanvasGroup>();
            // 전용 화면이므로 게임 화면을 완전히 덮는다.
            _root.gameObject.AddComponent<Image>().color = LobbyUiTokens.InkNavy;

            BuildTopBar();
            BuildPanel();
            BuildLeaveBand();
            BuildDialog();
            SetVisible(false);
        }

        private void BuildTopBar()
        {
            var wordmark = Line("Wordmark", _root, 40, LobbyUiTokens.FontFace.BlackHanRegular,
                LobbyUiTokens.WarmIvory, 48, 64, -44, 400);
            wordmark.text = "GETOUT";   // 제품명. 번역 대상이 아니다.
            _contextLabel = Line("Context", _root, 20, LobbyUiTokens.FontFace.NotoBold,
                LobbyUiTokens.WarmIvory, 26, 1456, -52, 400, TextAlignmentOptions.MidlineRight);
        }

        private void BuildPanel()
        {
            _panel = Rect("ResultPanel", _root, PanelX, -PanelY, PanelW, PanelH);
            Panel(_panel, LobbyUiTokens.WarmIvory);

            _endedLabel = Line("MatchEnded", _panel, 20, LobbyUiTokens.FontFace.NotoMedium,
                LobbyUiTokens.DisabledLabel, 26, Pad, -Pad, 600);
            _outcomeLabel = Line("Outcome", _panel, 56, LobbyUiTokens.FontFace.BlackHanRegular,
                LobbyUiTokens.InkNavy, 64, Pad, -78, 800);
            _reasonLabel = Line("Reason", _panel, 26, LobbyUiTokens.FontFace.NotoBold,
                LobbyUiTokens.InkNavy, 34, Pad, -172, 800);
            // 반출 여부와 종료 이유를 합친 영문도 개인 카드 위의 여백에서 읽을 수 있게 한다.
            _reasonLabel.textWrappingMode = TextWrappingModes.Normal;
            _reasonLabel.alignment = TextAlignmentOptions.TopLeft;
            _reasonLabel.rectTransform.sizeDelta = new Vector2(800, 100);

            // 경기 결과 쪽 상징은 집주인이다(승인본 §3 「집주인 상징」). 내 역할과 다른 값이다.
            _outcomeEmblem = Icon("OutcomeEmblem", _panel, "role-homeowner-standard");
            Place(_outcomeEmblem.rectTransform, PanelW - Pad - 96, -84, 96, 96);

            BuildPersonalCard();
            BuildFailureBand();

            _hostBlock = Rect("HostBlock", _panel, Pad, NextBlockY, CardW, 120);
            _returnTitle = Line("ReturnTitle", _hostBlock, 22, LobbyUiTokens.FontFace.NotoBold,
                LobbyUiTokens.InkNavy, 28, 0, 0, 620);
            _returnBody = Line("ReturnBody", _hostBlock, 18, LobbyUiTokens.FontFace.NotoRegular,
                LobbyUiTokens.DisabledLabel, 28, 0, -42, 620);
            ReturnButton = InGameMenuElements.Action("ReturnParty", _hostBlock, () => _source?.RequestPartyReturn(), primary: true);
            Place((RectTransform)ReturnButton.transform, CardW - 392, -4, 392, 56);

            // 참가자 묶음 — 버튼이 없다. 기다림은 행동이 아니다.
            _waitBlock = Rect("WaitBlock", _panel, Pad, NextBlockY, CardW, 120);
            _waitTitle = Line("WaitingTitle", _waitBlock, 22, LobbyUiTokens.FontFace.NotoBold,
                LobbyUiTokens.InkNavy, 28, 0, 0, CardW);
            _waitBody = Line("WaitingBody", _waitBlock, 18, LobbyUiTokens.FontFace.NotoRegular,
                LobbyUiTokens.DisabledLabel, 28, 0, -42, CardW);
        }

        private void BuildPersonalCard()
        {
            var card = Rect("PersonalCard", _panel, Pad, -300, CardW, CardH);
            _personalCard = card;
            Panel(card, LobbyUiTokens.InkNavy);

            _roleBadge = Icon("RoleBadge", card, "role-thief-standard");
            Place(_roleBadge.rectTransform, Pad, -42, 56, 56);

            _roleCaption = Line("RoleCaption", card, 16, LobbyUiTokens.FontFace.NotoRegular,
                LobbyUiTokens.DisabledSurface, 22, Pad + 72, -32, 400);
            // 닉네임은 사용자 입력이라 길다. 말줄임은 Label 기본값(NoWrap + Ellipsis)이 처리한다.
            _nicknameLabel = Line("Nickname", card, 24, LobbyUiTokens.FontFace.NotoBold,
                LobbyUiTokens.WarmIvory, 30, Pad + 72, -62, 560);

            _personalTitle = Line("PersonalTitle", card, 16, LobbyUiTokens.FontFace.NotoRegular,
                LobbyUiTokens.DisabledSurface, 22, CardW - Pad - 300, -32, 300, TextAlignmentOptions.MidlineRight);
            _personalLabel = Line("PersonalOutcome", card, 28, LobbyUiTokens.FontFace.NotoBold,
                LobbyUiTokens.WarmIvory, 34, CardW - Pad - 300, -60, 300, TextAlignmentOptions.MidlineRight);

            _statistics = Rect("Statistics", card, Pad, -CardH, CardW - Pad * 2, StatisticsHeight);
            float column = (CardW - Pad * 2) / 3;
            for (int i = 0; i < 3; i++)
            {
                _statTitles[i] = Line("StatisticTitle" + i, _statistics, 16, LobbyUiTokens.FontFace.NotoRegular,
                    LobbyUiTokens.DisabledSurface, 22, column * i, 0, column - 16);
                _statValues[i] = Line("StatisticValue" + i, _statistics, 24, LobbyUiTokens.FontFace.NotoBold,
                    LobbyUiTokens.WarmIvory, 30, column * i, -28, column - 16);
            }
            _statistics.gameObject.SetActive(false);
        }

        /// <summary>
        /// 게시 실패 배너. <b>승패가 서던 자리에 선다</b> — 결과가 없을 때만 뜨므로 그 자리가 비어 있고,
        /// 사용자가 「경기 끝」 다음으로 눈을 두는 곳도 거기다.
        ///
        /// <para>
        /// 배경을 깔지 않는다. 경고색 띠를 두르면 <b>패배나 오류로 읽힌다</b> — 이것은 진단이고,
        /// 늦게라도 결과가 오면 그대로 사라진다. 계약이 「패배 판정이 아니다」라고 못박아 둔 값이다.
        /// </para>
        /// </summary>
        private void BuildFailureBand()
        {
            _failureBand = Rect("FailureBand", _panel, Pad, -78, 800, 120);
            _failureTitle = Line("FailureTitle", _failureBand, 32, LobbyUiTokens.FontFace.NotoBold,
                LobbyUiTokens.InkNavy, 40, 0, 0, 800);
            _failureBody = Line("FailureBody", _failureBand, 20, LobbyUiTokens.FontFace.NotoRegular,
                LobbyUiTokens.DisabledLabel, 26, 0, -52, 800);
            _failureBand.gameObject.SetActive(false);
        }

        /// 개인 나가기는 패널 안의 전원 복귀와 <b>공간적으로 분리</b>한다(승인본 §2).
        private void BuildLeaveBand()
        {
            _leaveNotice = Line("LeaveNotice", _root, 18, LobbyUiTokens.FontFace.NotoRegular,
                LobbyUiTokens.DisabledSurface, 28, PanelX, -952, 820);
            LeaveButton = InGameMenuElements.Action("LeaveMatch", _root, () => _source?.OpenLeaveConfirm());
            Place((RectTransform)LeaveButton.transform, PanelX + PanelW - 224, -940, 224, 56);
        }

        private void BuildDialog()
        {
            var backdrop = Rect("ConfirmBackdrop", _root, 0, 0, 0, 0);
            Stretch(backdrop);
            // 승인된 모달 배경 60% 불투명. 배경 클릭으로 닫거나 실행하지 않고 입력만 막는다(§5).
            backdrop.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .6f);
            _backdropGroup = backdrop.gameObject.AddComponent<CanvasGroup>();
            _backdropGroup.alpha = 0;

            // 큰 쪽(Host)으로 세워 두고 실제 높이는 PaintDialog 가 본문에 맞춰 정한다.
            _dialog = Rect("ConfirmDialog", _root, 0, 0, DialogW, DialogHostH);
            _dialog.anchorMin = _dialog.anchorMax = _dialog.pivot = new Vector2(.5f, .5f);
            _dialog.anchoredPosition = Vector2.zero;
            Panel(_dialog, LobbyUiTokens.WarmIvory);
            _dialogGroup = _dialog.gameObject.AddComponent<CanvasGroup>();
            _dialogGroup.alpha = 0;

            _dialogTitle = Line("ConfirmTitle", _dialog, 28, LobbyUiTokens.FontFace.NotoBold,
                LobbyUiTokens.InkNavy, 34, Pad, -Pad, DialogW - Pad * 2);
            _dialogImpact = Line("ConfirmImpact", _dialog, 18, LobbyUiTokens.FontFace.NotoRegular,
                LobbyUiTokens.DisabledLabel, 28, Pad, -104, DialogW - Pad * 2);
            _dialogBody = Line("ConfirmBody", _dialog, 18, LobbyUiTokens.FontFace.NotoRegular,
                LobbyUiTokens.DisabledLabel, 28, Pad, -136, DialogW - Pad * 2);

            // 취소가 안전 행동이고 초기 초점이다(§5). 가로 배치, 취소가 왼쪽.
            CancelButton = InGameMenuElements.Action("ConfirmCancel", _dialog, () => _source?.CancelLeaveConfirm());
            UiSfxButtonHook.MarkBack(CancelButton);
            ConfirmButton = InGameMenuElements.Action("ConfirmLeave", _dialog, () => _source?.ConfirmLeave(), danger: true);
            PlaceDialogButtons(true);
            InGameMenuElements.Cycle(CancelButton, ConfirmButton);
        }

        /// <summary>확인창이 열린 프레임에 취소로 초점을 준다(§5). Runtime 이 EventSystem 을 쥔 뒤 부른다.</summary>
        public void FocusCancel()
        {
            if (CancelButton != null && CancelButton.IsInteractable())
                EventSystem.current?.SetSelectedGameObject(CancelButton.gameObject);
        }

        /// <summary>확인창이 닫힌 뒤 호출한 나가기 버튼으로 초점을 돌린다(§5).</summary>
        public void FocusLeave()
        {
            if (LeaveButton != null && LeaveButton.IsInteractable())
                EventSystem.current?.SetSelectedGameObject(LeaveButton.gameObject);
        }
    }
}
