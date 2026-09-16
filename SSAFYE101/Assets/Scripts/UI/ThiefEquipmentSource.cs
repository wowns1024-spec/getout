using System;
using GetOut.Interaction;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace GetOut.UI
{
    /// <summary>공개 FreeSlot의 보유 정보만 읽는다. 사용 권한·돈보따리·동료 상태를 판정하지 않는다.</summary>
    public sealed class ThiefEquipmentSource : IThiefHudSource, IDisposable
    {
        private readonly int _sceneHandle;
        private readonly Texture2D[] _icons = new Texture2D[8];
        private readonly string[] _names = new string[8];
        private string _role, _bagUnknown, _empty, _usageUnknown, _ammoFormat;
        private bool _ready, _allowed, _disposed, _dirty = true;
        private EquipmentSlotView _lastSlot;
        public ThiefHudSnapshot CurrentSnapshot { get; private set; } = new();
        public event Action Changed;

        public ThiefEquipmentSource(int sceneHandle)
        {
            _sceneHandle = sceneHandle;
            _icons[(int)EquipmentKind.TranquilizerGun] = LobbyUiResources.LoadWeaponIcon("TranquilizerGun");
            _icons[(int)EquipmentKind.TaserGun] = LobbyUiResources.LoadUiIcon("weapon-taser-item-v1");
            _icons[(int)EquipmentKind.Scissors] = LobbyUiResources.LoadUiIcon("thief-hud-scissors");
            _icons[(int)EquipmentKind.Crowbar] = LobbyUiResources.LoadUiIcon("thief-hud-crowbar");
            _icons[(int)EquipmentKind.Lockpick] = LobbyUiResources.LoadUiIcon("thief-hud-lockpick");
            _icons[(int)EquipmentKind.FryingPan] = LobbyUiResources.LoadUiIcon("weapon-frying-pan-item-v1");
            _icons[(int)EquipmentKind.BaseballBat] = LobbyUiResources.LoadUiIcon("weapon-baseball-bat-item-v1");
            _icons[(int)EquipmentKind.CableTie] = LobbyUiResources.LoadUiIcon("trap-hud-cable-tie");
        }

        public void SetCopy(StringTable copy, StringTable equipmentNames)
        {
            _role = Read(copy, "role"); _bagUnknown = Read(copy, "bag-unknown");
            _empty = Read(copy, "empty"); _usageUnknown = Read(copy, "usage-unknown");
            _ammoFormat = Read(copy, "ammo-format");
            _ready = !string.IsNullOrWhiteSpace(_role) && !string.IsNullOrWhiteSpace(_bagUnknown) &&
                !string.IsNullOrWhiteSpace(_empty) && !string.IsNullOrWhiteSpace(_usageUnknown) &&
                !string.IsNullOrWhiteSpace(_ammoFormat);
            foreach (EquipmentKind kind in Enum.GetValues(typeof(EquipmentKind)))
                _names[(int)kind] = Read(equipmentNames, "weapon-" + kind);
            _dirty = true;
            Refresh();
        }
        private static string Read(StringTable table, string key) => table?.GetEntry(key)?.LocalizedValue;
        public void SetPresentationAllowed(bool allowed) { _allowed = allowed; Refresh(); }

        // 게시판은 Changed가 없는 최신값 계약이다. Runtime이 LateUpdate에서 읽는다.
        public void Refresh()
        {
            if (_disposed) return;
            var loadout = WeaponLoadoutFeed.Get(_sceneHandle);
            var slot = loadout.FreeSlot;
            int kind = (int)slot.Kind;
            bool valid = !slot.HasItem || (kind >= 0 && kind < _names.Length &&
                _icons[kind] != null && !string.IsNullOrWhiteSpace(_names[kind]));
            bool visible = _allowed && _ready && loadout.IsShown && valid;
            if (!_dirty && CurrentSnapshot.Visible == visible && (!visible || Same(_lastSlot, slot))) return;
            _dirty = false; _lastSlot = slot;
            var next = new ThiefHudSnapshot();
            if (visible)
            {
                string detail = slot.HasItem ? _usageUnknown : string.Empty;
                // 잔탄은 보유 정보다. 0발을 빈 슬롯 또는 모든 행동 불가로 바꾸지 않는다.
                if (slot.HasItem && slot.UsesAmmo && slot.Ammo >= 0 && slot.MaxAmmo > 0 && slot.Ammo <= slot.MaxAmmo)
                    detail = string.Format(_ammoFormat, slot.Ammo, slot.MaxAmmo, _usageUnknown);
                next.Visible = true; next.RoleLabel = _role; next.MoneyBagLabel = _bagUnknown;
                next.Equipment = new ThiefEquipmentSnapshot {
                    Occupied = slot.HasItem, ItemId = slot.HasItem ? slot.ItemId.ToString() : string.Empty,
                    Label = slot.HasItem ? _names[kind] : _empty, AvailabilityLabel = detail,
                    Icon = slot.HasItem ? _icons[kind] : null,
                    MonochromeIcon = slot.HasItem && slot.Kind == EquipmentKind.TaserGun
                };
            }
            CurrentSnapshot = next;
            Changed?.Invoke();
        }
        private static bool Same(EquipmentSlotView a, EquipmentSlotView b) => a.HasItem == b.HasItem &&
            a.Kind == b.Kind && a.ItemId == b.ItemId && a.IsBasicIssue == b.IsBasicIssue &&
            a.UsesAmmo == b.UsesAmmo && a.Ammo == b.Ammo && a.MaxAmmo == b.MaxAmmo;
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true; CurrentSnapshot = new ThiefHudSnapshot();
            Changed?.Invoke(); Changed = null;
        }
    }
}
