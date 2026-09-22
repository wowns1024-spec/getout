using System;
using System.IO;
using System.Linq;
using GetOut.Interaction;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace GetOut.UI.Editor
{
    /// <summary>UI 소비 계약 검사. 값 주입 검사이며 실제 발사·네트워크 검증은 별도다.</summary>
    public static class CombatEquipmentCheck
    {
        private sealed class Health : ICombatHudSource
        {
            public CombatHudSnapshot CurrentSnapshot { get; private set; }
            public event Action Changed;
            public int Subscribers => Changed?.GetInvocationList().Length ?? 0;
            public void Set(bool visible) { CurrentSnapshot = new CombatHudSnapshot(visible, 70, 100, CombatHudWeaponState.Unknown, null, null, null, null, CombatHudCrosshairState.Hidden); Changed?.Invoke(); }
        }
        private static int _checks;
        private static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); _checks++; Debug.Log("[EquipmentCheck] " + message); }
        public static void Prepare()
        {
            CombatHealthCheck.Prepare();
            string[] ko = { "마취총", "테이저건", "가위", "빠루", "락픽", "프라이팬", "야구방망이", "케이블타이" };
            string[] en = { "Tranquilizer gun", "Taser", "Scissors", "Crowbar", "Lockpick", "Frying pan", "Baseball bat", "Cable tie" };
            foreach (bool korean in new[] { true, false })
            {
                var table = AssetDatabase.LoadAssetAtPath<StringTable>("Assets/UI/Resources/UI/Combat" + (korean ? "Ko" : "En") + ".asset");
                foreach (EquipmentKind kind in Enum.GetValues(typeof(EquipmentKind)))
                    if (table.GetEntry("weapon-" + kind) == null) table.AddEntry("weapon-" + kind, (korean ? ko : en)[(int)kind]);
                EditorUtility.SetDirty(table); EditorUtility.SetDirty(table.SharedData);
            }
            AssetDatabase.SaveAssets();
        }
        public static void RunBatch()
        {
            const int scene = -9346, other = -9347;
            GameObject root = null;
            CombatEquipmentSource source = null;
            try
            {
                Prepare();
                var health = new Health(); health.Set(true);
                source = new CombatEquipmentSource(scene, health);
                source.SetCopy(Resources.Load<StringTable>("UI/CombatKo"));
                Check(source.CurrentSnapshot.Visible && source.CurrentSnapshot.WeaponState == CombatHudWeaponState.Hidden, "무기 공급 전 체력 유지·무기 영역 숨김");
                Check(health.Subscribers == 1, "체력 소비 구독 한 번");
                var gun = new EquipmentSlotView(true, EquipmentKind.TranquilizerGun, 23, true, true, 6, 6);
                WeaponLoadoutFeed.Publish(other, new WeaponLoadout(true, HandSlot.BasicWeapon, gun, default)); source.Refresh();
                Check(source.CurrentSnapshot.WeaponState == CombatHudWeaponState.Hidden, "다른 씬 무기 차단");
                WeaponLoadoutFeed.Publish(scene, new WeaponLoadout(true, HandSlot.BasicWeapon, gun, default)); source.Refresh();
                Check(source.CurrentSnapshot.Ammo == 6 && source.CurrentSnapshot.AmmoCapacity == 6 && source.CurrentSnapshot.WeaponIcon != null, "실제 공급 탄약·승인 마취총 에셋");
                int changes = 0; source.Changed += () => changes++; source.Refresh(); source.Refresh(); Check(changes == 0, "동일 최신값 반복 렌더 알림 없음");
                root = new GameObject("EquipmentContractCheck"); var view = root.AddComponent<CombatHudView>(); view.SendMessage("Awake");
                view.SetCopy(new CombatHudCopy("체력", "상태 확인 중", "장비 없음")); view.Bind(source);
                Func<string, TMP_Text> text = name => view.GetComponentsInChildren<TMP_Text>(true).Single(t => t.name == name);
                Check(text("WeaponStatus").text == "6 / 6", "잔탄 실제 표시");
                var emptyGun = new EquipmentSlotView(true, EquipmentKind.TranquilizerGun, 23, true, true, 0, 6);
                WeaponLoadoutFeed.Publish(scene, new WeaponLoadout(true, HandSlot.BasicWeapon, emptyGun, default)); source.Refresh();
                Check(source.CurrentSnapshot.WeaponState == CombatHudWeaponState.Equipped && text("WeaponStatus").text == "0 / 6", "소진은 무기 유지·0 표시");
                var pan = new EquipmentSlotView(true, EquipmentKind.FryingPan, 35, false, false, 0, 0);
                WeaponLoadoutFeed.Publish(scene, new WeaponLoadout(true, HandSlot.FreeSlot, gun, pan)); source.Refresh();
                Check(!source.CurrentSnapshot.UsesAmmo && !source.CurrentSnapshot.Ammo.HasValue && text("WeaponStatus").text == "프라이팬", "근접 무기는 숫자 없음·정식 이름 표시");
                source.SetCopy(Resources.Load<StringTable>("UI/CombatEn")); Check(text("WeaponStatus").text == "Frying pan", "무기명 영어 전환");
                WeaponLoadoutFeed.Publish(scene, new WeaponLoadout(true, HandSlot.FreeSlot, gun, default)); source.Refresh();
                Check(source.CurrentSnapshot.WeaponState == CombatHudWeaponState.None && text("WeaponStatus").text == "장비 없음", "빈 자유 칸과 미수신 구분");
                WeaponLoadoutFeed.Publish(scene, new WeaponLoadout(true, HandSlot.Trap, gun, default)); source.Refresh();
                Check(!text("WeaponStatus").gameObject.activeSelf, "함정 손은 무기 영역 숨김");
                foreach (AimWeaponTarget target in Enum.GetValues(typeof(AimWeaponTarget)))
                {
                    AimStateFeed.Publish(scene, new AimState(true, true, true, EquipmentKind.TranquilizerGun, target, 2, 9, Vector3.zero)); source.Refresh();
                    var expected = target == AimWeaponTarget.Valid ? CombatHudCrosshairState.Interactable : target == AimWeaponTarget.Ineffective ? CombatHudCrosshairState.Blocked : CombatHudCrosshairState.Default;
                    Check(source.CurrentSnapshot.Crosshair == expected, "공급된 조준 효과 매핑 " + target);
                }
                AimStateFeed.Publish(scene, new AimState(true, true, false, default, default, 0, 0, Vector3.zero)); source.Refresh();
                Check(source.CurrentSnapshot.Crosshair == CombatHudCrosshairState.Interactable, "비무기 손의 E 상호작용 표시");
                AimStateFeed.Clear(scene); WeaponLoadoutFeed.Clear(scene); source.Refresh();
                Check(source.CurrentSnapshot.Crosshair == CombatHudCrosshairState.Hidden && !text("WeaponStatus").gameObject.activeSelf, "Clear 즉시 이전 조준·무기 표시 제거");
                WeaponLoadoutFeed.Publish(scene, new WeaponLoadout(true, HandSlot.BasicWeapon, gun, default)); source.Refresh(); health.Set(false);
                Check(!source.CurrentSnapshot.Visible, "건강 공급·개인 표시 종료가 합성 HUD 숨김");
                source.Dispose(); Check(health.Subscribers == 0 && WeaponLoadoutFeed.Get(scene).IsShown, "UI 파괴는 구독만 제거·Interaction 값 보존");
                string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../docs/ui_ux/S346_weapon_review")); Directory.CreateDirectory(output);
                File.WriteAllText(Path.Combine(output, "ui-contract-checks.txt"), "PASS " + _checks + " checks; Editor-injected contract values, not network validation");
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
            finally { source?.Dispose(); if (root != null) UnityEngine.Object.DestroyImmediate(root); WeaponLoadoutFeed.Clear(scene); WeaponLoadoutFeed.Clear(other); AimStateFeed.Clear(scene); }
        }
    }
}
