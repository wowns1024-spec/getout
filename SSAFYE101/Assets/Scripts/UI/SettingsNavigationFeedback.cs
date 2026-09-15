using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static GetOut.UI.PersonalStatusHudElements;
namespace GetOut.UI
{
    internal sealed class SettingsNavigationFeedback : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,IPointerDownHandler,IPointerUpHandler,ISelectHandler,IDeselectHandler
    {
        internal bool Selected;
        private Button _button;
        private SettingsShapeGraphic _background,_focus,_marker;
        private bool _hover,_pressed,_focused;
        private RectTransform _tooltip;
        private TMPro.TMP_Text _tooltipText,_label;
        internal void Configure(Button button)
        {
            _button=button;_background=SettingsControl.Shape("NavigationSurface",transform,Color.clear);Stretch(_background.rectTransform);_background.transform.SetAsFirstSibling();
            _focus=SettingsControl.Shape("NavigationFocus",transform,LobbyUiTokens.InkNavy,8,2);Stretch(_focus.rectTransform);_focus.rectTransform.offsetMin=new Vector2(-4,-4);_focus.rectTransform.offsetMax=new Vector2(4,4);
            _marker=SettingsControl.Shape("SelectedMarker",transform,LobbyUiTokens.PlayfulYellow,0);Place(_marker.rectTransform,0,-12,4,32);
            _label=transform.Find("CategoryLabel").GetComponent<TMPro.TMP_Text>();
            _tooltip=Rect("CategoryTooltip",transform,0,-60,320,64);Panel(_tooltip,LobbyUiTokens.InkNavy);
            _tooltipText=InGameMenuElements.Text("FullCategoryName",_tooltip,16,LobbyUiTokens.FontFace.NotoRegular,LobbyUiTokens.WarmIvory,22);Place(_tooltipText.rectTransform,12,-8,296,48);_tooltipText.textWrappingMode=TMPro.TextWrappingModes.Normal;
            _tooltip.gameObject.SetActive(false);
        }
        private void LateUpdate()
        {
            if(_button==null)return;bool enabled=_button.IsInteractable();
            Color bg=Selected?Color.Lerp(LobbyUiTokens.WarmIvory,LobbyUiTokens.PlayfulYellow,.18f):LobbyUiTokens.WarmIvory;
            _background.color=Color.Lerp(bg,LobbyUiTokens.InkNavy,enabled?(_pressed?.08f:_hover?.04f:0):0);
            _focused=EventSystem.current?.currentSelectedGameObject==gameObject;
            _marker.gameObject.SetActive(Selected);_focus.gameObject.SetActive(enabled&&_focused);
            bool show=enabled&&(_hover||_focused)&&_label.preferredWidth>_label.rectTransform.rect.width;
            _tooltip.gameObject.SetActive(show);if(show){_tooltipText.text=_label.text;float h=Mathf.Max(24,_tooltipText.GetPreferredValues(_label.text,296,0).y);_tooltip.sizeDelta=new Vector2(320,h+16);_tooltipText.rectTransform.sizeDelta=new Vector2(296,h);}
        }
        public void OnPointerEnter(PointerEventData e)=>_hover=true;
        public void OnPointerExit(PointerEventData e)=>_hover=false;
        public void OnPointerDown(PointerEventData e)=>_pressed=true;
        public void OnPointerUp(PointerEventData e)=>_pressed=false;
        public void OnSelect(BaseEventData e)=>_focused=true;
        public void OnDeselect(BaseEventData e)=>_focused=false;
    }
}
