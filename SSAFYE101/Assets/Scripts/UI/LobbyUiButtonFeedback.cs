using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GetOut.UI
{
    /// <summary>입력 영역은 고정하고 Hover 화살표와 Keyboard Focus Ring을 독립적으로 표시한다.</summary>
    public sealed class LobbyUiButtonFeedback : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler, ISubmitHandler, IMoveHandler
    {
        [SerializeField] private RectTransform visualLayer;
        [SerializeField] private Graphic focusMark;
        [SerializeField] private Button button;
        private Graphic _hoverMark;
        private TMP_Text _label;
        private Outline _border;
        private Color _fillColor;
        private Color _labelColor;
        private Color _borderColor;
        private bool _hasBorder;
        private bool _hovered;
        private bool _pressed;
        private bool _keyboardFocus;
        private bool _wasInteractable;
        private Vector2 _basePosition;
        private float _fromY;
        private float _targetY;
        private float _elapsed;
        private float _duration;
        private float _submitUntil;
        private CanvasGroup _focusGroup;
        private CanvasGroup _hoverGroup;
        private float _focusFrom;
        private float _hoverFrom;
        private float _focusTarget;
        private float _hoverTarget;
        private RawImage _icon;
        private GameObject _tooltip;
        private bool _iconDanger;

        public void ConfigureIcon(RawImage icon, GameObject tooltip, bool danger)
        {
            _icon = icon;
            _tooltip = tooltip;
            _iconDanger = danger;
            Refresh(true);
        }

        public void Configure(RectTransform visual, Graphic focus, Graphic hover, Button target,
            TMP_Text label, Outline border)
        {
            visualLayer = visual;
            focusMark = focus;
            _hoverMark = hover;
            _focusGroup = focus.gameObject.AddComponent<CanvasGroup>();
            _hoverGroup = hover != null ? hover.gameObject.AddComponent<CanvasGroup>() : null;
            _focusGroup.blocksRaycasts = false;
            _focusGroup.alpha = 0;
            if (_hoverGroup != null) { _hoverGroup.blocksRaycasts = false; _hoverGroup.alpha = 0; }
            button = target;
            _label = label;
            _border = border;
            _fillColor = target.targetGraphic.color;
            _labelColor = label.color;
            _borderColor = border.effectColor;
            _hasBorder = border.enabled;
            _basePosition = visual.anchoredPosition;
            _wasInteractable = target.IsInteractable();
            Refresh(true);
        }

        private bool IsInteractable => button != null && button.IsActive() && button.IsInteractable();

        private void OnEnable()
        {
            _hovered = _pressed = _keyboardFocus = false;
            _submitUntil = 0f;
            if (button != null)
            {
                _keyboardFocus = EventSystem.current != null &&
                    EventSystem.current.currentSelectedGameObject == gameObject;
                _wasInteractable = IsInteractable;
                Refresh(true);
            }
        }

        private void OnDisable()
        {
            _hovered = _pressed = _keyboardFocus = false;
            _submitUntil = 0f;
            if (visualLayer != null) visualLayer.anchoredPosition = _basePosition;
            if (focusMark != null) focusMark.gameObject.SetActive(false);
            if (_hoverMark != null) _hoverMark.gameObject.SetActive(false);
            if (_tooltip != null) _tooltip.SetActive(false);
        }

        private void LateUpdate()
        {
            bool available = IsInteractable;
            if (available != _wasInteractable)
            {
                _wasInteractable = available;
                _pressed = false;
                _submitUntil = 0f;
                Refresh(true);
            }
            if (_submitUntil > 0f && Time.unscaledTime >= _submitUntil)
            {
                _submitUntil = 0f;
                _pressed = false;
                Refresh();
            }
            if (visualLayer == null || !available) return;
            _elapsed += Time.unscaledDeltaTime;
            float t = _duration > 0 ? Mathf.Clamp01(_elapsed / _duration) : 1f;
            visualLayer.anchoredPosition = _basePosition +
                Vector2.up * Mathf.Lerp(_fromY, _targetY, Mathf.SmoothStep(0f, 1f, t));
            if (_focusGroup != null) _focusGroup.alpha = Mathf.Lerp(_focusFrom, _focusTarget, t);
            if (_hoverGroup != null) _hoverGroup.alpha = Mathf.Lerp(_hoverFrom, _hoverTarget, t);
            if (t >= 1f)
            {
                if (focusMark != null) focusMark.gameObject.SetActive(_focusTarget > 0);
                if (_hoverMark != null) _hoverMark.gameObject.SetActive(_hoverTarget > 0);
            }
        }

        public void OnPointerEnter(PointerEventData eventData) { _hovered = true; Refresh(); }
        public void OnPointerExit(PointerEventData eventData) { _hovered = false; _pressed = false; Refresh(); }
        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !IsInteractable) return;
            _keyboardFocus = false;
            _pressed = true;
            Refresh();
        }
        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            _pressed = false;
            Refresh();
        }
        public void OnSelect(BaseEventData eventData)
        {
            _keyboardFocus = eventData is not PointerEventData;
            Refresh();
        }
        public void OnDeselect(BaseEventData eventData) { _keyboardFocus = false; _pressed = false; Refresh(); }
        public void OnMove(AxisEventData eventData)
        {
            _keyboardFocus = EventSystem.current != null &&
                EventSystem.current.currentSelectedGameObject == gameObject;
            Refresh();
        }
        public void OnSubmit(BaseEventData eventData)
        {
            if (!IsInteractable) return;
            _keyboardFocus = true;
            _pressed = true;
            _submitUntil = Time.unscaledTime + LobbyUiTokens.PressDuration;
            Refresh();
        }

        private void Refresh(bool immediate = false)
        {
            if (button == null || visualLayer == null) return;
            bool available = IsInteractable;
            button.targetGraphic.color = available ? _fillColor : LobbyUiTokens.DisabledSurface;
            if (_icon != null)
            {
                _icon.color = available ? LobbyUiTokens.InkNavy : LobbyUiTokens.DisabledLabel;
                if (available && _hovered && !_pressed && !_iconDanger)
                    button.targetGraphic.color = LobbyUiTokens.PlayfulYellow;
                _tooltip.SetActive(available && (_hovered || _keyboardFocus));
            }
            if (_label != null) _label.color = available ? _labelColor : LobbyUiTokens.DisabledLabel;
            if (_border != null)
            {
                _border.enabled = !available || _hasBorder;
                _border.effectColor = available ? _borderColor : LobbyUiTokens.DisabledBorder;
            }
            _focusFrom = _focusGroup != null ? _focusGroup.alpha : 0;
            _hoverFrom = _hoverGroup != null ? _hoverGroup.alpha : 0;
            _focusTarget = available && _keyboardFocus ? 1f : 0f;
            _hoverTarget = available && _hovered && !_pressed ? 1f : 0f;
            if (focusMark != null) focusMark.gameObject.SetActive(available && (_focusTarget > 0 || _focusFrom > 0));
            if (_hoverMark != null) _hoverMark.gameObject.SetActive(available && !_pressed && (_hoverTarget > 0 || _hoverFrom > 0));
            _fromY = visualLayer.anchoredPosition.y - _basePosition.y;
            _targetY = available ? (_pressed ? -2f : _hovered ? 2f : 0f) : 0f;
            _duration = _pressed ? LobbyUiTokens.PressDuration :
                _hovered || _keyboardFocus ? LobbyUiTokens.HoverDuration : LobbyUiTokens.RestoreDuration;
            _elapsed = 0f;
            if (immediate || !available)
            {
                visualLayer.anchoredPosition = _basePosition + Vector2.up * _targetY;
                if (_focusGroup != null) _focusGroup.alpha = _focusFrom = _focusTarget;
                if (_hoverGroup != null) _hoverGroup.alpha = _hoverFrom = _hoverTarget;
            }
        }
    }
}
