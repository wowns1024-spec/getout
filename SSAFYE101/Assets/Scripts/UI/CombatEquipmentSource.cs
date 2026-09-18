using System;
using GetOut.Interaction;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace GetOut.UI
{
    /// <summary>체력 소비자와 S393/기존 조준 표면을 합친다. 무기·탄약·효과 판정은 Interaction에 남긴다.</summary>
    public sealed class CombatEquipmentSource : ICombatHudSource, IDisposable
    {
        private readonly int _sceneHandle;
        private readonly ICombatHudSource _health;
        private readonly Texture2D[] _icons = new Texture2D[Enum.GetValues(typeof(EquipmentKind)).Length];
        private StringTable _copy;
        private readonly string[] _names = new string[Enum.GetValues(typeof(EquipmentKind)).Length];
        private bool _disposed;
        private CombatHudSnapshot _snapshot;
        // 1·2번 전환 표시 — 든 칸이 실제로 바뀐 순간만 번호를 올린다. 처음 본 값·함정(G 휠)로 가는 전환은 알리지 않는다.
        private HandSlot _lastHeld;
        private bool _heldKnown;
        private int _switchId;
        private string _switchKey;
        private Texture2D _switchIcon;
        private bool _switchMonochrome;
        public CombatHudSnapshot CurrentSnapshot => _snapshot;
        public event Action Changed;

        public CombatEquipmentSource(int sceneHandle, ICombatHudSource health)
        {
            _sceneHandle = sceneHandle;
            _health = health ?? throw new ArgumentNullException(nameof(health));
            // 승인 에셋은 연결 시 한 번 읽는다. 프라이팬/배트의 두 색과 내부 선을 그대로 보존한다.
            _icons[(int)EquipmentKind.TranquilizerGun] = LobbyUiResources.LoadWeaponIcon("TranquilizerGun");
            _icons[(int)EquipmentKind.TaserGun] = LobbyUiResources.LoadUiIcon("weapon-taser-item-v1");
            _icons[(int)EquipmentKind.Scissors] = LobbyUiResources.LoadUiIcon("thief-hud-scissors");
            _icons[(int)EquipmentKind.Crowbar] = LobbyUiResources.LoadUiIcon("thief-hud-crowbar");
            _icons[(int)EquipmentKind.Lockpick] = LobbyUiResources.LoadUiIcon("thief-hud-lockpick");
            _icons[(int)EquipmentKind.FryingPan] = LobbyUiResources.LoadUiIcon("weapon-frying-pan-item-v1");
            _icons[(int)EquipmentKind.BaseballBat] = LobbyUiResources.LoadUiIcon("weapon-baseball-bat-item-v1");
            _icons[(int)EquipmentKind.CableTie] = LobbyUiResources.LoadUiIcon("trap-hud-cable-tie");
            _health.Changed += Refresh;
            Refresh();
        }
        public void SetCopy(StringTable copy)
        {
            _copy = copy;
            foreach (EquipmentKind kind in Enum.GetValues(typeof(EquipmentKind)))
                _names[(int)kind] = _copy?.GetEntry("weapon-" + kind)?.LocalizedValue;
            Refresh();
        }

        // 두 Interaction 표면은 이벤트가 없는 최신값 계약이다. Runtime이 LateUpdate에서 읽는다.
        public void Refresh()
        {
            if (_disposed) return;
            var health = _health.CurrentSnapshot;
            var next = default(CombatHudSnapshot);
            if (health.Visible)
            {
                var loadout = WeaponLoadoutFeed.Get(_sceneHandle);
                var aim = AimStateFeed.Get(_sceneHandle);
                CombatHudWeaponState weapon = CombatHudWeaponState.Hidden;
                Texture2D icon = null;
                string name = null;
                int? ammo = null, maximum = null;
                bool usesAmmo = false, monochrome = false;
                if (loadout.IsShown && loadout.Held != HandSlot.Trap)
                {
                    weapon = CombatHudWeaponState.None;
                    if (loadout.TryGetHeld(out var held))
                    {
                        weapon = CombatHudWeaponState.Equipped;
                        monochrome = held.Kind == EquipmentKind.TaserGun;
                        int kindIndex = (int)held.Kind;
                        icon = kindIndex >= 0 && kindIndex < _icons.Length ? _icons[kindIndex] : null;
                        name = kindIndex >= 0 && kindIndex < _names.Length ? _names[kindIndex] : null;
                        usesAmmo = held.UsesAmmo;
                        if (usesAmmo) { ammo = held.Ammo; maximum = held.MaxAmmo; }
                    }
                }
                if (loadout.IsShown)
                {
                    if (_heldKnown && loadout.Held != _lastHeld && loadout.Held != HandSlot.Trap)
                    {
                        _switchId++;
                        _switchKey = loadout.Held == HandSlot.BasicWeapon ? "1" : "2";
                        // 빈 보조 칸으로 바꿔도 「2번을 눌렀다」는 알린다 — 빈 칸 아이콘으로.
                        _switchIcon = icon != null ? icon : LobbyUiResources.LoadUiIcon("hud-empty-equipment");
                        _switchMonochrome = monochrome && icon != null;
                    }
                    _lastHeld = loadout.Held;
                    _heldKnown = true;
                }
                else _heldKnown = false;
                next = new CombatHudSnapshot(true, health.Health, health.MaxHealth, weapon, icon, name,
                    ammo, maximum, MapCrosshair(in aim), monochrome, usesAmmo,
                    health.Stamina, health.MaxStamina, _switchId, _switchKey, _switchIcon, _switchMonochrome);
            }
            else _heldKnown = false;
            if (Same(_snapshot, next)) return;
            _snapshot = next;
            Changed?.Invoke();
        }
        public static CombatHudCrosshairState MapCrosshair(in AimState aim)
        {
            if (!aim.IsShown) return CombatHudCrosshairState.Hidden;
            if (aim.HasWeapon)
            {
                // E 가능 여부로 무기의 명중 효과 색을 덮어쓰지 않는다.
                if (aim.WeaponTarget == AimWeaponTarget.Valid) return CombatHudCrosshairState.Interactable;
                if (aim.WeaponTarget == AimWeaponTarget.Ineffective) return CombatHudCrosshairState.Blocked;
                return CombatHudCrosshairState.Default;
            }
            return aim.HasInteractable ? CombatHudCrosshairState.Interactable : CombatHudCrosshairState.Default;
        }
        private static bool Same(CombatHudSnapshot a, CombatHudSnapshot b) => a.Visible == b.Visible &&
            a.Health == b.Health && a.MaxHealth == b.MaxHealth && a.WeaponState == b.WeaponState &&
            a.WeaponIcon == b.WeaponIcon && a.WeaponName == b.WeaponName && a.Ammo == b.Ammo &&
            a.AmmoCapacity == b.AmmoCapacity && a.Crosshair == b.Crosshair &&
            a.MonochromeWeaponIcon == b.MonochromeWeaponIcon && a.UsesAmmo == b.UsesAmmo &&
            a.Stamina == b.Stamina && a.MaxStamina == b.MaxStamina && a.SwitchNoticeId == b.SwitchNoticeId;
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _health.Changed -= Refresh;
            _snapshot = default;
            Changed?.Invoke(); Changed = null;
        }
    }
}
