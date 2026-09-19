using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using GetOut.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace GetOut.UI.Editor
{
    [InitializeOnLoad]
    public static class InGameSettingsCheck
    {
        private const string Key="GetOut.UI383.Check.";
        private static int _checks;
        private sealed class Source:IInGameSettingsSource
        {
            private Action _changed;
            public InGameSettingsSnapshot CurrentSnapshot {get;private set;}
            public event Action Changed{add=>_changed+=value;remove=>_changed-=value;}
            public int Subscribers=>_changed?.GetInvocationList().Length??0;
            public int Requests;
            public InGameSettingsRequest Last;
            public bool Reply=true;
            public void Publish(InGameSettingsSnapshot s,bool notify=true){CurrentSnapshot=s;if(notify)_changed?.Invoke();}
            public void Request(InGameSettingsRequest request)
            {
                Requests++;Last=request;if(!Reply)return;
                var s=Clone(CurrentSnapshot);s.Revision++;
                var row=s.Categories.SelectMany(c=>c.Rows).FirstOrDefault(r=>r.Id==request.TargetId);
                switch(request.Action)
                {
                    case InGameSettingsAction.Change:
                        if(row!=null){row.Value=request.Number;if(request.OptionId!=null){row.OptionId=request.OptionId;row.ValueLabel=row.OptionLabels[Array.IndexOf(row.OptionIds,request.OptionId)];}
                        else row.ValueLabel=row.Kind==InGameSettingKind.Switch?(row.Value>0?"On":"Off"):row.Value.ToString("0.0");
                        row.Editing=!request.InteractionEnded;row.Success=request.InteractionEnded?"Saved":null;row.FeedbackId="reply-"+s.Revision;}break;
                    case InGameSettingsAction.BeginRebind:s.RebindingRowId=request.TargetId;break;
                    case InGameSettingsAction.CancelRebind:s.RebindingRowId=null;break;
                    case InGameSettingsAction.CancelConflict:case InGameSettingsAction.SwapKeys:s.Dialog=null;s.RebindingRowId=null;break;
                    case InGameSettingsAction.KeepDisplay:case InGameSettingsAction.RevertDisplay:s.Dialog=null;break;
                    case InGameSettingsAction.Retry:if(row!=null){row.Error=null;row.Success="Saved";row.CanRetry=false;row.FeedbackId="retry-"+s.Revision;}break;
                    case InGameSettingsAction.ResetCategory:
                        var cat=s.Categories.First(c=>c.Id==request.TargetId);cat.CanReset=false;cat.ResetFeedback="Defaults restored";cat.ResetDisabledReason="Already at defaults";break;
                }
                Publish(s);
            }
            // 테스트 공급자는 응답마다 새 객체를 만들어 늦은 응답·수명 검사와 제품 계약을 구분한다.
            private static T Copy<T>(T source)where T:new(){var result=new T();foreach(var p in typeof(T).GetProperties())if(p.CanWrite)p.SetValue(result,p.GetValue(source));return result;}
            public static InGameSettingsSnapshot Clone(InGameSettingsSnapshot source)
            {var s=Copy(source);s.Categories=source.Categories.Select(c=>{var r=Copy(c);r.Rows=c.Rows.Select(Copy).ToArray();return r;}).ToArray();if(source.Dialog!=null)s.Dialog=Copy(source.Dialog);return s;}
        }
        private sealed class MenuSource:IInGameMenuSource
        {
            public InGameMenuSnapshot CurrentSnapshot{get;set;}
            public event Action Changed {add{}remove{}}
            public Action<InGameMenuAction> Requested;
            public void Request(InGameMenuAction a)=>Requested?.Invoke(a);
        }
        static InGameSettingsCheck()
        {
            EditorApplication.playModeStateChanged+=state=>{
                if(!SessionState.GetBool(Key+"Active",false))return;
                if(state==PlayModeStateChange.EnteredPlayMode)RunChecks();
                if(state!=PlayModeStateChange.EnteredEditMode)return;
                string previous=SessionState.GetString(Key+"PreviousStart","");
                EditorSceneManager.playModeStartScene=string.IsNullOrEmpty(previous)?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
                SessionState.SetBool(Key+"Active",false);EditorApplication.Exit(SessionState.GetBool(Key+"Passed",false)?0:1);
            };
        }
        public static void RunBatch()
        {
            if(!Application.isBatchMode||Application.isPlaying)throw new InvalidOperationException("전용 배치에서 실행하세요.");
            BootstrapSceneSetup.ValidateEntryScene();SessionState.SetString(Key+"PreviousStart",AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath,OpenSceneMode.Single);SessionState.SetBool(Key+"Active",true);SessionState.SetBool(Key+"Passed",false);EditorApplication.EnterPlaymode();
        }
        private static InGameSettingsSnapshot State(string state,bool ko=true)
        {
            string L(string k,string e)=>ko?k:e;
            InGameSettingRow Row(string id,string section,string label,string en,string desc,string endesc,InGameSettingKind kind,string value,double number=.5)
                =>new(){Id=id,Section=section,Label=L(label,en),Description=L(desc,endesc),Kind=kind,Enabled=true,HasValue=true,Value=number,
                    Minimum=0,Maximum=1,Step=.05,LargeStep=.1,ValueLabel=value};
            var audio=new InGameSettingsCategory{Id="audio",Label=L("오디오","Audio"),IconResource="settings-volume-2",CanReset=true,
                Rows=new[]{Row("master",L("음량","Volume"),"전체 음량","Master volume","전체 소리 크기를 조절합니다.","Adjust the overall volume.",InGameSettingKind.Slider,"50%"),
                Row("music",null,"음악 음량","Music volume","배경 음악의 크기를 조절합니다.","Adjust background music volume.",InGameSettingKind.Slider,"50%"),
                Row("effects",null,"효과음 음량","Sound effects","효과음 크기를 조절합니다.","Adjust sound effects volume.",InGameSettingKind.Slider,"50%")}};
            var graphics=new InGameSettingsCategory{Id="graphics",Label=L("그래픽","Graphics"),IconResource="settings-monitor",CanReset=true,
                Rows=new[]{Row("resolution",L("디스플레이","Display"),"해상도","Resolution","변경 후 유지 여부를 확인합니다.","Confirm after changing.",InGameSettingKind.Select,"1920 × 1080"),
                Row("window",null,"화면 모드","Window mode","변경 후 유지 여부를 확인합니다.","Confirm after changing.",InGameSettingKind.Select,L("전체 화면","Fullscreen")),
                Row("quality",L("화면 품질","Visual quality"),"그래픽 품질","Graphics quality","화면의 표현 품질을 선택합니다.","Choose visual quality.",InGameSettingKind.Select,L("높음","High")),
                Row("blur",null,"모션 블러","Motion blur","움직임에 따른 잔상을 표시합니다.","Show motion blur.",InGameSettingKind.Switch,L("끔","Off"),0)}};
            graphics.Rows[0].OptionIds=new[]{"1080","1440"};graphics.Rows[0].OptionLabels=new[]{"1920 × 1080","2560 × 1440"};graphics.Rows[0].OptionId="1080";
            graphics.Rows[1].OptionIds=new[]{"full","window"};graphics.Rows[1].OptionLabels=new[]{L("전체 화면","Fullscreen"),L("창 모드","Windowed")};graphics.Rows[1].OptionId="full";
            graphics.Rows[2].OptionIds=new[]{"high","low"};graphics.Rows[2].OptionLabels=new[]{L("높음","High"),L("낮음","Low")};graphics.Rows[2].OptionId="high";
            var controls=new InGameSettingsCategory{Id="controls",Label=L("조작","Controls"),IconResource="settings-keyboard",CanReset=true,
                Rows=new[]{Row("sensitivity",L("마우스","Mouse"),"마우스 감도","Mouse sensitivity","시점 이동 감도를 조절합니다.","Adjust camera sensitivity.",InGameSettingKind.Slider,"0.1",.1),
                Row("forward",L("키 설정","Key bindings"),"앞으로 이동","Move forward","","",InGameSettingKind.Key,"W"),
                Row("back",null,"뒤로 이동","Move backward","","",InGameSettingKind.Key,"S"),Row("left",null,"왼쪽으로 이동","Move left","","",InGameSettingKind.Key,"A"),
                Row("right",null,"오른쪽으로 이동","Move right","","",InGameSettingKind.Key,"D"),Row("run",null,"달리기","Sprint","","",InGameSettingKind.Key,"Left Shift"),
                Row("jump",null,"점프","Jump","","",InGameSettingKind.Key,"Space"),Row("interact",null,"상호작용","Interact","","",InGameSettingKind.Key,"E")}};
            controls.Rows[0].Step=.1;controls.Rows[0].LargeStep=.5;
            var gameplay=new InGameSettingsCategory{Id="gameplay",Label=L("게임플레이","Gameplay"),IconResource="settings-gamepad-2",CanReset=true,
                Rows=new[]{Row("language",L("인터페이스","Interface"),"언어","Language","메뉴와 안내에 사용할 언어입니다.","Choose the menu and guide language.",InGameSettingKind.Select,L("한국어","English")),
                Row("crosshair",null,"조준점 표시","Show crosshair","화면 중앙에 조준점을 표시합니다.","Show a crosshair at screen center.",InGameSettingKind.Switch,L("켬","On"),1),
                Row("subtitles",null,"자막","Subtitles","자막 표시를 켜거나 끕니다.","Turn subtitles on or off.",InGameSettingKind.Switch,L("켬","On"),1),
                Row("fov",L("카메라","Camera"),"시야각 (FOV)","Field of view (FOV)","카메라 시야 범위를 조절합니다.","Adjust the camera field of view.",InGameSettingKind.Slider,"90°",90),
                Row("shake",null,"카메라 흔들림 강도","Camera shake intensity","화면 흔들림의 강도를 조절합니다.","Adjust camera shake intensity.",InGameSettingKind.Slider,"50%")}};
            gameplay.Rows[0].OptionIds=new[]{"ko","en"};gameplay.Rows[0].OptionLabels=new[]{"한국어","English"};gameplay.Rows[0].OptionId=ko?"ko":"en";
            gameplay.Rows[3].Minimum=60;gameplay.Rows[3].Maximum=120;gameplay.Rows[3].Step=1;gameplay.Rows[3].LargeStep=5;
            var s=new InGameSettingsSnapshot{Available=true,InputEnabled=true,InputSceneHandle=SceneManager.GetActiveScene().handle,ContextId="offline-match",MenuSessionId="session-1",Revision=1,InitialCategoryId="audio",
                Title=L("설정","Settings"),BackLabel=L("게임 메뉴","Game menu"),BackAccessibleName=L("게임 메뉴로 돌아가기","Return to game menu"),
                Warning=L("메뉴를 열어도 경기는 계속됩니다.","The match continues while this menu is open."),ResetLabel=L("기본값 복원","Restore defaults"),CancelLabel=L("취소","Cancel"),
                RetryLabel=L("재시도","Retry"),RebindingLabel=L("키 입력 대기…","Press a key…"),CountdownLabel=L("자동 복구까지","Reverting in"),
                SecondsFormat=L("{0}초","{0} s"),PausedLabel=L("일시정지 · 게임으로 돌아오면 계속","Paused · resume when the game is focused"),Categories=new[]{graphics,audio,controls,gameplay}};
            foreach(var c in s.Categories){c.ResetTitle=ko?c.Label+" 설정을 기본값으로 복원할까요?":"Restore "+c.Label.ToLower()+" defaults?";c.ResetDescription=L("이 카테고리의 변경 사항이 기본값으로 바뀌고 저장됩니다.\n다른 카테고리는 유지됩니다.","Changes in this category will reset to defaults and be saved.\nOther categories will stay unchanged.");}
            if(state.StartsWith("graphics")||state.StartsWith("display")||state=="kept"||state=="reverted"||state=="dropdown")s.InitialCategoryId="graphics";
            if(state.StartsWith("controls")||state=="rebinding"||state=="conflict"||state=="cancel-return")s.InitialCategoryId="controls";
            if(state.StartsWith("gameplay")||state=="switch-focus")s.InitialCategoryId="gameplay";
            if(state=="saved"||state=="reset-partial"){audio.Rows[1].Success=L("기본값 저장됨","Defaults saved");audio.Rows[1].FeedbackId="success-1";audio.Rows[2].Success=audio.Rows[1].Success;audio.Rows[2].FeedbackId="success-2";}
            if(state=="saved"){audio.Rows[0].Success=L("저장됨","Saved");audio.Rows[0].FeedbackId="success-0";}
            if(state=="error"||state=="reset-partial"){audio.Rows[0].Error=L("설정을 저장하지 못했습니다.","Could not save this setting.");audio.Rows[0].CanRetry=true;audio.Rows[0].FeedbackId="error";}
            if(state=="reset-restored"){audio.CanReset=false;audio.ResetFeedback=L("기본값으로 복원됨","Defaults restored");audio.ResetDisabledReason=L("이미 기본값입니다","Already at defaults");}
            if(state=="rebinding")s.RebindingRowId="jump";
            if(state=="conflict")s.Dialog=new InGameSettingsDialog{Token="conflict-1",RowId="jump",CanConfirm=true,Title=L("키를 교환할까요?","Swap these keys?"),
                Description=L("E 키는 이미 ‘상호작용’에 지정되어 있습니다.\n두 동작의 키를 아래와 같이 교환합니다.","E is already assigned to Interact.\nThe two actions will exchange keys as shown below."),CancelLabel=s.CancelLabel,ConfirmLabel=L("키 교환","Swap keys"),
                BeforeLabel=L("현재","Current"),AfterLabel=L("교환 후","After"),FirstAction=L("점프","Jump"),FirstBefore="Space",FirstAfter="E",SecondAction=L("상호작용","Interact"),SecondBefore="E",SecondAfter="Space"};
            if(state.StartsWith("display"))s.Dialog=new InGameSettingsDialog{Token="display-1",IsDisplay=true,DisplayReady=state!="display-unready",RowId="resolution",CanConfirm=true,
                Title=L("화면 설정을 유지할까요?","Keep these display settings?"),Description=L("화면이 정상적으로 보이면 변경을 유지하세요.\n선택하지 않으면 이전 설정으로 자동 복구됩니다.","Keep the changes if the screen looks right.\nOtherwise, your previous settings will be restored automatically."),
                CancelLabel=L("되돌리기","Revert"),ConfirmLabel=L("변경 유지","Keep changes")};
            if(state=="reverted"){s.ToastId="revert-1";s.ToastText=L("이전 화면 설정으로 복구했습니다.","Previous display settings restored.");s.ToastDuration=3;}
            if(state=="disabled"){audio.Rows[0].Enabled=false;audio.Rows[0].DisabledReason=L("현재 사용할 수 없습니다.","Currently unavailable.");}
            // 제품이 음량을 못 읽을 때 실제로 내는 모양(-390 계약: 값 0·라벨 「—」·HasValue 거짓).
            // 위 disabled 와 다르다 — 저기는 값 50% 를 든 채 잠근 것이고, 여기는 값 자체가 없다.
            // 슬라이더가 바닥에 붙는 것이 곧 증상이라는 계약 주석을 화면으로 확인하는 자리다.
            if(state=="volume-unreadable")
                foreach(var row in audio.Rows)
                { row.Enabled=false; row.HasValue=false; row.Value=0;
                  row.ValueLabel="—"; row.DisabledReason=L("음량을 읽지 못했습니다. 믹서 배선을 확인해 주세요.","The volume could not be read. Check the mixer wiring."); }
            if(state=="unknown"){foreach(var r in audio.Rows){r.HasValue=false;r.Enabled=false;r.ValueLabel="";r.DisabledReason=L("설정 값을 기다리는 중입니다.","Waiting for setting values.");}}
            if(state=="reduced")s.ReduceMotion=true;
            return s;
        }
        private static async void RunChecks()
        {
            _checks=0;string error=null;Application.LogCallback log=(message,stack,type)=>{if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)error??=message;};Application.logMessageReceived+=log;
            try
            {
                await Until(()=>SceneManager.GetActiveScene().path==BootstrapSceneSetup.LobbyPath,"실제 Bootstrap Play → Lobby");
                var loading=SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath,LoadSceneMode.Single);await Until(()=>loading.isDone,"오프라인 Game Main");
                Check(UnityEngine.Object.FindObjectsByType<InGameSettingsView>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length==0,"제품 가짜 자동 공급 없음");
                var camera=Camera.main;Check(camera!=null,"맵 카메라");
                GameObject events=null;if(EventSystem.current==null)events=new GameObject("OfflineSettingsEvents",typeof(EventSystem));
                var es=EventSystem.current;int before=0;
                var source=new Source();source.Publish(State("audio"));
                var root=new GameObject("OfflineSettings");root.SetActive(false);var hud=root.AddComponent<InGameSettingsView>();hud.Bind(source);
                Check(source.Subscribers==0,"비활성 Bind");root.SetActive(true);Check(source.Subscribers==1,"단일 구독");hud.Bind(source);Check(source.Subscribers==1,"중복 Bind");
                int scene=SceneManager.GetActiveScene().handle;var other=new object();InputFocus.Acquire(scene,other);
                hud.Open();await Until(()=>!hud.IsTransitioning,"설정 전환");
                Check(hud.IsOpen&&hud.SelectedCategory=="audio"&&Mathf.Abs(hud.PanelWidth-880)<.1,"승인 880px");
                Check(es.currentSelectedGameObject.name=="Category_audio","진입 Category Focus");
                hud.MoveTab(false);Check(es.currentSelectedGameObject.name=="Control_master","Tab 콘텐츠 진입");
                hud.AdjustSelected(1);Check(Math.Abs(source.Last.Number-.55)<.0001&&!source.Last.InteractionEnded,"Slider Metadata Step");
                hud.EndAdjustment();Check(source.Last.InteractionEnded,"연속 입력 종료");
                hud.HomeEnd(true);Check(Math.Abs(source.Last.Number-1)<.0001,"Slider End Clamp");
                hud.HomeEnd(false);Check(source.Last.Number==0,"Slider Home Clamp");
                var sliderObject=Part(hud,"Control_master");var pointer=new PointerEventData(es){button=PointerEventData.InputButton.Left};
                pointer.position=RectTransformUtility.WorldToScreenPoint(null,sliderObject.transform.TransformPoint(new Vector3(270,-32,0)));
                ExecuteEvents.Execute(sliderObject,pointer,ExecuteEvents.beginDragHandler);ExecuteEvents.Execute(sliderObject,pointer,ExecuteEvents.dragHandler);ExecuteEvents.Execute(sliderObject,pointer,ExecuteEvents.endDragHandler);
                Check(source.Last.Number>=.75&&source.Last.InteractionEnded,"포인터 Drag 및 종료 값");
                hud.SelectCategory("controls");hud.SelectCategory("graphics");await Until(()=>hud.SelectedCategory=="graphics"&&!hud.IsCategoryTransitioning,"연속 Category 마지막 요청");
                Submit(hud,"Control_resolution");await Until(()=>!hud.OptionsAnimating,"옵션 진입 완료");before=source.Requests;
                ExecuteEvents.Execute(Part(hud,"Option_0"),new AxisEventData(es){moveDir=MoveDirection.Up},ExecuteEvents.moveHandler);Check(es.currentSelectedGameObject.name=="Option_0","옵션 시작 비순환");
                hud.HandleBack();await Until(()=>!hud.OptionsVisible,"옵션 Esc 퇴장");Check(source.Requests==before&&es.currentSelectedGameObject.name=="Control_resolution","옵션 취소 값·Focus 보존");
                Submit(hud,"Control_resolution");await Until(()=>!hud.OptionsAnimating,"옵션 재진입");Part(hud,"Option_1").GetComponent<Button>().onClick.Invoke();await Until(()=>!hud.OptionsVisible,"옵션 선택 퇴장");Check(source.Last.OptionId=="1440","지원 옵션 확정 요청");
                await Category(hud,"gameplay");Submit(hud,"Control_crosshair");Check(source.Last.Number==0,"Switch 단일 전환");
                await Category(hud,"controls");Select(hud,"Control_interact");await Task.Yield();await Task.Yield();Check(hud.ScrollOffset>600,"하단 Focus 자동 스크롤");
                float saved=hud.ScrollOffset;await Category(hud,"audio");await Category(hud,"controls");Check(Math.Abs(hud.ScrollOffset-saved)<1,"카테고리 Scroll 기억");
                Submit(hud,"Control_jump");Check(source.CurrentSnapshot.RebindingRowId=="jump","키 입력 대기 요청");
                before=source.Requests;hud.MoveTab(false);Check(source.Requests==before,"입력 대기 Tab 플레이 행동 없음");
                hud.HandleBack();hud.HandleBack();Check(hud.IsOpen&&source.CurrentSnapshot.RebindingRowId==null&&!hud.IsTransitioning,"동일 프레임 Esc 하위 취소만");
                await Task.Yield();
                var conflict=State("conflict");conflict.Revision=source.CurrentSnapshot.Revision+1;source.Publish(conflict);Check(hud.ModalVisible&&es.currentSelectedGameObject==hud.CancelButton.gameObject,"충돌 취소 초기 Focus");
                before=source.Requests;hud.ConfirmModal();Check(source.Requests==before,"충돌 진입 프레임 실행 차단");
                hud.SelectCategory("graphics");Check(hud.SelectedCategory=="controls","Modal Category 잠금");
                hud.MoveTab(false);Check(es.currentSelectedGameObject==hud.ConfirmButton.gameObject,"Modal Tab 범위");
                await Task.Yield();hud.CancelModal();Check(!hud.ModalVisible&&es.currentSelectedGameObject.name=="Control_jump","충돌 취소 원래 키 Focus");
                var display=State("display-unready");display.Revision=source.CurrentSnapshot.Revision+1;source.Publish(display);hud.SelectCategory("graphics");await Task.Yield();
                float remaining=hud.DisplaySeconds;hud.AdvanceDisplayCountdown(5);Check(hud.DisplaySeconds==remaining,"표시 준비 전 타이머 정지");
                var ready=Source.Clone(source.CurrentSnapshot);ready.Revision++;ready.Dialog.DisplayReady=true;source.Publish(ready);await Task.Yield();
                hud.SetApplicationFocused(false);hud.AdvanceDisplayCountdown(5);Check(Math.Abs(hud.DisplaySeconds-15)<.2,"앱 Focus 상실 정지");
                hud.SetApplicationFocused(true);source.Reply=false;before=source.Requests;hud.AdvanceDisplayCountdown(16);hud.AdvanceDisplayCountdown(16);Check(source.Requests==before+1&&source.Last.Action==InGameSettingsAction.RevertDisplay,"만료 복원 요청 단일 실행");
                source.Reply=true;
                var reset=State("audio");reset.Revision=source.CurrentSnapshot.Revision+1;source.Publish(reset);await Category(hud,"audio");hud.RequestReset();
                before=source.Requests;hud.ConfirmModal();Check(source.Requests==before,"초기화 진입 프레임 차단");await Task.Yield();hud.ConfirmModal();
                Check(!source.CurrentSnapshot.Categories.First(c=>c.Id=="audio").CanReset&&es.currentSelectedGameObject.name=="Control_master","초기화 성공 비활성 버튼 대신 첫 입력");
                var stale=State("audio");stale.Revision=0;source.Publish(stale);Check(!hud.ResetButton.interactable,"과거 응답 무시");
                var good=State("audio");good.Revision=100;source.Publish(good);
                var retryState=State("error");retryState.Revision=101;source.Publish(retryState);source.Reply=false;
                var retry=Part(hud,"Retry_master").GetComponent<Button>();before=source.Requests;retry.onClick.Invoke();retry.onClick.Invoke();Check(source.Requests==before+1,"재시도 응답 대기 중 중복 차단");
                source.Reply=true;good=State("audio");good.Revision=102;source.Publish(good);
                hud.ReturnToMenu();await Until(()=>!hud.IsOpen,"설정만 닫기");Check(InputFocus.IsUiFocused(scene),"외부 InputFocus 보존");InputFocus.Release(scene,other);
                // S382와 실제 객체 계약으로 440↔880·포커스·세션 기억을 확인한다.
                var menuRoot=new GameObject("OfflineMenuBridge");var menu=menuRoot.AddComponent<InGameMenuView>();var menuSource=new MenuSource{CurrentSnapshot=new InGameMenuSnapshot{
                    Available=true,InputEnabled=true,InputSceneHandle=scene,ContextId="offline-match",PolicyRevision="1",CanOpenSettings=true,Title="게임 메뉴",Warning="메뉴를 열어도 경기는 계속됩니다.",
                    ContinueLabel="계속하기",SettingsLabel="설정",LeaveLabel="경기 나가기",QuitLabel="게임 종료",BackBinding="Esc",CloseLabel="닫기"}};
                menu.Bind(menuSource);hud.Bind(source,menu);menuSource.Requested=a=>{if(a==InGameMenuAction.Settings)hud.Open();};
                menu.Open();await Until(()=>menu.PanelAlpha==1,"메뉴 진입");menu.RequestSettings();await Until(()=>!hud.IsTransitioning,"440→880 전환");
                Check(menu.SettingsVisible&&InputFocus.IsUiFocused(scene),"메뉴 입력 잠금 유지");
                await Category(hud,"controls");Select(hud,"Control_interact");await Task.Yield();await Task.Yield();saved=hud.ScrollOffset;
                hud.ReturnToMenu();await Until(()=>!hud.IsOpen,"880→440 복귀");Check(es.currentSelectedGameObject==menu.SettingsButton.gameObject&&InputFocus.IsUiFocused(scene),"Settings Focus·메뉴 입력 소유");
                menu.RequestSettings();await Until(()=>!hud.IsTransitioning,"설정 재진입");Check(hud.SelectedCategory=="controls"&&Math.Abs(hud.ScrollOffset-saved)<1&&es.currentSelectedGameObject.name=="Control_interact","같은 메뉴 세션 Category·Scroll·Focus 기억");
                menu.Close();await Until(()=>menu.PanelAlpha==0&&!InputFocus.IsUiFocused(scene),"전체 메뉴 닫기·퇴장 입력 반환");Check(!hud.IsOpen&&!InputFocus.IsUiFocused(scene),"메뉴 종료 수명 정리");
                hud.Bind(source);UnityEngine.Object.Destroy(menuRoot);
                string directory=Path.GetFullPath(Path.Combine(Application.dataPath,"../../docs/ui_ux/S383_review/captures"));Directory.CreateDirectory(directory);var report=new StringBuilder();
                string[] states={"audio","volume-unreadable","saved","error","focus","graphics","controls","controls-bottom","gameplay","gameplay-bottom","rebinding","conflict","cancel-return","display15","display1","kept","reverted","reset","reset-cancel","reset-restored","reset-partial","dropdown","switch-focus","disabled","reduced","unknown"};
                int captures=0;
                foreach(bool ko in new[]{true,false})foreach(string state in states)
                {
                    root.SetActive(false);var s=State(state,ko);s.MenuSessionId=state+(ko?"ko":"en");s.Revision=1000+captures;source.Publish(s);root.SetActive(true);hud.Open();await Until(()=>!hud.IsTransitioning,"캡처 진입 "+state);
                    if(state=="controls-bottom"||state=="cancel-return")Select(hud,"Control_interact");
                    if(state=="rebinding")Select(hud,"Control_jump");
                    if(state=="conflict"){hud.SetScroll(748);hud.CancelButton.Select();}
                    if(state=="gameplay-bottom")Select(hud,"Control_shake");
                    if(state=="focus")Select(hud,"Control_master");
                    if(state=="switch-focus")Select(hud,"Control_crosshair");
                    if(state=="kept"||state=="reverted")Select(hud,"Control_resolution");
                    if(state=="reset"||state=="reset-cancel"){hud.RequestReset();if(state=="reset-cancel")hud.CancelModal();}
                    if(state=="reset-restored")Select(hud,"Control_master");
                    if(state=="reset-partial")hud.ResetButton.Select();
                    if(state=="dropdown"){Submit(hud,"Control_resolution");await Until(()=>!hud.OptionsAnimating,"Dropdown Fade 완료");}
                    foreach(int width in new[]{1920,1440,2560})
                    {
                        if(state.StartsWith("display")){var countdown=Source.Clone(source.CurrentSnapshot);countdown.Revision++;countdown.Dialog.Token=state+width;source.Publish(countdown);await Task.Yield();if(state=="display1")hud.AdvanceDisplayCountdown(13.98f);}
                        string path=Path.Combine(directory,(ko?"ko":"en")+"-"+state+"-"+width+".png");
                        await Capture(hud,camera,width,1080,path,true);report.AppendLine(Path.GetFileName(path));captures++;
                    }
                    hud.SetApplicationFocused(true);
                }
                root.SetActive(false);Check(source.Subscribers==0&&!InputFocus.IsUiFocused(scene),"비활성 수명 정리");
                UnityEngine.Object.Destroy(root);if(events!=null)UnityEngine.Object.Destroy(events);await Task.Yield();
                Check(error==null,"실행 오류 없음: "+error);
                string result=$"[UI-383] PASS {_checks} checks, {captures} captures. 설정 표시·오프라인 계약 검사이며 실제 저장/키 바인딩/장치 입력/멀티플레이 미검증.";
                report.AppendLine(result);File.WriteAllText(Path.Combine(directory,"checks.txt"),report.ToString());Debug.Log(result);SessionState.SetBool(Key+"Passed",true);
            }
            catch(Exception e){Debug.LogError("[UI-383] FAIL "+e);}
            finally{Application.logMessageReceived-=log;EditorApplication.ExitPlaymode();}
        }
        private static GameObject Part(InGameSettingsView hud,string name)=>hud.GetComponentsInChildren<Transform>(true).Where(t=>t.name==name).OrderByDescending(t=>t.gameObject.activeInHierarchy).First().gameObject;
        private static void Select(InGameSettingsView hud,string name)=>EventSystem.current.SetSelectedGameObject(Part(hud,name));
        private static void Submit(InGameSettingsView hud,string name){Select(hud,name);ExecuteEvents.Execute(Part(hud,name),new BaseEventData(EventSystem.current),ExecuteEvents.submitHandler);}
        private static async Task Category(InGameSettingsView hud,string id) {hud.SelectCategory(id);await Until(()=>hud.SelectedCategory==id&&!hud.IsCategoryTransitioning,"Category Fade "+id);}
        private static void Check(bool condition,string name){if(!condition)throw new InvalidOperationException(name);_checks++;}
        private static async Task Until(Func<bool> ready,string name)
        {double deadline=Time.realtimeSinceStartupAsDouble+45;while(!ready()){if(Time.realtimeSinceStartupAsDouble>deadline)throw new TimeoutException(name);await Task.Yield();}Check(true,name);}
        private static async Task Capture(InGameSettingsView hud, Camera camera, int width, int height, string path, bool visible)
        {
            var canvas = hud.HudCanvas;
            var previousMode = canvas.renderMode;
            var previousCamera = canvas.worldCamera;
            float previousPlane = canvas.planeDistance;
            var previousTarget = camera.targetTexture;
            float previousAspect = camera.aspect;
            int previousMask = camera.cullingMask;
            var transforms = hud.GetComponentsInChildren<Transform>(true);
            var layers = transforms.Select(child => child.gameObject.layer).ToArray();
            var overlayObject = new GameObject("OfflineHudCaptureCamera", typeof(Camera));
            var overlay = overlayObject.GetComponent<Camera>();
            overlay.transform.SetPositionAndRotation(camera.transform.position, camera.transform.rotation);
            overlay.enabled = false;
            overlay.clearFlags = CameraClearFlags.SolidColor;
            overlay.cullingMask = 1 << 31;
            overlay.nearClipPlane = 0.1f;
            var previousActive = RenderTexture.active;
            var target = RenderTexture.GetTemporary(width, height, 24);
            var mapTarget = RenderTexture.GetTemporary(width, height, 24);
            var backgroundObject = new GameObject("OfflineMapRender", typeof(RectTransform), typeof(RawImage));
            backgroundObject.layer = 31;
            var background = backgroundObject.GetComponent<RawImage>();
            background.raycastTarget = false;
            background.texture = mapTarget;
            background.rectTransform.SetParent(canvas.transform, false);
            background.rectTransform.SetAsFirstSibling();
            background.rectTransform.anchorMin = Vector2.zero;
            background.rectTransform.anchorMax = Vector2.one;
            background.rectTransform.offsetMin = background.rectTransform.offsetMax = Vector2.zero;
            Texture2D pixels = null;
            try
            {
                camera.targetTexture = mapTarget;
                camera.aspect = (float)width / height;
                camera.cullingMask = previousMask & ~(1 << 31);
                foreach (var child in transforms) child.gameObject.layer = 31;
                overlay.targetTexture = target;
                overlay.aspect = camera.aspect;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = overlay;
                canvas.planeDistance = 1;
                typeof(CanvasScaler).GetMethod("Handle", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(canvas.GetComponent<CanvasScaler>(), null);
                Canvas.ForceUpdateCanvases();
                // 새 카메라와 Canvas 연결이 렌더 루프에 반영된 뒤 캡처한다.
                await Task.Yield();
                await Task.Yield();
                Canvas.ForceUpdateCanvases();
                Check(hud.IsOpen == visible, "메뉴 가시 상태");
                foreach (var label in hud.GetComponentsInChildren<TMP_Text>())
                {
                    label.ForceMeshUpdate();
                    Check(!label.isTextOverflowing, $"문구 영역 {Path.GetFileName(path)}/{label.name}: {label.rectTransform.rect.size}/{label.preferredWidth},{label.preferredHeight}");
                    Check(label.preferredHeight <= label.rectTransform.rect.height + .2f, "세로 글리프 잘림 없음: " + label.name);
                }
                var focusObjects=hud.GetComponentsInChildren<Transform>().Where(t=>t.name=="NavigationFocus"||t.name=="ControlFocus").ToArray();
                Check(focusObjects.Length<=1,"실제 포커스 하나만 표시: "+Path.GetFileName(path));
                foreach(var focus in focusObjects)
                {
                    var viewport=focus.GetComponentInParent<RectMask2D>();if(viewport==null)continue;
                    var corners=new Vector3[4];focus.GetComponent<RectTransform>().GetWorldCorners(corners);
                    var bounds=viewport.GetComponent<RectTransform>();foreach(var corner in corners){var p=bounds.InverseTransformPoint(corner);Check(p.x>=bounds.rect.xMin-.1f&&p.x<=bounds.rect.xMax+.1f&&p.y>=bounds.rect.yMin-.1f&&p.y<=bounds.rect.yMax+.1f,"Focus 잘림 없음: "+focus.parent.name+"/"+Path.GetFileName(path));}
                }
                // 제품의 Overlay 순서를 재현한다. 색보정 완료된 맵을 배경으로 놓고 제품 HUD를 마지막에 렌더한다.
                camera.Render();
                overlay.Render();
                RenderTexture.active = target;
                pixels = new Texture2D(width, height, TextureFormat.RGBA32, false);
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                pixels.Apply();
                if (visible)
                {
                    foreach (string part in new[] { "InGameSettingsPanel", "SettingsDialog" })
                    {
                        var obj = Part(hud, part); if (!obj.activeInHierarchy) continue;
                        var corners = new Vector3[4]; obj.GetComponent<RectTransform>().GetWorldCorners(corners);
                        var bottomLeft = overlay.WorldToScreenPoint(corners[0]); var topRight = overlay.WorldToScreenPoint(corners[2]);
                        Check(bottomLeft.x >= 0 && bottomLeft.y >= 0 && topRight.x <= width && topRight.y <= height, "화면 경계 " + part + "/" + Path.GetFileName(path));
                    }
                }
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget;
                camera.aspect = previousAspect;
                camera.cullingMask = previousMask;
                for (int i = 0; i < transforms.Length; i++)
                    if (transforms[i] != null) transforms[i].gameObject.layer = layers[i];
                canvas.renderMode = previousMode;
                canvas.worldCamera = previousCamera;
                canvas.planeDistance = previousPlane;
                RenderTexture.active = previousActive;
                overlay.targetTexture = null;
                background.texture = null;
                backgroundObject.SetActive(false);
                UnityEngine.Object.Destroy(backgroundObject);
                RenderTexture.ReleaseTemporary(target);
                RenderTexture.ReleaseTemporary(mapTarget);
                if (pixels != null) UnityEngine.Object.Destroy(pixels);
                UnityEngine.Object.Destroy(overlayObject);
            }
        }
    }
}
