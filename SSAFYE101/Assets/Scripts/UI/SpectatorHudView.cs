using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static GetOut.UI.PersonalStatusHudElements;

namespace GetOut.UI
{
    [DisallowMultipleComponent]
    public sealed class SpectatorHudView : MonoBehaviour
    {
        private ISpectatorHudSource _source;
        private bool _subscribed, _shown;
        private SpectatorHudSnapshot _snapshot;
        private RectTransform _bar;
        private CanvasGroup _barGroup, _oldGroup, _nameGroup;
        private TMP_Text _watching, _nickname, _oldNickname, _previousLabel, _nextLabel;
        private RawImage _eye, _previousChevron, _nextChevron;
        private Image _leftDivider, _rightDivider;
        private double _entryAt = double.NegativeInfinity, _switchAt = double.NegativeInfinity;
        private Vector2 _canvasSize;
        private Rect _safeArea;
        public Canvas HudCanvas { get; private set; }
        public Button PreviousButton { get; private set; }
        public Button NextButton { get; private set; }
        public string AccessibleText { get; private set; } = "";
        public string PreviousBinding => _snapshot.PreviousBinding ?? "";
        public string NextBinding => _snapshot.NextBinding ?? "";
        public SpectatorTargetAvailability Availability => _snapshot.Availability;
        public float TargetBlend => _snapshot.ReduceMotion ? 1 : Mathf.Clamp01((float)(Time.unscaledTimeAsDouble - _switchAt) / .12f);

        private void Awake() => Build();
        private void OnEnable() { Build(); Subscribe(); Refresh(); }
        private void OnDisable() { Unsubscribe(); Hide(); }
        private void OnDestroy() => Unsubscribe();
        public void Bind(ISpectatorHudSource source)
        {
            if (ReferenceEquals(_source, source)) { Refresh(); return; }
            Unsubscribe(); _source = source; _snapshot = default; _shown = false;
            _oldNickname.text = ""; _entryAt = _switchAt = double.NegativeInfinity;
            Subscribe(); Refresh();
        }
        private void Subscribe()
        { if (_source == null || _subscribed || !isActiveAndEnabled) return; _source.Changed += Refresh; _subscribed = true; }
        private void Unsubscribe()
        { if (!_subscribed) return; _source.Changed -= Refresh; _subscribed = false; }
        public void RequestPrevious() => Request(SpectatorSwitchDirection.Previous);
        public void RequestNext() => Request(SpectatorSwitchDirection.Next);
        private void Request(SpectatorSwitchDirection direction)
        {
            if (!isActiveAndEnabled || !_shown || _source == null) return;
            // 버튼 클릭·키 호출 모두 최신 표시 허용값을 다시 읽는다. 캐시된 권한을 믿지 않는다.
            var current = _source.CurrentSnapshot;
            if (!current.Active || !current.RailVisible || !current.InputEnabled || !current.HasTarget ||
                current.ContextId != _snapshot.ContextId || current.TargetId != _snapshot.TargetId) return;
            if (direction == SpectatorSwitchDirection.Previous ? !current.CanPrevious : !current.CanNext) return;
            _source.RequestSwitch(direction);
        }
        private void Refresh()
        {
            if (!isActiveAndEnabled) return;
            var next = _source?.CurrentSnapshot ?? default;
            bool visible = next.Active && next.RailVisible;
            bool contextChanged = _snapshot.ContextId != next.ContextId;
            bool targetChanged = contextChanged || _snapshot.TargetId != next.TargetId || _snapshot.HasTarget != next.HasTarget;
            if (visible && (!_shown || contextChanged)) _entryAt = Time.unscaledTimeAsDouble;
            if (targetChanged)
            {
                _oldNickname.text = visible && _shown && !contextChanged && _snapshot.HasTarget && next.HasTarget && next.PreviousTargetStillValid ? _nickname.text : "";
                _switchAt = Time.unscaledTimeAsDouble;
            }
            if (!next.HasTarget || !visible || !next.PreviousTargetStillValid) _oldNickname.text = "";
            _snapshot = next; _shown = visible; _bar.gameObject.SetActive(visible);
            _nickname.text = visible && next.HasTarget ? Plain(next.Nickname) : "";
            _watching.text = next.WatchingLabel ?? "";
            _previousLabel.text = next.PreviousLabel ?? ""; _nextLabel.text = next.NextLabel ?? "";
            PreviousButton.interactable = visible && next.HasTarget && next.InputEnabled && next.CanPrevious;
            NextButton.interactable = visible && next.HasTarget && next.InputEnabled && next.CanNext;
            _previousChevron.color = PreviousButton.interactable ? LobbyUiTokens.WarmIvory : LobbyUiTokens.DisabledLabel;
            _nextChevron.color = NextButton.interactable ? LobbyUiTokens.WarmIvory : LobbyUiTokens.DisabledLabel;
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if ((!PreviousButton.interactable && selected == PreviousButton.gameObject) ||
                (!NextButton.interactable && selected == NextButton.gameObject)) ClearOwnSelection();
            AccessibleText = visible ? _watching.text + (next.HasTarget ? " " + _nickname.text : "") : "";
            Layout(); Animate();
        }
        private void Hide()
        {
            _shown = false; _bar.gameObject.SetActive(false); AccessibleText = "";
            _nickname.text = _oldNickname.text = ""; ClearOwnSelection();
        }
        private void ClearOwnSelection()
        {
            var system = EventSystem.current; if (system == null) return;
            if (system.currentSelectedGameObject == PreviousButton.gameObject || system.currentSelectedGameObject == NextButton.gameObject) system.SetSelectedGameObject(null);
        }
        private void LateUpdate()
        {
            if (!_shown) return;
            var size = ((RectTransform)HudCanvas.transform).rect.size;
            if (_canvasSize != size || _safeArea != Screen.safeArea) { _canvasSize = size; _safeArea = Screen.safeArea; Layout(); }
            Animate();
        }
        private void Animate()
        {
            _barGroup.alpha = _snapshot.ReduceMotion ? 1 : Mathf.Clamp01((float)(Time.unscaledTimeAsDouble - _entryAt) / .12f);
            float t = TargetBlend; _nameGroup.alpha = t; _oldGroup.alpha = 1 - t;
            if (t >= 1) _oldNickname.text = "";
        }
        private void Layout()
        {
            if (_bar == null) return;
            var canvas = ((RectTransform)HudCanvas.transform).rect;
            float safeWidth = canvas.width * Screen.safeArea.width / Mathf.Max(1, Screen.width);
            float maxWidth = Mathf.Max(280, safeWidth - 48);
            float buttonWidth = Mathf.Clamp(Mathf.Max(_previousLabel.preferredWidth, _nextLabel.preferredWidth) + 52, 96, 180);
            float watchingWidth = Mathf.Min(_watching.preferredWidth + 2, 160);
            float nameWidth = Mathf.Min(Mathf.Max(_nickname.preferredWidth, _oldNickname.preferredWidth) + 2, 320);
            float centralWidth = 24 + 8 + watchingWidth + 8 + nameWidth + 32;
            float width = Mathf.Min(maxWidth, Mathf.Max(500, buttonWidth * 2 + centralWidth));
            float centerSpace = width - buttonWidth * 2;
            nameWidth = Mathf.Max(0, Mathf.Min(nameWidth, centerSpace - 72 - watchingWidth));
            _bar.sizeDelta = new Vector2(width, 52);
            float safeTop = (1 - Screen.safeArea.yMax / Mathf.Max(1, Screen.height)) * canvas.height;
            float safeCenter = ((Screen.safeArea.center.x / Mathf.Max(1, Screen.width)) - .5f) * canvas.width;
            _bar.anchoredPosition = new Vector2(safeCenter, -140 - safeTop);
            Place((RectTransform)PreviousButton.transform, 0, 0, buttonWidth, 52);
            Place((RectTransform)NextButton.transform, width - buttonWidth, 0, buttonWidth, 52);
            Place(_leftDivider.rectTransform, buttonWidth, -10, 1, 32);
            Place(_rightDivider.rectTransform, width - buttonWidth, -10, 1, 32);
            float rowWidth = 24 + 8 + watchingWidth + (nameWidth > 0 ? 8 + nameWidth : 0);
            float x = buttonWidth + (centerSpace - rowWidth) * .5f;
            Place(_eye.rectTransform, x, -14, 24, 24);
            Place(_watching.rectTransform, x + 32, -10, watchingWidth, 32);
            Place(_nickname.rectTransform, x + 40 + watchingWidth, -10, nameWidth, 32);
            Place(_oldNickname.rectTransform, x + 40 + watchingWidth, -10, nameWidth, 32);
        }
        private static string Plain(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var safe = new StringBuilder(text.Length);
            foreach (char c in text) if (!char.IsControl(c)) safe.Append(c);
            return safe.ToString();
        }
        private Button SwitchButton(string name, bool previous, out TMP_Text label)
        {
            var root = Rect(name, _bar); var hit = root.gameObject.AddComponent<Image>(); hit.color = Color.clear;
            var button = root.gameObject.AddComponent<Button>(); button.transition = Selectable.Transition.None;
            var visual = Rect(name + "Visual", root); Stretch(visual);
            var surface = Panel(visual, Color.clear); surface.raycastTarget = false; button.targetGraphic = surface;
            var outline = visual.gameObject.AddComponent<Outline>(); outline.enabled = false; UiSfxButtonHook.Attach(button);
            label = Label(name + "Label", visual, 18, LobbyUiTokens.FontFace.NotoRegular); Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(previous ? 36 : 12, 0); label.rectTransform.offsetMax = new Vector2(previous ? -12 : -36, 0);
            label.alignment = TextAlignmentOptions.Midline;
            var icon = Icon(name + "Chevron", visual, "spectator-chevron");
            if (previous) _previousChevron = icon; else _nextChevron = icon;
            icon.material = LobbyUiResources.LoadIconSilhouetteMaterial(); icon.color = LobbyUiTokens.WarmIvory;
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(previous ? 0 : 1, .5f);
            icon.rectTransform.pivot = new Vector2(.5f, .5f); icon.rectTransform.anchoredPosition = new Vector2(previous ? 24 : -24, 0); icon.rectTransform.sizeDelta = new Vector2(16, 16);
            icon.rectTransform.localEulerAngles = new Vector3(0, 0, previous ? -90 : 90);
            var focus = Rect(name + "Focus", root); Stretch(focus); focus.offsetMin = new Vector2(3, 3); focus.offsetMax = new Vector2(-3, -3);
            var focusGraphic = focus.gameObject.AddComponent<Image>(); focusGraphic.color = Color.clear; focusGraphic.raycastTarget = false;
            for (int side = 0; side < 4; side++)
            {
                var line = Rect(name + "FocusLine" + side, focus); var g = line.gameObject.AddComponent<Image>(); g.color = LobbyUiTokens.WarmIvory; g.raycastTarget = false;
                line.anchorMin = side < 2 ? new Vector2(0, side) : new Vector2(side - 2, 0);
                line.anchorMax = side < 2 ? new Vector2(1, side) : new Vector2(side - 2, 1);
                line.pivot = new Vector2(.5f, .5f); line.sizeDelta = side < 2 ? new Vector2(0, 2) : new Vector2(2, 0); line.anchoredPosition = Vector2.zero;
            }
            root.gameObject.AddComponent<LobbyUiButtonFeedback>().Configure(visual, focusGraphic, null, button, label, outline);
            button.onClick.AddListener(previous ? RequestPrevious : RequestNext); return button;
        }
        private void Build()
        {
            if (HudCanvas != null) return;
            var root = Rect("SpectatorHudCanvas", transform); HudCanvas = root.gameObject.AddComponent<Canvas>();
            HudCanvas.renderMode = RenderMode.ScreenSpaceOverlay; HudCanvas.sortingOrder = 12;
            var scaler = root.gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 1;
            root.gameObject.AddComponent<GraphicRaycaster>();
            _bar = Rect("SpectatorBar", root); _bar.anchorMin = _bar.anchorMax = new Vector2(.5f, 1); _bar.pivot = new Vector2(.5f, 1);
            _bar.gameObject.AddComponent<SpectatorBarGraphic>().raycastTarget = false;
            _barGroup = _bar.gameObject.AddComponent<CanvasGroup>();
            PreviousButton = SwitchButton("SpectatorPrevious", true, out _previousLabel);
            NextButton = SwitchButton("SpectatorNext", false, out _nextLabel);
            var nav = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = NextButton }; PreviousButton.navigation = nav;
            nav.selectOnRight = null; nav.selectOnLeft = PreviousButton; NextButton.navigation = nav;
            _leftDivider = Panel(Rect("SpectatorLeftDivider", _bar), LobbyUiTokens.WithAlpha(LobbyUiTokens.WarmIvory, .2f));
            _rightDivider = Panel(Rect("SpectatorRightDivider", _bar), LobbyUiTokens.WithAlpha(LobbyUiTokens.WarmIvory, .2f));
            _eye = Icon("SpectatorEye", _bar, "spectator-eye");
            _watching = Label("SpectatorWatching", _bar, 18, LobbyUiTokens.FontFace.NotoRegular);
            _oldNickname = Label("SpectatorOldNickname", _bar, 20, LobbyUiTokens.FontFace.NotoBold); _oldGroup = _oldNickname.gameObject.AddComponent<CanvasGroup>();
            _nickname = Label("SpectatorNickname", _bar, 20, LobbyUiTokens.FontFace.NotoBold); _nameGroup = _nickname.gameObject.AddComponent<CanvasGroup>();
            _bar.gameObject.SetActive(false);
        }
    }
}
