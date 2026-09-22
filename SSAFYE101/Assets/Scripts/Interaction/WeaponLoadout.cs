namespace GetOut.Interaction
{
    // 손 칸 하나의 실물 — 1번(기본 무기) · 2번(자유 칸). UI 가 무기·탄약 HUD 를 그리는 데 필요한 값만 담는다.
    //
    // <b>탄약은 종류가 아니라 인스턴스(ItemId)에 붙는다.</b> "해당 무기 인스턴스는 경기 전체에서 총 6발" —
    // 그래서 ItemId 를 같이 낸다. 같은 마취총이라도 다른 실물이면 번호가 다르고, 드롭했다 다시 주우면 같은 번호로 돌아온다.
    //
    // <b>탄약 개념이 없는 장비를 숫자로 그리지 않게 한다.</b> 장부(WeaponAmmoLedger)는 근접 무기에 int.MaxValue 를
    // 답하는데 그 값이 화면에 가면 "무한대 정수"다. 여기서는 UsesAmmo 로 접는다 — 거짓이면 Ammo·MaxAmmo 는 0 이고
    // 무의미하다. UI 는 UsesAmmo 를 먼저 보고 숫자를 그릴지 정한다. "무기 없음"과 "탄약 0"은 다른 화면이다.
    public readonly struct EquipmentSlotView
    {
        public readonly bool HasItem;        // 칸에 실물이 있다. 거짓이면 나머지 전부 무의미(빈 칸)
        public readonly EquipmentKind Kind;
        public readonly int ItemId;          // 인스턴스 식별값(장부 발급, 1부터). 0 = 없음
        public readonly bool IsBasicIssue;   // 기본 지급 — 드롭·전달·자동 교환 불가
        public readonly bool UsesAmmo;       // 탄약 개념이 있다(마취총·테이저건). 거짓이면 Ammo/MaxAmmo 를 그리지 않는다
        public readonly int Ammo;            // Host 장부의 실제 잔탄(UsesAmmo 일 때만)
        public readonly int MaxAmmo;         // 그 종류의 경기 전체 발 수(UsesAmmo 일 때만)

        // "탄약 소진" — 무기는 칸에 있고 쏠 수 없다. "기본 무기의 탄약을 모두 사용해도 빈 무기는 경기 종료까지
        // 해당 인벤토리 슬롯에 남는다" — 소진돼도 HasItem 은 참이다.
        public bool IsOutOfAmmo => UsesAmmo && Ammo <= 0;

        public EquipmentSlotView(bool hasItem, EquipmentKind kind, int itemId, bool isBasicIssue, bool usesAmmo, int ammo, int maxAmmo)
        {
            HasItem = hasItem;
            Kind = kind;
            ItemId = itemId;
            IsBasicIssue = isBasicIssue;
            UsesAmmo = usesAmmo;
            Ammo = ammo;
            MaxAmmo = maxAmmo;
        }

        public static EquipmentSlotView Empty => default;

        // 장부 사실 → 표시값. remainingAmmo 는 장부의 답(근접이면 int.MaxValue 가 올 수 있다) — 원거리일 때만 쓴다.
        // 최대 탄 수는 설정에서 읽는다 — UI 가 6·3 을 상수로 갖지 않게 하려는 것이다.
        public static EquipmentSlotView Of(in EquipmentItem item, int remainingAmmo, in WeaponSettings settings)
            => Of(in item, remainingAmmo, item.ItemId == 0 ? 0 : settings.AmmoFor(item.Kind));

        // 최대치를 직접 받는 입구 — 마취총 최대는 설정값이 아니라 장부(도둑 수 × 3)가 답하므로,
        // 복제된 값을 그대로 넣는다. 설정값 입구는 장부가 없는 자리(테스트·단독 검증)용으로 남긴다.
        public static EquipmentSlotView Of(in EquipmentItem item, int remainingAmmo, int maxAmmo)
        {
            if (item.ItemId == 0)
            {
                return Empty;
            }
            bool usesAmmo = WeaponUseRule.IsRanged(item.Kind);
            int ammo = usesAmmo ? (remainingAmmo < 0 ? 0 : remainingAmmo) : 0;
            int max = usesAmmo ? (maxAmmo < 0 ? 0 : maxAmmo) : 0;
            return new EquipmentSlotView(true, item.Kind, item.ItemId, item.IsBasicIssue, usesAmmo, ammo, max);
        }
    }

    // 무기 HUD 한 장 — 일곱 번째 표면. 다른 여섯과 같은 이유로 순수 어셈블리에 둔다.
    //
    // <b>손이 아니라 칸을 낸다.</b> 든 칸 하나만 내면 "바꿨다 돌아왔을 때 잔탄이 유지된다"를 UI 가 자기 기억으로
    // 확인해야 한다. 두 칸을 늘 내면 그 유지는 값 자체로 보인다 — 어느 칸을 보고 있든 각 칸의 실물과 잔탄이 그대로다.
    //
    // <b>잔탄은 Host 장부에서만 온다.</b> 장부는 Host 에만 채워지고 클라이언트는 자기 것도 모른다 — 릴레이가 자기
    // 배우의 두 칸을 복제하고 그 값을 여기로 흘린다(함정 휠 수량과 같은 방식). UI 는 발사 입력 횟수로 빼지 않는다:
    // 거부된 발사(준비 시간·쿨다운·상태이상)는 소모가 없고, "Host 가 유효한 발사 요청을 승인하여 투사체를 생성하는
    // 순간 탄약을 1발 소모한다. 이후 빗나가거나 환경 물체에 맞아도 탄약을 돌려주지 않는다."
    public readonly struct WeaponLoadout
    {
        public readonly bool IsShown;                  // 내 아바타가 있고 기본 무기 지급까지 복제됐다. 거짓 = 무기·탄약 HUD 전체를 감춘다
        public readonly HandSlot Held;                 // 지금 손 — BasicWeapon / FreeSlot / Trap
        public readonly EquipmentSlotView BasicWeapon; // 1번 칸. IsShown 이면 HasItem 은 참이다
        public readonly EquipmentSlotView FreeSlot;    // 2번 칸. 비어 있을 수 있다

        public WeaponLoadout(bool isShown, HandSlot held, in EquipmentSlotView basicWeapon, in EquipmentSlotView freeSlot)
        {
            IsShown = isShown;
            Held = held;
            BasicWeapon = basicWeapon;
            FreeSlot = freeSlot;
        }

        // 손에 든 칸. 함정 손이면 거짓 — 함정 종류는 TrapLoadout.Selected 가 답한다.
        public bool TryGetHeld(out EquipmentSlotView slot)
        {
            switch (Held)
            {
                case HandSlot.BasicWeapon:
                    slot = BasicWeapon;
                    return slot.HasItem;
                case HandSlot.FreeSlot:
                    slot = FreeSlot;
                    return slot.HasItem;
                default:
                    slot = EquipmentSlotView.Empty;
                    return false;
            }
        }

        public static WeaponLoadout Hidden => default;
    }
}
