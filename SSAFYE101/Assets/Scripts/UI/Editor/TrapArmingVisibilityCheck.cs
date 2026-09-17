using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GetOut.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.UI.Editor
{
    /// <summary>실제 준비 View를 통제된 배경에서 렌더한다. 합성 피드 검사이며 네트워크·실제 경기 조명 검증이 아니다.</summary>
    [InitializeOnLoad]
    public static class TrapArmingVisibilityCheck
    {
        private const string Key = "GetOut.UI362.ArmingVisibility.";
        private static readonly StringBuilder Report = new();
        private static int _checks, _failures, _captures;
        private static string _directory;
        static TrapArmingVisibilityCheck()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (!SessionState.GetBool(Key + "Active", false)) return;
                if (state == PlayModeStateChange.EnteredPlayMode) Run();
                if (state != PlayModeStateChange.EnteredEditMode) return;
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString(Key + "Previous", ""));
                SessionState.SetBool(Key + "Active", false);
                EditorApplication.Exit(SessionState.GetBool(Key + "Pass", false) ? 0 : 1);
            };
        }
        public static void RunBatch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("전용 배치에서 실행하세요.");
            BootstrapSceneSetup.ValidateEntryScene();
            SessionState.SetString(Key + "Previous", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath, OpenSceneMode.Single);
            SessionState.SetBool(Key + "Active", true); SessionState.SetBool(Key + "Pass", false);
            EditorApplication.EnterPlaymode();
        }
        private static async Task Until(Func<bool> condition)
        {
            double deadline = EditorApplication.timeSinceStartup + 60;
            while (!condition()) { if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException(); await Task.Yield(); }
        }
        private static async Task Frames() { for (int i = 0; i < 8; i++) await Task.Yield(); }
        private static void Check(bool pass, string label)
        { _checks++; if (!pass) _failures++; Report.AppendLine((pass ? "PASS | " : "FAIL | ") + label); }
        private static void Layers(GameObject root)
        { foreach (var item in root.GetComponentsInChildren<Transform>(true)) item.gameObject.layer = 30; }
        private static void Publish(int scene, Vector3 position, PlacedTrapState state = PlacedTrapState.Arming, float remaining = .6f)
        { PlacedTrapsFeed.Set(scene, new PlacedTrapView(362, TrapKind.Lego, position, Quaternion.identity, state, remaining, 1, true)); }
        private static Color32[] Capture(Camera camera, int width, int height, string name)
        {
            var previous = camera.targetTexture; var active = RenderTexture.active; float aspect = camera.aspect;
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                camera.targetTexture = target; camera.aspect = (float)width / height;
                Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0); texture.Apply();
                File.WriteAllBytes(Path.Combine(_directory, name + ".png"), texture.EncodeToPNG()); _captures++;
                return texture.GetPixels32();
            }
            finally
            {
                camera.targetTexture = previous; camera.aspect = aspect; RenderTexture.active = active;
                UnityEngine.Object.DestroyImmediate(texture); RenderTexture.ReleaseTemporary(target);
            }
        }
        private static int Different(Color32[] a, Color32[] b)
        {
            int count = 0;
            for (int i = 0; i < a.Length; i++)
                if (Math.Abs(a[i].r - b[i].r) + Math.Abs(a[i].g - b[i].g) + Math.Abs(a[i].b - b[i].b) > 12) count++;
            return count;
        }
        private static async void Run()
        {
            _directory = Environment.GetEnvironmentVariable("GETOUT_UI_ARMING_REVIEW");
            if (string.IsNullOrEmpty(_directory)) throw new InvalidOperationException("검사 출력 폴더 필요");
            Directory.CreateDirectory(_directory); Report.Clear(); _checks = _failures = _captures = 0;
            GameObject root = null; Material material = null; int scene = 0; string error = null;
            Application.LogCallback log = (message, stack, type) => { if (type is LogType.Error or LogType.Exception or LogType.Assert) error ??= message; };
            Application.logMessageReceived += log;
            try
            {
                await Until(() => SceneManager.GetActiveScene().path == BootstrapSceneSetup.LobbyPath && UiLanguage.IsReady);
                var load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath); await Until(() => load.isDone);
                scene = SceneManager.GetActiveScene().handle;
                root = new GameObject("OfflineArmingVisibilityFixture");
                Vector3 origin = new(5000, 5000, 5000);
                var cameraObject = new GameObject("FixtureCamera", typeof(Camera)); cameraObject.transform.SetParent(root.transform);
                var camera = cameraObject.GetComponent<Camera>(); camera.enabled = false; camera.cullingMask = 1 << 30;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.allowHDR = false; camera.allowMSAA = false;
                camera.nearClipPlane = .1f; camera.farClipPlane = 20; camera.fieldOfView = 60;
                camera.transform.position = origin + new Vector3(0, 1.6f, -3);
                camera.transform.LookAt(origin + Vector3.up * .35f);
                var view = root.AddComponent<TrapArmingView>(); view.ReviewCamera = camera; view.SetPresentationAllowed(true);
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.name = "RuntimeOnlyBackdrop";
                floor.transform.SetParent(root.transform); floor.transform.position = origin + new Vector3(0, -.05f, 2);
                floor.transform.localScale = new Vector3(12, .1f, 12); floor.GetComponent<Renderer>().sharedMaterial = material;
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.name = "RuntimeOnlyOccluder";
                wall.transform.SetParent(root.transform); wall.transform.position = Vector3.Lerp(camera.transform.position, origin + Vector3.up * .2f, .5f);
                wall.transform.rotation = camera.transform.rotation; wall.transform.localScale = new Vector3(4, 4, .25f);
                wall.GetComponent<Renderer>().sharedMaterial = material; wall.SetActive(false);
                foreach (bool korean in new[] { true, false })
                {
                    UiLanguage.SetKorean(korean); Publish(scene, origin); await Frames(); Layers(root);
                    string language = korean ? "ko" : "en";
                    foreach (bool bright in new[] { false, true })
                    {
                        Color color = bright ? new Color(.85f, .85f, .85f) : new Color(.025f, .025f, .025f);
                        material.SetColor("_BaseColor", color); camera.backgroundColor = color;
                        foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(1920, 1080) })
                        {
                            string key = language + (bright ? "-bright-" : "-dark-") + size.x;
                            view.enabled = false; await Frames(); var baseline = Capture(camera, size.x, size.y, key + "-baseline");
                            view.enabled = true; await Frames(); Layers(root);
                            var rendered = Capture(camera, size.x, size.y, key);
                            int pixels = Different(baseline, rendered);
                            Check(pixels > 100, key + " 실제 준비 UI 픽셀=" + pixels);
                            if (bright)
                            {
                                int dark = rendered.Count(p => (p.r + p.g + p.b) / 3 < 120);
                                Check(dark > 20, key + " 밝은 배경 위 어두운 글자 테두리 픽셀=" + dark);
                            }
                        }
                    }
                    material.SetColor("_BaseColor", new Color(.35f, .35f, .35f)); wall.SetActive(true);
                    view.enabled = false; await Frames(); var coveredBaseline = Capture(camera, 1280, 720, language + "-wall-baseline");
                    view.enabled = true; await Frames(); Layers(root);
                    int leaked = Different(coveredBaseline, Capture(camera, 1280, 720, language + "-wall"));
                    Check(leaked == 0, language + " 벽 뒤 준비 UI 누출 픽셀=" + leaked);
                    wall.SetActive(false);
                }
                UiLanguage.SetKorean(true); material.SetColor("_BaseColor", new Color(.12f, .12f, .12f));
                camera.backgroundColor = new Color(.12f, .12f, .12f); Publish(scene, origin); await Frames(); Layers(root);
                double start = EditorApplication.timeSinceStartup;
                var timing = new StringBuilder("frame,elapsed,remaining\n");
                for (int frame = 0; frame < 16; frame++)
                {
                    await Until(() => EditorApplication.timeSinceStartup >= start + frame * .08);
                    Capture(camera, 1280, 720, "pulse-" + frame.ToString("00"));
                    timing.AppendLine(frame + "," + (EditorApplication.timeSinceStartup - start).ToString("F4", System.Globalization.CultureInfo.InvariantCulture) + ",0.6");
                }
                File.WriteAllText(Path.Combine(_directory, "pulse-timing.csv"), timing.ToString());
                Check(PlacedTrapsFeed.Get(scene)[0].ArmingRemainingSeconds == .6f, "연속 장식 캡처가 공급 시간을 바꾸지 않음");
                view.enabled = false; await Frames(); var empty = Capture(camera, 1280, 720, "empty-baseline");
                view.enabled = true;
                foreach (var state in new[] { PlacedTrapState.Armed, PlacedTrapState.Revealed })
                {
                    Publish(scene, origin, state, 0); await Frames();
                    Check(view.VisibleCount == 0 && Different(empty, Capture(camera, 1280, 720, state.ToString().ToLowerInvariant())) == 0,
                        state + " 공급 후 준비 UI 픽셀 제거");
                }
                Publish(scene, camera.transform.position - camera.transform.forward * 3); await Frames();
                Check(view.VisibleCount == 0, "카메라 뒤 함정의 화면 가장자리 표시 없음");
                PlacedTrapsFeed.ClearScene(scene); await Frames(); Check(view.VisibleCount == 0, "공개 목록 제거 후 표시 없음");
                Check(error == null, "실행 오류 0: " + error);
                Report.AppendLine($"{_checks} checks, {_failures} failures, {_captures} captures. 통제된 합성 피드/배경, 네트워크 및 실제 경기 조명 검증 아님.");
                File.WriteAllText(Path.Combine(_directory, "checks.txt"), Report.ToString());
                SessionState.SetBool(Key + "Pass", _failures == 0);
            }
            catch (Exception exception) { Debug.LogError(exception); File.WriteAllText(Path.Combine(_directory, "failure.txt"), Report + "\n" + exception); }
            finally
            {
                PlacedTrapsFeed.ClearScene(scene); if (root != null) UnityEngine.Object.DestroyImmediate(root);
                if (material != null) UnityEngine.Object.DestroyImmediate(material);
                Application.logMessageReceived -= log; EditorApplication.ExitPlaymode();
            }
        }
    }
}
