using System;
using System.IO;
using System.Threading.Tasks;
using GetOut.Core;
using GetOut.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace GetOut.UI.Editor
{
    /// <summary>장치 입력은 사용자가 한다. 검사 피드만 공급하고 제품 상태·요청을 관찰한다.</summary>
    [InitializeOnLoad]
    public static class TrapWheelDeviceCheck
    {
        private const string Key = "GetOut.UI362.DeviceCheck";
        private static string DirectoryPath => Path.GetFullPath("../docs/ui_ux/S362_device_input_review");
        private static HomeownerTrapLoadoutRuntime _runtime;
        private static InGameMenuRuntime _menu;
        private static int _scene, _requests, _capture;
        private static string _signature;
        private static double _captureAt = double.MaxValue;
        private static double _stableSince;
        private sealed class Context : IInGameMenuRuntimeContext
        {
            public bool Ready => true;
            public int SceneHandle { get; set; }
            public string ContextId => "S362-device-input-offline";
            public string LeavePolicy => "host";
            public void RequestLeave() => EditorApplication.isPlaying = false;
        }
        static TrapWheelDeviceCheck()
        {
            // Fusion 코드 생성이 추가 컴파일을 예약할 수 있으므로 가져오기 직후 Play하지 않는다.
            _stableSince = EditorApplication.timeSinceStartup;
            EditorApplication.update += StartWhenStable;
            AssemblyReloadEvents.beforeAssemblyReload += () =>
            {
                if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying) return;
                SessionState.SetBool(Key + ".Interrupted", true);
                Record("INVALID: Play 도중 스크립트 재로딩. 이 실행을 검증 결과로 사용하지 않습니다.");
                StopObserving();
            };
            if (SessionState.GetBool(Key + ".Interrupted", false))
                EditorApplication.delayCall += () =>
                {
                    SessionState.SetBool(Key + ".Interrupted", false);
                    if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
                };
            EditorApplication.playModeStateChanged += state =>
            {
                if (!SessionState.GetBool(Key, false)) return;
                if (state == PlayModeStateChange.EnteredPlayMode) PreparePlay();
                if (state == PlayModeStateChange.ExitingPlayMode) StopObserving();
                if (state == PlayModeStateChange.EnteredEditMode)
                {
                    SessionState.SetBool(Key, false);
                    EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString(Key + ".Previous", ""));
                }
            };
        }
        [MenuItem("GetOut/UI/S362/Start Device Input Check")]
        public static void Start()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("EditMode에서 시작하세요.");
            Directory.CreateDirectory(DirectoryPath);
            SessionState.SetBool(Key + ".Queued", true);
            _stableSince = EditorApplication.timeSinceStartup;
            Debug.Log("[S362 Device] 컴파일/에셋 가져오기 안정화 후 검사 Play를 시작합니다.");
        }
        private static void StartWhenStable()
        {
            if (!SessionState.GetBool(Key + ".Queued", false)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                _stableSince = EditorApplication.timeSinceStartup;
                return;
            }
            if (EditorApplication.timeSinceStartup - _stableSince < 15) return;
            SessionState.SetBool(Key + ".Queued", false);
            SessionState.SetString(Key + ".Previous", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath, OpenSceneMode.Single);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            SessionState.SetBool(Key, true);
            EditorApplication.isPlaying = true;
        }
        private static async Task Wait(Func<bool> condition)
        {
            double end = EditorApplication.timeSinceStartup + 90;
            while (!condition())
            {
                if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup > end) throw new TimeoutException("장치 검사 준비 제한 시간");
                await Task.Yield();
            }
        }
        private static async void PreparePlay()
        {
            try
            {
                await Wait(() => SceneManager.GetActiveScene().path == BootstrapSceneSetup.LobbyPath && UiLanguage.IsReady);
                var load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath);
                await Wait(() => load.isDone);
                _scene = SceneManager.GetActiveScene().handle;
                var root = new GameObject("DeviceInputOfflineFixture");
                _runtime = root.AddComponent<HomeownerTrapLoadoutRuntime>();
                _runtime.Initialize(_scene); _runtime.SetPresentationAllowed(true);
                _menu = root.AddComponent<InGameMenuRuntime>(); _menu.Initialize(new Context { SceneHandle = _scene });
                // Host 상태를 흉내 내어 확정하지 않는다. 요청 후에도 최초 게시값을 유지한다.
                TrapLoadoutFeed.Publish(_scene, new TrapLoadout(true, new[]
                {
                    new TrapLoadoutEntry(TrapKind.Lego, 8), new TrapLoadoutEntry(TrapKind.Banana, 5), new TrapLoadoutEntry(TrapKind.Slime, 15)
                }, TrapKind.Lego, 28, 28));
                _requests = _capture = 0; _signature = null;
                string eventsPath = Path.Combine(DirectoryPath, "events.txt");
                if (File.Exists(eventsPath)) File.Copy(eventsPath, Path.Combine(DirectoryPath, "events-before-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".txt"));
                File.WriteAllText(eventsPath, "S362 실제 사용자 장치 입력 관찰. 오프라인 피드 주입, Host 승인/Player 이동·시점 잠금 검증 아님.\n");
                InteractionInputRequests.HoldTrapRequested += Requested;
                EditorApplication.update += Observe;
                Application.logMessageReceived += Error;
                foreach (var device in InputSystem.devices) Record("DEVICE " + device.displayName + " native=" + device.native + " layout=" + device.layout);
                var view = EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));
                view.Focus();
                Record("READY: G 중앙 release → G 조각 release → G+Esc 취소 → Esc 메뉴/G 차단/Esc 닫기. F8 캡처.");
            }
            catch (Exception ex) { Debug.LogException(ex); StopObserving(); }
        }
        private static void Requested(int scene, TrapKind kind)
        {
            if (scene != _scene) return;
            _requests++;
            Record("REQUEST " + _requests + " kind=" + kind + " (Host 수신/승인 아님)");
        }
        private static void Observe()
        {
            if (_runtime == null || !EditorApplication.isPlaying) return;
            var snapshot = _runtime.CurrentSnapshot;
            if (snapshot == null) return;
            var keyboard = Keyboard.current;
            string next = $"g={keyboard?.gKey.isPressed} esc={keyboard?.escapeKey.isPressed} wheel={_runtime.View.WheelVisible} candidate={snapshot.CandidateIndex} selected={snapshot.SelectedIndex} menu={_menu.View.IsOpen} focus={InputFocus.IsUiFocused(_scene)} app={Application.isFocused} cursor={Cursor.lockState}/{Cursor.visible} requests={_requests}";
            if (next != _signature)
            {
                _signature = next; Record(next);
                _captureAt = EditorApplication.timeSinceStartup + .3;
            }
            if (keyboard?.f8Key.wasPressedThisFrame == true) _captureAt = 0;
            if (EditorApplication.timeSinceStartup < _captureAt) return;
            _captureAt = double.MaxValue;
            ScreenCapture.CaptureScreenshot(Path.Combine(DirectoryPath, "device-" + (++_capture).ToString("D3") + ".png"));
            Record("CAPTURE device-" + _capture.ToString("D3") + ": " + _signature);
        }
        private static void Error(string message, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) Record("ERROR " + message);
        }
        private static void Record(string message) => File.AppendAllText(Path.Combine(DirectoryPath, "events.txt"), DateTime.UtcNow.ToString("O") + " frame=" + Time.frameCount + " " + message + "\n");
        private static void StopObserving()
        {
            EditorApplication.update -= Observe;
            InteractionInputRequests.HoldTrapRequested -= Requested;
            Application.logMessageReceived -= Error;
            if (_runtime != null) _runtime.enabled = false;
            if (_menu != null) _menu.enabled = false;
            // 이 검사기가 발행한 오프라인 씬 값만 정리한다. 제품 소비자는 Clear를 호출하지 않는다.
            if (_scene != 0) TrapLoadoutFeed.Clear(_scene);
        }
    }
}
