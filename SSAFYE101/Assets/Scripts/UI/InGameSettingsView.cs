using System;
using System.Collections.Generic;
using System.Linq;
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
    public sealed class InGameSettingsView : MonoBehaviour
    {
        private IInGameSettingsSource _source;
        private InGameSettingsSnapshot _snapshot;
        private InGameMenuView _menu;
        private bool _subscribed, _transition, _opening, _appFocused=true, _modalSent, _reset, _rendering;
        private int? _focusScene;
        private string _context, _session, _categoryId, _schema, _dialogToken, _resetRevision, _restoreFocus, _lastFocus, _toastId;
        private long _revision=-1;
        private int _lastBack=-1, _modalFrame=-1;
        private double _motionAt, _toastAt, _categoryAt=-100;
        private float _remaining=15, _width=440;
        private string _pendingCategoryId;
        private bool _categoryMoving, _categorySwapped, _optionsClosing;
        private double _optionsAt;
        private RectTransform _optionsList;
        private float _optionsY, _optionsDirection;
        public bool IsCategoryTransitioning => _categoryMoving;
        public bool OptionsVisible => _popup!=null&&_popup.gameObject.activeSelf;
        public bool OptionsAnimating => OptionsVisible&&(_optionsClosing||Time.unscaledTimeAsDouble-_optionsAt<(_snapshot.ReduceMotion?.08:.14));
        private readonly Dictionary<string,(float scroll,string focus)> _memory=new();
        private readonly Dictionary<string,SettingsRowView> _rows=new();
        private readonly Dictionary<string,Button> _nav=new();
        private readonly List<RectTransform> _sectionHeaders=new();
        private readonly List<Selectable> _scope=new();
        private readonly System.Collections.Generic.HashSet<string> _pendingRequests=new();
        private RectTransform _root,_panel,_body,_content,_modal,_dialog,_popup,_navRoot;
        private CanvasGroup _input,_contentFade,_modalInput,_popupInput;
        private Image _standaloneDim;
        private ScrollRect _scroll;
        private SettingsScrollbar _bar;
        private TMP_Text _title,_warning,_categoryTitle,_headerFeedback,_resetReason,_dialogTitle,_dialogBody,_countLabel,_countValue,_toast;
        private SettingsShapeGraphic _countTrack,_countFill;
        private readonly List<GameObject> _comparison=new();
        public Canvas HudCanvas { get; private set; }
        public Button BackButton { get; private set; }
        public Button ResetButton { get; private set; }
        public Button CancelButton { get; private set; }
        public Button ConfirmButton { get; private set; }
        public Button CloseConflictButton { get; private set; }
        public bool IsOpen { get; private set; }
        public bool IsTransitioning => _transition;
        public bool ModalVisible => _reset || _snapshot?.Dialog != null;
        public string SelectedCategory => _categoryId;
        public float DisplaySeconds => _remaining;
        public float PanelWidth => _width;
        public float ScrollOffset => _scroll?.content.anchoredPosition.y??0;
        public string AccessibleText { get; private set; }
        public event Action ReturnedToMenu;

        private void Awake()=>Build();
        private void OnEnable(){Build();Subscribe();Refresh();}
        private void OnDisable(){Unsubscribe();ForceClose(true);}
        private void OnDestroy(){Unsubscribe();ReleaseFocus();if(_menu!=null)_menu.OpenChanged-=MenuOpenChanged;}
        private void OnApplicationFocus(bool focus)=>SetApplicationFocused(focus);
        public void SetApplicationFocused(bool focus) { _appFocused=focus; UpdateCountdown(); }
        public void Bind(IInGameSettingsSource source,InGameMenuView menu=null)
        {
            Build();if(ReferenceEquals(_source,source)&&_menu==menu){Refresh();return;}
            Unsubscribe();ForceClose(true);if(_menu!=null)_menu.OpenChanged-=MenuOpenChanged;
            _source=source;_menu=menu;if(_menu!=null)_menu.OpenChanged+=MenuOpenChanged;
            _standaloneDim.enabled = _menu == null;
            _context=_session=null;_revision=-1;_snapshot=null;_memory.Clear();_schema=null;Subscribe();Refresh();
        }
        private void Subscribe(){if(_subscribed||_source==null||!isActiveAndEnabled)return;_source.Changed+=Refresh;_subscribed=true;}
        private void Unsubscribe(){if(!_subscribed)return;_source.Changed-=Refresh;_subscribed=false;}
        private void MenuOpenChanged(bool open){if(!open){ForceClose(false);_memory.Clear();_categoryId=null;}}
        private bool Current(bool interactive=true)
        {
            var s=_source?.CurrentSnapshot;
            return isActiveAndEnabled&&IsOpen&&s!=null&&s.Available&&s.InputSceneHandle.HasValue&&
                s.ContextId==_context&&s.MenuSessionId==_session&&s.Revision==_revision&&s.InputSceneHandle==_focusScene&&
                (!interactive||s.InputEnabled);
        }
        private InGameSettingsCategory Category()=>_snapshot?.Categories?.FirstOrDefault(c=>c.Id==_categoryId);
        public void Open()
        {
            Refresh();if(IsOpen||_snapshot==null||!_snapshot.Available||!_snapshot.InputEnabled||!_snapshot.InputSceneHandle.HasValue)return;
            if(_menu!=null&&(!_menu.IsOpen||_menu.ConfirmationVisible))return;
            IsOpen=true;_opening=true;_transition=true;_motionAt=Time.unscaledTimeAsDouble;
            _dialogToken=_snapshot.Dialog?.Token;_modalFrame=Time.frameCount;_remaining=15;_modalSent=false;
            _root.gameObject.SetActive(true);_panel.gameObject.SetActive(true);AcquireFocus();
            if(_categoryId==null||Category()==null)_categoryId=_snapshot.InitialCategoryId;
            if(Category()==null){ForceClose(false);return;}
            _schema=null;RenderCategory();RestoreMemory();RefreshVisuals();
            if(_menu!=null)_menu.SetSettingsTransition(true,1,440);
            ClearSelection();
        }
        public void HandleBack()
        {
            if(_lastBack==Time.frameCount||!Current()||_transition)return;_lastBack=Time.frameCount;
            UiSfxPlayer.Play(UiSfxCue.Back);// Esc 와 SettingsBack 버튼(Silent) 둘 다 여기서 한 번
            if(_popup.gameObject.activeSelf){CloseOptions();return;}
            if(ModalVisible){CancelModal();return;}
            if(!string.IsNullOrEmpty(_snapshot.RebindingRowId)){Send(InGameSettingsAction.CancelRebind,_snapshot.RebindingRowId);return;}
            ReturnToMenu();
        }
        public void ReturnToMenu()
        {
            if(!Current()||_transition||ModalVisible||!string.IsNullOrEmpty(_snapshot.RebindingRowId))return;
            Remember();CloseOptions(false);_opening=false;_transition=true;_motionAt=Time.unscaledTimeAsDouble;RefreshVisuals();ClearSelection();
        }
        private void ForceClose(bool returnMenu)
        {
            IsOpen=false;_transition=false;_reset=false;_dialogToken=null;_modalSent=false;
            _categoryMoving=false;_pendingCategoryId=null;_optionsClosing=false;
            if(_popup!=null)CloseOptions(false);
            if(_root!=null)_root.gameObject.SetActive(false);ReleaseFocus();ClearSelection();
            if(returnMenu&&_menu!=null&&_menu.IsOpen){_menu.SetSettingsVisible(false);_menu.SetSettingsTransition(false);}
        }
        private void AcquireFocus()
        {
            if(_focusScene==_snapshot.InputSceneHandle)return;ReleaseFocus();_focusScene=_snapshot.InputSceneHandle;
            if(_focusScene.HasValue)InputFocus.Acquire(_focusScene.Value,this);
        }
        private void ReleaseFocus(){if(_focusScene.HasValue)InputFocus.Release(_focusScene.Value,this);_focusScene=null;}
        private void Refresh()
        {
            if(!isActiveAndEnabled)return;
            var s=_source?.CurrentSnapshot;
            if(s==null||!s.Available||!s.InputSceneHandle.HasValue){ForceClose(true);_snapshot=s;return;}
            if(s.ContextId==_context&&s.MenuSessionId==_session&&s.Revision<_revision)return;
            if(s.ContextId!=_context||s.MenuSessionId!=_session||s.Revision>_revision)_pendingRequests.Clear();
            bool sessionChanged=s.ContextId!=_context||s.MenuSessionId!=_session;
            if(sessionChanged){ForceClose(true);_memory.Clear();_categoryId=null;_schema=null;}
            string oldRebind=_snapshot?.RebindingRowId;
            _snapshot=s;_context=s.ContextId;_session=s.MenuSessionId;_revision=s.Revision;
            if(!IsOpen)return;
            if(_focusScene!=s.InputSceneHandle){ForceClose(true);return;}
            if(_reset&&_resetRevision!=ResetSignature()){_reset=false;Select(ResetButton);}
            var d=s.Dialog;
            string token=d?.Token;
            if(token!=_dialogToken)
            {
                bool was=_dialogToken!=null;_dialogToken=token;_modalSent=false;_modalFrame=Time.frameCount;_remaining=15;
                if(d!=null){Remember();_restoreFocus="Control_"+d.RowId;CloseOptions(false);_reset=false;}
                else if(was){_reset=false;_restoreFocus??="Reset";}
            }
            RenderCategory();RefreshVisuals();
            if(d!=null&&Time.frameCount==_modalFrame)Select(CancelButton);
            else if(d==null&&!_reset&&!OptionsVisible&&!string.IsNullOrEmpty(_restoreFocus)){RestoreFocus(_restoreFocus);_restoreFocus=null;}
            else if(!string.IsNullOrEmpty(oldRebind)&&string.IsNullOrEmpty(s.RebindingRowId))RestoreFocus("Control_"+oldRebind);
        }
        private void RefreshVisuals()
        {
            if(_snapshot==null)return;
            _title.text=_snapshot.Title??"";_warning.text=_snapshot.Warning??"";ButtonLabel(BackButton).text=_snapshot.BackLabel??"";
            BackButton.gameObject.name="SettingsBack";
            ButtonLabel(ResetButton).text=_snapshot.ResetLabel??"";
            bool enabled=Current()&&!_transition&&!ModalVisible&&string.IsNullOrEmpty(_snapshot.RebindingRowId)&&!_popup.gameObject.activeSelf;
            _input.interactable=_input.blocksRaycasts=Current()&&!_transition&&!ModalVisible&&!_popup.gameObject.activeSelf;
            BackButton.interactable=enabled;
            var c=Category();_categoryTitle.text=c?.Label??"";
            bool canReset=c!=null&&c.CanReset&&!string.IsNullOrEmpty(c.ResetTitle)&&!string.IsNullOrEmpty(c.ResetDescription);
            ResetButton.interactable=enabled&&canReset&&!_pendingRequests.Contains(InGameSettingsAction.ResetCategory+"|"+_categoryId);
            _headerFeedback.text=!string.IsNullOrEmpty(c?.ResetFeedback)?c.ResetFeedback:c?.ResetDisabledReason??"";
            _resetReason.text=!string.IsNullOrEmpty(c?.ResetFeedback)?c?.ResetDisabledReason??"":"";
            foreach(var row in _rows.Values){row.Control.KeepActiveAppearance=OptionsVisible&&_restoreFocus=="Control_"+row.Model.Id;row.Apply(c.Rows.First(r=>r.Id==row.Model.Id),_snapshot,enabled || (Current()&&!_transition&&!ModalVisible&&_snapshot.RebindingRowId==row.Model.Id));}
            foreach(var row in _rows.Values)if(_pendingRequests.Contains(InGameSettingsAction.Retry+"|"+row.Model.Id))row.Retry.interactable=false;
            _scroll.enabled=enabled;
            foreach(var item in _nav)
            {
                item.Value.interactable=enabled;
                var model=_snapshot.Categories.First(cat=>cat.Id==item.Key);
                var label=item.Value.GetComponentInChildren<TMP_Text>();label.text=model.Label??"";
                label.font=LobbyUiResources.LoadFont(item.Key==_categoryId?LobbyUiTokens.FontFace.NotoBold:LobbyUiTokens.FontFace.NotoRegular);
                item.Value.GetComponent<SettingsNavigationFeedback>().Selected=item.Key==_categoryId;
            }
            if(_snapshot.ToastId!=_toastId){_toastId=_snapshot.ToastId;_toastAt=Time.unscaledTimeAsDouble;}
            _toast.text=_snapshot.ToastText??"";
            RenderModal();LayoutRows();BuildScope();
            AccessibleText=IsOpen?(_snapshot.BackAccessibleName+" "+_title.text+" "+_warning.text+" "+_categoryTitle.text+" "+(ModalVisible?_dialogTitle.text+" "+_dialogBody.text:"")):"";
        }
        private void RenderCategory()
        {
            var c=Category();if(c==null){_categoryId=_snapshot.InitialCategoryId;c=Category();}if(c==null){ForceClose(true);return;}
            string schema=string.Join("|",c.Rows.Select(r=>r.Id+":"+r.Kind+":"+r.Section));
            string key=c.Id+";"+schema+";"+string.Join("|",_snapshot.Categories.Select(cat=>cat.Id));
            if(_schema==key)return;_schema=key;
            foreach(var row in _rows.Values){row.Root.gameObject.SetActive(false);Destroy(row.Root.gameObject);}_rows.Clear();
            foreach(var r in _sectionHeaders){r.gameObject.SetActive(false);Destroy(r.gameObject);}_sectionHeaders.Clear();
            if(_nav.Count==0||!_nav.Keys.SequenceEqual(_snapshot.Categories.Select(cat=>cat.Id)))
            {
                foreach(var n in _nav.Values){n.gameObject.SetActive(false);Destroy(n.gameObject);}_nav.Clear();
                int index=0;foreach(var cat in _snapshot.Categories)
                {
                    string id=cat.Id;var root=Rect("Category_"+id,_navRoot,4,-4-index++*64,240,56);
                    var button=root.gameObject.AddComponent<Button>();button.transition=Selectable.Transition.None;
                    var hit=root.gameObject.AddComponent<Image>();hit.color=Color.clear;button.targetGraphic=hit;
                    var icon=Icon("CategoryIcon",root,cat.IconResource);Place(icon.rectTransform,16,-16,24,24);
                    var label=Text("CategoryLabel",root,18,LobbyUiTokens.FontFace.NotoRegular,LobbyUiTokens.InkNavy,28);Place(label.rectTransform,52,-14,172,28);
                    root.gameObject.AddComponent<SettingsNavigationFeedback>().Configure(button);UiSfxButtonHook.Attach(button);
                    button.onClick.AddListener(()=>SelectCategory(id));_nav.Add(id,button);
                }
            }
            string section=null;foreach(var r in c.Rows)
            {
                if(!string.IsNullOrEmpty(r.Section)&&r.Section!=section)
                {
                    section=r.Section;var header=Rect("Section_"+r.Id,_content,8,0,496,72);
                    var marker=SettingsControl.Shape("SectionMarker",header,LobbyUiTokens.PlayfulYellow,0);Place(marker.rectTransform,0,-32,4,24);
                    var title=Text("SectionTitle",header,22,LobbyUiTokens.FontFace.NotoBold,LobbyUiTokens.InkNavy,28);Place(title.rectTransform,16,-30,480,34);title.text=section;
                    _sectionHeaders.Add(header);
                }
                string id=r.Id;
                _rows.Add(id,new SettingsRowView(_content,r,(value,end)=>Change(id,value,end),()=>Activate(id),()=>Send(InGameSettingsAction.Retry,id),LayoutRows));
            }
        }
        public void SelectCategory(string id)
        {
            if(!Current()||_transition||ModalVisible||!string.IsNullOrEmpty(_snapshot.RebindingRowId)||_popup.gameObject.activeSelf||(_categoryId==id&&!_categoryMoving))return;
            if(!_snapshot.Categories.Any(c=>c.Id==id))return;
            Remember();_pendingCategoryId=id;_categoryAt=Time.unscaledTimeAsDouble;_categoryMoving=true;_categorySwapped=false;
            if(_snapshot.ReduceMotion)AdvanceCategory();
        }
        private void AdvanceCategory()
        {
            if(!_categoryMoving)return;float elapsed=(float)(Time.unscaledTimeAsDouble-_categoryAt);
            if(_snapshot.ReduceMotion||elapsed>=.07f)
            {
                if(!_categorySwapped){_categoryId=_pendingCategoryId;_schema=null;RenderCategory();RefreshVisuals();RestoreMemory();Select(_nav[_categoryId]);_categorySwapped=true;}
                _contentFade.alpha=_snapshot.ReduceMotion?1:Mathf.Clamp01((elapsed-.07f)/.07f);
            }
            else _contentFade.alpha=1-Mathf.Clamp01(elapsed/.07f);
            if(_snapshot.ReduceMotion||elapsed>=.14f){_categoryMoving=false;_pendingCategoryId=null;_contentFade.alpha=1;}
        }
        private void Remember()
        {
            var selected=EventSystem.current?.currentSelectedGameObject;
            if(selected!=null&&selected.transform.IsChildOf(_content))_lastFocus=selected.name;
            if(_categoryId!=null)_memory[_categoryId]=(ScrollOffset,_lastFocus);
        }
        private void RestoreMemory()
        {
            LayoutRows();if(_memory.TryGetValue(_categoryId,out var m)){SetScroll(m.scroll);_lastFocus=m.focus;}else{SetScroll(0);_lastFocus=null;}
        }
        public void SetScroll(float offset)
        { if(_scroll==null)return;_scroll.StopMovement();_content.anchoredPosition=new Vector2(0,Mathf.Clamp(offset,0,Mathf.Max(0,_content.rect.height-_scroll.viewport.rect.height)));_bar?.Refresh(); }
        private void LayoutRows()
        {
            if(_rendering||_content==null||Category()==null)return;_rendering=true;
            float y=8;string section=null;int sectionIndex=0;
            foreach(var row in _rows.Values)
            {
                if(!string.IsNullOrEmpty(row.Model.Section)&&row.Model.Section!=section)
                {section=row.Model.Section;var h=_sectionHeaders[sectionIndex++];h.anchoredPosition=new Vector2(8,-y);y+=72;}
                row.Layout();row.Root.anchoredPosition=new Vector2(8,-y);y+=row.Height;
            }
            _content.sizeDelta=new Vector2(512,y+8);_bar?.Refresh();_rendering=false;
        }
        private bool RowAllowed(string id,out InGameSettingRow row)
        {
            row=_source?.CurrentSnapshot?.Categories?.FirstOrDefault(c=>c.Id==_categoryId)?.Rows?.FirstOrDefault(r=>r.Id==id);
            return Current()&&!_transition&&!_categoryMoving&&!ModalVisible&&row!=null&&row.Enabled&&row.HasValue;
        }
        private void Change(string id,double value,bool ended)
        {
            if(!RowAllowed(id,out var row)||!string.IsNullOrEmpty(_snapshot.RebindingRowId))return;
            if(double.IsNaN(value)||double.IsInfinity(value))return;
            if(row.Kind==InGameSettingKind.Slider&&(value<row.Minimum||value>row.Maximum||row.Step<=0))return;
            Send(InGameSettingsAction.Change,id,number:value,ended:ended);
        }
        private void Activate(string id)
        {
            if(!RowAllowed(id,out var row)||!string.IsNullOrEmpty(_snapshot.RebindingRowId))return;
            if(row.Kind==InGameSettingKind.Select)OpenOptions(row);
            if(row.Kind==InGameSettingKind.Key){_restoreFocus="Control_"+id;Send(InGameSettingsAction.BeginRebind,id);}
        }
        public void AdjustSelected(int direction,bool large=false)
        {if(!Current()||_transition||ModalVisible)return;EventSystem.current?.currentSelectedGameObject?.GetComponent<SettingsControl>()?.Adjust(direction,large);}
        public void EndAdjustment()=>EventSystem.current?.currentSelectedGameObject?.GetComponent<SettingsControl>()?.EndAdjustment();
        public void HomeEnd(bool end)
        {if(!Current()||_transition||ModalVisible)return;EventSystem.current?.currentSelectedGameObject?.GetComponent<SettingsControl>()?.HomeEnd(end);}
        private void Send(InGameSettingsAction action,string target,string token=null,double number=0,string option=null,bool ended=true)
        {
            if(!Current(action!=InGameSettingsAction.RevertDisplay))return;
            string key=action+"|"+target;bool dedupe=action==InGameSettingsAction.Retry||action==InGameSettingsAction.ResetCategory;
            if(action==InGameSettingsAction.Retry){var row=_source.CurrentSnapshot.Categories.SelectMany(c=>c.Rows).FirstOrDefault(r=>r.Id==target);if(row==null||!row.CanRetry||string.IsNullOrEmpty(row.Error)||ModalVisible)return;}
            if(dedupe&&!_pendingRequests.Add(key))return;
            if(dedupe)RefreshVisuals();
            try{_source.Request(new InGameSettingsRequest(action,_context,_revision,target,token,number,option,ended));}
            catch{_pendingRequests.Remove(key);_modalSent=false;RefreshVisuals();throw;}
        }
        private string ResetSignature(){var c=Category();return c==null?"":c.Id+"|"+c.ResetTitle+"|"+c.ResetDescription+"|"+c.CanReset;}
        public void RequestReset()
        {
            if(!Current()||_transition||_categoryMoving||ModalVisible||!string.IsNullOrEmpty(_snapshot.RebindingRowId)||!ResetButton.IsInteractable())return;
            _reset=true;_resetRevision=ResetSignature();_modalSent=false;_modalFrame=Time.frameCount;_restoreFocus="Reset";RefreshVisuals();Select(CancelButton);
        }
        public void CancelModal()
        {
            if(!Current()||_modalSent||_transition)return;
            if(_reset){_reset=false;RefreshVisuals();Select(ResetButton);_restoreFocus=null;return;}
            var d=_snapshot.Dialog;if(d==null)return;
            _modalSent=true;RefreshVisuals();Send(d.IsDisplay?InGameSettingsAction.RevertDisplay:InGameSettingsAction.CancelConflict,d.RowId,d.Token);
        }
        public void ConfirmModal()
        {
            if(!Current()||_modalSent||Time.frameCount<=_modalFrame||_transition)return;
            var d=_source.CurrentSnapshot.Dialog;
            if(_reset)
            {
                var latest=_source.CurrentSnapshot.Categories.FirstOrDefault(c=>c.Id==_categoryId);
                if(_resetRevision!=ResetSignature()||latest==null||!latest.CanReset||latest.ResetTitle!=Category().ResetTitle||latest.ResetDescription!=Category().ResetDescription){_reset=false;Refresh();return;}
                _reset=false;_modalSent=true;Send(InGameSettingsAction.ResetCategory,_categoryId);
                // 공급자의 실제 성공·일부 실패·화면 확인 응답으로 표시를 결정한다.
                Refresh();if(_snapshot.Dialog==null){_modalSent=false;RestoreFocus("Reset");_restoreFocus=null;}
            }
            else if(d!=null&&d.Token==_dialogToken&&d.Title==_dialogTitle.text&&d.Description==_dialogBody.text&&d.CanConfirm&&(!d.IsDisplay||d.DisplayReady))
            { _modalSent=true;RefreshVisuals();Send(d.IsDisplay?InGameSettingsAction.KeepDisplay:InGameSettingsAction.SwapKeys,d.RowId,d.Token); }
        }
        private void RenderModal()
        {
            bool visible=ModalVisible;_modal.gameObject.SetActive(visible);
            if(!visible)return;var d=_snapshot.Dialog;bool display=d?.IsDisplay==true;bool conflict=d!=null&&!display;
            _dialogTitle.text=_reset?Category().ResetTitle:d?.Title??"";_dialogBody.text=_reset?Category().ResetDescription:d?.Description??"";
            ButtonLabel(CancelButton).text=_reset?_snapshot.CancelLabel:d?.CancelLabel??"";ButtonLabel(ConfirmButton).text=_reset?_snapshot.ResetLabel:d?.ConfirmLabel??"";
            bool enabled=Current()&&!_transition&&!_modalSent;
            _modalInput.interactable=_modalInput.blocksRaycasts=enabled;CancelButton.interactable=enabled;
            ConfirmButton.interactable=enabled&&(_reset||(d!=null&&d.CanConfirm&&(!display||d.DisplayReady)));
            CloseConflictButton.gameObject.SetActive(conflict);CloseConflictButton.interactable=enabled;
            _countLabel.gameObject.SetActive(display);_countValue.gameObject.SetActive(display);_countTrack.gameObject.SetActive(display);_countFill.gameObject.SetActive(display);
            foreach(var item in _comparison)item.SetActive(conflict);
            float titleH=Mathf.Max(40,_dialogTitle.GetPreferredValues(_dialogTitle.text,conflict?512:576,0).y);
            float bodyH=Mathf.Max(56,_dialogBody.GetPreferredValues(_dialogBody.text,576,0).y);
            float top=32+titleH+16+bodyH+32;
            Place(_dialogTitle.rectTransform,32,-32,conflict?512:576,titleH);Place(_dialogBody.rectTransform,32,-48-titleH,576,bodyH);
            if(display){Place(_countLabel.rectTransform,32,-top,440,24);Place(_countValue.rectTransform,488,-top,120,24);Place(_countTrack.rectTransform,32,-top-30,576,12);Place(_countFill.rectTransform,32,-top-30,576*_remaining/15,12);top+=74;}
            if(conflict){SetComparison(0,d.FirstAction,d.FirstBefore,d.FirstAfter,d,top);SetComparison(1,d.SecondAction,d.SecondBefore,d.SecondAfter,d,top+102);top+=204;}
            float confirmW=Mathf.Max(160,ButtonLabel(ConfirmButton).preferredWidth+48), cancelW=Mathf.Max(160,ButtonLabel(CancelButton).preferredWidth+48);
            Place((RectTransform)ConfirmButton.transform,608-confirmW,-top,confirmW,56);Place((RectTransform)CancelButton.transform,592-confirmW-cancelW,-top,cancelW,56);
            _dialog.sizeDelta=new Vector2(640,top+88);UpdateCountdown();
        }
        private void SetComparison(int index,string action,string before,string after,InGameSettingsDialog d,float top)
        {
            var root=_comparison[index].GetComponent<RectTransform>();Place(root,32,-top,576,78);
            root.Find("Action").GetComponent<TMP_Text>().text=action??"";
            root.Find("BeforeLabel").GetComponent<TMP_Text>().text=d.BeforeLabel??"";root.Find("AfterLabel").GetComponent<TMP_Text>().text=d.AfterLabel??"";
            root.Find("Before/Value").GetComponent<TMP_Text>().text=before??"";root.Find("After/Value").GetComponent<TMP_Text>().text=after??"";
        }
        public void AdvanceDisplayCountdown(float seconds)
        {
            var d=_snapshot?.Dialog;
            if(!IsOpen||_transition||d==null||!d.IsDisplay||!d.DisplayReady||!_appFocused||_modalSent||Time.frameCount<=_modalFrame)return;
            _remaining=Mathf.Max(0,_remaining-Mathf.Max(0,seconds));UpdateCountdown();
            if(_remaining<=0){_modalSent=true;RefreshVisuals();Send(InGameSettingsAction.RevertDisplay,d.RowId,d.Token);}
        }
        private void UpdateCountdown()
        {
            if(_countLabel==null||_snapshot?.Dialog?.IsDisplay!=true)return;
            _countLabel.text=_appFocused?_snapshot.CountdownLabel??"":_snapshot.PausedLabel??"";
            try{_countValue.text=string.Format(_snapshot.SecondsFormat??"{0}",Mathf.CeilToInt(_remaining));}catch(FormatException){_countValue.text="";}
            _countFill.rectTransform.sizeDelta=new Vector2(576*_remaining/15,12);
        }
        private void OpenOptions(InGameSettingRow row)
        {
            if(row.OptionIds==null||row.OptionLabels==null||row.OptionIds.Length!=row.OptionLabels.Length||row.OptionIds.Length==0)return;
            CloseOptions(false);_popup.gameObject.SetActive(true);_restoreFocus="Control_"+row.Id;
            var list=Rect("OptionsList",_popup,0,0,320,Mathf.Min(336,row.OptionIds.Length*56));
            Panel(list,LobbyUiTokens.WarmIvory);Border(list);
            var vp=Rect("OptionsViewport",list);Stretch(vp);vp.gameObject.AddComponent<RectMask2D>();var scroll=vp.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.viewport=vp;scroll.movementType=ScrollRect.MovementType.Clamped;
            var content=Rect("Options",vp,0,0,320,row.OptionIds.Length*56);scroll.content=content;_scope.Clear();
            var corners=new Vector3[4];_rows[row.Id].Control.GetComponent<RectTransform>().GetWorldCorners(corners);
            var point=_panel.InverseTransformPoint(corners[0]);float y=point.y-4;float available=_panel.rect.height+y-16;if(available<list.rect.height)y+=list.rect.height+64;
            Place(list,point.x+_panel.rect.width,y,320,list.sizeDelta.y);
            _optionsList=list;_optionsY=y;_optionsDirection=available<list.rect.height?-1:1;_optionsAt=Time.unscaledTimeAsDouble;_optionsClosing=false;_popupInput.interactable=_popupInput.blocksRaycasts=true;_popupInput.alpha=0;
            for(int i=0;i<row.OptionIds.Length;i++)
            {
                string option=row.OptionIds[i],id=row.Id;var item=Rect("Option_"+i,content,0,-i*56,320,56);
                var hit=item.gameObject.AddComponent<Image>();hit.color=Color.clear;var b=item.gameObject.AddComponent<Button>();b.transition=Selectable.Transition.None;b.targetGraphic=hit;b.onClick.AddListener(()=>Choose(id,option));
                var label=Text("OptionLabel",item,18,LobbyUiTokens.FontFace.NotoRegular,LobbyUiTokens.InkNavy,28);Place(label.rectTransform,16,-14,244,28);label.text=row.OptionLabels[i];
                var feedback=item.gameObject.AddComponent<SettingsOptionFeedback>();feedback.Configure();UiSfxButtonHook.Attach(b);feedback.Selected=option==row.OptionId;_scope.Add(b);
            }
            list.Find("Border").SetAsLastSibling();RefreshVisuals();OptionNavigation();int selected=Array.IndexOf(row.OptionIds,row.OptionId);Select(_scope[Mathf.Max(0,selected)]);
        }
        private void Choose(string id,string option)
        {
            if(!RowAllowed(id,out var row)||!row.OptionIds.Contains(option))return;CloseOptions();Send(InGameSettingsAction.Change,id,option:option);
        }
        private void CloseOptions(bool restore=true)
        {
            if(_popup==null)return;_popup.gameObject.SetActive(false);
            if(restore&&_optionsList!=null){_popup.gameObject.SetActive(true);_optionsClosing=true;_optionsAt=Time.unscaledTimeAsDouble;_popupInput.interactable=_popupInput.blocksRaycasts=false;return;}
            foreach(Transform child in _popup){child.gameObject.SetActive(false);Destroy(child.gameObject);}
            if(restore&&IsOpen){RefreshVisuals();RestoreFocus(_restoreFocus);_restoreFocus=null;}
        }
        private void AdvanceOptions()
        {
            if(_optionsList==null||!_popup.gameObject.activeSelf)return;
            float duration=_snapshot.ReduceMotion?.08f:_optionsClosing?.1f:.14f;
            float t=Mathf.Clamp01((float)(Time.unscaledTimeAsDouble-_optionsAt)/duration),alpha=_optionsClosing?1-t:t;
            _popupInput.alpha=alpha;
            _optionsList.anchoredPosition=new Vector2(_optionsList.anchoredPosition.x,_optionsY+(_snapshot.ReduceMotion?0:_optionsDirection*4*(1-alpha)));
            if(_restoreFocus!=null){var control=GetComponentsInChildren<Transform>().FirstOrDefault(x=>x.name==_restoreFocus);var arrow=control?.Find("SelectChevron");if(arrow!=null)arrow.localRotation=Quaternion.Euler(0,0,_snapshot.ReduceMotion?0:180*alpha);}
            if(_optionsClosing&&t>=1){_optionsClosing=false;CloseOptions(false);_optionsList=null;RefreshVisuals();RestoreFocus(_restoreFocus);_restoreFocus=null;return;}
            var selected=EventSystem.current?.currentSelectedGameObject;
            if(selected!=null&&selected.transform.IsChildOf(_optionsList)&&!_optionsClosing)
            {
                var scroll=_optionsList.GetComponentInChildren<ScrollRect>();var r=selected.GetComponent<RectTransform>();float top=-r.anchoredPosition.y,bottom=top+r.rect.height;
                float offset=scroll.content.anchoredPosition.y;if(top<offset)scroll.content.anchoredPosition=new Vector2(0,top);else if(bottom>offset+scroll.viewport.rect.height)scroll.content.anchoredPosition=new Vector2(0,bottom-scroll.viewport.rect.height);
            }
        }
        public void MoveTab(bool backwards)
        {
            if(!Current()||_transition)return;
            if(!string.IsNullOrEmpty(_snapshot.RebindingRowId)&&!ModalVisible)return;
            UiSfxPlayer.Play(UiSfxCue.Hover);// Tab 이동은 SetSelectedGameObject 라 훅이 못 듣는다
            if(!ModalVisible&&!_popup.gameObject.activeSelf)
            {
                var selected=EventSystem.current?.currentSelectedGameObject;
                if(selected!=null&&_nav.Values.Any(n=>n.gameObject==selected)&&!backwards){FirstRow();return;}
                if(backwards&&selected!=null&&_rows.Values.FirstOrDefault(r=>r.Control.IsInteractable())?.Control.gameObject==selected){Select(_nav[_categoryId]);return;}
            }
            BuildScope();if(_scope.Count==0)return;int i=_scope.FindIndex(s=>s.gameObject==EventSystem.current?.currentSelectedGameObject);
            Select(_scope[(i+(backwards?-1:1)+_scope.Count)%_scope.Count]);EnsureVisible();
        }
        private void BuildScope()
        {
            _scope.Clear();
            if(_popup.gameObject.activeSelf){_scope.AddRange(_popup.GetComponentsInChildren<Button>().Where(b=>b.transform!=_popup&&b.IsInteractable()));OptionNavigation();return;}
            if(ModalVisible){if(CancelButton.IsInteractable())_scope.Add(CancelButton);if(ConfirmButton.IsInteractable())_scope.Add(ConfirmButton);if(CloseConflictButton.gameObject.activeSelf&&CloseConflictButton.IsInteractable())_scope.Add(CloseConflictButton);Cycle(_scope.ToArray());return;}
            if(BackButton.IsInteractable())_scope.Add(BackButton);
            _scope.AddRange(_nav.Values.Where(b=>b.IsInteractable()));if(ResetButton.IsInteractable())_scope.Add(ResetButton);
            foreach(var row in _rows.Values){if(row.Control.IsInteractable())_scope.Add(row.Control);if(row.Retry.gameObject.activeSelf&&row.Retry.IsInteractable())_scope.Add(row.Retry);}
            Cycle(_scope.ToArray());
            var nav=_nav.Values.ToArray();for(int i=0;i<nav.Length;i++)nav[i].navigation=new Navigation{mode=Navigation.Mode.Explicit,selectOnUp=i>0?nav[i-1]:null,selectOnDown=i+1<nav.Length?nav[i+1]:null};
        }
        private void FirstRow(){var first=_rows.Values.FirstOrDefault(r=>r.Control.IsInteractable());if(first!=null)Select(first.Control);else if(_nav.TryGetValue(_categoryId,out var n))Select(n);}
        private void OptionNavigation()
        {for(int i=0;i<_scope.Count;i++)_scope[i].navigation=new Navigation{mode=Navigation.Mode.Explicit,selectOnUp=i>0?_scope[i-1]:null,selectOnDown=i+1<_scope.Count?_scope[i+1]:null};}
        private void RestoreFocus(string name)
        {
            if(name=="Reset"){if(ResetButton.IsInteractable())Select(ResetButton);else FirstRow();return;}
            var t=GetComponentsInChildren<Selectable>().FirstOrDefault(s=>s.name==name&&s.IsInteractable());if(t!=null)Select(t);else FirstRow();EnsureVisible();
        }
        private void Select(Selectable selectable){if(selectable!=null&&selectable.IsInteractable()&&selectable.gameObject.activeInHierarchy)EventSystem.current?.SetSelectedGameObject(selectable.gameObject);}
        private void ClearSelection(){var s=EventSystem.current?.currentSelectedGameObject;if(s!=null&&s.transform.IsChildOf(transform))EventSystem.current.SetSelectedGameObject(null);}
        private void EnsureVisible()
        {
            var s=EventSystem.current?.currentSelectedGameObject;if(s==null||!s.transform.IsChildOf(_content))return;
            _lastFocus=s.name;var corners=new Vector3[4];s.GetComponent<RectTransform>().GetWorldCorners(corners);
            float top=_scroll.viewport.InverseTransformPoint(corners[1]).y+6,bottom=_scroll.viewport.InverseTransformPoint(corners[0]).y-6;
            if(top>0)SetScroll(ScrollOffset-top);else if(bottom<-_scroll.viewport.rect.height)SetScroll(ScrollOffset-bottom-_scroll.viewport.rect.height);
        }
        private void LateUpdate()
        {
            if(!IsOpen)return;
            Layout();foreach(var row in _rows.Values)row.Tick();AdvanceDisplayCountdown(Time.unscaledDeltaTime);AdvanceOptions();AdvanceCategory();
            if(_transition)
            {
                float elapsed=(float)(Time.unscaledTimeAsDouble-_motionAt), duration=_snapshot.ReduceMotion?.1f:.2f;
                float w=Mathf.Clamp01(elapsed/.18f);w=1-(1-w)*(1-w);_width=_snapshot.ReduceMotion?(_opening?880:440):Mathf.Lerp(_opening?440:880,_opening?880:440,w);
                float content=_snapshot.ReduceMotion?Mathf.Clamp01(elapsed/.1f):_opening?Mathf.Clamp01((elapsed-.08f)/.12f):1-Mathf.Clamp01(elapsed/.08f);
                _input.alpha=content;_panel.sizeDelta=new Vector2(_width,_panel.sizeDelta.y);
                if(_menu!=null)
                {
                    bool menuVisible=!_snapshot.ReduceMotion&&(_opening?elapsed<.08f:elapsed>=.08f);
                    _menu.SetSettingsVisible(!menuVisible);
                    _menu.SetSettingsTransition(true,_opening?1-Mathf.Clamp01(elapsed/.08f):Mathf.Clamp01((elapsed-.08f)/.12f),_width);
                    _panel.gameObject.SetActive(!menuVisible);
                }
                if(elapsed>=duration)
                {
                    _transition=false;_input.alpha=1;_width=_opening?880:440;
                    if(_opening){_panel.gameObject.SetActive(true);if(_menu!=null){_menu.SetSettingsVisible(true);_menu.SetSettingsTransition(false);}RefreshVisuals();if(ModalVisible)Select(CancelButton);else if(!string.IsNullOrEmpty(_snapshot.RebindingRowId))RestoreFocus("Control_"+_snapshot.RebindingRowId);else if(_memory.TryGetValue(_categoryId,out var remembered)&&!string.IsNullOrEmpty(remembered.focus))RestoreFocus(remembered.focus);else Select(_nav[_categoryId]);}
                    else {IsOpen=false;_root.gameObject.SetActive(false);ReleaseFocus();if(_menu!=null){_menu.SetSettingsTransition(false);_menu.SetSettingsVisible(false);}ReturnedToMenu?.Invoke();}
                }
            }
            else
            {
                if(!_categoryMoving)_contentFade.alpha=1;
                var selected=EventSystem.current?.currentSelectedGameObject;
                if(Current()&&!string.IsNullOrEmpty(_snapshot.RebindingRowId)) { }
                else if(Current()&&(selected==null||!selected.transform.IsChildOf(ModalVisible?_dialog:_popup.gameObject.activeSelf?_popup:_input.transform))) {if(ModalVisible)Select(CancelButton);else FirstRow();}
                EnsureVisible();
            }
            float age=(float)(Time.unscaledTimeAsDouble-_toastAt),toastIn=_snapshot.ReduceMotion?.1f:.16f,toastOut=_snapshot.ReduceMotion?.1f:.12f;
            float toastAlpha=Mathf.Min(Mathf.Clamp01(age/toastIn),Mathf.Clamp01((_snapshot.ToastDuration+toastOut-age)/toastOut));
            var toastRect=(RectTransform)_toast.transform.parent;toastRect.gameObject.SetActive(!string.IsNullOrEmpty(_toast.text)&&_snapshot.ToastDuration>0&&toastAlpha>0);
            toastRect.GetComponent<CanvasGroup>().alpha=toastAlpha;toastRect.anchoredPosition=new Vector2(-32+(_snapshot.ReduceMotion?0:24*(1-toastAlpha)),-32);
        }
        private void Layout()
        {
            var canvas=((RectTransform)HudCanvas.transform).rect;float scale=canvas.height/Mathf.Max(1,Screen.height);
            float right=(Screen.width-Screen.safeArea.xMax)*scale,top=(Screen.height-Screen.safeArea.yMax)*scale,bottom=Screen.safeArea.yMin*scale;
            float height=Mathf.Max(680,canvas.height-top-bottom-80);
            _panel.anchoredPosition=new Vector2(-32-right,-40-top);_panel.sizeDelta=new Vector2(_transition?_width:880,height);
            Place(_body,0,-212,880,height-212);float headerExtra=string.IsNullOrEmpty(_headerFeedback.text)?0:30;
            Place(_scroll.viewport,304,-292-headerExtra,512,height-324-headerExtra);
            _bar.SetGeometry(828,-292-headerExtra,height-324-headerExtra,_snapshot?.ReduceMotion==true);
            Place(_modal,0,-212,880,height-212);
            _dialog.anchorMin=_dialog.anchorMax=_dialog.pivot=new Vector2(.5f,.5f);_dialog.anchoredPosition=Vector2.zero;
            LayoutRows();
        }
        private static void Border(RectTransform panel){var g=SettingsControl.Shape("Border",panel,LobbyUiTokens.InkNavy,12,2);Stretch(g.rectTransform);}
        private void Build()
        {
            if(HudCanvas!=null)return;
            var canvas=Rect("InGameSettingsCanvas",transform);HudCanvas=canvas.gameObject.AddComponent<Canvas>();HudCanvas.renderMode=RenderMode.ScreenSpaceOverlay;HudCanvas.sortingOrder=61;
            var scaler=canvas.gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=1;canvas.gameObject.AddComponent<GraphicRaycaster>();
            _root=Rect("SettingsRoot",canvas);Stretch(_root);var dim=Rect("SettingsDim",_root);Stretch(dim);_standaloneDim=dim.gameObject.AddComponent<Image>();_standaloneDim.color=LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy,.2f);
            _panel=Rect("InGameSettingsPanel",_root);_panel.anchorMin=_panel.anchorMax=_panel.pivot=new Vector2(1,1);Panel(_panel,LobbyUiTokens.WarmIvory);Border(_panel);
            var clip=_panel.gameObject.AddComponent<RectMask2D>();
            var input=Rect("SettingsScope",_panel);Stretch(input);_input=input.gameObject.AddComponent<CanvasGroup>();
            BackButton=Action("SettingsBack",input,HandleBack);UiSfxButtonHook.MarkSilent(BackButton);/* 소리는 HandleBack 이 상태 전이 뒤에 낸다 */Place((RectTransform)BackButton.transform,32,-32,232,56);
            var backIcon=Icon("BackArrow",BackButton.transform,"spectator-chevron");backIcon.rectTransform.pivot=new Vector2(.5f,.5f);Place(backIcon.rectTransform,28,-28,20,20);backIcon.rectTransform.localRotation=Quaternion.Euler(0,0,-90);
            _title=Text("SettingsTitle",input,32,LobbyUiTokens.FontFace.NotoBold,LobbyUiTokens.InkNavy,40);Place(_title.rectTransform,288,-36,496,48);
            var warning=Rect("SettingsWarning",input,32,-112,816,76);Panel(warning,Color.Lerp(LobbyUiTokens.WarmIvory,LobbyUiTokens.InkNavy,.9f));
            var accent=SettingsControl.Shape("WarningAccent",warning,LobbyUiTokens.Warning,0);Place(accent.rectTransform,0,0,816,4);
            var icon=Icon("WarningIcon",warning,"trap-hud-warning");Place(icon.rectTransform,24,-28,24,24);icon.material=LobbyUiResources.LoadIconSilhouetteMaterial();icon.color=LobbyUiTokens.Warning;
            _warning=Text("WarningText",warning,16,LobbyUiTokens.FontFace.NotoRegular,LobbyUiTokens.WarmIvory,26);Place(_warning.rectTransform,60,-14,732,52);_warning.textWrappingMode=TextWrappingModes.Normal;
            _body=Rect("SettingsBody",input);_navRoot=Rect("Navigation",_body,28,4,248,264);
            _categoryTitle=Text("CategoryTitle",input,22,LobbyUiTokens.FontFace.NotoBold,LobbyUiTokens.InkNavy,28);Place(_categoryTitle.rectTransform,304,-220,264,40);
            ResetButton=Action("Reset",input,RequestReset);Place((RectTransform)ResetButton.transform,608,-212,232,56);
            _headerFeedback=Text("CategoryFeedback",input,16,LobbyUiTokens.FontFace.NotoRegular,LobbyUiTokens.InkNavy,22);Place(_headerFeedback.rectTransform,304,-276,300,24);
            _resetReason=Text("ResetDisabledReason",input,16,LobbyUiTokens.FontFace.NotoRegular,LobbyUiTokens.InkNavy,22);Place(_resetReason.rectTransform,608,-276,232,24);
            var viewport=Rect("SettingsViewport",input);viewport.gameObject.AddComponent<RectMask2D>();var hit=viewport.gameObject.AddComponent<Image>();hit.color=Color.clear;
            _scroll=viewport.gameObject.AddComponent<ScrollRect>();_scroll.viewport=viewport;_scroll.horizontal=false;_scroll.movementType=ScrollRect.MovementType.Clamped;_scroll.scrollSensitivity=48;
            _content=Rect("SettingsRows",viewport,0,0,512,0);_scroll.content=_content;_contentFade=_content.gameObject.AddComponent<CanvasGroup>();
            _bar=Rect("SettingsScrollbar",input).gameObject.AddComponent<SettingsScrollbar>();_bar.Configure(_scroll);
            _popup=Rect("SettingsOptionsOverlay",_panel);Stretch(_popup);_popupInput=_popup.gameObject.AddComponent<CanvasGroup>();_popup.gameObject.AddComponent<Image>().color=Color.clear;_popup.gameObject.SetActive(false);
            var outside=_popup.gameObject.AddComponent<Button>();outside.transition=Selectable.Transition.None;outside.onClick.AddListener(()=>CloseOptions());outside.navigation=new Navigation{mode=Navigation.Mode.None};UiSfxButtonHook.MarkBack(outside);
            _modal=Rect("SettingsModalOverlay",_panel);var backdrop=_modal.gameObject.AddComponent<Image>();backdrop.color=LobbyUiTokens.WithAlpha(LobbyUiTokens.InkNavy,.6f);
            _dialog=Rect("SettingsDialog",_modal);Panel(_dialog,LobbyUiTokens.WarmIvory);Border(_dialog);_modalInput=_dialog.gameObject.AddComponent<CanvasGroup>();
            _dialogTitle=Text("DialogTitle",_dialog,32,LobbyUiTokens.FontFace.NotoBold,LobbyUiTokens.InkNavy,40);_dialogTitle.textWrappingMode=TextWrappingModes.Normal;
            _dialogBody=Text("DialogBody",_dialog,18,LobbyUiTokens.FontFace.NotoRegular,LobbyUiTokens.InkNavy,28);_dialogBody.textWrappingMode=TextWrappingModes.Normal;
            CancelButton=Action("SettingsCancel",_dialog,CancelModal);UiSfxButtonHook.MarkBack(CancelButton);ConfirmButton=Action("SettingsConfirm",_dialog,ConfirmModal,true);
            CloseConflictButton=Action("ConflictClose",_dialog,CancelModal);UiSfxButtonHook.MarkBack(CloseConflictButton);Place((RectTransform)CloseConflictButton.transform,560,-32,48,48);ButtonLabel(CloseConflictButton).text="";
            var close=Icon("CloseIcon",CloseConflictButton.transform,"settings-close");Place(close.rectTransform,12,-12,24,24);
            _countLabel=Text("CountdownLabel",_dialog,16,LobbyUiTokens.FontFace.NotoRegular,LobbyUiTokens.InkNavy,22);
            _countValue=Text("CountdownValue",_dialog,16,LobbyUiTokens.FontFace.NotoRegular,LobbyUiTokens.InkNavy,22);_countValue.alignment=TextAlignmentOptions.MidlineRight;
            _countTrack=SettingsControl.Shape("CountdownTrack",_dialog,LobbyUiTokens.DisabledSurface,6);_countFill=SettingsControl.Shape("CountdownFill",_dialog,LobbyUiTokens.PlayfulYellow,6);
            for(int i=0;i<2;i++)
            {
                var r=Rect("Comparison"+i,_dialog);_comparison.Add(r.gameObject);
                var action=Text("Action",r,22,LobbyUiTokens.FontFace.NotoBold,LobbyUiTokens.InkNavy,28);Place(action.rectTransform,0,-25,390,40);
                foreach(var name in new[]{"Before","After"})
                {
                    float x=name=="Before"?416:508;
                    var caption=Text(name+"Label",r,16,LobbyUiTokens.FontFace.NotoRegular,LobbyUiTokens.InkNavy,22);Place(caption.rectTransform,x-12,0,80,24);
                    var cap=Rect(name,r,x,-32,68,40);Panel(cap,LobbyUiTokens.WarmIvory);Border(cap);
                    var value=Text("Value",cap,16,LobbyUiTokens.FontFace.NotoRegular,LobbyUiTokens.InkNavy,22);Stretch(value.rectTransform);value.alignment=TextAlignmentOptions.Midline;
                }
            }
            var toast=Rect("DisplayRestoreToast",_root,-32,-32,400,60);toast.anchorMin=toast.anchorMax=toast.pivot=new Vector2(1,1);Panel(toast,LobbyUiTokens.InkNavy);
            toast.gameObject.AddComponent<CanvasGroup>();
            var toastAccent=SettingsControl.Shape("ToastAccent",toast,LobbyUiTokens.WarmIvory,0);Place(toastAccent.rectTransform,0,0,4,60);
            var info=Icon("ToastInfo",toast,"settings-info");Place(info.rectTransform,20,-18,24,24);
            _toast=Text("ToastText",toast,18,LobbyUiTokens.FontFace.NotoRegular,LobbyUiTokens.WarmIvory,28);Place(_toast.rectTransform,56,-2,324,56);_toast.textWrappingMode=TextWrappingModes.Normal;
            _root.gameObject.SetActive(false);_modal.gameObject.SetActive(false);
        }
    }
}
