using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using GetOut.Interaction;
using GetOut.Network;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;

namespace GetOut.UI.Editor
{
    /// <summary>공개 Feed 주입을 사용하는 오프라인 연결 검사. 실제 Host/Client 검증과 구분한다.</summary>
    [InitializeOnLoad]
    public static class ThiefEquipmentBindingCheck
    {
        private const string Key = "GetOut.UI368.Check.";
        private static readonly string Output = Path.GetFullPath("../docs/ui_ux/S368_review");
        private static readonly StringBuilder Report = new();
        private static int _checks, _captures;
        static ThiefEquipmentBindingCheck()
        {
            EditorApplication.playModeStateChanged += state => {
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
            if (!Application.isBatchMode || Application.isPlaying) throw new InvalidOperationException("전용 Editor 배치에서 실행하세요.");
            ThiefEquipmentLocalizationSetup.Prepare();
            BootstrapSceneSetup.ValidateEntryScene();
            SessionState.SetString(Key + "Previous", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapSceneSetup.BootstrapPath);
            EditorSceneManager.OpenScene(BootstrapSceneSetup.BootstrapPath, OpenSceneMode.Single);
            SessionState.SetBool(Key + "Active", true); SessionState.SetBool(Key + "Pass", false);
            EditorApplication.delayCall += EditorApplication.EnterPlaymode;
        }
        private static void Check(bool value, string name)
        {
            if (!value) throw new InvalidOperationException(name);
            _checks++; Report.AppendLine("PASS " + name);
        }
        private static async Task Until(Func<bool> ready, string name)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 60;
            while (!ready()) { if (Time.realtimeSinceStartupAsDouble > deadline) throw new TimeoutException(name); await Task.Yield(); }
            Check(true, name);
        }
        private static EquipmentSlotView Slot(EquipmentKind kind, int id = 17, int ammo = 2, int maximum = 6) =>
            new(true, kind, id, false, kind == EquipmentKind.TranquilizerGun || kind == EquipmentKind.TaserGun, ammo, maximum);
        private static WeaponLoadout Load(EquipmentSlotView free, HandSlot held = HandSlot.FreeSlot) =>
            new(true, held, new EquipmentSlotView(true, EquipmentKind.TranquilizerGun, 1, true, true, 6, 6), free);
        private static int Subscribers() => ((Delegate)typeof(UiLanguage).GetField("Changed", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null))?.GetInvocationList().Length ?? 0;

        private static void SourceChecks(int handle)
        {
            var ko = Resources.Load<StringTable>("UI/ThiefEquipmentKo");
            var en = Resources.Load<StringTable>("UI/ThiefEquipmentEn");
            // 돈보따리 상태 다섯이 더해져 열 키가 됐다(S15P21E101-504).
            // 숫자를 세는 이유는 한영 표가 서로 어긋난 채로 지나가지 않게 하는 것이다.
            Check(ko != null && en != null && ko.Count == 10 && en.Count == 10, "한영 10키 테이블");
            foreach (var entry in ko.Values) Check(!string.IsNullOrWhiteSpace(en.GetEntry(entry.KeyId)?.LocalizedValue), "영어 대응 " + entry.KeyId);
            object publisher = new(), replacement = new();
            using var source = new ThiefEquipmentSource(handle);
            source.SetCopy(ko, Resources.Load<StringTable>("UI/CombatKo"));
            source.SetPresentationAllowed(true);
            Check(!source.CurrentSnapshot.Visible, "발행 전 숨김");
            WeaponLoadoutFeed.Publish(handle + 100000, Load(Slot(EquipmentKind.Scissors)), publisher);
            source.Refresh(); Check(!source.CurrentSnapshot.Visible, "다른 씬 값 무시");
            WeaponLoadoutFeed.Clear(handle + 100000, publisher);
            WeaponLoadoutFeed.Publish(handle, Load(default), publisher); source.Refresh();
            Check(source.CurrentSnapshot.Visible && !source.CurrentSnapshot.Equipment.Occupied, "확정 빈 칸 표시");
            Check(source.CurrentSnapshot.CarryingMoneyBag == null && source.CurrentSnapshot.Teammates.Count == 0 &&
                !source.CurrentSnapshot.ShowCarryRestrictions, "돈보따리·동료·제한 추정 없음");
            int changed = 0; source.Changed += () => changed++;
            WeaponLoadoutFeed.Publish(handle, Load(Slot(EquipmentKind.Scissors)), publisher); source.Refresh();
            Check(source.CurrentSnapshot.Equipment.Icon != null && source.CurrentSnapshot.Equipment.ItemId == "17", "아이콘·실물 ID 연결");
            int before = changed;
            for (int i = 0; i < 20; i++) source.Refresh();
            Check(changed == before, "같은 값 반복 게시에 재렌더 알림 없음");
            WeaponLoadoutFeed.Publish(handle, Load(Slot(EquipmentKind.Scissors), HandSlot.BasicWeapon), publisher); source.Refresh();
            Check(changed == before && source.CurrentSnapshot.Equipment.Occupied, "손 전환해도 일반 보유 칸 유지");
            WeaponLoadoutFeed.Publish(handle, Load(Slot(EquipmentKind.Scissors, 18)), publisher); source.Refresh();
            Check(changed == before + 1 && source.CurrentSnapshot.Equipment.ItemId == "18", "같은 종류 다른 인스턴스 갱신");
            WeaponLoadoutFeed.Publish(handle, Load(Slot(EquipmentKind.TaserGun, ammo: 0, maximum: 3)), replacement); source.Refresh();
            Check(source.CurrentSnapshot.Equipment.Occupied && source.CurrentSnapshot.Equipment.AvailabilityLabel.StartsWith("0 / 3") &&
                !source.CurrentSnapshot.Equipment.Unavailable, "0발 보유 유지·사용 권한 선판정 없음");
            WeaponLoadoutFeed.Clear(handle, publisher); source.Refresh();
            Check(source.CurrentSnapshot.Visible, "이전 게시자 늦은 정리로 새 값 소실 없음");
            WeaponLoadoutFeed.Publish(handle, Load(Slot(EquipmentKind.Crowbar, ammo: int.MaxValue)), replacement); source.Refresh();
            Check(!source.CurrentSnapshot.Equipment.AvailabilityLabel.Contains("2147483647"), "탄약 없는 도구에 숫자 표시 없음");
            WeaponLoadoutFeed.Publish(handle, Load(Slot((EquipmentKind)999)), replacement); source.Refresh();
            Check(!source.CurrentSnapshot.Visible, "알 수 없는 종류의 임시 아이콘 생성 없음");
            WeaponLoadoutFeed.Clear(handle, replacement); source.Refresh();
            Check(!source.CurrentSnapshot.Visible, "공급자 해제 숨김");
            source.Dispose(); WeaponLoadoutFeed.Publish(handle, Load(Slot(EquipmentKind.Lockpick)), replacement); source.Refresh();
            Check(!source.CurrentSnapshot.Visible && WeaponLoadoutFeed.Get(handle).IsShown, "소비자 해제 후 재표시·공급자 데이터 삭제 없음");
            WeaponLoadoutFeed.Clear(handle, replacement);

            foreach (var phase in new[] { MatchPhase.Preparation, MatchPhase.Intrusion, MatchPhase.Escape })
                Check(ThiefEquipmentContext.CanPresent(phase, FinalRole.Thief, 1, true, false), "정상 도둑 국면 " + phase);
            Check(!ThiefEquipmentContext.CanPresent(MatchPhase.Ended, FinalRole.Thief, 1, true, false), "경기 종료 숨김");
            Check(!ThiefEquipmentContext.CanPresent(MatchPhase.Intrusion, FinalRole.Homeowner, 1, true, false), "집주인 숨김");
            Check(!ThiefEquipmentContext.CanPresent(MatchPhase.Intrusion, FinalRole.Unassigned, 1, true, false), "미확정 역할 숨김");
            Check(!ThiefEquipmentContext.CanPresent(MatchPhase.Intrusion, FinalRole.Thief, 2, true, false), "중복 본인 명부 숨김");
            Check(!ThiefEquipmentContext.CanPresent(MatchPhase.Intrusion, FinalRole.Thief, 1, false, false), "카메라 상실 숨김");
            Check(!ThiefEquipmentContext.CanPresent(MatchPhase.Intrusion, FinalRole.Thief, 1, true, true), "UI 입력 점유 숨김");
        }

        private static async void Run()
        {
            _checks = _captures = 0; Report.Clear();
            Report.AppendLine("S368 실제 Bootstrap Play→Lobby→오프라인 Game Main. Feed 주입 검사이며 실제 네트워크·Player 시점·전체 HUD 합성 검증 아님.");
            string error = null;
            Application.LogCallback log = (message, stack, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error ??= message; };
            Application.logMessageReceived += log;
            object publisher = new(); int handle = 0; bool published = false;
            try
            {
                Directory.CreateDirectory(Output);
                await Until(() => SceneManager.GetActiveScene().path == BootstrapSceneSetup.LobbyPath, "Bootstrap Play→Lobby");
                Check(UnityEngine.Object.FindObjectsByType<ThiefEquipmentRuntime>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 0, "로비에는 설치하지 않음");
                var load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.GamePath, LoadSceneMode.Single);
                await Until(() => load.isDone, "Game Main 오프라인 로드");
                await Until(() => UiLanguage.IsReady, "Localization 준비");
                handle = SceneManager.GetActiveScene().handle;
                var products = UnityEngine.Object.FindObjectsByType<ThiefEquipmentRuntime>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                Check(products.Length == 1 && !products[0].CurrentSnapshot.Visible, "제품 자동 설치 1개·미준비 숨김");
                products[0].enabled = false;
                SourceChecks(handle);
                int baseline = Subscribers(); bool allowed = true;
                var runtime = new GameObject("OfflineThiefEquipmentFixture").AddComponent<ThiefEquipmentRuntime>();
                runtime.Initialize(() => allowed);
                Check(Subscribers() == baseline + 1, "언어 이벤트 단일 구독");
                WeaponLoadoutFeed.Publish(handle, Load(Slot(EquipmentKind.Scissors)), publisher); published = true;
                runtime.Refresh(); await Task.Yield(); await Task.Yield();
                Check(runtime.CurrentSnapshot.Visible, "실제 Runtime의 Feed 소비");
                runtime.enabled = false;
                Check(Subscribers() == baseline && runtime.View.AccessibleText == "", "OnDisable 구독 해제·즉시 숨김");
                WeaponLoadoutFeed.Publish(handle, Load(Slot(EquipmentKind.Crowbar)), publisher);
                runtime.enabled = true; runtime.Refresh(); await Task.Yield(); await Task.Yield();
                Check(Subscribers() == baseline + 1 && runtime.View.AccessibleText.Contains("빠루"), "재활성 최신 값 재연결");
                allowed = false; runtime.Refresh();
                Check(!runtime.CurrentSnapshot.Visible && runtime.View.AccessibleText == "", "컨텍스트 상실 즉시 숨김");
                allowed = true; runtime.Refresh();
                UnityEngine.Object.Destroy(runtime.View.gameObject); await Task.Yield(); await Task.Yield(); runtime.Refresh();
                Check(runtime.View != null && runtime.CurrentSnapshot.Visible, "View 수명 복원");
                var capture = typeof(ThiefHudCheck).GetMethod("Capture", BindingFlags.NonPublic | BindingFlags.Static);
                var camera = Camera.main; Check(camera != null, "맵 카메라 존재");
                foreach (bool ko in new[] { true, false })
                foreach (int kind in new[] { -1, 0, 1, 2, 3, 4, 5, 6 })
                {
                    UiLanguage.SetKorean(ko);
                    WeaponLoadoutFeed.Publish(handle, Load(kind < 0 ? default : Slot((EquipmentKind)kind, ammo: kind == 1 ? 0 : 2)), publisher);
                    runtime.Refresh(); await Task.Yield(); await Task.Yield();
                    Check(runtime.CurrentSnapshot.Visible && (kind < 0 || runtime.CurrentSnapshot.Equipment.Icon != null), "표시 " + ko + "/" + kind);
                    string file = $"{(ko ? "ko" : "en")}-{(kind < 0 ? "empty" : ((EquipmentKind)kind).ToString())}-1920.png";
                    await (Task)capture.Invoke(null, new object[] { runtime.View, camera, 1920, 1080, Path.Combine(Output, file), runtime.CurrentSnapshot });
                    _captures++; Report.AppendLine("CAPTURE " + file);
                    if (kind == 1)
                    {
                        file = file.Replace("1920", "1440");
                        await (Task)capture.Invoke(null, new object[] { runtime.View, camera, 1440, 1080, Path.Combine(Output, file), runtime.CurrentSnapshot });
                        _captures++; Report.AppendLine("CAPTURE " + file);
                    }
                }
                Check(runtime.View.AccessibleText.Contains("Baseball bat") && runtime.View.AccessibleText.Contains("Awaiting use status"), "한영 전환 실제 View 반영");
                WeaponLoadoutFeed.Clear(handle, publisher); runtime.Refresh();
                Check(!runtime.CurrentSnapshot.Visible && runtime.View.AccessibleText == "", "실제 공급 중단 즉시 숨김");
                UnityEngine.Object.Destroy(runtime.gameObject); await Task.Yield(); await Task.Yield();
                Check(Subscribers() == baseline, "OnDestroy 정적 이벤트 정리");
                load = SceneManager.LoadSceneAsync(BootstrapSceneSetup.LobbyPath, LoadSceneMode.Single);
                await Until(() => load.isDone, "로비 복귀");
                Check(UnityEngine.Object.FindObjectsByType<ThiefEquipmentRuntime>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 0, "씬 종료 제품 Runtime 정리");
                Check(error == null, "실행 오류 없음: " + error);
                string result = $"[UI-368] PASS {_checks} checks, {_captures} captures. 오프라인 연결 검사, 네트워크 미검증.";
                Report.AppendLine(result); File.WriteAllText(Path.Combine(Output, "checks.txt"), Report.ToString()); Debug.Log(result);
                SessionState.SetBool(Key + "Pass", true);
            }
            catch (Exception exception) { Debug.LogError("[UI-368] FAIL " + exception); File.WriteAllText(Path.Combine(Output, "failed-checks.txt"), Report + "\n" + exception); }
            finally
            {
                if (published) WeaponLoadoutFeed.Clear(handle, publisher);
                Application.logMessageReceived -= log; EditorApplication.ExitPlaymode();
            }
        }
    }
}
