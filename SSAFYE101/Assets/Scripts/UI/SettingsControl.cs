using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static GetOut.UI.PersonalStatusHudElements;
using static GetOut.UI.InGameMenuElements;
namespace GetOut.UI
{
    // 장치 키를 조회하지 않는다. Input Action 라우터는 Adjust/EndAdjustment/HomeEnd를 호출한다.
    internal sealed class SettingsControl : Selectable, IPointerClickHandler, ISubmitHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        internal InGameSettingRow Model { get; private set; }
        internal Action<double,bool> Changed;
        internal Action Activated;
        internal bool ReduceMotion;
        internal bool KeepActiveAppearance;
        internal bool IsEditing => _drag;
        private SettingsShapeGraphic _surface, _focus, _track, _progress, _handle, _trackBorder;
        private SettingsShapeGraphic _fieldFill, _focusAccent;
        private TMP_Text _value;
        private RawImage _chevron, _keyboard;
        private bool _hover, _pressed, _focused, _drag, _initialized;
        private float _handleX, _handleSize = 24, _switchBlend;
        internal static SettingsShapeGraphic Shape(string name, Transform parent, Color color, float radius=8, float stroke=0)
        {
            var r=Rect(name,parent); var g=r.gameObject.AddComponent<SettingsShapeGraphic>(); g.color=color; g.Radius=radius; g.Stroke=stroke; g.raycastTarget=false; return g;
        }
        internal void Build(InGameSettingKind kind)
        {
            transition=Transition.None;
            var hit=gameObject.AddComponent<Image>(); hit.color=Color.clear; targetGraphic=hit;
            _surface=Shape("Surface",transform,Color.clear); Stretch(_surface.rectTransform);
            _fieldFill=Shape("FieldFill",transform,Color.clear);Stretch(_fieldFill.rectTransform);_fieldFill.rectTransform.offsetMin=new Vector2(2,2);_fieldFill.rectTransform.offsetMax=new Vector2(-2,-2);
            _focus=Shape("ControlFocus",transform,LobbyUiTokens.InkNavy,8,2); Stretch(_focus.rectTransform);
            _focus.rectTransform.offsetMin=new Vector2(-4,-4); _focus.rectTransform.offsetMax=new Vector2(4,4);
            _focusAccent=Shape("SelectFocusAccent",transform,LobbyUiTokens.PlayfulYellow,8,2);Stretch(_focusAccent.rectTransform);_focusAccent.rectTransform.offsetMin=new Vector2(-4,-4);_focusAccent.rectTransform.offsetMax=new Vector2(4,4);
            _value=Text("Value",transform,18,LobbyUiTokens.FontFace.NotoRegular,LobbyUiTokens.InkNavy,28);
            _track=Shape("Track",transform,LobbyUiTokens.DisabledSurface,14);
            _progress=Shape("Progress",transform,LobbyUiTokens.PlayfulYellow,4);
            _handle=Shape("Handle",transform,LobbyUiTokens.InkNavy,20);
            _trackBorder=Shape("TrackBorder",transform,LobbyUiTokens.InkNavy,14,2);
            _chevron=Icon("SelectChevron",transform,"spectator-chevron");_chevron.rectTransform.pivot=new Vector2(.5f,.5f); Place(_chevron.rectTransform,286,-28,20,20);
            _keyboard=Icon("RebindingKeyboard",transform,"settings-keyboard");
            Model=new InGameSettingRow{Kind=kind}; Apply(Model,false,false); _surface.transform.SetAsFirstSibling();
        }
        internal void Apply(InGameSettingRow row, bool enabled, bool rebinding)
        {
            Model=row; interactable=enabled; _value.text=row.ValueLabel??"";
            bool slider=row.Kind==InGameSettingKind.Slider, toggle=row.Kind==InGameSettingKind.Switch;
            _track.gameObject.SetActive(slider||toggle); _handle.gameObject.SetActive(slider||toggle);
            _trackBorder.gameObject.SetActive(toggle); _progress.gameObject.SetActive(slider);
            _chevron.gameObject.SetActive(row.Kind==InGameSettingKind.Select); _keyboard.gameObject.SetActive(rebinding);
            _surface.Stroke=row.Kind==InGameSettingKind.Select||row.Kind==InGameSettingKind.Key?2:0;
            _surface.SetVerticesDirty();
            if (slider) { Place(_value.rectTransform,360,-18,72,28); _value.alignment=TextAlignmentOptions.MidlineRight; }
            else if (toggle) { Place(_value.rectTransform,12,-10,Mathf.Max(30,_value.preferredWidth),28); _value.alignment=TextAlignmentOptions.MidlineLeft; }
            else { Stretch(_value.rectTransform); _value.rectTransform.offsetMin=new Vector2(rebinding?38:8,0); _value.rectTransform.offsetMax=new Vector2(row.Kind==InGameSettingKind.Select?-48:-8,0); _value.alignment=row.Kind==InGameSettingKind.Select?TextAlignmentOptions.MidlineLeft:TextAlignmentOptions.Midline; }
            if(rebinding) Place(_keyboard.rectTransform,8,-14,20,20);
            if(!enabled) { _hover=_pressed=_drag=false; _focused=false; }
            Render(!_initialized); _initialized=true;
        }
        private void Update() => Render(false);
        private void Render(bool snap)
        {
            if(_surface==null) return;
            bool enabled=IsInteractable()||KeepActiveAppearance, slider=Model.Kind==InGameSettingKind.Slider, toggle=Model.Kind==InGameSettingKind.Switch;
            var ink=enabled?LobbyUiTokens.InkNavy:LobbyUiTokens.DisabledLabel;
            _focused=EventSystem.current?.currentSelectedGameObject==gameObject;
            _value.color=ink; _focus.gameObject.SetActive(enabled&&_focused);
            bool select=Model.Kind==InGameSettingKind.Select;
            _focus.Stroke=select?4:2;_focus.SetVerticesDirty();_focusAccent.gameObject.SetActive(select&&enabled&&_focused);
            _fieldFill.color=select||Model.Kind==InGameSettingKind.Key?(enabled?LobbyUiTokens.WarmIvory:LobbyUiTokens.DisabledSurface):Color.clear;
            _chevron.color=enabled?LobbyUiTokens.InkNavy:LobbyUiTokens.DisabledLabel;
            _surface.color=Model.Kind==InGameSettingKind.Select||Model.Kind==InGameSettingKind.Key?
                (enabled?LobbyUiTokens.InkNavy:LobbyUiTokens.DisabledBorder):Color.Lerp(LobbyUiTokens.WarmIvory,LobbyUiTokens.InkNavy,enabled?(_pressed?.08f:_hover?.04f:0):0);
            if(slider) _surface.color=Color.clear;
            if(slider) {
                float t=Model.HasValue&&Model.Maximum>Model.Minimum?(float)((Model.Value-Model.Minimum)/(Model.Maximum-Model.Minimum)):0;
                float x=14+320*Mathf.Clamp01(t), target=enabled&&(_hover||_drag)?28:24;
                _handleSize=snap||ReduceMotion||!enabled?target:Mathf.MoveTowards(_handleSize,target,4*Time.unscaledDeltaTime/.12f);
                Place(_track.rectTransform,14,-28,320,8); Place(_progress.rectTransform,14,-28,320*Mathf.Clamp01(t),8);
                Place(_handle.rectTransform,x-_handleSize/2,-32+_handleSize/2,_handleSize,_handleSize);
                _track.color=enabled?Color.Lerp(LobbyUiTokens.WarmIvory,LobbyUiTokens.InkNavy,.24f):LobbyUiTokens.DisabledSurface;
                _progress.color=enabled?LobbyUiTokens.PlayfulYellow:LobbyUiTokens.DisabledBorder;
            } else if(toggle) {
                float target=Model.Value>0?28:4; float targetBlend=Model.Value>0?1:0;
                _handleX=snap||ReduceMotion||!enabled?target:Mathf.MoveTowards(_handleX,target,24*Time.unscaledDeltaTime/.12f);
                _switchBlend=snap||!enabled?targetBlend:Mathf.MoveTowards(_switchBlend,targetBlend,Time.unscaledDeltaTime/(ReduceMotion?.08f:.12f));
                float x=24+Mathf.Max(18,_value.preferredWidth);
                Place(_track.rectTransform,x,-10,52,28); Place(_trackBorder.rectTransform,x,-10,52,28); Place(_handle.rectTransform,x+_handleX,-14,20,20);
                _track.color=enabled?Color.Lerp(LobbyUiTokens.WarmIvory,LobbyUiTokens.PlayfulYellow,_switchBlend):LobbyUiTokens.DisabledSurface;
                _trackBorder.color=enabled?LobbyUiTokens.InkNavy:LobbyUiTokens.DisabledBorder;
            }
            _handle.color=ink;
        }
        public override void OnPointerEnter(PointerEventData e){base.OnPointerEnter(e);_hover=true;}
        public override void OnPointerExit(PointerEventData e){base.OnPointerExit(e);_hover=false;}
        public override void OnPointerDown(PointerEventData e){base.OnPointerDown(e);if(IsInteractable())_pressed=true;}
        public override void OnPointerUp(PointerEventData e){base.OnPointerUp(e);_pressed=false;}
        public override void OnSelect(BaseEventData e){base.OnSelect(e);_focused=true;}
        public override void OnDeselect(BaseEventData e){base.OnDeselect(e);_focused=false;if(_drag)EndAdjustment();}
        public void OnSubmit(BaseEventData e){ if(!IsInteractable())return;if(Model.Kind==InGameSettingKind.Switch)Changed?.Invoke(Model.Value>0?0:1,true);else if(Model.Kind!=InGameSettingKind.Slider)Activated?.Invoke(); }
        public void OnPointerClick(PointerEventData e){if(e.button!=PointerEventData.InputButton.Left||!IsInteractable())return;if(Model.Kind==InGameSettingKind.Slider)PointerValue(e,true);else OnSubmit(e);}
        public void OnBeginDrag(PointerEventData e){if(Model.Kind!=InGameSettingKind.Slider||!IsInteractable())return;_drag=true;PointerValue(e,false);}
        public void OnDrag(PointerEventData e){if(_drag&&IsInteractable())PointerValue(e,false);}
        public void OnEndDrag(PointerEventData e){if(_drag){PointerValue(e,true);_drag=false;}}
        private void PointerValue(PointerEventData e)
        { PointerValue(e, false); }
        private void PointerValue(PointerEventData e,bool ended)
        {
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,e.position,e.pressEventCamera,out var p))return;
            var r=((RectTransform)transform).rect;
            Change(Model.Minimum+Mathf.Clamp01((p.x-r.xMin-14)/320)*(Model.Maximum-Model.Minimum),ended);
        }
        internal void Adjust(int direction,bool large=false) {if(IsInteractable()&&Model.Kind==InGameSettingKind.Slider)Change(Model.Value+direction*(large?Model.LargeStep:Model.Step),false);}
        internal void HomeEnd(bool end){if(IsInteractable()&&Model.Kind==InGameSettingKind.Slider)Change(end?Model.Maximum:Model.Minimum,true);}
        internal void EndAdjustment(){if(Model.Kind==InGameSettingKind.Slider&&IsInteractable())Changed?.Invoke(Model.Value,true);_drag=false;}
        private void Change(double value,bool ended)
        {
            if(!IsInteractable()||!Model.HasValue||Model.Maximum<=Model.Minimum||Model.Step<=0)return;
            value=Model.Minimum+Math.Round((value-Model.Minimum)/Model.Step,MidpointRounding.AwayFromZero)*Model.Step;
            Changed?.Invoke(Math.Max(Model.Minimum,Math.Min(Model.Maximum,value)),ended);
        }
        public override void OnMove(AxisEventData e)
        { if(Model.Kind==InGameSettingKind.Slider&&(e.moveDir==MoveDirection.Left||e.moveDir==MoveDirection.Right)){Adjust(e.moveDir==MoveDirection.Right?1:-1);EndAdjustment();e.Use();}else base.OnMove(e); }
    }
}
