using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GetOut.UI.PersonalStatusHudElements;

namespace GetOut.UI
{
    /// <summary>S358 표시 상태·진행률 계약과 전환기를 재사용한 구조 전용 배치. 입력을 받지 않는다.</summary>
    [DefaultExecutionOrder(120)]
    public sealed class RescueHudView : MonoBehaviour
    {
        private readonly InteractionPromptPresentation _presentation = new();
        private IInteractionPromptSource _source;
        private bool _subscribed, _allowed;
        private string _feedbackTarget;
        private int _revision = -1;
        private Vector2 _size;
        private RectTransform _panel;
        private CanvasGroup _group;
        private Image _keyPanel, _track, _fill;
        private TMP_Text _key, _action, _helper, _status, _percent;
        private RawImage _check;
        public string AccessibleText { get; private set; } = "";
        public InteractionPromptState DisplayedState => _presentation.Displayed.State;
        public bool DisplayAllowed
        {
            get => _allowed;
            set
            {
                if (_allowed == value) return;
                _allowed = value;
                if (!value) { _presentation.Reset(); AccessibleText = ""; if (_panel != null) _panel.gameObject.SetActive(false); }
                else Refresh();
            }
        }
        public bool ReduceMotion { get => _presentation.ReduceMotion; set => _presentation.ReduceMotion = value; }
        private void Awake() => Build();
        private void OnEnable() { Build(); Subscribe(); Refresh(); }
        private void OnDisable() { Unsubscribe(); _presentation.Reset(); AccessibleText = ""; _panel.gameObject.SetActive(false); }
        private void OnDestroy() => Unsubscribe();
        public void Bind(IInteractionPromptSource source)
        {
            if (ReferenceEquals(source, _source)) { Refresh(); return; }
            Unsubscribe(); _source = source; _feedbackTarget = null; _presentation.Reset(); Subscribe(); Refresh();
        }
        private void Subscribe()
        {
            if (_subscribed || _source == null || !isActiveAndEnabled) return;
            _source.Changed += Refresh; _source.Feedback += Feedback; _subscribed = true;
        }
        private void Unsubscribe()
        {
            if (!_subscribed) return; _source.Changed -= Refresh; _source.Feedback -= Feedback; _subscribed = false;
        }
        private void Refresh()
        {
            if (!isActiveAndEnabled || !_allowed) return;
            _presentation.SetCurrent(_source?.CurrentSnapshot ?? default);
        }
        private void Feedback(InteractionPromptSnapshot s)
        {
            if (!_allowed || !isActiveAndEnabled || _source == null || s.TargetId != _source.CurrentSnapshot.TargetId) return;
            if (_source.CurrentSnapshot.State == InteractionPromptState.Hidden) return;
            // TargetId는 경기/대상/시도 ID를 포함한다. 같은 승인 결과가 표시 시간을 연장하지 않는다.
            if (s.TargetId == _feedbackTarget) return;
            if (s.State != InteractionPromptState.Interrupted && s.State != InteractionPromptState.Complete) return;
            _feedbackTarget = s.TargetId; _presentation.ShowFeedback(s);
        }
        private void LateUpdate()
        {
            if (!_allowed) return;
            _presentation.Advance(Time.unscaledDeltaTime);
            bool showing = _presentation.Alpha > 0 && !HudFeedbackLayout.HasCentralFeedback(gameObject.scene.handle);
            _panel.gameObject.SetActive(showing); _group.alpha = _presentation.Alpha;
            var size = ((RectTransform)transform).rect.size;
            if (_revision != _presentation.Revision || size != _size)
            { _revision = _presentation.Revision; _size = size; Render(_presentation.Displayed); }
            if (!showing) { AccessibleText = ""; _revision = -1; }
        }
        private void Render(InteractionPromptSnapshot s)
        {
            bool complete = s.State == InteractionPromptState.Complete;
            bool hold = s.State == InteractionPromptState.Hold || s.State == InteractionPromptState.Interrupted;
            bool cancel = s.State == InteractionPromptState.Interrupted, disabled = s.State == InteractionPromptState.Disabled;
            bool valid = s.Progress01.HasValue && !float.IsNaN(s.Progress01.Value) && !float.IsInfinity(s.Progress01.Value);
            _action.text = s.Primary; _helper.text = s.Secondary; _status.text = s.ShortSecondary;
            _key.text = s.Binding; _keyPanel.gameObject.SetActive(!complete && !string.IsNullOrWhiteSpace(s.Binding));
            _keyPanel.color = disabled ? LobbyUiTokens.DisabledSurface : LobbyUiTokens.WarmIvory;
            _key.color = disabled ? LobbyUiTokens.DisabledLabel : LobbyUiTokens.InkNavy;
            _check.gameObject.SetActive(complete);
            _action.color = complete ? LobbyUiTokens.ThiefTeal : LobbyUiTokens.WarmIvory;
            _helper.gameObject.SetActive(!complete && !string.IsNullOrEmpty(s.Secondary));
            _status.gameObject.SetActive(hold && !string.IsNullOrEmpty(s.ShortSecondary));
            _track.gameObject.SetActive(hold && valid); _percent.gameObject.SetActive(hold && valid);
            float progress = valid ? Mathf.Clamp01(s.Progress01.Value) : 0;
            _percent.text = Mathf.RoundToInt(progress * 100) + "%";
            _fill.rectTransform.anchorMax = new Vector2(progress, 1);
            _fill.gameObject.SetActive(progress > 0);
            _fill.color = cancel ? LobbyUiTokens.WithAlpha(LobbyUiTokens.WarmIvory, .72f) : LobbyUiTokens.ThiefTeal;
            _status.color = cancel ? LobbyUiTokens.WithAlpha(LobbyUiTokens.WarmIvory, .72f) : LobbyUiTokens.WarmIvory;
            float max = Mathf.Max(280, _size.x - 48);
            float keyWidth = _keyPanel.gameObject.activeSelf ? Mathf.Clamp(_key.preferredWidth + 24, 40, 240) : 0;
            float leading = complete ? 36 : keyWidth > 0 ? keyWidth + 12 : 0;
            float textWidth = Mathf.Min(max - 32 - leading, Mathf.Max(_action.preferredWidth + 2, !complete ? _helper.preferredWidth + 2 : 0));
            float width = Mathf.Min(max, Mathf.Max(hold ? 280 : 80, leading + textWidth + 32));
            float height = hold ? 132 : _helper.gameObject.activeSelf ? 76 : 56;
            Place(_panel, 0, -68, width, height);
            Place(_keyPanel.rectTransform, 16, -8, keyWidth, 40);
            Place(_check.rectTransform, 16, -16, 24, 24);
            Place(_action.rectTransform, 16 + leading, -12, textWidth, 32);
            Place(_helper.rectTransform, 16 + leading, -46, textWidth, 26);
            Place(_status.rectTransform, (width - 240) / 2, -76, 184, 26);
            Place(_percent.rectTransform, (width + 240) / 2 - 52, -76, 52, 26);
            Place(_track.rectTransform, (width - 240) / 2, -108, 240, 12);
            AccessibleText = s.AccessibleText + (hold && valid ? " " + _percent.text : "");
        }
        private void Build()
        {
            if (_panel != null) return;
            _panel = Rect("RescuePrompt", transform); _panel.anchorMin = _panel.anchorMax = new Vector2(.5f, .5f); _panel.pivot = new Vector2(.5f, 1);
            Panel(_panel, LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy, .85f));
            _group = _panel.gameObject.AddComponent<CanvasGroup>(); _group.blocksRaycasts = _group.interactable = false;
            _keyPanel = Panel(Rect("RescueKeycap", _panel), LobbyUiTokens.WarmIvory);
            _key = Label("RescueBinding", _keyPanel.transform, 16, LobbyUiTokens.FontFace.NotoRegular); Stretch(_key.rectTransform); _key.alignment = TextAlignmentOptions.Midline;
            _action = Label("RescueAction", _panel, 18, LobbyUiTokens.FontFace.NotoBold);
            _helper = Label("RescueHelper", _panel, 16, LobbyUiTokens.FontFace.NotoRegular); _helper.color = LobbyUiTokens.WithAlpha(LobbyUiTokens.WarmIvory, .72f);
            _status = Label("RescueStatus", _panel, 16, LobbyUiTokens.FontFace.NotoMedium);
            _percent = Label("RescuePercent", _panel, 16, LobbyUiTokens.FontFace.NotoRegular); _percent.alignment = TextAlignmentOptions.MidlineRight;
            _check = Icon("RescueCheck", _panel, "prompt-success");
            _check.material = LobbyUiResources.LoadIconSilhouetteMaterial(); _check.color = LobbyUiTokens.ThiefTeal;
            _track = Panel(Rect("RescueTrack", _panel), LobbyUiTokens.WithAlpha(LobbyUiTokens.WarmIvory, .24f));
            _fill = Panel(Rect("RescueFill", _track.transform), LobbyUiTokens.ThiefTeal); Stretch(_fill.rectTransform);
            _panel.gameObject.SetActive(false);
        }
    }
}
