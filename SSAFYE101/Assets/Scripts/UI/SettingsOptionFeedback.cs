using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static GetOut.UI.PersonalStatusHudElements;
namespace GetOut.UI
{
    internal sealed class SettingsOptionFeedback:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler
    {
        internal bool Selected;
        private bool _hover;
        private SettingsShapeGraphic _background,_focus;
        private RawImage _check;
        internal void Configure()
        {
            _background=SettingsControl.Shape("OptionSurface",transform,Color.clear,0);Stretch(_background.rectTransform);_background.transform.SetAsFirstSibling();
            _focus=SettingsControl.Shape("OptionFocus",transform,LobbyUiTokens.InkNavy,4,2);Stretch(_focus.rectTransform);_focus.rectTransform.offsetMin=new Vector2(2,2);_focus.rectTransform.offsetMax=new Vector2(-2,-2);
            _check=Icon("SelectedCheck",transform,"prompt-success");Place(_check.rectTransform,272,-18,20,20);_check.material=LobbyUiResources.LoadIconSilhouetteMaterial();_check.color=LobbyUiTokens.InkNavy;
        }
        private void LateUpdate()
        {
            _background.color=Selected?LobbyUiTokens.PlayfulYellow:Color.Lerp(LobbyUiTokens.WarmIvory,LobbyUiTokens.InkNavy,_hover?.04f:0);
            _check.gameObject.SetActive(Selected);_focus.gameObject.SetActive(EventSystem.current?.currentSelectedGameObject==gameObject);
        }
        public void OnPointerEnter(PointerEventData e)=>_hover=true;
        public void OnPointerExit(PointerEventData e)=>_hover=false;
    }
}

