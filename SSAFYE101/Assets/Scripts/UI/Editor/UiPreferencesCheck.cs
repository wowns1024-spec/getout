using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;

namespace GetOut.UI.Editor
{
    [InitializeOnLoad]
    public static class UiPreferencesCheck
    {
        private const string Key = "GetOut.UI384.Graphics";
        private static int _checks;
        private sealed class Context : IInGameMenuRuntimeContext
        {
            public bool Ready { get; set; } = true;
            public int SceneHandle { get; set; }
            public string ContextId => "settings-offline";
            public string LeavePolicy => "thief";
            public void RequestLeave() { }
        }
        private sealed class Platform : IUiPreferencesPlatform
        {
            public string[] Qualities => new[] { "Mobile", "PC" };
            public Vector2Int[] Resolutions => new[] { new Vector2Int(1920,1080), new Vector2Int(1280,720) };
            public bool SupportsDisplay => true;
            public UiPreferencesData Value = new() { quality="PC",language="ko",width=1920,height=1080,mode=FullScreenMode.Windowed };
            public UiPreferencesData Pending;
            public bool FailDisplay;
            public UiPreferencesData Read() => Value.Copy();
            public void ApplyQuality(string quality) { Value.quality=quality; }
            public void ApplyLanguage(string language) { Value.language=language; }
            public void ApplyDisplay(UiPreferencesData value) { if(FailDisplay) throw new IOException(); Pending=value.Copy(); }
            public void Complete() { if(Pending == null)return;Value.width=Pending.width;Value.height=Pending.height;Value.mode=Pending.mode;Pending=null; }
        }
        static UiPreferencesCheck()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if(!SessionState.GetBool(Key,false))return;
                if(state==PlayModeStateChange.EnteredPlayMode) Run();
                if(state==PlayModeStateChange.EnteredEditMode)
                {
                    EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString(Key+"Previous",""));
                    SessionState.SetBool(Key,false);EditorApplication.Exit(SessionState.GetBool(Key+"Pass",false)?0:1);
                }
            };
        }
        public static void Prepare()
        {
            const string root="Assets/UI/Resources/UI/";
            var shared=AssetDatabase.LoadAssetAtPath<SharedTableData>(root+"SettingsShared.asset");
            if(shared==null) { shared=ScriptableObject.CreateInstance<SharedTableData>(); shared.TableCollectionName="InGameSettings"; AssetDatabase.CreateAsset(shared,root+"SettingsShared.asset"); }
            foreach(bool ko in new[]{true,false})
            {
                string path=root+(ko?"SettingsKo.asset":"SettingsEn.asset");var table=AssetDatabase.LoadAssetAtPath<StringTable>(path);
                if(table==null){table=ScriptableObject.CreateInstance<StringTable>();table.SharedData=shared;table.LocaleIdentifier=new LocaleIdentifier(ko?"ko":"en");AssetDatabase.CreateAsset(table,path);}
                void Add(string key,string korean,string english) { if(table.GetEntry(key)==null)table.AddEntry(key,ko?korean:english); }
                Add("title","설정","Settings");Add("back","돌아가기","Back");Add("back-accessible","게임 메뉴로 돌아가기","Return to game menu");
                Add("warning","설정을 바꾸는 동안에도 경기는 계속됩니다.","The match continues while you change settings.");
                Add("graphics","그래픽","Graphics");Add("audio","오디오","Audio");Add("controls","조작","Controls");Add("gameplay","게임플레이","Gameplay");
                Add("display","화면","Display");Add("render","렌더링","Rendering");Add("interface","인터페이스","Interface");Add("camera","카메라","Camera");
                Add("volume","음량","Volume");Add("accessibility","접근성","Accessibility");Add("mouse","마우스","Mouse");Add("keyboard","키보드","Keyboard");
                Add("resolution","해상도","Resolution");Add("resolution-description","게임을 표시할 해상도입니다.","Choose the game resolution.");
                Add("mode","화면 모드","Display mode");Add("mode-description","전체 화면 또는 창 모드를 선택합니다.","Choose fullscreen or windowed mode.");
                Add("quality","그래픽 품질","Graphics quality");Add("quality-description","현재 빌드에 포함된 품질 프리셋입니다.","Quality presets available in this build.");
                Add("quality-Mobile","모바일","Mobile");Add("quality-PC","PC","PC");
                Add("Windowed","창 모드","Windowed");Add("FullScreenWindow","테두리 없는 전체 화면","Borderless fullscreen");Add("ExclusiveFullScreen","전체 화면","Fullscreen");
                Add("language","언어","Language");Add("language-description","메뉴와 안내에 사용할 언어입니다.","Choose the menu and guide language.");Add("ko","한국어","한국어");Add("en","English","English");
                Add("motion-blur","모션 블러","Motion blur");Add("fov","시야각","Field of view");Add("shake","카메라 흔들림","Camera shake");
                Add("master","전체 음량","Master volume");Add("music","음악 음량","Music volume");Add("sfx","효과음 음량","Sound effects volume");
                Add("subtitles","자막","Subtitles");Add("sensitivity","마우스 감도","Mouse sensitivity");Add("bindings","키 설정","Key bindings");
                Add("sensitivity-description","마우스로 시점을 움직이는 속도를 조절합니다.","Adjust how quickly the view turns with the mouse.");
                Add("reset-controls","마우스 감도와 키 설정을 기본값으로 복원합니다.","Restore mouse sensitivity and key bindings to defaults.");
                Add("unsupported","아직 사용할 수 없는 설정입니다.","This setting is not available yet.");Add("unavailable","—","—");
                // 볼륨(-390). percent 는 숫자 뒤에 붙는 기호라 두 언어가 같다 — 키로 두는 이유는 하드코딩 금지 규칙이다.
                Add("percent","{0}%","{0}%");
                Add("sound-missing","이 씬에 사운드가 연결되지 않았습니다.","Sound is not connected in this scene.");
                Add("reset-audio","음량이 기본값으로 돌아갑니다.\n다른 카테고리는 유지됩니다.","Volume returns to its defaults.\nOther categories will stay unchanged.");
                Add("sound-unreadable","음량을 읽지 못했습니다. 믹서 배선을 확인해 주세요.","The volume could not be read. Check the mixer wiring.");
                Add("display-build","Windows 게임 실행 파일에서 변경할 수 있습니다.","Available in the Windows game build.");
                Add("saved","적용하고 저장했습니다.","Applied and saved.");Add("restored","이전 화면으로 복구했습니다.","Previous display restored.");Add("restoring","이전 화면으로 복구 중입니다.","Restoring the previous display.");
                Add("save-error","저장하지 못했습니다. 설정을 다시 선택해 주세요.","Could not save. Select the setting again.");
                Add("apply-error","변경을 적용하지 못했습니다.","Could not apply the change.");Add("restore-error","화면 복구를 확인하지 못했습니다.","Could not confirm display restoration.");
                Add("future","새 버전의 설정 파일을 보호하기 위해 저장을 잠갔습니다.","Saving is locked to protect settings from a newer version.");
                Add("recovered","설정 파일을 읽지 못해 시작 설정을 사용합니다.","Using startup settings because saved settings could not be read.");
                Add("reset","기본값 복원","Restore defaults");Add("reset-title","시작 설정으로 복원할까요?","Restore startup settings?");
                Add("reset-graphics","저장값을 불러오기 전의 품질과 화면으로 복원합니다.\n화면 변경은 유지 여부를 확인합니다.","Restore quality and display values from before loading saved settings.\nDisplay changes require confirmation.");
                Add("reset-language","저장값을 불러오기 전의 언어로 복원합니다.\n다른 설정은 유지됩니다.","Restore the language from before loading saved settings.\nOther settings stay unchanged.");
                Add("cancel","취소","Cancel");Add("retry","다시 시도","Retry");Add("keep","유지","Keep changes");Add("revert","되돌리기","Revert");
                Add("display-title","변경한 화면 설정을 유지할까요?","Keep these display settings?");
                Add("display-description","{0}\n→ {1}\n15초 안에 유지하지 않으면 이전 화면으로 돌아갑니다.","{0}\n→ {1}\nReverts in 15 seconds unless you keep these changes.");
                Add("countdown","자동 복구까지","Reverting in");Add("seconds","{0}초","{0} s");Add("paused","일시정지 · 게임으로 돌아오면 계속","Paused · resumes when the game is focused");
                EditorUtility.SetDirty(table);
            }
            EditorUtility.SetDirty(shared);AssetDatabase.SaveAssets();
            BindingsLocalizationSetup.Prepare();
            if(!File.Exists(root+"UiPreferencesBootstrapScene.txt"))File.WriteAllText(root+"UiPreferencesBootstrapScene.txt",BootstrapSceneSetup.BootstrapPath);
            AssetDatabase.Refresh();
        }
        public static void RunBatch()
        {
            Prepare();BootstrapSceneSetup.ValidateEntryScene();
            SessionState.SetString(Key+"Previous",AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath,OpenSceneMode.Single);
            SessionState.SetBool(Key,true);SessionState.SetBool(Key+"Pass",false);EditorApplication.EnterPlaymode();
        }
        private static void Check(bool value,string message) { if(!value)throw new InvalidOperationException(message);_checks++; }
        private static async Task Until(Func<bool> predicate,string message)
        { double deadline=EditorApplication.timeSinceStartup+45;while(!predicate()){if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException(message);await Task.Yield();}Check(true,message); }
        private static async Task Frames(){for(int i=0;i<6;i++)await Task.Yield();}
        private static async Task KeyboardTest(InGameMenuRuntime runtime)
        {
            var settings=UnityEngine.InputSystem.InputSystem.settings;var fixture=UnityEngine.Object.Instantiate(settings);var flags=settings.hideFlags;settings.hideFlags=HideFlags.DontSave;
            fixture.backgroundBehavior=UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
            fixture.editorInputBehaviorInPlayMode=UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            UnityEngine.InputSystem.InputSystem.settings=fixture;var keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
            async Task Keys(params UnityEngine.InputSystem.Key[] keys)
            // UI Submit은 같은 Dynamic Update의 performed 상태를 소비하므로 실제 PlayerLoop에 처리를 맡긴다.
            { UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(keys));await Frames(); }
            try
            {
                string start=UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject.name;
                await Keys(UnityEngine.InputSystem.Key.Tab);Check(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject.name=="Control_quality","실제 UI Tab Action으로 첫 사용 가능한 설정 이동");
                await Keys();await Keys(UnityEngine.InputSystem.Key.LeftShift,UnityEngine.InputSystem.Key.Tab);
                Check(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject.name==start,"Shift+Tab은 한 번만 역방향 이동");
                await Keys();await Keys(UnityEngine.InputSystem.Key.Tab);await Keys();await Keys(UnityEngine.InputSystem.Key.Enter);
                Check(runtime.SettingsView.OptionsVisible,"Submit Action으로 실제 설정 옵션 열기");
                await Keys();await Keys(UnityEngine.InputSystem.Key.Escape);await Until(()=>!runtime.SettingsView.OptionsVisible,"Cancel Action 옵션 우선 닫기");
                Check(runtime.SettingsView.IsOpen,"옵션 취소는 설정 유지");await Keys();
            }
            finally
            {
                UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);UnityEngine.InputSystem.InputSystem.settings=settings;settings.hideFlags=flags;if(fixture!=null)UnityEngine.Object.Destroy(fixture);
            }
        }
        private static void StorageTests(string dir)
        {
            string path=Path.Combine(dir,"preferences.json");var platform=new Platform();var store=new UiPreferencesStore(path);var service=new UiPreferencesService(platform,store);
            Check(!File.Exists(path)&&service.Current.quality=="PC","파일 없으면 실제 시작 설정, 불필요한 기본 저장 없음");
            Check(service.Change("quality","Mobile")&&File.Exists(path),"품질 적용 및 저장");
            Check(service.Change("language","en"),"언어 저장");
            var nextPlatform=new Platform();var restarted=new UiPreferencesService(nextPlatform,new UiPreferencesStore(path));nextPlatform.Complete();restarted.Tick(.25f);restarted.Tick(.25f);
            Check(restarted.Current.quality=="Mobile"&&restarted.Current.language=="en","새 서비스 재실행 복원");
            var screen=service.Current;screen.width=1280;screen.height=720;
            Check(service.BeginDisplay(screen)&&!service.DisplayReady,"지연 화면 적용 전 유지 차단");string token=service.DisplayToken;
            Check(!service.Keep(token)&&!service.Keep("stale"),"준비 전 또는 오래된 유지 요청 차단");
            Check(store.Load().width==1920,"임시 화면은 저장하지 않음");platform.Complete();service.Tick(.25f);service.Tick(.25f);
            Check(service.DisplayReady&&service.Keep(token)&&store.Load().width==1280,"실제 읽기 일치 후 유지 저장");
            screen.width=1920;screen.height=1080;service.BeginDisplay(screen);token=service.DisplayToken;platform.Complete();service.Tick(.25f);service.Tick(.25f);service.Revert(token);platform.Complete();service.Tick(.25f);service.Tick(.25f);
            Check(service.Current.width==1280&&store.Load().width==1280&&!service.Restoring,"취소는 마지막 확정 화면 복구");
            service.BeginDisplay(screen);service.Tick(11);platform.Complete();service.Tick(.25f);service.Tick(.25f);
            Check(service.DisplayToken==null&&service.Current.width==1280&&service.Error=="apply-error","화면 적용 미완료 제한 시간 복구");
            service.Change("language","ko");service.ResetCategory("gameplay");Check(service.Current.language=="ko"&&service.Current.quality=="Mobile","카테고리 초기화 범위");
            string bad=Path.Combine(dir,"bad.json");File.WriteAllText(bad,"{broken");var badStore=new UiPreferencesStore(bad);var recovered=new UiPreferencesService(new Platform(),badStore);
            Check(badStore.Recovered&&recovered.Current.quality=="PC","손상 파일 안전 복구");recovered.Change("language","en");Check(Directory.GetFiles(dir,"bad.json.*.backup").Length==1,"손상 원본 보존");
            string missingVersion=Path.Combine(dir,"missing-version.json");File.WriteAllText(missingVersion,"{\"quality\":\"PC\"}");var old=new UiPreferencesStore(missingVersion);old.Load();Check(old.Recovered,"버전 누락 복구");
            string future=Path.Combine(dir,"future.json");File.WriteAllText(future,"{\"version\":2}");var futureStore=new UiPreferencesStore(future);var guarded=new UiPreferencesService(new Platform(),futureStore);
            Check(!guarded.CanSave&&!guarded.Change("language","en")&&File.ReadAllText(future)=="{\"version\":2}","미래 버전 원본 및 저장 차단");
            string blocker=Path.Combine(dir,"blocked");File.WriteAllText(blocker,"fixture");var failurePlatform=new Platform();var failure=new UiPreferencesService(failurePlatform,new UiPreferencesStore(Path.Combine(blocker,"settings.json")));
            Check(!failure.Change("quality","Mobile")&&failure.Current.quality=="PC"&&failure.Error=="save-error","저장 실패 품질 롤백");
            Check(!failure.Change("language","en")&&failure.Current.language=="ko","저장 실패 언어 롤백");
            Check(!failure.BeginDisplay(screen)&&failure.DisplayToken==null&&failurePlatform.Pending==null,"화면 체크포인트 저장 실패 시 적용 차단");
            Check(!service.Change("quality","invented")&&!service.Change("language","fr"),"임의 품질/언어 거절");
            screen.width=12;Check(!service.BeginDisplay(screen),"미지원 해상도 거절");
        }
        private static async void Run()
        {
            string dir=Path.GetFullPath("../docs/ui_ux/S384_review/graphics");Directory.CreateDirectory(dir);
            string scratch=Path.Combine(Path.GetTempPath(),"getout-preferences-check-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(scratch);
            var actual=new UnityUiPreferencesPlatform();var original=actual.Read();GameObject root=null;string error=null;
            Application.LogCallback log=(m,s,t)=>{if(t==LogType.Error||t==LogType.Exception||t==LogType.Assert)error??=m;};Application.logMessageReceived+=log;
            try
            {
                StorageTests(scratch);
                await Until(()=>SceneManager.GetActiveScene().path==BootstrapSceneSetup.LobbyPath&&UiLanguage.IsReady,"실제 Bootstrap Play→Lobby 및 Localization");
                string retryPath=Path.Combine(scratch,"retry.json");var retryService=new UiPreferencesService(new Platform(),new UiPreferencesStore(retryPath));retryService.Change("quality","PC");
                using(var retrySource=new InGameSettingsRuntimeSource(retryService,()=>true,()=>true,SceneManager.GetActiveScene().handle,"retry-contract"))
                {
                    retrySource.OpenSession();
                    using(var held=new FileStream(retryPath,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
                    {
                        var s=retrySource.CurrentSnapshot;retrySource.Request(new InGameSettingsRequest(InGameSettingsAction.Change,s.ContextId,s.Revision,"quality",option:"Mobile"));
                        Check(retryService.Error=="save-error"&&retryService.Current.quality=="PC"&&retrySource.CurrentSnapshot.Categories[0].Rows[2].CanRetry,"파일 잠금 실패는 실제 복구와 재시도 표시");
                    }
                    var latestRetry=retrySource.CurrentSnapshot;retrySource.Request(new InGameSettingsRequest(InGameSettingsAction.Retry,latestRetry.ContextId,latestRetry.Revision,"quality"));
                    Check(retryService.Error==null&&retryService.Current.quality=="Mobile"&&new UiPreferencesStore(retryPath).Load().quality=="Mobile","파일 잠금 해제 후 같은 요청 재시도 적용·저장");
                }
                Check(UiPreferencesBootstrap.Service!=null,"Bootstrap 설정 서비스 초기화");
                var load=SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath);await Until(()=>load.isDone,"오프라인 Game Main");
                var service=new UiPreferencesService(actual,new UiPreferencesStore(Path.Combine(scratch,"actual.json")));
                root=new GameObject("OfflineActualSettings");var context=new Context{SceneHandle=SceneManager.GetActiveScene().handle};var runtime=root.AddComponent<InGameMenuRuntime>();runtime.Initialize(context,service);runtime.SendMessage("OnApplicationFocus",true);
                await Until(()=>runtime.IsReady,"설정 연결 Localization");runtime.RouteBack();await Until(()=>runtime.View.PanelAlpha==1,"메뉴 열기");
                Check(runtime.View.SettingsButton.interactable&&!runtime.View.QuitButton.interactable,"설정만 활성화, 종료 게이트 보존");runtime.View.RequestSettings();
                await Until(()=>runtime.SettingsView.IsOpen&&!runtime.SettingsView.IsTransitioning,"실제 설정 버튼→S383 설정");
                await KeyboardTest(runtime);
                void Change(string id,string option){var s=runtime.SettingsSource.CurrentSnapshot;runtime.SettingsSource.Request(new InGameSettingsRequest(InGameSettingsAction.Change,s.ContextId,s.Revision,id,option:option));}
                string quality=actual.Qualities.FirstOrDefault(q=>q!=original.quality)??actual.Qualities.First();
                Debug.Log("[UI-384-Graphics] 실제 품질 목록="+string.Join(",",actual.Qualities)+", 시작="+original.quality+", 선택="+quality);
                Change("quality",quality);await Frames();
                Check(actual.Read().quality==quality,"실제 QualitySettings 적용");
                var capture=typeof(InGameSettingsCheck).GetMethod("Capture",BindingFlags.NonPublic|BindingFlags.Static);int captures=0;
                foreach(bool ko in new[]{true,false})
                {
                    Change("language",ko?"ko":"en");await Frames();Check(UiLanguage.IsKorean==ko,"실제 UiLanguage 변경");
                    Check(UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale.Identifier.Code==(ko?"ko":"en"),"실제 Localization Locale 적용");
                    foreach(string cat in new[]{"graphics","gameplay","audio","controls"})
                    {
                        runtime.SettingsView.SelectCategory(cat);await Until(()=>runtime.SettingsView.SelectedCategory==cat&&!runtime.SettingsView.IsCategoryTransitioning,"카테고리 "+cat);
                        foreach(int width in new[]{1920,1440,2560}){await (Task)capture.Invoke(null,new object[]{runtime.SettingsView,Camera.main,width,1080,Path.Combine(dir,(ko?"ko":"en")+"-"+cat+"-"+width+".png"),true});captures++;}
                    }
                }
                var latest=runtime.SettingsSource.CurrentSnapshot;runtime.SettingsSource.Request(new InGameSettingsRequest(InGameSettingsAction.Change,latest.ContextId,latest.Revision-1,"language",option:"ko"));Check(!UiLanguage.IsKorean,"오래된 설정 요청 거절");
                runtime.RouteBack();await Until(()=>!runtime.SettingsView.IsOpen,"Esc 설정→메뉴");Check(runtime.View.IsOpen,"설정에서 Esc 한 번은 경기 복귀 아님");
                runtime.RouteBack();await Until(()=>runtime.View.PanelAlpha==0,"메뉴 닫기");
                Check(!GetOut.Core.InputFocus.IsUiFocused(context.SceneHandle),"설정 입력 소유권 반환");
                var restored=new UiPreferencesService(actual,new UiPreferencesStore(Path.Combine(scratch,"actual.json")));Check(restored.Current.language=="en"&&restored.Current.quality==quality,"실제 적용값 새 서비스 복원");
                UnityEngine.Object.Destroy(root);root=null;await Frames();
                // 화면 판정은 지연 플랫폼 계약으로 검사하며 Editor 운영체제 전환과 구분한다.
                var fake=new Platform();var displayService=new UiPreferencesService(fake,new UiPreferencesStore(Path.Combine(scratch,"display.json")));
                root=new GameObject("OfflineDisplayContract");runtime=root.AddComponent<InGameMenuRuntime>();runtime.Initialize(context,displayService);runtime.SendMessage("OnApplicationFocus",true);await Frames();runtime.RouteBack();await Until(()=>runtime.View.PanelAlpha==1,"화면 검사 메뉴");runtime.View.RequestSettings();await Until(()=>!runtime.SettingsView.IsTransitioning,"화면 검사 설정");
                Change("resolution","1280x720");Check(runtime.SettingsView.ModalVisible&&!runtime.SettingsView.ConfirmButton.interactable,"적용 중 유지 비활성");
                fake.Complete();displayService.Tick(.25f);displayService.Tick(.25f);await Frames();Check(runtime.SettingsView.ConfirmButton.interactable,"실제 화면 값 확인 뒤 유지 활성");
                runtime.SendMessage("OnApplicationFocus",false);float remaining=runtime.SettingsView.DisplaySeconds;runtime.SettingsView.AdvanceDisplayCountdown(20);Check(runtime.SettingsView.DisplaySeconds==remaining,"포커스 상실 카운트 정지");runtime.SendMessage("OnApplicationFocus",true);
                await (Task)capture.Invoke(null,new object[]{runtime.SettingsView,Camera.main,1920,1080,Path.Combine(dir,"display-confirm-contract.png"),true});captures++;
                runtime.SettingsView.AdvanceDisplayCountdown(20);fake.Complete();displayService.Tick(.25f);displayService.Tick(.25f);await Frames();Check(displayService.DisplayToken==null&&fake.Value.width==1920,"15초 경과 자동 복구");
                Change("resolution","1280x720");fake.Complete();displayService.Tick(.25f);displayService.Tick(.25f);await Frames();runtime.RouteBack();fake.Complete();displayService.Tick(.25f);displayService.Tick(.25f);Check(displayService.DisplayToken==null&&runtime.SettingsView.IsOpen,"Esc는 화면 복구 우선");
                Change("resolution","1280x720");fake.Complete();displayService.Tick(.25f);displayService.Tick(.25f);await Frames();context.Ready=false;await Frames();fake.Complete();displayService.Tick(.25f);displayService.Tick(.25f);Check(displayService.DisplayToken==null&&!runtime.SettingsView.IsOpen&&fake.Value.width==1920,"준비 상실 시 임시 화면 복구");
                Check(error==null,"실행 오류 없음: "+error);
                File.WriteAllText(Path.Combine(dir,"checks.txt"),"PASS "+_checks+" checks, "+captures+" captures. 실제 Bootstrap/Localization/QualitySettings + 오프라인 설정 연결. 화면 전환은 지연 플랫폼 계약, 실제 Windows/물리 입력/멀티플레이 미검증.");
                Debug.Log("[UI-384-Graphics] PASS "+_checks+" checks, "+captures+" captures.");SessionState.SetBool(Key+"Pass",true);
            }
            catch(Exception exception){Debug.LogException(exception);}
            finally
            {
                if(root!=null)UnityEngine.Object.Destroy(root);actual.ApplyQuality(original.quality);actual.ApplyLanguage(original.language);
                Application.logMessageReceived-=log;EditorApplication.ExitPlaymode();
            }
        }
    }
}
