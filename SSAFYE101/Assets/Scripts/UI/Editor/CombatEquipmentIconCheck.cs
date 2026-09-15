using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using GetOut.Interaction;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GetOut.UI.Editor
{
    /// <summary>실제 맵과 제품 표시기를 사용하는 장비 에셋 QA. 장비 값은 주입하며 네트워크 검증이 아니다.</summary>
    [InitializeOnLoad]
    public static class CombatEquipmentIconCheck
    {
        private const string Key = "GetOut.UI346.Icons.";
        private static int _checks;
        private sealed class Health : ICombatHudSource
        {
            public CombatHudSnapshot CurrentSnapshot => new CombatHudSnapshot(true, 70, 100, CombatHudWeaponState.Hidden, null, null, null, null, CombatHudCrosshairState.Hidden);
            public event Action Changed { add { } remove { } }
        }

        static CombatEquipmentIconCheck()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (!SessionState.GetBool(Key + "Active", false)) return;
                if (state == PlayModeStateChange.EnteredPlayMode) Run();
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
            foreach (string name in new[] { "weapon-baseball-bat-item-v1", "weapon-frying-pan-item-v1" })
            {
                string path = "Assets/UI/Resources/UI/Icons/" + name + ".png";
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Default;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.SaveAndReimport();
            }
            BootstrapSceneSetup.ValidateEntryScene();
            SessionState.SetString(Key + "PreviousStart", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath, OpenSceneMode.Single);
            SessionState.SetBool(Key + "Active", true);
            SessionState.SetBool(Key + "Passed", false);
            EditorApplication.EnterPlaymode();
        }

        private static async void Run()
        {
            CombatEquipmentSource source = null;
            CombatHudView view = null;
            int scene = -9348;
            string error = null;
            Application.LogCallback log = (message, stack, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error ??= message;
            };
            Application.logMessageReceived += log;
            try
            {
                await Until(() => SceneManager.GetActiveScene().path == BootstrapSceneSetup.LobbyPath);
                var load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath, LoadSceneMode.Single);
                await Until(() => load.isDone);
                Check(Camera.main != null && Camera.main.gameObject.scene.path == BootstrapSceneSetup.GamePath, "실제 맵 카메라");
                Check(UnityEngine.Object.FindObjectsByType<CombatHudView>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 0, "오프라인 씬에 제품 HUD 자동 생성 없음");
                source = new CombatEquipmentSource(scene, new Health());
                view = new GameObject("OfflineEquipmentIconFixture").AddComponent<CombatHudView>();
                view.Bind(source);
                var icon = view.GetComponentsInChildren<RawImage>(true).Single(x => x.name == "WeaponIcon");
                var label = view.GetComponentsInChildren<TMP_Text>(true).Single(x => x.name == "WeaponStatus");
                var capture = typeof(CombatHudCheck).GetMethod("Capture", BindingFlags.NonPublic | BindingFlags.Static);
                string directory = Environment.GetEnvironmentVariable("GETOUT_ICON_QA_OUTPUT");
                if (string.IsNullOrEmpty(directory)) directory = Path.GetFullPath("../docs/ui_ux/S346_equipment_icons_review/captures");
                Directory.CreateDirectory(directory);
                var report = new StringBuilder("Bootstrap Play → 오프라인 Game Main. 실제 맵 렌더 + 제품 공급 소비/표시기 + Editor 장비 값 주입. 실제 장착/네트워크 검증 아님.\n");
                foreach (bool korean in new[] { true, false })
                {
                    var copy = Resources.Load<StringTable>("UI/Combat" + (korean ? "Ko" : "En"));
                    source.SetCopy(copy);
                    view.SetCopy(korean ? new CombatHudCopy("체력", "상태 확인 중", "장비 없음") : new CombatHudCopy("Health", "Waiting for data", "No weapon"));
                    foreach (EquipmentKind kind in Enum.GetValues(typeof(EquipmentKind)))
                    {
                        bool ammo = kind == EquipmentKind.TranquilizerGun || kind == EquipmentKind.TaserGun;
                        var held = new EquipmentSlotView(true, kind, 100 + (int)kind, ammo, ammo, ammo ? 2 : 0, ammo ? 6 : 0);
                        WeaponLoadoutFeed.Publish(scene, new WeaponLoadout(true, HandSlot.FreeSlot, default, held));
                        source.Refresh();
                        Check(source.CurrentSnapshot.WeaponIcon != null && icon.gameObject.activeInHierarchy, "아이콘 표시 " + kind);
                        Check(ammo ? label.text == "2 / 6" : label.text == copy.GetEntry("weapon-" + kind).LocalizedValue && !source.CurrentSnapshot.Ammo.HasValue, "탄약 또는 정식 현지화 이름 " + kind);
                        Check(!source.CurrentSnapshot.MonochromeWeaponIcon || kind == EquipmentKind.TaserGun, "원본 내부 색 보존 " + kind);
                        Check(Mathf.Abs(icon.rectTransform.rect.width / icon.rectTransform.rect.height - (float)icon.texture.width / icon.texture.height) < .001f, "아이콘 종횡비 보존 " + kind);
                        Check(!icon.raycastTarget && !label.raycastTarget, "입력 가로채기 없음 " + kind);
                        foreach (int width in new[] { 1920, 1728, 1440 })
                        {
                            string name = $"{(korean ? "ko" : "en")}-{kind}-{width}.png";
                            await (Task)capture.Invoke(null, new object[] { view, Camera.main, width, 1080, Path.Combine(directory, name) });
                            report.AppendLine(name + " | " + icon.texture.name + " | " + label.text);
                        }
                    }
                }
                WeaponLoadoutFeed.Clear(scene); source.Refresh();
                Check(!icon.gameObject.activeSelf && !label.gameObject.activeSelf, "Clear 후 이전 장비 잔상 제거");
                Check(error == null, "오류·예외 없음 " + error);
                int renderChecks = (int)typeof(CombatHudCheck).GetField("_checks", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
                string result = $"PASS {_checks} equipment checks + {renderChecks} render checks; 48 captures. Offline injected values, not network equipment validation.";
                report.AppendLine(result);
                File.WriteAllText(Path.Combine(directory, "checks.txt"), report.ToString());
                Debug.Log(result);
                SessionState.SetBool(Key + "Passed", true);
            }
            catch (Exception exception) { Debug.LogError("[EquipmentIconCheck] FAIL " + exception); }
            finally
            {
                source?.Dispose();
                if (view != null) UnityEngine.Object.Destroy(view.gameObject);
                WeaponLoadoutFeed.Clear(scene);
                Application.logMessageReceived -= log;
                EditorApplication.ExitPlaymode();
            }
        }
        private static void Check(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException(name);
            _checks++;
        }
        private static async Task Until(Func<bool> ready)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 45;
            while (!ready())
            {
                if (Time.realtimeSinceStartupAsDouble > deadline) throw new TimeoutException("Bootstrap/맵 로드");
                await Task.Yield();
            }
        }
    }
}
