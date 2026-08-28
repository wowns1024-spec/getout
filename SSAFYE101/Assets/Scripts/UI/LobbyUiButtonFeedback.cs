using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GetOut.UI
{
    /// <summary>
    /// Hover, keyboard focus, pressed 상태를 색상 외 이동과 표식으로 함께 전달한다.
    /// Layout 기준점은 건드리지 않고 시각 레이어만 이동한다.
    /// </summary>
    public sealed class LobbyUiButtonFeedback : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IPointerUpHandler,
        ISelectHandler,
        IDeselectHandler
    {
        [SerializeField] private RectTransform visualLayer;
        [SerializeField] private Graphic focusMark;
        [SerializeField] private Button button;

        private bool isHovered;
        private bool isPressed;
        private bool isSelected;
        private Vector2 basePosition;

        public void Configure(RectTransform targetVisualLayer, Graphic targetFocusMark, Button targetButton)
        {
            visualLayer = targetVisualLayer;
            focusMark = targetFocusMark;
            button = targetButton;
            basePosition = targetVisualLayer.anchoredPosition;
            Refresh();
        }

        private void Awake()
        {
            if (visualLayer != null)
            {
                basePosition = visualLayer.anchoredPosition;
            }

            Refresh();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            isHovered = true;
            Refresh();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isHovered = false;
            isPressed = false;
            Refresh();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            isPressed = true;
            Refresh();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            isPressed = false;
            Refresh();
        }

        public void OnSelect(BaseEventData eventData)
        {
            isSelected = true;
            Refresh();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            isSelected = false;
            Refresh();
        }

        private void Refresh()
        {
            bool interactable = button == null || button.interactable;
            if (visualLayer != null)
            {
                float y = interactable ? (isPressed ? -2f : isHovered ? 2f : 0f) : 0f;
                visualLayer.anchoredPosition = basePosition + Vector2.up * y;
            }

            if (focusMark != null)
            {
                focusMark.gameObject.SetActive(interactable && (isSelected || isHovered));
            }
        }
    }
}
