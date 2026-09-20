using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using GetOut.Core;
using GetOut.Network;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;

namespace GetOut.UI.Editor
{
    [InitializeOnLoad]
    public static class InGameMenuConnectionCheck
    {
        private const string Key="GetOut.UI384.Check";
        private static int _checks;
        private sealed class Context:IInGameMenuRuntimeContext
        {
            public bool Ready {get;set;}=true;
            public int SceneHandle {get;set;}
            public string ContextId {get;set;}="offline-contract";
            public string LeavePolicy {get;set;}="host";
            public int Requests;
            public void RequestLeave(){Requests++;}
        }
        static InGameMenuConnectionCheck()
        {
            EditorApplication.playModeStateChanged+= state=> {
                if(!SessionState.GetBool(Key,false)) return;
                if(state==PlayModeStateChange.EnteredPlayMode) Run();
                if(state==PlayModeStateChange.EnteredEditMode) {
                    EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString(Key+"Previous",""));
                    SessionState.SetBool(Key,false); EditorApplication.Exit(SessionState.GetBool(Key+"Pass",false)?0:1);
                }
            };
        }
        public static void Prepare()
        {
            const string root="Assets/UI/Resources/UI/";
            var shared=AssetDatabase.LoadAssetAtPath<SharedTableData>(root+"MenuShared.asset");
            if(shared==null){shared=ScriptableObject.CreateInstance<SharedTableData>();shared.TableCollectionName="InGameMenu";AssetDatabase.CreateAsset(shared,root+"MenuShared.asset");}
            foreach(bool ko in new[]{true,false}) {
                string path=root+(ko?"MenuKo.asset":"MenuEn.asset");
                var table=AssetDatabase.LoadAssetAtPath<StringTable>(path);
                if(table==null){table=ScriptableObject.CreateInstance<StringTable>();table.SharedData=shared;table.LocaleIdentifier=new LocaleIdentifier(ko?"ko":"en");AssetDatabase.CreateAsset(table,path);}
                void Add(string key,string korean,string english){if(table.GetEntry(key)==null)table.AddEntry(key,ko?korean:english);}
                Add("title","게임 메뉴","Game menu"); Add("warning","메뉴를 열어도\n경기는 계속됩니다.","The match continues\nwhile this menu is open.");
                Add("continue","계속하기","Continue");Add("settings","설정","Settings");Add("leave","경기 나가기","Leave match");Add("quit","게임 종료","Quit game");
                Add("close","닫기","Close");Add("cancel","취소","Cancel");Add("leave-title","경기에서 나갈까요?","Leave this match?");Add("quit-title","게임을 종료할까요?","Quit the game?");
                Add("leave-host","방장이 나가면 현재 세션이 종료됩니다.\n결과가 확정되지 않으면 모든 플레이어의 재화와 랭킹 보상이 지급되지 않을 수 있습니다.","If the host leaves, the current session ends.\nIf results are not finalized, currency and ranking rewards may not be granted to any player.");
                Add("leave-homeowner","집주인이 나가면 현재 경기가 중단됩니다.\n남은 플레이어는 파티 로비로 돌아가며, 이번 경기의 재화와 랭킹 보상은 지급되지 않습니다.","If the homeowner leaves, the match is interrupted.\nOther players return to the party lobby. No currency or ranking rewards are granted for this match.");
                Add("leave-thief","현재 세션을 떠나 메인 메뉴로 이동합니다.\n개인 결과가 확정되기 전에 나가면 이탈로 처리되며 개인 보상을 받지 못합니다.","Leave this session and return to the main menu.\nLeaving before your personal result is finalized counts as a disconnect and grants no personal rewards.");
                EditorUtility.SetDirty(table);
            }
            EditorUtility.SetDirty(shared);AssetDatabase.SaveAssets();
            string scenePath=root+"InGameMenuScene.txt";
            if(!File.Exists(scenePath))File.WriteAllText(scenePath,BootstrapSceneSetup.GamePath);
            AssetDatabase.Refresh();
        }
        public static void RunBatch()
        {
            Prepare(); BootstrapSceneSetup.ValidateEntryScene();
            SessionState.SetString(Key+"Previous",AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath,OpenSceneMode.Single);
            SessionState.SetBool(Key,true);SessionState.SetBool(Key+"Pass",false);EditorApplication.EnterPlaymode();
        }
        private static void Check(bool value,string message){if(!value)throw new InvalidOperationException(message);_checks++;}
        private static async Task Until(Func<bool> predicate,string message){double until=EditorApplication.timeSinceStartup+30;while(!predicate()){if(EditorApplication.timeSinceStartup>until)throw new TimeoutException(message);await Task.Yield();}Check(true,message);}
        private static async Task Frames(){for(int i=0;i<5;i++)await Task.Yield();}
        private static async void Run()
        {
            string error=null;Application.LogCallback log=(m,s,t)=>{if(t==LogType.Error||t==LogType.Exception||t==LogType.Assert)error??=m;};Application.logMessageReceived+=log;
            try {
                await Until(()=>SceneManager.GetActiveScene().path==BootstrapSceneSetup.LobbyPath,"Bootstrap Play→Lobby");
                var operation=SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath);await Until(()=>operation.isDone,"오프라인 Game Main");
                Check(UnityEngine.Object.FindObjectsByType<InGameMenuInstaller>(FindObjectsSortMode.None).Length==1,"본게임 자동 Installer 하나");
                Check(UnityEngine.Object.FindObjectsByType<InGameMenuRuntime>(FindObjectsSortMode.None).Length==0,"실제 명부·카메라 없는 오프라인 자동 메뉴 차단");
                var network=new InGameMenuNetworkContext(NetworkServices.Instance,SceneManager.GetActiveScene());Check(!network.Ready,"실제 Network 준비 전 게이트");
                var context=new Context{SceneHandle=SceneManager.GetActiveScene().handle};var root=new GameObject("OfflineMenuConnectionContract");var runtime=root.AddComponent<InGameMenuRuntime>();runtime.Initialize(context);
                await Until(()=>runtime.IsReady,"실제 Localization 준비");Check(runtime.CurrentSnapshot.Title=="게임 메뉴","한국어 StringTable 읽기");
                // 숨긴 배치 프로세스에서는 창 포커스 콜백을 주입한다. 물리 창 검증과 구분한다.
                runtime.SendMessage("OnApplicationFocus",false);runtime.RouteBack();Check(!runtime.View.IsOpen,"앱 포커스 없으면 메뉴 진입 차단");
                runtime.SendMessage("OnApplicationFocus",true);
                Check(runtime.BackAction.bindings.Count>0,"기존 UI/Cancel binding 재사용");
                var other=new object();InputFocus.Acquire(context.SceneHandle,other);runtime.RouteBack();Check(!runtime.View.IsOpen,"다른 UI 포커스 침범 차단");InputFocus.Release(context.SceneHandle,other);
                var eventFixture=new GameObject("PreviousEventSystemFixture",typeof(EventSystem));var previousEvents=eventFixture.GetComponent<EventSystem>();EventSystem.current=previousEvents;
                var previousSelection=new GameObject("PreviousSelection");previousSelection.transform.SetParent(eventFixture.transform);previousEvents.SetSelectedGameObject(previousSelection);
                runtime.RouteBack();Check(runtime.View.IsOpen,"실제 메뉴 라우터 열기");
                await Until(()=>runtime.View.PanelAlpha==1,"열기 전환");Check(InputFocus.IsUiFocused(context.SceneHandle),"본인 입력 잠금");
                Check(runtime.View.SettingsButton.interactable&&!runtime.View.QuitButton.interactable,"실제 설정 활성화, 미연결 종료 차단");
                string dir=Path.GetFullPath("../docs/ui_ux/S384_review/captures");Directory.CreateDirectory(dir);
                var capture=typeof(InGameMenuCheck).GetMethod("Capture",BindingFlags.NonPublic|BindingFlags.Static);
                foreach(bool ko in new[]{true,false}) {
                    UiLanguage.SetKorean(ko);await Frames();Check(runtime.CurrentSnapshot.Title==(ko?"게임 메뉴":"Game menu"),"실제 Locale 변경");
                    foreach(string policy in new[]{"host","homeowner","thief"}) {
                        context.LeavePolicy=policy;await Frames();
                        if(runtime.View.ConfirmationVisible){runtime.View.CancelConfirmation();await Frames();}
                        runtime.View.RequestLeave();Check(runtime.View.ConfirmationVisible,"역할별 확인창 "+policy);
                        Check(EventSystem.current.currentSelectedGameObject==runtime.View.CancelButton.gameObject,"초기 취소");
                        runtime.View.Confirm();Check(context.Requests==0,"동일 프레임 실행 차단");
                        await Frames();foreach(int width in new[]{1920,1440,2560}) await (Task)capture.Invoke(null,new object[]{runtime.View,Camera.main,width,1080,Path.Combine(dir,(ko?"ko":"en")+"-"+policy+"-"+width+".png"),true});
                        runtime.RouteBack();Check(runtime.View.IsOpen&&!runtime.View.ConfirmationVisible,"Esc 모달 우선 취소");await Frames();
                    }
                }
                runtime.RouteBack();await Until(()=>runtime.View.PanelAlpha==0,"닫기 전환");Check(!InputFocus.IsUiFocused(context.SceneHandle),"잠금 반환");Check(EventSystem.current==previousEvents,"이전 EventSystem 복원");
                Check(previousEvents.currentSelectedGameObject==previousSelection,"이전 UI 선택 보존");
                await Frames();runtime.SendMessage("OnApplicationFocus",true);
                var originalInputSettings=InputSystem.settings;var inputFixture=UnityEngine.Object.Instantiate(originalInputSettings);
                var originalFlags=originalInputSettings.hideFlags;originalInputSettings.hideFlags=HideFlags.DontSave;
                inputFixture.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                inputFixture.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings=inputFixture;var keyboard=InputSystem.AddDevice<Keyboard>();
                try {Check(runtime.BackAction.enabled,"닫기 후 Cancel Action 유지");InputSystem.QueueStateEvent(keyboard,new KeyboardState(UnityEngine.InputSystem.Key.Escape));InputSystem.Update();Check(runtime.View.IsOpen,"Input System Escape performed 이벤트 경로");InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();await Frames();}
                finally{InputSystem.RemoveDevice(keyboard);InputSystem.settings=originalInputSettings;originalInputSettings.hideFlags=originalFlags;if(inputFixture!=null)UnityEngine.Object.Destroy(inputFixture);}
                float scale=Time.timeScale;runtime.View.RequestLeave();await Frames();runtime.View.Confirm();runtime.View.Confirm();Check(context.Requests==1,"실제 요청 경계 단일 호출");Check(Time.timeScale==scale,"경기 시간 변경 없음");
                context.Ready=false;await Frames();Check(!runtime.View.IsOpen,"준비 상실 시 닫기");
                UnityEngine.Object.Destroy(root);await Frames();Check(!InputFocus.IsUiFocused(context.SceneHandle),"파괴 후 입력 반환");
                UnityEngine.Object.Destroy(eventFixture);
                Check(error==null,"실행 오류 없음: "+error);
                File.WriteAllText(Path.Combine(dir,"checks.txt"),"PASS "+_checks+" checks, 18 captures. Bootstrap Play + 오프라인 연결 계약. 실제 참가자/물리 장치/나가기 성공/멀티플레이 미검증.");
                Debug.Log("[UI-384] PASS "+_checks+" checks, 18 captures.");SessionState.SetBool(Key+"Pass",true);
            }catch(Exception exception){Debug.LogException(exception);}finally{Application.logMessageReceived-=log;EditorApplication.ExitPlaymode();}
        }
    }
}
