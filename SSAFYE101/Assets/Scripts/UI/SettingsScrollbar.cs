using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static GetOut.UI.PersonalStatusHudElements;
namespace GetOut.UI
{
    internal sealed class SettingsScrollbar : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,IPointerDownHandler,IBeginDragHandler,IDragHandler,IEndDragHandler
    {
        private ScrollRect _scroll;
        private SettingsShapeGraphic _track,_thumb;
        private bool _hover,_drag,_reduced;
        private float _width=8,_length,_thumbY,_grab;
        internal void Configure(ScrollRect scroll)
        {
            _scroll=scroll;var hit=gameObject.AddComponent<Image>();hit.color=Color.clear;
            _track=SettingsControl.Shape("ScrollbarTrack",transform,LobbyUiTokens.DisabledSurface,4);_thumb=SettingsControl.Shape("ScrollbarThumb",transform,LobbyUiTokens.InkNavy,4);
            _scroll.onValueChanged.AddListener(_=>Refresh());
        }
        internal void SetGeometry(float x,float y,float height,bool reduced)
        {Place((RectTransform)transform,x,y,20,height);_reduced=reduced;Refresh();}
        internal void Refresh()
        {
            if(_scroll==null)return;float v=((RectTransform)transform).rect.height,c=_scroll.content.rect.height;
            bool overflow=c>v+.1f;_track.gameObject.SetActive(overflow);_thumb.gameObject.SetActive(overflow);
            if(!overflow)return;_length=Mathf.Min(v,Mathf.Max(40,v*v/c));
            _thumbY=Mathf.Clamp01(_scroll.content.anchoredPosition.y/(c-v))*(v-_length);
            Place(_track.rectTransform,6,0,8,v);Place(_thumb.rectTransform,(20-_width)/2,-_thumbY,_width,_length);
        }
        private void Update(){float target=_scroll!=null&&_scroll.enabled&&(_hover||_drag)?12:8;_width=_reduced?target:Mathf.MoveTowards(_width,target,4*Time.unscaledDeltaTime/.12f);Refresh();}
        public void OnPointerEnter(PointerEventData e)=>_hover=true;
        public void OnPointerExit(PointerEventData e)=>_hover=false;
        private float Y(PointerEventData e){RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,e.position,e.pressEventCamera,out var p);return -p.y;}
        public void OnPointerDown(PointerEventData e){if(!_scroll.enabled)return;float y=Y(e);_grab=y>=_thumbY&&y<=_thumbY+_length?y-_thumbY:_length/2;Set(y);}
        public void OnBeginDrag(PointerEventData e){if(_scroll.enabled)_drag=true;}
        public void OnDrag(PointerEventData e){if(_drag&&_scroll.enabled)Set(Y(e));}
        public void OnEndDrag(PointerEventData e)=>_drag=false;
        private void Set(float y){float v=((RectTransform)transform).rect.height;if(v<=_length)return;_scroll.StopMovement();_scroll.verticalNormalizedPosition=1-Mathf.Clamp01((y-_grab)/(v-_length));}
    }
}

