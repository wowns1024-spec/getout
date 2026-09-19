using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GetOut.UI.PersonalStatusHudElements;
using static GetOut.UI.InGameMenuElements;
namespace GetOut.UI
{
    internal sealed class SettingsRowView
    {
        internal RectTransform Root { get; }
        internal SettingsControl Control { get; }
        internal Button Retry { get; }
        internal InGameSettingRow Model { get; private set; }
        internal float Height { get; private set; }
        private readonly TMP_Text _label, _description, _feedback;
        private readonly RawImage _feedbackIcon;
        private readonly CanvasGroup _feedbackGroup;
        private string _feedbackId;
        private double _successAt=-100;
        private bool _successVisible;
        private readonly Action _layout;
        internal SettingsRowView(Transform parent,InGameSettingRow model,Action<double,bool> change,Action activate,Action retry,Action layout)
        {
            Model=model; _layout=layout; Root=Rect("SettingRow_"+model.Id,parent,0,0,496,158);
            _label=Text("Label_"+model.Id,Root,22,LobbyUiTokens.FontFace.NotoMedium,LobbyUiTokens.InkNavy,28);
            _description=Text("Description_"+model.Id,Root,16,LobbyUiTokens.FontFace.NotoRegular,LobbyUiTokens.InkNavy,22);
            _label.textWrappingMode=_description.textWrappingMode=TextWrappingModes.Normal;
            var c=Rect("Control_"+model.Id,Root,4,-78,432,64); Control=c.gameObject.AddComponent<SettingsControl>(); Control.Build(model.Kind); UiSfxButtonHook.Attach(Control);
            Control.Changed=change;Control.Activated=activate;
            var feedback=Rect("Feedback_"+model.Id,Root); _feedbackGroup=feedback.gameObject.AddComponent<CanvasGroup>();
            _feedbackIcon=Icon("FeedbackIcon",feedback,"prompt-success");
            _feedback=Text("FeedbackText",feedback,16,LobbyUiTokens.FontFace.NotoRegular,LobbyUiTokens.InkNavy,22);_feedback.textWrappingMode=TextWrappingModes.Normal;
            Retry=Action("Retry_"+model.Id,Root,()=>retry()); Place((RectTransform)Retry.transform,332,-158,160,56);
        }
        internal void Apply(InGameSettingRow model,InGameSettingsSnapshot snapshot,bool input)
        {
            Model=model; _label.text=model.Label??"";
            _description.text=!model.Enabled&&!string.IsNullOrEmpty(model.DisabledReason)?model.DisabledReason:model.Description??"";
            bool rebinding=snapshot.RebindingRowId==model.Id;
            // 대기 문구만 임시 표시하며 공급자의 저장 Binding 객체는 변경하지 않는다.
            var display=model;
            Control.ReduceMotion=snapshot.ReduceMotion;
            Control.Apply(display,input&&model.Enabled&&model.HasValue,rebinding);
            if(rebinding) Control.GetComponentInChildren<TMP_Text>().text=snapshot.RebindingLabel??"";
            if(_feedbackId!=model.FeedbackId)
            { _feedbackId=model.FeedbackId;_successAt=Time.unscaledTimeAsDouble; }
            _successVisible=!string.IsNullOrEmpty(model.Success)&&string.IsNullOrEmpty(model.Error)&&!model.Editing;
            _feedback.text=!string.IsNullOrEmpty(model.Error)?model.Error:model.Success??"";
            _feedbackIcon.texture=LobbyUiResources.LoadUiIcon(string.IsNullOrEmpty(model.Error)?"prompt-success":"prompt-error");
            // S279 QA의 기존 Success Dark / Error Dark 토큰은 아이콘에만 사용한다.
            _feedback.color=LobbyUiTokens.InkNavy;_feedbackIcon.material=LobbyUiResources.LoadIconSilhouetteMaterial();
            _feedbackIcon.color=string.IsNullOrEmpty(model.Error)?new Color32(36,122,58,255):new Color32(184,56,43,255);
            ButtonLabel(Retry).text=snapshot.RetryLabel??"";
            Retry.gameObject.SetActive(!string.IsNullOrEmpty(model.Error));Retry.interactable=input&&model.CanRetry;
            Layout();Tick();
        }
        internal void Layout()
        {
            float labelH=Mathf.Max(28,_label.GetPreferredValues(_label.text,496,0).y);
            float descH=Mathf.Max(22,_description.GetPreferredValues(_description.text,496,0).y);
            Place(_label.rectTransform,0,-12,496,labelH);Place(_description.rectTransform,0,-16-labelH,496,descH);
            float top=28+labelH+descH; float width=Model.Kind==InGameSettingKind.Slider?432:Model.Kind==InGameSettingKind.Select?320:
                Model.Kind==InGameSettingKind.Switch?Mathf.Max(105,Control.GetComponentInChildren<TMP_Text>().preferredWidth+88):
                Mathf.Max(48,Control.GetComponentInChildren<TMP_Text>().preferredWidth+16+(Control.transform.Find("RebindingKeyboard").gameObject.activeSelf?30:0));
            float controlH=Model.Kind==InGameSettingKind.Slider?64:Model.Kind==InGameSettingKind.Select?56:48;
            Place((RectTransform)Control.transform,4,-top,width,controlH);
            // TMP 한글 글리프 여유를 포함해도 승인 기본 행 간격은 유지한다.
            Height=Mathf.Max(158,top+64+7);
            bool error=!string.IsNullOrEmpty(Model.Error);
            bool reserveSuccess=_successVisible;
            float feedbackHeight=error?Mathf.Max(56,_feedback.GetPreferredValues(_feedback.text,292,0).y):24;
            var root=(RectTransform)_feedbackGroup.transform;Place(root,0,-Height,316,feedbackHeight);
            Place(_feedbackIcon.rectTransform,0,-3,16,16);Place(_feedback.rectTransform,24,0,error?292:472,feedbackHeight);
            Place((RectTransform)Retry.transform,332,-Height,160,56);
            if(error)Height+=feedbackHeight+12;else if(reserveSuccess)Height+=34;
            Root.sizeDelta=new Vector2(496,Height);
        }
        internal void Tick()
        {
            bool error=!string.IsNullOrEmpty(Model.Error);
            double age=Time.unscaledTimeAsDouble-_successAt;
            _feedbackGroup.alpha=error?1:!_successVisible?0:Mathf.Min(Mathf.Clamp01((float)age/.1f),Mathf.Clamp01((float)(1.6-age)/.1f));
            // 메시지는 사라져도 영역은 이번 응답 동안 유지해 목록이 갑자기 이동하지 않는다.
        }
    }
}
