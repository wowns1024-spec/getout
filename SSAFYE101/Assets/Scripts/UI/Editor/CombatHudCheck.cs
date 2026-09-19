using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GetOut.UI.Editor
{
    /// <summary>Editor 전용 고정 데이터와 실제 맵 배경을 사용하는 표시 QA. 네트워크 경기가 아니다.</summary>
    [InitializeOnLoad]
    public static class CombatHudCheck
    {
        private const string Key = "GetOut.UI345.Check.";
        private static int _checks;
        private sealed class Source : ICombatHudSource
        {
            public CombatHudSnapshot CurrentSnapshot { get; private set; }
            public event Action Changed;
            public int Subscribers => Changed?.GetInvocationList().Length ?? 0;
            public void Publish(CombatHudSnapshot snapshot)
            {
                CurrentSnapshot = snapshot;
                Changed?.Invoke();
            }
        }

        static CombatHudCheck()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (!SessionState.GetBool(Key + "Active", false)) return;
                if (state == PlayModeStateChange.EnteredPlayMode) RunChecks();
                if (state != PlayModeStateChange.EnteredEditMode) return;
                string previous = SessionState.GetString(Key + "PreviousStart", "");
                EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
                SessionState.SetBool(Key + "Active", false);
                EditorApplication.Exit(SessionState.GetBool(Key + "Passed", false) ? 0 : 1);
            };
        }

        public static void RunBatch()
        {
            if (!Application.isBatchMode || Application.isPlaying) throw new InvalidOperationException("전용 배치에서 실행하세요.");
            var taserImporter = (TextureImporter)AssetImporter.GetAtPath("Assets/UI/Resources/UI/Icons/weapon-taser-item-v1.png");
            if (taserImporter == null) throw new InvalidOperationException("기존 Figma 테이저 아이콘이 없습니다.");
            if (taserImporter.mipmapEnabled || taserImporter.textureCompression != TextureImporterCompression.Uncompressed || !taserImporter.alphaIsTransparency)
            {
                taserImporter.mipmapEnabled = false;
                taserImporter.alphaIsTransparency = true;
                taserImporter.textureCompression = TextureImporterCompression.Uncompressed;
                taserImporter.wrapMode = TextureWrapMode.Clamp;
                taserImporter.SaveAndReimport();
            }
            BootstrapSceneSetup.ValidateEntryScene();
            SessionState.SetString(Key + "PreviousStart", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath, OpenSceneMode.Single);
            SessionState.SetBool(Key + "Active", true);
            SessionState.SetBool(Key + "Passed", false);
            EditorApplication.EnterPlaymode();
        }

        private static CombatHudSnapshot State(string name)
        {
            var icon = LobbyUiResources.LoadWeaponIcon("TranquilizerGun");
            return name switch
            {
                "hidden" => default,
                "unknown" => new CombatHudSnapshot(true, null, null, CombatHudWeaponState.Unknown, null, null, null, null, CombatHudCrosshairState.Hidden),
                "none" => new CombatHudSnapshot(true, 75, 100, CombatHudWeaponState.None, null, null, null, null, CombatHudCrosshairState.Hidden),
                "zero" => new CombatHudSnapshot(true, 0, 100, CombatHudWeaponState.Equipped, icon, null, 0, 6, CombatHudCrosshairState.Blocked),
                "taser" => new CombatHudSnapshot(true, 75, 100, CombatHudWeaponState.Equipped, LobbyUiResources.LoadUiIcon("weapon-taser-item-v1"), null, 3, 3, CombatHudCrosshairState.Default, true),
                _ => new CombatHudSnapshot(true, 75, 100, CombatHudWeaponState.Equipped, icon, null, 6, 6,
                    name == "interactable" ? CombatHudCrosshairState.Interactable : name == "blocked" ? CombatHudCrosshairState.Blocked : CombatHudCrosshairState.Default)
            };
        }

        private static async void RunChecks()
        {
            _checks = 0;
            string error = null;
            Application.LogCallback log = (message, stack, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error ??= message;
            };
            Application.logMessageReceived += log;
            try
            {
                await Until(() => SceneManager.GetActiveScene().path == BootstrapSceneSetup.LobbyPath, "Bootstrap → Lobby");
                var load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath, LoadSceneMode.Single);
                await Until(() => load.isDone, "오프라인 Game Main 로드");
                Check(UnityEngine.Object.FindObjectsByType<CombatHudView>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 0, "제품 씬에 QA 데이터/자동 생성 없음");
                var camera = Camera.main;
                Check(camera != null && camera.gameObject.scene.path == BootstrapSceneSetup.GamePath, "실제 맵 카메라");
                foreach (string state in new[] { "default", "interactable", "blocked" })
                {
                    var texture = LobbyUiResources.LoadUiIcon("crosshair-" + state);
                    Check(texture != null && texture.width == 128 && texture.height == 128, "Figma 조준점 리소스 " + state);
                }
                Check(LobbyUiResources.LoadWeaponIcon("TranquilizerGun") != null, "기존 승인 무기 아이콘");
                var hud = new GameObject("OfflineCombatHudFixture").AddComponent<CombatHudView>();
                var source = new Source();
                hud.SetCopy(new CombatHudCopy("체력", "상태 확인 중", "장비 없음"));
                hud.Bind(source);
                Check(source.Subscribers == 1, "공급자 1회 구독");
                Check(!Part(hud, "CombatStatus").activeSelf && !Part(hud, "Crosshair").activeSelf, "초기 전체 숨김");
                source.Publish(State("unknown"));
                Check(Text(hud, "HealthNumber") == "— / —", "미수신 값과 0 구분");
                Check(Text(hud, "WeaponStatus") == "상태 확인 중", "무기 미수신 문구");
                source.Publish(State("zero"));
                Check(Text(hud, "HealthNumber") == "0 / 100" && !Part(hud, "HealthFill").activeSelf, "체력 0과 빈 막대");
                Check(Text(hud, "WeaponStatus") == "0 / 6", "탄약 0 보존");
                source.Publish(State("none"));
                Check(Text(hud, "WeaponStatus") == "장비 없음" && !Part(hud, "WeaponIcon").activeSelf, "무기 없음과 미수신 구분");
                source.Publish(new CombatHudSnapshot(true, float.NaN, 0, CombatHudWeaponState.Equipped, null, "Unknown tool", -1, null, CombatHudCrosshairState.Hidden));
                Check(Text(hud, "HealthNumber") == "— / —" && !Part(hud, "HealthFill").activeSelf, "유효하지 않은 체력/최대값");
                Check(Text(hud, "WeaponStatus") == "Unknown tool  — / —" && !Part(hud, "WeaponIcon").activeSelf, "원본 없는 무기를 임시 그림으로 대체하지 않음");
                source.Publish(new CombatHudSnapshot(true, 12.5f, null, CombatHudWeaponState.Equipped, LobbyUiResources.LoadWeaponIcon("TranquilizerGun"), null, 0, null, CombatHudCrosshairState.Hidden));
                Check(Text(hud, "HealthNumber") == "12.5 / —" && Text(hud, "WeaponStatus") == "0 / —", "부분 수신과 소수 체력 보존");
                hud.enabled = false;
                Check(source.Subscribers == 0 && !Part(hud, "CombatStatus").activeSelf, "비활성 시 구독 해제·숨김");
                source.Publish(State("normal"));
                hud.enabled = true;
                Check(source.Subscribers == 1 && Text(hud, "HealthNumber") == "75 / 100", "재활성 시 최신 상태");
                var old = source;
                source = new Source();
                source.Publish(State("zero"));
                hud.Bind(source);
                hud.Bind(source);
                old.Publish(State("normal"));
                Check(old.Subscribers == 0 && source.Subscribers == 1 && Text(hud, "HealthNumber") == "0 / 100", "재연결·중복 구독·늦은 이전 이벤트");
                hud.Bind(null);
                Check(source.Subscribers == 0 && !Part(hud, "CombatStatus").activeSelf, "연결 해제 시 잔상 없음");
                hud.Bind(source);
                Check(hud.GetComponentsInChildren<Graphic>(true).All(graphic => !graphic.raycastTarget) && hud.GetComponentsInChildren<GraphicRaycaster>(true).Length == 0, "입력 가로채기 없음");

                string directory = Path.GetFullPath("../docs/ui_ux/S345_review/captures");
                Directory.CreateDirectory(directory);
                var report = new StringBuilder("S345 오프라인 PlayMode: 실제 Game Main 맵 렌더 + 주입된 전투 HUD. 네트워크 경기/플레이어 시점/실데이터 검증 아님.\n");
                report.AppendLine($"Camera: {camera.name}, position={camera.transform.position}, rotation={camera.transform.eulerAngles}, FOV={camera.fieldOfView}");
                foreach (bool korean in new[] { true, false })
                {
                    // QA에만 문구를 둔다. 제품은 Localization 어댑터가 해석한 동일 키를 주입한다.
                    hud.SetCopy(korean ? new CombatHudCopy("체력", "상태 확인 중", "장비 없음") : new CombatHudCopy("Health", "Waiting for data", "No weapon"));
                    foreach (string state in new[] { "normal", "taser", "zero", "none", "unknown", "interactable", "blocked", "hidden" })
                    {
                        source.Publish(State(state));
                        foreach (int width in new[] { 1920, 1728, 1440 })
                        {
                            string name = $"{(korean ? "ko" : "en")}-{state}-{width}.png";
                            await Capture(hud, camera, width, 1080, Path.Combine(directory, name));
                            await Task.Yield();
                            report.AppendLine(name + " | " + Text(hud, "HealthNumber") + " | " + Text(hud, "WeaponStatus"));
                        }
                    }
                }
                // 기본 디자인의 예시 최대값을 넘어도 숫자를 잘라 표시하지 않는다.
                source.Publish(new CombatHudSnapshot(true, 1234, 2000, CombatHudWeaponState.Equipped, LobbyUiResources.LoadWeaponIcon("TranquilizerGun"), null, 123, 999, CombatHudCrosshairState.Default));
                await Capture(hud, camera, 1440, 1080, Path.Combine(directory, "en-large-values-1440.png"));
                UnityEngine.Object.Destroy(hud.gameObject);
                await Task.Yield();
                await Task.Yield();
                Check(source.Subscribers == 0, "파괴 시 구독 해제");
                Check(error == null, "오류·예외 없음: " + error);
                string result = $"[UI-345] PASS {_checks} checks, 49 captures. 오프라인 표시 검증; 실제 데이터와 멀티플레이 미검증.";
                report.AppendLine(result);
                File.WriteAllText(Path.Combine(directory, "checks.txt"), report.ToString());
                SessionState.SetBool(Key + "Passed", true);
                Debug.Log(result);
            }
            catch (Exception exception) { Debug.LogError("[UI-345] FAIL " + exception); }
            finally
            {
                Application.logMessageReceived -= log;
                EditorApplication.ExitPlaymode();
            }
        }

        private static GameObject Part(CombatHudView hud, string name) => hud.GetComponentsInChildren<Transform>(true).Single(child => child.name == name).gameObject;
        private static string Text(CombatHudView hud, string name) => Part(hud, name).GetComponent<TMP_Text>().text;

        private static async Task Capture(CombatHudView hud, Camera camera, int width, int height, string path)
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
                foreach (var label in hud.GetComponentsInChildren<TMP_Text>())
                {
                    label.ForceMeshUpdate();
                    Check(!label.isTextOverflowing && label.preferredWidth <= label.rectTransform.rect.width,
                        $"문구 영역 초과 없음 {Path.GetFileName(path)}/{label.name}");
                }
                // 제품의 Overlay 순서를 재현한다. 색보정 완료된 맵을 배경으로 놓고 제품 HUD를 마지막에 렌더한다.
                camera.Render();
                overlay.Render();
                RenderTexture.active = target;
                pixels = new Texture2D(width, height, TextureFormat.RGBA32, false);
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                pixels.Apply();
                if (Part(hud, "Crosshair").activeSelf)
                {
                    Color marker = pixels.GetPixel(width / 2, height / 2);
                    Check(marker.r > .7f && marker.g > .5f, "중앙 조준점 실제 픽셀 출력 " + Path.GetFileName(path));
                }
                if (Part(hud, "HealthFill").activeInHierarchy)
                {
                    Color marker = pixels.GetPixel(44, 111);
                    Check(marker.r > .75f && marker.g > .6f && marker.b < .6f, "체력 막대 실제 픽셀 출력 " + Path.GetFileName(path) + " " + marker);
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



        private static async Task Until(Func<bool> ready, string name)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 45;
            while (!ready())
            {
                if (Time.realtimeSinceStartupAsDouble > deadline) throw new TimeoutException(name);
                await Task.Yield();
            }
            Check(true, name);
        }
        private static void Check(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException(name);
            _checks++;
        }
    }
}
