using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using GetOut.Core;
using GetOut.Network;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;

namespace GetOut.UI.Editor
{
    /// <summary>S363 원본 게시판을 사용하는 UI 통합 검사. 게시값 주입이며 네트워크 경기 검증은 아니다.</summary>
    [InitializeOnLoad]
    public static class CombatHealthCheck
    {
        private const string Key = "GetOut.UI346.Health";
        private static int _checks, _captures;
        private static readonly string Output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../docs/ui_ux/S346_review/captures"));
        static CombatHealthCheck()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (!SessionState.GetBool(Key, false)) return;
                if (state == PlayModeStateChange.EnteredPlayMode) Run();
                if (state == PlayModeStateChange.EnteredEditMode)
                {
                    EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString(Key + "Previous", ""));
                    SessionState.SetBool(Key, false);
                    EditorApplication.Exit(SessionState.GetBool(Key + "Pass", false) ? 0 : 1);
                }
            };
        }

        public static void Prepare()
        {
            const string root = "Assets/UI/Resources/UI/";
            var shared = AssetDatabase.LoadAssetAtPath<SharedTableData>(root + "CombatShared.asset");
            if (shared == null)
            {
                shared = ScriptableObject.CreateInstance<SharedTableData>();
                shared.TableCollectionName = "CombatHud";
                AssetDatabase.CreateAsset(shared, root + "CombatShared.asset");
            }
            foreach (bool ko in new[] { true, false })
            {
                string path = root + (ko ? "CombatKo.asset" : "CombatEn.asset");
                var table = AssetDatabase.LoadAssetAtPath<StringTable>(path);
                if (table == null)
                {
                    table = ScriptableObject.CreateInstance<StringTable>();
                    table.SharedData = shared;
                    table.LocaleIdentifier = new LocaleIdentifier(ko ? "ko" : "en");
                    AssetDatabase.CreateAsset(table, path);
                }
                if (table.GetEntry("health") == null) table.AddEntry("health", ko ? "체력" : "Health");
                if (table.GetEntry("waiting") == null) table.AddEntry("waiting", ko ? "상태 확인 중" : "Waiting for status");
                if (table.GetEntry("no-weapon") == null) table.AddEntry("no-weapon", ko ? "장비 없음" : "No equipment");
                EditorUtility.SetDirty(table);
            }
            EditorUtility.SetDirty(shared);
            AssetDatabase.SaveAssets();
        }

        public static void RunBatch()
        {
            if (!Application.isBatchMode || Application.isPlaying) throw new InvalidOperationException("전용 배치 실행이 필요합니다.");
            Prepare();
            BootstrapSceneSetup.ValidateEntryScene();
            SessionState.SetString(Key + "Previous", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath, OpenSceneMode.Single);
            SessionState.SetBool(Key, true); SessionState.SetBool(Key + "Pass", false);
            EditorApplication.EnterPlaymode();
        }

        private static GameObject Part(CombatHudView view, string name) => view.GetComponentsInChildren<Transform>(true).Single(t => t.name == name).gameObject;
        private static string Text(CombatHudView view, string name) => Part(view, name).GetComponent<TMP_Text>().text;
        private static int Subscribers(string name) => ((Delegate)typeof(LocalPlayerHealth).GetField(name, BindingFlags.Static | BindingFlags.NonPublic).GetValue(null))?.GetInvocationList().Length ?? 0;
        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            _checks++; Debug.Log("[UI-346 CHECK] " + message);
        }
        private static async Task Until(Func<bool> condition, string name)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 50;
            while (!condition()) { if (Time.realtimeSinceStartupAsDouble > deadline) throw new TimeoutException(name); await Task.Yield(); }
        }
        private static async Task Frames() { for (int i = 0; i < 4; i++) await Task.Yield(); }
        private static async Task Capture(CombatHudView view, Camera camera, int width, int height, string name)
        {
            // S345와 동일한 맵+Overlay 합성 렌더. 실제 참가자 시점이라고 기록하지 않는다.
            var method = typeof(CombatHudCheck).GetMethod("Capture", BindingFlags.Static | BindingFlags.NonPublic);
            await (Task)method.Invoke(null, new object[] { view, camera, width, height, Path.Combine(Output, name + ".png") });
            _captures++;
        }

        private static async void Run()
        {
            _checks = _captures = 0;
            string error = null;
            Application.LogCallback log = (text, stack, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error ??= text; };
            Application.logMessageReceived += log;
            object first = new object(), replacement = new object(), foreign = new object();
            int sceneHandle = -1, foreignHandle = -346;
            try
            {
                Directory.CreateDirectory(Output);
                await Until(() => SceneManager.GetActiveScene().path == BootstrapSceneSetup.LobbyPath, "Bootstrap → Lobby");
                Check(true, "Bootstrap 실제 열기/Play → Lobby 도달");
                await Until(() => UiLanguage.IsReady, "Localization 준비");
                var load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath, LoadSceneMode.Single);
                await Until(() => load.isDone, "Game Main 로드"); await Frames();
                var scene = SceneManager.GetActiveScene(); sceneHandle = scene.handle;
                Check(!CombatHealthInstaller.IsLocalMatchReady(NetworkServices.Instance, scene), "네트워크 경기 미준비 차단");
                var installed = UnityEngine.Object.FindObjectsByType<CombatHealthInstaller>(FindObjectsSortMode.None);
                Check(installed.Length == 1, "Game Main 자동 설치 1개");
                Check(installed[0].GetComponentInChildren<CombatHealthRuntime>() == null, "실제 경기 없는 제품 HUD 생성 차단");
                // 오프라인 검사는 표시 허용 문맥만 주입한다. 제품 설치기의 권한 조건은 수정하지 않는다.
                var root = new GameObject("OfflineHealthContract");
                var runtime = root.AddComponent<CombatHealthRuntime>(); runtime.Initialize(sceneHandle); runtime.SetPresentationAllowed(true);
                Check(!runtime.CurrentSnapshot.Visible, "게시 전 숨김/0 체력과 구분");
                LocalPlayerHealth.Publish(sceneHandle, first, 42, 175);
                Check(Text(runtime.View, "HealthNumber") == "42 / 175", "실제 공급 최대값 사용/100 상수 없음");
                Check(!Part(runtime.View, "Crosshair").activeSelf && !Part(runtime.View, "WeaponIcon").activeSelf, "미연결 무기/조준 값 생성 없음");
                LocalPlayerHealth.Publish(foreignHandle, foreign, 1, 9); LocalPlayerHealth.Clear(foreignHandle, foreign);
                Check(Text(runtime.View, "HealthNumber") == "42 / 175", "다른 씬 Changed/Cleared 무시");
                int before = Subscribers("Changed");
                using (var late = new CombatHealthSource(sceneHandle))
                {
                    late.SetPresentationAllowed(true);
                    Check(late.CurrentSnapshot.Health == 42 && late.CurrentSnapshot.MaxHealth == 175, "구독 전 게시된 초기값 조회");
                }
                Check(Subscribers("Changed") == before, "소비자 Dispose 구독 해제");
                foreach (bool ko in new[] { true, false })
                {
                    UiLanguage.SetKorean(ko); await Frames();
                    Check(Text(runtime.View, "HealthLabel") == (ko ? "체력" : "Health"), "실제 Locale 변경/테이블 문구 " + ko);
                    foreach (var size in new[] { new Vector2Int(1920,1080), new Vector2Int(1728,1080), new Vector2Int(1440,1080) })
                    {
                        foreach (var item in new[] { ("initial", 100f), ("damaged", 40f), ("zero", 0f), ("recovered", 50f) })
                        {
                            LocalPlayerHealth.Publish(sceneHandle, first, item.Item2, 100);
                            Check(Text(runtime.View, "HealthNumber") == item.Item2.ToString("0") + " / 100", "게시값 표시 " + item.Item1);
                            Check(Part(runtime.View, "HealthFill").activeInHierarchy == (item.Item2 > 0), "체력 0 막대 숨김 " + item.Item1);
                            await Capture(runtime.View, Camera.main, size.x, size.y, (ko ? "ko-" : "en-") + item.Item1 + "-" + size.x);
                        }
                    }
                }
                LocalPlayerHealth.Publish(sceneHandle, first, 1, float.NaN);
                Check(Text(runtime.View, "HealthNumber") == "1 / —" && !Part(runtime.View, "HealthFill").activeInHierarchy, "잘못된 최대값 안전 표시");
                LocalPlayerHealth.Publish(sceneHandle, replacement, 80, 160);
                LocalPlayerHealth.Clear(sceneHandle, first);
                Check(Text(runtime.View, "HealthNumber") == "80 / 160", "이전 게시자 뒤늦은 Clear가 새 체력 유지");
                runtime.enabled = false;
                Check(Subscribers("Changed") == before - 1 && !Part(runtime.View, "CombatStatus").activeSelf, "비활성 구독 해제/숨김");
                LocalPlayerHealth.Publish(sceneHandle, replacement, 31, 160);
                runtime.enabled = true;
                Check(Text(runtime.View, "HealthNumber") == "31 / 160" && Subscribers("Changed") == before, "재활성 최신값과 구독 복원");
                runtime.SetPresentationAllowed(false);
                Check(!runtime.CurrentSnapshot.Visible && !runtime.CurrentSnapshot.Health.HasValue, "개인 HUD 표시 종료 시 스냅샷과 표시 숨김");
                LocalPlayerHealth.Publish(sceneHandle, replacement, 19, 160);
                runtime.SetPresentationAllowed(true);
                Check(Text(runtime.View, "HealthNumber") == "19 / 160", "다시 허용 시 최신값");
                LocalPlayerHealth.Clear(sceneHandle, replacement);
                Check(!runtime.CurrentSnapshot.Visible && !Part(runtime.View, "CombatStatus").activeSelf, "공급 종료 후 이전 체력 숨김");
                await Capture(runtime.View, Camera.main, 1920,1080,"en-cleared-1920");
                LocalPlayerHealth.Publish(sceneHandle, replacement, 60, 120);
                UnityEngine.Object.Destroy(root); await Frames();
                Check(Subscribers("Changed") == before - 1, "소비 객체 파괴 구독 해제");
                Check(LocalPlayerHealth.TryGet(sceneHandle, out var still, out _) && still == 60, "UI 파괴가 게시판 값을 지우지 않음");
                var unload = SceneManager.LoadSceneAsync(BootstrapSceneSetup.LobbyPath, LoadSceneMode.Single);
                await Until(() => unload.isDone, "오프라인 로비 재로드"); await Frames();
                Check(Subscribers("Changed") == 0 && Subscribers("Cleared") == 0, "게임 씬 언로드 후 UI 구독 0");
                LocalPlayerHealth.Clear(sceneHandle, replacement);
                Check(error == null, "실행 오류 없음");
                File.WriteAllText(Path.Combine(Output,"checks.txt"), $"PASS {_checks} checks / {_captures} captures\nS363 원본 게시판, Editor 게시값/표시 문맥 주입. 네트워크 참가자·Player 실제 피해/부활·경기 복귀 미검증.\n");
                Debug.Log($"[UI-346] PASS {_checks} checks / {_captures} captures");
                SessionState.SetBool(Key + "Pass", true);
            }
            catch (Exception exception) { Debug.LogError("[UI-346] FAIL " + exception); }
            finally
            {
                LocalPlayerHealth.Clear(sceneHandle, first); LocalPlayerHealth.Clear(sceneHandle, replacement); LocalPlayerHealth.Clear(foreignHandle, foreign);
                Application.logMessageReceived -= log;
                EditorApplication.ExitPlaymode();
            }
        }
    }
}
