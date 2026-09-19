using System;
using System.Collections.Generic;
using GetOut.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static GetOut.UI.PersonalStatusHudElements;
using static GetOut.UI.InGameMenuElements;

namespace GetOut.UI
{
    [DisallowMultipleComponent]
    public sealed class InGameMenuView : MonoBehaviour
    {
        private IInGameMenuSource _source;
        private InGameMenuSnapshot _snapshot;
        private bool _subscribed, _requestSent, _settingsVisible;
        private bool _settingsTransition;
        private float _settingsWidth = 440;
        private int? _focusScene;
        private int _lastBackFrame = -1, _confirmationFrame = -1;
        private InGameMenuAction _confirmation;
        private RectTransform _overlay, _panel, _warning, _modal, _dialog, _scrollContent;
        private CanvasGroup _overlayGroup, _panelGroup, _menuInput, _modalInput;
        private Image _dim;
        private TMP_Text _title, _warningLabel, _key, _close, _dialogTitle, _dialogBody;
        private ScrollRect _scroll;
        private double _motionAt;
        private float _fromAlpha, _alpha, _duration;
        public Canvas HudCanvas { get; private set; }
        public Button ContinueButton { get; private set; }
        public Button SettingsButton { get; private set; }
        public Button LeaveButton { get; private set; }
        public Button QuitButton { get; private set; }
        public Button CancelButton { get; private set; }
        public Button ConfirmButton { get; private set; }
        public bool IsOpen { get; private set; }
        public bool ConfirmationVisible => _confirmation != InGameMenuAction.None;
        public bool SettingsVisible => _settingsVisible;
        public float PanelAlpha => _alpha;
        public string AccessibleText { get; private set; } = "";
        // 전체 HUD 조립자가 오른쪽 HUD를 가리고 최신 스냅샷으로 복원할 수 있는 신호다.
        public event Action<bool> OpenChanged;

        private void Awake() => Build();
        private void OnEnable() { Build(); Subscribe(); Refresh(); }
        private void OnDisable() { Unsubscribe(); ForceClosed(); }
        private void OnDestroy() { Unsubscribe(); ReleaseFocus(); }
        public void Bind(IInGameMenuSource source)
        {
            Build();
            if (ReferenceEquals(source, _source)) { Refresh(); return; }
            Unsubscribe(); ForceClosed(); _source = source; _snapshot = default; Subscribe(); Refresh();
        }
        private void Subscribe()
        { if (_source == null || _subscribed || !isActiveAndEnabled) return; _source.Changed += Refresh; _subscribed = true; }
        private void Unsubscribe()
        { if (!_subscribed) return; _source.Changed -= Refresh; _subscribed = false; }
        private bool CurrentAllowed()
        {
            if (!isActiveAndEnabled || _source == null) return false;
            var now = _source.CurrentSnapshot;
            return now.Available && now.InputEnabled && now.InputSceneHandle.HasValue &&
                now.InputSceneHandle == _snapshot.InputSceneHandle && now.ContextId == _snapshot.ContextId && now.PolicyRevision == _snapshot.PolicyRevision;
        }
        public void Open()
        {
            Refresh(); if (IsOpen || !CurrentAllowed()) return;
            IsOpen = true; _settingsVisible = false; _requestSent = false;
            AcquireFocus(); BeginMotion(); _scroll.verticalNormalizedPosition = 1;
            Refresh(); Select(ContinueButton); OpenChanged?.Invoke(true);
        }
        public void Close()
        {
            if (!IsOpen || _requestSent) return;
            IsOpen = false; _settingsVisible = false; _confirmation = InGameMenuAction.None;
            BeginMotion(); Refresh(); ClearSelection(); OpenChanged?.Invoke(false);
            // Gameplay 포커스는 퇴장 Fade가 끝난 뒤 반환한다.
        }
        public void HandleBack()
        {
            if (_lastBackFrame == Time.frameCount || !CurrentAllowed()) return;
            _lastBackFrame = Time.frameCount;
            if (!IsOpen) { UiSfxPlayer.Play(UiSfxCue.Click); Open(); return; }
            if (_requestSent || _settingsVisible || _settingsTransition) return;
            UiSfxPlayer.Play(UiSfxCue.Back);
            if (ConfirmationVisible) CancelConfirmation(); else Close();
        }
        // 설정 최상위 Back/Esc만 이 경계를 호출한다. 설정 내부 모달은 S383이 먼저 소비한다.
        public void SetSettingsVisible(bool visible)
        {
            if (!IsOpen || _requestSent || ConfirmationVisible || (visible && !CurrentAllowed())) return;
            _settingsVisible = visible; Refresh();
            if (!visible) Select(SettingsButton); else ClearSelection();
        }
        public void RequestSettings()
        {
            if (!IsOpen || _settingsVisible || ConfirmationVisible || !CurrentAllowed() || !_source.CurrentSnapshot.Allows(InGameMenuAction.Settings)) return;
            _source.Request(InGameMenuAction.Settings);
        }
        // S383 전환 중 콘텐츠만 교차 표시하며 두 화면의 입력을 동시에 허용하지 않는다.
        public void SetSettingsTransition(bool active, float contentAlpha = 1, float panelWidth = 440)
        {
            _settingsTransition = active; _settingsWidth = active ? panelWidth : 440;
            _menuInput.alpha = active ? contentAlpha : 1; Refresh();
        }
        public void RequestLeave() => OpenConfirmation(InGameMenuAction.LeaveMatch);
        public void RequestQuit() => OpenConfirmation(InGameMenuAction.QuitGame);
        // 서비스 호출 자체가 실패한 경우에만 현재 확인창을 재시도 가능하게 한다.
        public void ResetPendingRequest() { _requestSent = false; Refresh(); }
        private void OpenConfirmation(InGameMenuAction action)
        {
            if (!IsOpen || _settingsVisible || ConfirmationVisible || _requestSent || !CurrentAllowed() || !_source.CurrentSnapshot.Allows(action)) return;
            _confirmation = action; _confirmationFrame = Time.frameCount; Refresh(); Select(CancelButton);
        }
        public void CancelConfirmation()
        {
            if (!ConfirmationVisible || _requestSent) return;
            var previous = _confirmation; _confirmation = InGameMenuAction.None; Refresh();
            Select(previous == InGameMenuAction.LeaveMatch ? LeaveButton : QuitButton);
        }
        public void Confirm()
        {
            if (!ConfirmationVisible || _requestSent || Time.frameCount <= _confirmationFrame || !CurrentAllowed()) return;
            var now = _source.CurrentSnapshot;
            // 표시 중인 위험 설명과 실제 실행 정책이 달라졌다면 새 확인을 받아야 한다.
            if (!now.Allows(_confirmation) || now.LeaveDescription != _snapshot.LeaveDescription || now.QuitDescription != _snapshot.QuitDescription) { Refresh(); return; }
            _requestSent = true; var action = _confirmation; Refresh();
            try { _source.Request(action); }
            catch { _requestSent = false; Refresh(); throw; }
        }
        private void Refresh()
        {
            if (!isActiveAndEnabled) return;
            var next = _source?.CurrentSnapshot ?? default;
            bool contextChanged = next.ContextId != _snapshot.ContextId;
            bool policyChanged = next.PolicyRevision != _snapshot.PolicyRevision || next.LeaveDescription != _snapshot.LeaveDescription || next.QuitDescription != _snapshot.QuitDescription;
            _snapshot = next;
            if (contextChanged || !next.Available || !next.InputSceneHandle.HasValue) ForceClosed();
            if (policyChanged && ConfirmationVisible && !_requestSent) { _confirmation = InGameMenuAction.None; Select(ContinueButton); }
            if (IsOpen) AcquireFocus();
            _title.text = next.Title ?? ""; _warningLabel.text = next.Warning ?? "";
            ButtonLabel(ContinueButton).text = next.ContinueLabel ?? ""; ButtonLabel(SettingsButton).text = next.SettingsLabel ?? "";
            ButtonLabel(LeaveButton).text = next.LeaveLabel ?? ""; ButtonLabel(QuitButton).text = next.QuitLabel ?? "";
            _key.text = next.BackBinding ?? ""; _key.transform.parent.gameObject.SetActive(!string.IsNullOrWhiteSpace(next.BackBinding));
            _close.text = next.CloseLabel ?? "";
            bool menuActive = IsOpen && !_settingsVisible && !_settingsTransition && !ConfirmationVisible && next.InputEnabled && !_requestSent;
            _menuInput.interactable = _menuInput.blocksRaycasts = menuActive;
            ContinueButton.interactable = menuActive; SettingsButton.interactable = menuActive && next.Allows(InGameMenuAction.Settings);
            LeaveButton.interactable = menuActive && next.Allows(InGameMenuAction.LeaveMatch); QuitButton.interactable = menuActive && next.Allows(InGameMenuAction.QuitGame);
            _panel.gameObject.SetActive(!_settingsVisible);
            _modal.gameObject.SetActive(ConfirmationVisible);
            _modalInput.interactable = _modalInput.blocksRaycasts = ConfirmationVisible && next.InputEnabled && !_requestSent;
            CancelButton.interactable = ConfirmationVisible && next.InputEnabled && !_requestSent;
            ConfirmButton.interactable = CancelButton.interactable && next.Allows(_confirmation);
            bool leave = _confirmation == InGameMenuAction.LeaveMatch;
            _dialogTitle.text = ConfirmationVisible ? (leave ? next.LeaveTitle : next.QuitTitle) ?? "" : "";
            _dialogBody.text = ConfirmationVisible ? (leave ? next.LeaveDescription : next.QuitDescription) ?? "" : "";
            ButtonLabel(CancelButton).text = next.CancelLabel ?? "";
            ButtonLabel(ConfirmButton).text = (leave ? next.LeaveLabel : next.QuitLabel) ?? "";
            AccessibleText = IsOpen ? (ConfirmationVisible ? _dialogTitle.text + " " + _dialogBody.text : _title.text + " " + _warningLabel.text) : "";
            var active = new List<Selectable>();
            if (ConfirmationVisible) { if (CancelButton.interactable) active.Add(CancelButton); if (ConfirmButton.interactable) active.Add(ConfirmButton); }
            else foreach (var button in new[] { ContinueButton, SettingsButton, LeaveButton, QuitButton }) if (button.interactable) active.Add(button);
            Cycle(active.ToArray()); Layout();
            if (!next.InputEnabled) ClearSelection();
        }
        private void AcquireFocus()
        {
            if (_focusScene == _snapshot.InputSceneHandle) return;
            ReleaseFocus(); _focusScene = _snapshot.InputSceneHandle;
            if (_focusScene.HasValue) InputFocus.Acquire(_focusScene.Value, this);
        }
        private void ReleaseFocus()
        { if (!_focusScene.HasValue) return; InputFocus.Release(_focusScene.Value, this); _focusScene = null; }
        private void ForceClosed()
        {
            bool wasOpen = IsOpen; IsOpen = false; _settingsVisible = false; _requestSent = false; _confirmation = InGameMenuAction.None;
            _settingsTransition = false; _settingsWidth = 440; if (_menuInput != null) _menuInput.alpha = 1;
            _alpha = 0; if (_overlay != null) _overlay.gameObject.SetActive(false);
            ReleaseFocus(); ClearSelection(); AccessibleText = "";
            if (wasOpen) OpenChanged?.Invoke(false);
        }
        private void ClearSelection()
        {
            var system = EventSystem.current; var selected = system != null ? system.currentSelectedGameObject : null;
            if (selected != null && selected.transform.IsChildOf(transform)) system.SetSelectedGameObject(null);
        }
        private void Select(Selectable target)
        { if (IsOpen && _snapshot.InputEnabled && target != null && target.IsInteractable()) EventSystem.current?.SetSelectedGameObject(target.gameObject); }
        private void BeginMotion()
        {
            _motionAt = Time.unscaledTimeAsDouble; _fromAlpha = _alpha;
            _duration = _snapshot.ReduceMotion ? .1f : IsOpen ? .18f : .14f;
            _overlay.gameObject.SetActive(true);
        }
        private void LateUpdate()
        {
            if (_overlay == null || !_overlay.gameObject.activeSelf) return;
            float t = _duration > 0 ? Mathf.Clamp01((float)(Time.unscaledTimeAsDouble - _motionAt) / _duration) : 1;
            // 닫기에서 1-ease를 다시 빼면 종료 직전 반올림으로 0이 먼저 나온다.
            // 남은 비율을 직접 곱해 표시 완료와 입력 반환 프레임을 맞춘다.
            float remaining = (1 - t) * (1 - t);
            _alpha = IsOpen ? 1 - (1 - _fromAlpha) * remaining : _fromAlpha * remaining;
            _panelGroup.alpha = _alpha; _overlayGroup.alpha = 1;
            float dim = IsOpen && !_snapshot.ReduceMotion ? Mathf.Clamp01((float)(Time.unscaledTimeAsDouble - _motionAt) / .16f) : _alpha;
            _dim.color = LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, .2f * dim);
            Layout();
            if (!IsOpen && t >= 1) { _overlay.gameObject.SetActive(false); ReleaseFocus(); }
            if (IsOpen && !_settingsVisible && _snapshot.InputEnabled && !_requestSent)
            {
                var system = EventSystem.current; var selected = system != null ? system.currentSelectedGameObject : null;
                var scope = ConfirmationVisible ? _dialog : _panel;
                var selectable = selected != null ? selected.GetComponent<Selectable>() : null;
                if (selected == null || !selected.transform.IsChildOf(scope) || selectable != null && !selectable.IsInteractable()) Select(ConfirmationVisible ? CancelButton : ContinueButton);
            }
        }
        private void Layout()
        {
            var canvas = ((RectTransform)HudCanvas.transform).rect;
            float scale = canvas.height / Mathf.Max(1, Screen.height);
            float safeRight = (Screen.width - Screen.safeArea.xMax) * scale, safeTop = (Screen.height - Screen.safeArea.yMax) * scale;
            float safeBottom = Screen.safeArea.yMin * scale;
            float h = Mathf.Max(440, canvas.height - safeTop - safeBottom - 80);
            _panel.sizeDelta = new Vector2(_settingsTransition ? _settingsWidth : 440, h);
            _panel.anchoredPosition = new Vector2(-32 - safeRight + (_snapshot.ReduceMotion ? 0 : 24 * (1 - _alpha)), -40 - safeTop);
            var viewport = _scroll.viewport; Place(viewport, 24, -260, 392, Mathf.Max(112, h - 364));
            _scrollContent.sizeDelta = new Vector2(392, 216);
            float keyWidth = Mathf.Clamp(_key.preferredWidth + 24, 40, 160);
            Place(_key.transform.parent.GetComponent<RectTransform>(), 32, -h + 72, keyWidth, 40);
            float closeX = string.IsNullOrWhiteSpace(_key.text) ? 32 : 44 + keyWidth;
            Place(_close.rectTransform, closeX, -h + 72, 408 - closeX, 40);
            float bodyHeight = Mathf.Max(56, _dialogBody.GetPreferredValues(_dialogBody.text, 576, 0).y);
            float titleHeight = Mathf.Max(44, _dialogTitle.GetPreferredValues(_dialogTitle.text, 528, 0).y);
            float desired = 32 + titleHeight + 24 + bodyHeight + 32 + 56 + 32;
            _dialog.sizeDelta = new Vector2(640, desired);
            Place(_dialogTitle.rectTransform, 80, -32, 528, titleHeight);
            Place(_dialogBody.rectTransform, 32, -56 - titleHeight, 576, bodyHeight);
            Place((RectTransform)CancelButton.transform, 32, -desired + 88, 280, 56);
            Place((RectTransform)ConfirmButton.transform, 328, -desired + 88, 280, 56);
        }
        private void Build()
        {
            if (HudCanvas != null) return;
            var canvas = Rect("InGameMenuCanvas", transform); HudCanvas = canvas.gameObject.AddComponent<Canvas>();
            HudCanvas.renderMode = RenderMode.ScreenSpaceOverlay; HudCanvas.sortingOrder = 60;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 1;
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            _overlay = Rect("InGameMenuOverlay", canvas); Stretch(_overlay); _overlayGroup = _overlay.gameObject.AddComponent<CanvasGroup>();
            var dim = Rect("InGameMenuDim", _overlay); Stretch(dim); _dim = dim.gameObject.AddComponent<Image>();
            _dim.color = Color.clear; _dim.raycastTarget = true;
            _panel = Rect("InGameMenuPanel", _overlay); _panel.anchorMin = _panel.anchorMax = _panel.pivot = new Vector2(1, 1);
            Panel(_panel, LobbyUiTokens.WarmIvory); AddPanelBorder(_panel); _panelGroup = _panel.gameObject.AddComponent<CanvasGroup>();
            _menuInput = Rect("InGameMenuScope", _panel).gameObject.AddComponent<CanvasGroup>(); Stretch((RectTransform)_menuInput.transform);
            _title = Text("InGameMenuTitle", _menuInput.transform, 32, LobbyUiTokens.FontFace.BlackHanRegular, LobbyUiTokens.InkNavy, 44);
            Place(_title.rectTransform, 32, -32, 376, 44); _title.alignment = TextAlignmentOptions.Midline;
            _warning = Rect("InGameMenuWarning", _menuInput.transform, 32, -100, 376, 76);
            // 고정 Ivory 위의 90% Navy를 미리 합성해 Linear 렌더링에서 회색으로 뜨는 차이를 없앤다.
            Panel(_warning, Color.Lerp(LobbyUiTokens.WarmIvory, LobbyUiTokens.InkNavy, .9f));
            var accent = Rect("WarningAccent", _warning, 0, 0, 376, 4); var accentImage = accent.gameObject.AddComponent<Image>(); accentImage.color = LobbyUiTokens.Warning; accentImage.raycastTarget = false;
            var warningIcon = Icon("MenuWarningIcon", _warning, "trap-hud-warning"); Place(warningIcon.rectTransform, 24, -28, 24, 24);
            warningIcon.material = LobbyUiResources.LoadIconSilhouetteMaterial(); warningIcon.color = LobbyUiTokens.Warning;
            _warningLabel = Text("MenuWarningText", _warning, 16, LobbyUiTokens.FontFace.NotoRegular, LobbyUiTokens.WarmIvory, 26);
            Place(_warningLabel.rectTransform, 60, -12, 292, 56); _warningLabel.textWrappingMode = TextWrappingModes.Normal;
            ContinueButton = Action("MenuContinue", _menuInput.transform, Close, true); UiSfxButtonHook.MarkBack(ContinueButton); Place((RectTransform)ContinueButton.transform, 32, -200, 376, 56);
            var view = Rect("MenuActionsViewport", _menuInput.transform); view.gameObject.AddComponent<RectMask2D>();
            var scrollHit = view.gameObject.AddComponent<Image>(); scrollHit.color = Color.clear;
            _scroll = view.gameObject.AddComponent<ScrollRect>(); _scroll.viewport = view; _scroll.horizontal = false; _scroll.movementType = ScrollRect.MovementType.Clamped; _scroll.scrollSensitivity = 32;
            _scrollContent = Rect("MenuActionsContent", view, 0, 0, 392, 216); _scroll.content = _scrollContent;
            SettingsButton = Action("MenuSettings", _scrollContent, RequestSettings); Place((RectTransform)SettingsButton.transform, 8, -8, 376, 56);
            LeaveButton = Action("MenuLeave", _scrollContent, RequestLeave); Place((RectTransform)LeaveButton.transform, 8, -88, 376, 56);
            QuitButton = Action("MenuQuit", _scrollContent, RequestQuit); Place((RectTransform)QuitButton.transform, 8, -156, 376, 56);
            var key = Rect("MenuBackKeycap", _menuInput.transform, 32, -928, 48, 40); Panel(key, LobbyUiTokens.WarmIvory);
            var border = key.gameObject.AddComponent<Outline>(); border.effectDistance = new Vector2(1, -1); border.effectColor = LobbyUiTokens.InkNavy;
            _key = Text("MenuBackKey", key, 16, LobbyUiTokens.FontFace.NotoRegular, LobbyUiTokens.InkNavy, 22); Stretch(_key.rectTransform); _key.alignment = TextAlignmentOptions.Midline;
            _close = Text("MenuCloseLabel", _menuInput.transform, 18, LobbyUiTokens.FontFace.NotoRegular, LobbyUiTokens.InkNavy, 28);
            _modal = Rect("MenuConfirmationOverlay", _overlay); Stretch(_modal);
            var backdrop = _modal.gameObject.AddComponent<Image>(); backdrop.color = LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, .6f);
            _dialog = Rect("MenuConfirmationDialog", _modal); _dialog.anchorMin = _dialog.anchorMax = _dialog.pivot = new Vector2(.5f, .5f);
            Panel(_dialog, LobbyUiTokens.WarmIvory); AddPanelBorder(_dialog); _modalInput = _dialog.gameObject.AddComponent<CanvasGroup>();
            var icon = Icon("ConfirmationWarningIcon", _dialog, "trap-hud-warning"); Place(icon.rectTransform, 32, -38, 32, 32);
            icon.material = LobbyUiResources.LoadIconSilhouetteMaterial(); icon.color = LobbyUiTokens.Warning;
            _dialogTitle = Text("ConfirmationTitle", _dialog, 32, LobbyUiTokens.FontFace.NotoBold, LobbyUiTokens.InkNavy, 40); _dialogTitle.textWrappingMode = TextWrappingModes.Normal;
            _dialogBody = Text("ConfirmationDescription", _dialog, 18, LobbyUiTokens.FontFace.NotoRegular, LobbyUiTokens.InkNavy, 28); _dialogBody.textWrappingMode = TextWrappingModes.Normal;
            CancelButton = Action("MenuCancel", _dialog, CancelConfirmation); UiSfxButtonHook.MarkBack(CancelButton); ConfirmButton = Action("MenuConfirm", _dialog, Confirm, danger: true);
            _overlay.gameObject.SetActive(false); _modal.gameObject.SetActive(false);
        }
        private static void AddPanelBorder(RectTransform panel)
        {
            var shadow = panel.gameObject.AddComponent<Shadow>(); shadow.effectColor = LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, .12f); shadow.effectDistance = new Vector2(0, -4);
            var edge = Rect(panel.name + "Border", panel); Stretch(edge);
            var graphic = edge.gameObject.AddComponent<InGameMenuFrameGraphic>(); graphic.Thickness = 2; graphic.color = LobbyUiTokens.InkNavy; graphic.raycastTarget = false;
        }
    }
}
