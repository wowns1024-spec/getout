using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GetOut.UI.Editor
{
    /// <summary>로비 단독 Local Preview의 화면 검사. 온라인 방·Network 아바타는 생성하지 않는다.</summary>
    [InitializeOnLoad]
    public static class LobbyEnvironmentPreviewCheck
    {
        private const string Key = "GetOut.UI136.Preview.";
        private static int _frames;
        private static bool _warmedUp;
        private static readonly string[] Images = { "S136_MainMenu_KO.png", "S136_PartyLobby_KO.png", "S136_PartyLobby_EN.png" };

        static LobbyEnvironmentPreviewCheck()
        {
            EditorApplication.update += Tick;
            Application.logMessageReceived += OnLog;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Key + "Stopping", false)) return;
                string previous = SessionState.GetString(Key + "PreviousStart", "");
                EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
                bool passed = SessionState.GetBool(Key + "Passed", false);
                SessionState.SetBool(Key + "Active", false);
                SessionState.SetBool(Key + "Stopping", false);
                EditorApplication.Exit(passed ? 0 : 1);
            };
        }

        // GPU가 필요하다. -batchmode -executeMethod ...RunBatch, -quit/-nographics 제외.
        public static void RunBatch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("전용 배치 진입점입니다.");
            LobbyEnvironmentIntegrator.ValidateLobbyEnvironment();
            SessionState.SetString(Key + "PreviousStart", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(LobbyEnvironmentIntegrator.LobbyPath);
            EditorSceneManager.OpenScene(LobbyEnvironmentIntegrator.LobbyPath, OpenSceneMode.Single);
            SessionState.SetBool(Key + "Active", true);
            SessionState.SetBool(Key + "Stopping", false);
            SessionState.SetBool(Key + "Passed", false);
            SessionState.SetBool(Key + "PendingPlay", true);
            SessionState.SetInt(Key + "Step", 0);
            SessionState.SetString(Key + "Error", "");
            SessionState.SetString(Key + "Deadline", DateTime.UtcNow.AddMinutes(3).Ticks.ToString());
            SessionState.SetString(Key + "Ready", DateTime.UtcNow.AddSeconds(3).Ticks.ToString());
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(Key + "Active", false)) return;
            if (SessionState.GetBool(Key + "Stopping", false)) return;
            try
            {
                if (DateTime.UtcNow.Ticks > long.Parse(SessionState.GetString(Key + "Deadline", "0")))
                    throw new TimeoutException("UI 로비 미리보기 제한 시간을 넘겼습니다.");
                if (SessionState.GetBool(Key + "PendingPlay", false))
                {
                    if (EditorApplication.isCompiling || EditorApplication.isUpdating || DateTime.UtcNow.Ticks < long.Parse(SessionState.GetString(Key + "Ready", "0"))) return;
                    SessionState.SetBool(Key + "PendingPlay", false);
                    EditorApplication.EnterPlaymode();
                    return;
                }
                if (!EditorApplication.isPlaying || ++_frames < 40) return;
                string error = SessionState.GetString(Key + "Error", "");
                if (error.Length > 0) throw new InvalidOperationException(error);
                LobbyUiController ui = UnityEngine.Object.FindObjectsByType<LobbyUiController>(FindObjectsSortMode.None).Single();
                if (!ui.LocalPreviewEnabled) throw new InvalidOperationException("온라인 바인더가 연결된 상태에서는 이 검사를 실행하지 않습니다.");
                if (ui.transform.Find("Canvas_Lobby/Background_SunsetHouse") != null)
                    throw new InvalidOperationException("2D 배경이 환경을 가리고 있습니다.");
                if (Camera.allCameras.Length != 1 || UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(x => x.isActiveAndEnabled) != 1)
                    throw new InvalidOperationException("미리보기 Camera/AudioListener가 중복되거나 없습니다.");
                LobbyUiTypographyValidator.ValidateVisible(ui.gameObject);
                int step = SessionState.GetInt(Key + "Step", 0);
                string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../../docs/ui_ux"));
                Directory.CreateDirectory(directory);
                if (step % 2 == 0)
                {
                    if (step == 0 && !_warmedUp)
                    {
                        CaptureCameraAndUi(ui, null);
                        _warmedUp = true;
                        _frames = 0;
                        return;
                    }
                    if (ShaderUtil.anythingCompiling) return;
                    CaptureCameraAndUi(ui, Path.Combine(directory, Images[step / 2]));
                    SessionState.SetInt(Key + "Step", step + 1);
                    _frames = 0;
                    return;
                }
                string path = Path.Combine(directory, Images[step / 2]);
                if (!File.Exists(path) || new FileInfo(path).Length == 0) return;
                Debug.Log($"[UI-136-PREVIEW] CAPTURE PASS: {Images[step / 2]}, renderTarget=1920x1080, gameView={Screen.width}x{Screen.height}, scene camera=1, listener=1, 2D backdrop=0");
                if (step == 5)
                {
                    Debug.Log("[UI-136-PREVIEW] PASS: 로비 단독 PlayMode 메인/파티 한영 표본. 실제 입력·아바타·Network 검증은 아님.");
                    Stop(true);
                    return;
                }
                string button = step == 1 ? "Button_CreateRoom" : "Button_Language";
                ui.GetComponentsInChildren<Button>(true).Single(x => x.name == button).onClick.Invoke();
                SessionState.SetInt(Key + "Step", step + 1);
                _frames = 0;
            }
            catch (Exception exception)
            {
                Debug.LogError("[UI-136-PREVIEW] FAIL: " + exception.Message);
                Stop(false);
            }
        }

        private static void OnLog(string message, string stack, LogType type)
        {
            if (!SessionState.GetBool(Key + "Active", false) || SessionState.GetBool(Key + "Stopping", false)) return;
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                SessionState.SetString(Key + "Error", message);
        }

        private static void CaptureCameraAndUi(LobbyUiController ui, string path)
        {
            // 배치 모드의 화면 캡처는 Game View 출력이 없으면 파일이 생성되지 않는다.
            // 캡처 중에만 Overlay Canvas를 같은 카메라로 렌더하고 즉시 원래 모드로 복구한다.
            Camera camera = Camera.allCameras.Single();
            Canvas canvas = ui.GetComponentsInChildren<Canvas>(true).Single();
            RenderMode mode = canvas.renderMode;
            Camera previousCamera = canvas.worldCamera;
            float distance = canvas.planeDistance;
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            RenderTexture target = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.ARGB32);
            Texture2D pixels = new Texture2D(1920, 1080, TextureFormat.RGBA32, false);
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = camera.nearClipPlane + 1f;
                camera.targetTexture = target;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                pixels.Apply();
                if (path != null) File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget;
                canvas.renderMode = mode;
                canvas.worldCamera = previousCamera;
                canvas.planeDistance = distance;
                RenderTexture.active = previousActive;
                UnityEngine.Object.DestroyImmediate(pixels);
                RenderTexture.ReleaseTemporary(target);
            }
        }

        private static void Stop(bool passed)
        {
            SessionState.SetBool(Key + "Passed", passed);
            SessionState.SetBool(Key + "Stopping", true);
            if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
            else
            {
                SessionState.SetBool(Key + "Active", false);
                EditorApplication.Exit(passed ? 0 : 1);
            }
        }
    }
}
