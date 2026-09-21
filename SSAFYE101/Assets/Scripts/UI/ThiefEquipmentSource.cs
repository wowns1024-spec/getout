using System;
using GetOut.Interaction;
using GetOut.Network;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace GetOut.UI
{
    /// <summary>
    /// 공개 FreeSlot 의 보유 정보와 <b>돈보따리 게시판</b>을 읽는다. 사용 권한·동료 상태는 판정하지 않는다.
    ///
    /// <para>
    /// <b>돈보따리를 여기서 「판정」하지는 않는다.</b> 어느 상태인지는 <see cref="MoneyBagSlotMapping"/> 이 정하고
    /// 여기서는 문구만 입힌다 — 전에는 공급이 없어 늘 「소유 확인 중」이었다.
    /// </para>
    /// </summary>
    public sealed class ThiefEquipmentSource : IThiefHudSource, IDisposable
    {
        private readonly int _sceneHandle;
        private readonly Texture2D[] _icons = new Texture2D[8];
        private readonly string[] _names = new string[8];
        private string _role, _bagUnknown, _empty, _usageUnknown, _ammoFormat;
        private string _bagInSafe, _bagGround, _bagMine, _bagOther, _bagExtracted;
        private MoneyBagSlotState _lastBag = MoneyBagSlotState.Unknown;
        // 운반 중 제한 칸(승인 시안 「carry」) 문구. 속도 수치는 공급이 없어 비운다.
        private string _carryRestriction, _carrySpeed;
        // 탈출 마감 재촉 — 시계는 주입받고(테스트 대체 가능), 안내는 마감 1분 미만으로 내려간 순간 한 번만 띄운다.
        private readonly Func<MatchPhaseSnapshot> _match;
        // 발견자 액터 ID → 표시 이름. Network 명부는 UI 계층에만 있어(Interaction 은 참조 못 함)
        // 주입으로 받는다. null 이거나 못 찾으면 익명 문안으로 되돌아간다.
        private readonly Func<int, string> _resolveName;
        private string _closingTitle, _closingDetail;
        private bool _closingNoticed;
        // 금고 발견 안내(도둑 전용) — 다른 도둑이 금고를 처음 조작하면 뜬다. 개정 번호가 바뀌는 것으로
        // 새 발견을 가른다. 기준선(baseline)은 소스 생성 전 이미 쌓인 값으로 헛알림이 나지 않게 한다.
        private string _discoveredTitle = string.Empty, _discoveredDetail = string.Empty;
        // 발견자 이름을 넣는 문안({0} = 이름). 이름을 못 찾으면 위의 익명 문안(_discoveredDetail)으로 되돌아간다.
        private string _discoveredDetailNamed = string.Empty;
        private int _discoveryRevision;
        private bool _discoveryBaselined;
        private long _noticeId;
        private string _noticeTitle = string.Empty, _noticeDetail = string.Empty;
        // 안내는 배너 한 줄을 공유한다 — 강조색·표시 시간은 안내 종류마다 다르므로 값으로 든다.
        private bool _noticeCritical = true;
        private float _noticeDurationSeconds = 10f;
        private bool _ready, _allowed, _disposed, _dirty = true;
        private EquipmentSlotView _lastSlot;
        public ThiefHudSnapshot CurrentSnapshot { get; private set; } = new();
        public event Action Changed;

        public ThiefEquipmentSource(int sceneHandle, Func<MatchPhaseSnapshot> match = null, Func<int, string> resolveName = null)
        {
            _sceneHandle = sceneHandle;
            _match = match;
            _resolveName = resolveName;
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
            _bagInSafe = Read(copy, "bag-in-safe"); _bagGround = Read(copy, "bag-on-ground");
            _bagMine = Read(copy, "bag-carried-me"); _bagOther = Read(copy, "bag-carried-other");
            _bagExtracted = Read(copy, "bag-extracted");
            _carryRestriction = Read(copy, "carry-restriction"); _carrySpeed = Read(copy, "carry-speed");
            _closingTitle = Read(copy, "escape-closing-title"); _closingDetail = Read(copy, "escape-closing-detail");
            _discoveredTitle = Read(copy, "safe-discovered-title"); _discoveredDetail = Read(copy, "safe-discovered-detail");
            _discoveredDetailNamed = Read(copy, "safe-discovered-detail-named");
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
            MoneyBagSlotState bag = MoneyBagSlotMapping.Read(MoneyBagStatusFeed.Get(_sceneHandle));
            var slot = loadout.FreeSlot;
            int kind = (int)slot.Kind;
            bool valid = !slot.HasItem || (kind >= 0 && kind < _names.Length &&
                _icons[kind] != null && !string.IsNullOrWhiteSpace(_names[kind]));
            bool visible = _allowed && _ready && loadout.IsShown && valid;
            // 탈출 마감 1분 미만(MatchHudState.IsClosing)으로 처음 내려간 순간 재촉 안내 한 번. 탈출 국면을 벗어나면 다음 경기를 위해 푼다.
            var clock = MatchHudState.FromSnapshot(_match != null ? _match() : MatchPhaseSnapshot.NotReady);
            if (!clock.Visible || !clock.IsEscape) _closingNoticed = false;
            else if (visible && clock.IsClosing && !_closingNoticed && !string.IsNullOrWhiteSpace(_closingTitle))
            {
                _closingNoticed = true; _noticeId++; _noticeTitle = _closingTitle; _noticeDetail = _closingDetail ?? string.Empty;
                _noticeCritical = true; _noticeDurationSeconds = 10f; _dirty = true;
            }
            // 금고 발견 안내 — 다른 도둑이 금고를 처음 조작하면 SafeDiscoveryFeed의 개정 번호가 오른다.
            // 발견자 본인 제외는 금고 어댑터가 발행 단계에서 이미 걸렀다(이 소스에는 본인 발견이 오지 않는다).
            // 기준선은 소스가 생기기 전 이미 있던 발견을 헛알림으로 띄우지 않게 한다.
            var discovery = SafeDiscoveryFeed.Get(_sceneHandle);
            if (!_discoveryBaselined)
            {
                _discoveryBaselined = true; _discoveryRevision = discovery.Revision;
            }
            else if (discovery.Revision != _discoveryRevision)
            {
                _discoveryRevision = discovery.Revision;
                if (visible && !string.IsNullOrWhiteSpace(_discoveredTitle))
                {
                    _noticeId++; _noticeTitle = _discoveredTitle; _noticeDetail = DiscoveredDetail(discovery.DiscovererActorId);
                    // 발견은 경고가 아니라 팀 정보라 강조색(적색) 대신 도둑 청록으로 둔다(NoticeCritical=false).
                    _noticeCritical = false; _noticeDurationSeconds = 6f; _dirty = true;
                }
            }
            if (!_dirty && CurrentSnapshot.Visible == visible && bag == _lastBag &&
                (!visible || Same(_lastSlot, slot))) return;
            _dirty = false; _lastSlot = slot; _lastBag = bag;
            var next = new ThiefHudSnapshot();
            if (visible)
            {
                string detail = slot.HasItem ? _usageUnknown : string.Empty;
                // 잔탄은 보유 정보다. 0발을 빈 슬롯 또는 모든 행동 불가로 바꾸지 않는다.
                if (slot.HasItem && slot.UsesAmmo && slot.Ammo >= 0 && slot.MaxAmmo > 0 && slot.Ammo <= slot.MaxAmmo)
                    detail = string.Format(_ammoFormat, slot.Ammo, slot.MaxAmmo, _usageUnknown);
                next.Visible = true; next.RoleLabel = _role;
                next.MoneyBagState = bag;
                next.CarryingMoneyBag = MoneyBagSlotMapping.Carrying(bag);
                next.MoneyBagLabel = BagLabel(bag);
                // 운반 중 제한 칸 — 내가 들었을 때만. 장비 칸은 뷰가 이 값으로 숨긴다(승인 시안 「carry」).
                next.ShowCarryRestrictions = bag == MoneyBagSlotState.CarriedByMe && !string.IsNullOrWhiteSpace(_carryRestriction);
                next.RestrictionLabel = next.ShowCarryRestrictions ? _carryRestriction : string.Empty;
                // 둔화 수치는 공급값이 아니라 GAME_RULES 상수다(10%→25%, Interaction 통보 2026-09-18).
                // 규칙이 또 바뀌면 문구 표의 carry-speed 를 같이 고쳐야 한다 — 화면이 규칙을 계산하지는 않는다.
                next.SpeedLabel = next.ShowCarryRestrictions ? (_carrySpeed ?? string.Empty) : string.Empty;
                // 안내는 번호가 바뀔 때만 다시 뜬다(ThiefHudView) — 같은 번호를 스냅샷마다 실어 재생을 막는다.
                next.NoticeId = _noticeId; next.NoticeTitle = _noticeTitle; next.NoticeDetail = _noticeDetail;
                next.NoticeCritical = _noticeCritical; next.NoticeDurationSeconds = _noticeDurationSeconds;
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
        /// <summary>
        /// 발견 알림 본문. 발견자 이름을 찾으면 명명 문안({0} 자리에 이름)을, 못 찾으면 익명 문안을 쓴다.
        /// 이름은 「홍길동 님이」처럼 조사 없이 붙는 형태라 이름 끝 글자에 상관없이 자연스럽다.
        /// </summary>
        private string DiscoveredDetail(int discovererActorId)
        {
            string name = _resolveName?.Invoke(discovererActorId);
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(_discoveredDetailNamed))
            {
                return _discoveredDetail ?? string.Empty;
            }
            // 닉네임에 중괄호가 섞여도 화면이 죽지 않게 익명 문안으로 물러난다(공용 Format 과 같은 방어).
            try { return string.Format(_discoveredDetailNamed, name); }
            catch (FormatException) { return _discoveredDetail ?? string.Empty; }
        }

        /// <summary>
        /// 상태별 문구. <b>문구가 비어 있으면 「소유 확인 중」으로 되돌린다</b> —
        /// 표가 아직 없는데 빈 칸을 그리면 사용자는 돈보따리가 없다고 읽는다.
        /// </summary>
        private string BagLabel(MoneyBagSlotState state)
        {
            string label;
            switch (state)
            {
                case MoneyBagSlotState.InSafe: label = _bagInSafe; break;
                case MoneyBagSlotState.OnGround: label = _bagGround; break;
                case MoneyBagSlotState.CarriedByMe: label = _bagMine; break;
                case MoneyBagSlotState.CarriedByOther: label = _bagOther; break;
                case MoneyBagSlotState.Extracted: label = _bagExtracted; break;
                default: return _bagUnknown;
            }

            return string.IsNullOrWhiteSpace(label) ? _bagUnknown : label;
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
