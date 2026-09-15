#if GETOUT_UI_SETTINGS_SMOKE && DEVELOPMENT_BUILD && UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.UI
{
    /// <summary>명시적 검증 빌드에서만 동작한다. 네트워크 경기 문맥은 오프라인 주입이다.</summary>
    public sealed class UiPreferencesWindowsProbe : MonoBehaviour
    {
        private int _checks;
        private string _output;
        private InGameMenuRuntime _runtime;
        private UiPreferencesService _service;
        private sealed class Context : IInGameMenuRuntimeContext
        {
            public bool Ready => true;
            public int SceneHandle {get;set;}
            public string ContextId => "windows-settings-offline";
            public string LeavePolicy => "host";
            public void RequestLeave() { }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install() { var root=new GameObject("UiPreferencesWindowsProbe");DontDestroyOnLoad(root);root.AddComponent<UiPreferencesWindowsProbe>(); }
        private void Check(bool value,string message) { if(!value)throw new InvalidOperationException(message);_checks++;Debug.Log("[PreferencesWindows] "+message); }
        private async Task Until(Func<bool> predicate,string message)
        { double deadline=Time.realtimeSinceStartupAsDouble+30;while(!predicate()){if(Time.realtimeSinceStartupAsDouble>deadline)throw new TimeoutException(message);await Task.Yield();}Check(true,message); }
        private async Task Frames(){for(int i=0;i<10;i++)await Task.Yield();}
        private void Change(string id,string value)
        { _runtime.SendMessage("OnApplicationFocus",true);var s=_runtime.SettingsSource.CurrentSnapshot;_runtime.SettingsSource.Request(new InGameSettingsRequest(InGameSettingsAction.Change,s.ContextId,s.Revision,id,option:value)); }
        private IEnumerator Capture(string name,TaskCompletionSource<bool> completion)
        {
            yield return new WaitForEndOfFrame();
            try { var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Path.Combine(_output,name+".png"),image.EncodeToPNG());Destroy(image);completion.SetResult(true); }
            catch(Exception error){completion.SetException(error);}
        }
        private Task Capture(string name) { var completion=new TaskCompletionSource<bool>();StartCoroutine(Capture(name,completion));return completion.Task; }
        private async void Start()
        {
            string phase=Environment.GetEnvironmentVariable("GETOUT_UI_PREFERENCES_PHASE")??"write";
            _output=Environment.GetEnvironmentVariable("GETOUT_UI_PREFERENCES_OUTPUT");
            try
            {
                if(string.IsNullOrEmpty(_output)||!Path.IsPathRooted(_output))throw new InvalidOperationException("검증 산출물 절대 경로가 필요합니다.");
                Directory.CreateDirectory(_output);Application.runInBackground=true;
                await Until(()=>UiPreferencesBootstrap.Service!=null&&UiLanguage.IsReady&&SceneManager.GetActiveScene().path.EndsWith("/Lobby.unity"),"실제 Bootstrap→Lobby 및 저장 복원");
                _service=UiPreferencesBootstrap.Service;
                await Until(()=>!_service.Restoring,"시작 화면 적용 완료");
                Check(_service.Error==null,"초기 설정 오류 없음");
                if(phase=="read")
                {
                    var saved=new UiPreferencesStore(Environment.GetEnvironmentVariable("GETOUT_UI_PREFERENCES_TEST_PATH")).Load();
                    Check(saved!=null&&_service.Current.SameDisplay(saved)&&_service.Current.language==saved.language&&_service.Current.quality==saved.quality,"새 프로세스에서 품질·언어·해상도·화면 모드 복원");
                    Check(UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale.Identifier.Code==saved.language,"재실행 실제 Locale 복원");
                }
                var scene=Resources.Load<TextAsset>("UI/InGameMenuScene");var load=SceneManager.LoadSceneAsync(scene.text.Trim());await Until(()=>load.isDone,"오프라인 Game Main");
                var root=new GameObject("WindowsSettingsOfflineContext");_runtime=root.AddComponent<InGameMenuRuntime>();_runtime.Initialize(new Context{SceneHandle=SceneManager.GetActiveScene().handle},_service);
                _runtime.SendMessage("OnApplicationFocus",true);await Until(()=>_runtime.IsReady,"메뉴 준비");_runtime.RouteBack();await Until(()=>_runtime.View.PanelAlpha==1,"메뉴 열기");_runtime.View.RequestSettings();await Until(()=>_runtime.SettingsView.IsOpen&&!_runtime.SettingsView.IsTransitioning,"설정 열기");
                if(phase=="write")
                {
                    Check(_service.SupportsDisplay,"실제 Windows 화면 변경 지원");
                    var before=_service.Current;
                    var size=_service.Resolutions.Where(r=>r.x>=1280&&r.y>=720&&r.x<=1920&&r.y<=1080&&(r.x!=before.width||r.y!=before.height)).OrderByDescending(r=>r.x*r.y).First();
                    Change("resolution",size.x+"x"+size.y);await Until(()=>_service.DisplayReady,"실제 해상도 변경 결과 확인");
                    await Frames();await Capture("windows-resolution-preview");_runtime.SendMessage("OnApplicationFocus",true);_runtime.SettingsView.ConfirmModal();
                    Check(_service.DisplayToken==null&&_service.Error==null,"실제 해상도 유지 및 저장");
                    Change("quality",_service.Qualities.First());Change("language","en");await Frames();
                    Check(UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale.Identifier.Code=="en","실제 영어 적용");
                    _runtime.SettingsView.SelectCategory("gameplay");await Until(()=>!_runtime.SettingsView.IsCategoryTransitioning,"언어 화면");await Capture("windows-language-saved");
                    _runtime.SettingsView.SelectCategory("graphics");await Until(()=>!_runtime.SettingsView.IsCategoryTransitioning,"그래픽 화면");
                    foreach(string mode in new[]{"FullScreenWindow","ExclusiveFullScreen"})
                    {
                        var confirmed=_service.Current;Change("mode",mode);await Until(()=>_service.DisplayReady||(_service.DisplayToken==null&&!_service.Restoring),"화면 모드 요청 처리 "+mode);
                        await Task.Delay(1500);
                        if(!_service.DisplayReady)
                        {
                            await Until(()=>_service.DisplayToken==null&&!_service.Restoring,"OS 거부 후 자동 복구 "+mode);
                            Check(_service.Error=="apply-error"&&_service.Current.SameDisplay(confirmed),"OS 거부를 성공 처리하지 않고 이전 창 복구 "+mode);
                            await Capture("windows-"+mode+"-rejected-restored");
                            File.WriteAllText(Path.Combine(_output,"windows-"+mode+"-result.txt"),"OS가 요청 화면을 거부했습니다. 성공 적용은 미검증이며 오류 및 자동 복구를 검증했습니다.");
                            continue;
                        }
                        Check(_service.Current.mode.ToString()==mode,"안정된 실제 화면 모드 "+mode);
                        await Capture("windows-"+mode);_runtime.SendMessage("OnApplicationFocus",true);_runtime.RouteBack();
                        await Until(()=>!_service.Restoring&&_service.DisplayToken==null,"Esc 화면 복구 "+mode);Check(_service.Current.SameDisplay(confirmed),"실제 이전 창 복원 "+mode);
                        File.WriteAllText(Path.Combine(_output,"windows-"+mode+"-result.txt"),"요청 화면의 안정된 실제 값과 Esc 복구를 검증했습니다.");
                    }
                }
                else
                {
                    _runtime.SettingsView.SelectCategory("gameplay");await Until(()=>!_runtime.SettingsView.IsCategoryTransitioning,"재실행 언어 화면");await Capture("windows-restarted-language");
                }
                File.WriteAllText(Path.Combine(_output,"windows-"+phase+"-checks.txt"),"PASS "+_checks+" checks. 실제 Windows 프로세스/Screen/Localization/파일. 메뉴 경기 문맥 및 앱 포커스는 주입. 네트워크/물리 입력은 미검증.");
                Debug.Log("[PreferencesWindows] PASS "+phase+" "+_checks);Application.Quit(0);
            }
            catch(Exception error)
            { Debug.LogException(error);if(_service!=null)_service.Revert(_service.DisplayToken);if(!string.IsNullOrEmpty(_output))File.WriteAllText(Path.Combine(_output,"windows-"+phase+"-error.txt"),error.ToString());Application.Quit(1); }
        }
    }
}
#endif
