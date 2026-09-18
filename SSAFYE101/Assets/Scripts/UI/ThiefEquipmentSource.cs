using System;
using GetOut.Interaction;
using GetOut.Network;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace GetOut.UI
{
    /// <summary>공개 FreeSlot의 보유 정보와 돈보따리 소유 여부(어댑터 발행값)만 읽는다. 사용 권한·동료 상태를 판정하지 않는다.</summary>
    public sealed class ThiefEquipmentSource : IThiefHudSource, IDisposable
    {
        private readonly int _sceneHandle;
        private readonly Texture2D[] _icons = new Texture2D[8];
        private readonly string[] _names = new string[8];
        private string _role, _bagUnknown, _empty, _usageUnknown, _ammoFormat, _bagCarrying, _bagNone, _carryRestriction;
        private MoneyBagStatusState _lastBag;
        // 탈출 마감 재촉 — 시계는 주입받고(테스트 대체 가능), 안내는 마감 1분 미만으로 내려간 순간 한 번만 띄운다.
        private readonly Func<MatchPhaseSnapshot> _match;
        private string _closingTitle, _closingDetail;
        private bool _closingNoticed;
        private long _noticeId;
        private string _noticeTitle = string.Empty, _noticeDetail = string.Empty;
        private bool _ready, _allowed, _disposed, _dirty = true;
        private EquipmentSlotView _lastSlot;
        public ThiefHudSnapshot CurrentSnapshot { get; private set; } = new();
        public event Action Changed;

        public ThiefEquipmentSource(int sceneHandle, Func<MatchPhaseSnapshot> match = null)
        {
            _sceneHandle = sceneHandle;
            _match = match;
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
            _bagCarrying = Read(copy, "bag-carrying"); _bagNone = Read(copy, "bag-none"); _carryRestriction = Read(copy, "carry-restriction");
            _closingTitle = Read(copy, "escape-closing-title"); _closingDetail = Read(copy, "escape-closing-detail");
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
            var bag = MoneyBagStatusFeed.Get(_sceneHandle);
            int kind = (int)slot.Kind;
            bool valid = !slot.HasItem || (kind >= 0 && kind < _names.Length &&
                _icons[kind] != null && !string.IsNullOrWhiteSpace(_names[kind]));
            bool visible = _allowed && _ready && loadout.IsShown && valid;
            // 탈출 마감 1분 미만(MatchHudState.IsClosing)으로 처음 내려간 순간 재촉 안내 한 번. 탈출 국면을 벗어나면 다음 경기를 위해 푼다.
            var clock = MatchHudState.FromSnapshot(_match != null ? _match() : MatchPhaseSnapshot.NotReady);
            if (!clock.Visible || !clock.IsEscape) _closingNoticed = false;
            else if (visible && clock.IsClosing && !_closingNoticed && !string.IsNullOrWhiteSpace(_closingTitle))
            {
                _closingNoticed = true; _noticeId++; _noticeTitle = _closingTitle; _noticeDetail = _closingDetail ?? string.Empty; _dirty = true;
            }
            if (!_dirty && CurrentSnapshot.Visible == visible && (!visible || (Same(_lastSlot, slot) && SameBag(_lastBag, bag)))) return;
            _dirty = false; _lastSlot = slot; _lastBag = bag;
            var next = new ThiefHudSnapshot();
            if (visible)
            {
                string detail = slot.HasItem ? _usageUnknown : string.Empty;
                // 잔탄은 보유 정보다. 0발을 빈 슬롯 또는 모든 행동 불가로 바꾸지 않는다.
                if (slot.HasItem && slot.UsesAmmo && slot.Ammo >= 0 && slot.MaxAmmo > 0 && slot.Ammo <= slot.MaxAmmo)
                    detail = string.Format(_ammoFormat, slot.Ammo, slot.MaxAmmo, _usageUnknown);
                next.Visible = true; next.RoleLabel = _role; next.MoneyBagLabel = _bagUnknown;
                // 안내는 번호가 바뀔 때만 다시 뜬다(ThiefHudView) — 같은 번호를 스냅샷마다 실어 재생을 막는다.
                next.NoticeId = _noticeId; next.NoticeTitle = _noticeTitle; next.NoticeDetail = _noticeDetail;
                next.NoticeCritical = true; next.NoticeDurationSeconds = 10;
                // 돈보따리는 어댑터가 발행한 뒤에만 사실이다 — 미수신은 「소유 확인 중」으로 남긴다(MoneyBagStatusState 주석).
                // 운반 중 제한 칸은 승인 시안(ThiefHudCheck 「carry」)의 것. 속도 수치는 공급이 없어 비운다 — 임의 값을 채우지 않는다.
                if (bag.IsReady)
                {
                    next.CarryingMoneyBag = bag.IsCarriedByMe;
                    next.MoneyBagLabel = (bag.IsCarriedByMe ? _bagCarrying : _bagNone) ?? _bagUnknown;
                    next.ShowCarryRestrictions = bag.IsCarriedByMe && !string.IsNullOrWhiteSpace(_carryRestriction);
                    next.RestrictionLabel = next.ShowCarryRestrictions ? _carryRestriction : string.Empty;
                }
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
        private static bool SameBag(in MoneyBagStatusState a, in MoneyBagStatusState b) => a.IsReady == b.IsReady &&
            a.Location == b.Location && a.IsCarriedByMe == b.IsCarriedByMe && a.CarrierActorId == b.CarrierActorId;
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
