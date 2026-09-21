using System;
using GetOut.Core;

namespace GetOut.Interaction
{
    // 손 선택의 순수 규칙 — 숫자키·함정 휠·재고 변화가 손(HandSlot)을 어떻게 바꾸는지.
    // 상태는 어댑터(InteractionInputRelay)가 복제해 들고, 여기는 계산만 한다(TrapSelection과 같은 문법).
    // 순수 계산이라 EditMode로 고정한다.
    public static class HandSelection
    {
        // 손을 바꿀 수 있는 상태인가 — 숫자키·함정 휠·집어넣기가 공통으로 지나는 문. 수면·행동 불가·기절·속박은
        // 원문이 "장비 사용"을 막으므로 손도 그대로 둔다(자는 집주인의 HUD에 설치 미리보기가 뜨지 않는다).
        // 재고 변화에 따른 자동 복귀(Revalidate)는 이 문을 지나지 않는다 — 그건 행위가 아니라 사실 정정이다.
        public static bool CanChangeHand(IIncapacitationSource incapacitation, RestraintLedger restraints, int actorId,
            out InputDenyReason reason)
        {
            if (incapacitation == null)
            {
                throw new ArgumentNullException(nameof(incapacitation));
            }
            if (restraints == null)
            {
                throw new ArgumentNullException(nameof(restraints));
            }
            if (incapacitation.TryGetIncapacitation(actorId, out IncapacitationKind kind) && kind != IncapacitationKind.None)
            {
                reason = InputDenyReason.ActorIncapacitated;
                return false;
            }
            if (restraints.IsRestrained(actorId))
            {
                reason = InputDenyReason.ActorRestrained;
                return false;
            }
            reason = InputDenyReason.None;
            return true;
        }

        // 숫자키 n(1부터)이 가리키는 칸. 1 = 기본 무기, 2 = 자유 칸, 3 이상 = 예약(칸이 늘면 그때 배정).
        // 도구(빠루·락픽·가위)도 자유 칸에 있으면 들 수 있다 — 무기인지는 좌클릭 때 TryGetHeldWeapon이 가른다.
        //
        // <b>자유 칸은 비어 있어도 고를 수 있다</b>(사용자 결정 2026-09-18: "빈 자유 칸도 그냥 선택되게
        // 해서 맨손인 걸 보여 줘야지"). 예전에는 비면 거짓 + EmptySlot 이라 손이 그대로였는데, 화면에
        // 아무 표시가 없으니 "2번이 안 눌린다"로 읽혔다. 이제 고르면 맨손이 되고, 그 맨손이 곧 대답이다.
        //
        // 기본 무기 칸(1)과 예약 칸(3·4)은 그대로 거짓 + EmptySlot 이다. 1번은 지급 전에 고를 것이
        // 없고 — 빈손은 2번이 맡는다 — 3·4 는 아직 아무 칸도 아니다.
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
                    slot = HandSlot.FreeSlot;
                    reason = InputDenyReason.None;
                    return true;
            }
            slot = HandSlot.BasicWeapon;
            reason = InputDenyReason.EmptySlot;
            return false;
        }

        // 함정 휠이 고른 종류를 손에 들 수 있는가(설치 확정도 같은 문을 지난다). 보유 0이면 NoTrapCarried —
        // 도둑·빈손 집주인·None이 전부 여기서 걸리므로 역할 검사가 따로 필요 없다. 보유해도 돈보따리 운반 중이면
        // CarryingMoneyBag — "돈보따리를 든 캐릭터는 … 일반 장비를 사용할 수 없다"(131행)를 함정 슬롯까지 넓혔다
        // (사용자 확정 2026-09-06). 설치 규칙(TrapPlacementRule)도 같은 조건을 다시 본다 — 여기는 손, 거기는 확정.
        public static bool CanHoldTrap(TrapInventory traps, MoneyBagLedger moneyBag, int actorId, TrapKind kind,
            out InputDenyReason reason)
        {
            if (traps == null)
            {
                throw new ArgumentNullException(nameof(traps));
            }
            if (moneyBag == null)
            {
                throw new ArgumentNullException(nameof(moneyBag));
            }
            if (kind == TrapKind.None || traps.CountOf(actorId, kind) <= 0)
            {
                reason = InputDenyReason.NoTrapCarried;
                return false;
            }
            if (moneyBag.CarrierId == actorId)
            {
                reason = InputDenyReason.CarryingMoneyBag;
                return false;
            }
            reason = InputDenyReason.None;
            return true;
        }

        // 재고·상태가 바뀐 뒤(드롭·자동 교환·설치 완료·이탈·돈보따리 획득) 손이 아직 성립하는지. 자유 칸이 비면
        // 기본 무기로, 돈보따리를 들면 함정 손은 기본 무기로(함정 슬롯 잠금), 든 함정 종류가 떨어지면 다음 보유
        // 종류로(뒤가 없으면 앞에서부터), 어느 종류도 없으면 기본 무기로.
        // heldKind는 결과 손이 함정일 때만 값이 남고 아니면 None이 된다. 매 틱 불러도 싸다(사전 조회 두어 번).
        public static HandSlot Revalidate(EquipmentInventory inventory, TrapInventory traps, MoneyBagLedger moneyBag,
            int actorId, HandSlot held, ref TrapKind heldKind)
        {
            if (inventory == null)
            {
                throw new ArgumentNullException(nameof(inventory));
            }
            if (traps == null)
            {
                throw new ArgumentNullException(nameof(traps));
            }
            if (moneyBag == null)
            {
                throw new ArgumentNullException(nameof(moneyBag));
            }
            switch (held)
            {
                case HandSlot.FreeSlot:
                    // <b>빈 자유 칸은 그대로 둔다 — 그 빈손이 대답이다</b>(사용자 지적 2026-09-19:
                    // "2번에 도구 칸 없을 시 2번 누름이 반영이 안 됨, 맨손이 떠야 하는데").
                    //
                    // 09-18 에 TrySelectSlot 만 고쳐서 반쪽이었다. 고를 수는 있게 됐는데 같은 틱의 재검증이
                    // 「비었으니 기본 무기로」 하고 되돌려, 2번을 눌러도 총이 그대로 손에 있었다.
                    //
                    // 그래서 자유 칸에서는 재검증이 손을 옮기지 않는다. 드롭으로 칸이 비어도 맨손으로
                    // 남는다 — 방금 내려놓은 손이 빈손인 것이 자연스럽고, 총이 필요하면 1번이 있다.
                    heldKind = TrapKind.None;
                    return HandSlot.FreeSlot;
                case HandSlot.Trap:
                    if (moneyBag.CarrierId == actorId)
                    {
                        heldKind = TrapKind.None;
                        return HandSlot.BasicWeapon;
                    }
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

        // 손 칸에 든 장비. 무기든 도구(빠루·가위·락픽)든 가리지 않는다 — 표시(손 모델)가 도구도 그려야 한다.
        // 좌클릭이 쓸 무기인지는 TryGetHeldWeapon이 따로 답한다.
        public static bool TryGetHeldItem(EquipmentInventory inventory, int actorId, HandSlot held, out EquipmentItem item)
        {
            if (inventory == null)
            {
                throw new ArgumentNullException(nameof(inventory));
            }
            switch (held)
            {
                case HandSlot.BasicWeapon:
                    return inventory.TryGetBasicWeapon(actorId, out item);
                case HandSlot.FreeSlot:
                    return inventory.TryGetDroppableItem(actorId, out item);
                default:
                    item = default;
                    return false;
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
