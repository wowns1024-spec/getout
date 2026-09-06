using System;

namespace GetOut.Interaction
{
    // 손 선택의 순수 규칙 — 숫자키·함정 휠·재고 변화가 손(HandSlot)을 어떻게 바꾸는지.
    // 상태는 어댑터(InteractionInputRelay)가 복제해 들고, 여기는 계산만 한다(TrapSelection과 같은 문법).
    // 순수 계산이라 EditMode로 고정한다.
    public static class HandSelection
    {
        // 숫자키 n(1부터)이 가리키는 칸. 1 = 기본 무기, 2 = 자유 칸, 3 이상 = 예약(칸이 늘면 그때 배정).
        // 칸이 비어 있으면 거짓 + EmptySlot — 손은 그대로 두고 "눌렀는데 아무 일도 없다"를 통지로 알린다.
        // 도구(빠루·락픽·가위)도 자유 칸에 있으면 들 수 있다 — 무기인지는 좌클릭 때 TryGetHeldWeapon이 가른다.
        public static bool TrySelectSlot(EquipmentInventory inventory, int actorId, int slotNumber,
            out HandSlot slot, out InputDenyReason reason)
        {
            if (inventory == null)
            {
                throw new ArgumentNullException(nameof(inventory));
            }
            switch (slotNumber)
            {
                case 1:
                    if (inventory.TryGetBasicWeapon(actorId, out _))
                    {
                        slot = HandSlot.BasicWeapon;
                        reason = InputDenyReason.None;
                        return true;
                    }
                    break;
                case 2:
                    if (inventory.TryGetDroppableItem(actorId, out _))
                    {
                        slot = HandSlot.FreeSlot;
                        reason = InputDenyReason.None;
                        return true;
                    }
                    break;
            }
            slot = HandSlot.BasicWeapon;
            reason = InputDenyReason.EmptySlot;
            return false;
        }

        // 함정 휠이 고른 종류를 손에 들 수 있는가. 보유 0이면 거짓 — 도둑·빈손 집주인·None이 전부 여기서
        // 걸리므로 역할 검사가 따로 필요 없다(호출자가 NoTrapCarried를 알린다).
        public static bool CanHoldTrap(TrapInventory traps, int actorId, TrapKind kind)
        {
            if (traps == null)
            {
                throw new ArgumentNullException(nameof(traps));
            }
            return kind != TrapKind.None && traps.CountOf(actorId, kind) > 0;
        }

        // 재고가 바뀐 뒤(드롭·자동 교환·설치 완료·이탈) 손이 아직 성립하는지. 자유 칸이 비면 기본 무기로,
        // 든 함정 종류가 떨어지면 다음 보유 종류로(뒤가 없으면 앞에서부터), 어느 종류도 없으면 기본 무기로.
        // heldKind는 결과 손이 함정일 때만 값이 남고 아니면 None이 된다. 매 틱 불러도 싸다(사전 조회 두 번).
        public static HandSlot Revalidate(EquipmentInventory inventory, TrapInventory traps, int actorId,
            HandSlot held, ref TrapKind heldKind)
        {
            if (inventory == null)
            {
                throw new ArgumentNullException(nameof(inventory));
            }
            if (traps == null)
            {
                throw new ArgumentNullException(nameof(traps));
            }
            switch (held)
            {
                case HandSlot.FreeSlot:
                    heldKind = TrapKind.None;
                    return inventory.TryGetDroppableItem(actorId, out _) ? HandSlot.FreeSlot : HandSlot.BasicWeapon;
                case HandSlot.Trap:
                    if (heldKind != TrapKind.None && traps.CountOf(actorId, heldKind) > 0)
                    {
                        return HandSlot.Trap;
                    }
                    TrapKind next = TrapSelection.NextCarriedKind(traps, actorId, heldKind);
                    if (next == TrapKind.None)
                    {
                        next = TrapSelection.NextCarriedKind(traps, actorId, TrapKind.None);
                    }
                    heldKind = next;
                    return next == TrapKind.None ? HandSlot.BasicWeapon : HandSlot.Trap;
                default:
                    heldKind = TrapKind.None;
                    return HandSlot.BasicWeapon;
            }
        }

        // 좌클릭이 쓸 무기. 기본 칸은 기본 무기(지급 전·이탈 뒤면 없음), 자유 칸은 무기일 때만, 함정은 없다 —
        // 거짓이면 호출자가 NoWeapon을 알린다.
        public static bool TryGetHeldWeapon(EquipmentInventory inventory, int actorId, HandSlot held, out EquipmentItem weapon)
        {
            if (inventory == null)
            {
                throw new ArgumentNullException(nameof(inventory));
            }
            switch (held)
            {
                case HandSlot.BasicWeapon:
                    return inventory.TryGetBasicWeapon(actorId, out weapon);
                case HandSlot.FreeSlot:
                    if (inventory.TryGetDroppableItem(actorId, out weapon) && WeaponUseRule.IsWeapon(weapon.Kind))
                    {
                        return true;
                    }
                    weapon = default;
                    return false;
                default:
                    weapon = default;
                    return false;
            }
        }
    }
}
