using System;
using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    // 손 선택 규칙(숫자키 무기 칸·함정 휠·재고 변화 뒤 재검증)의 단위 검증 — 키 배정 A안(2026-09-06).
    public class HandSelectionTests
    {
        private const int Homeowner = 1;
        private const int Thief = 2;
        private const float MaxDist = 3f;

        private EquipmentInventory _inventory;
        private TrapInventory _traps;

        [SetUp]
        public void SetUp()
        {
            var restraints = new RestraintLedger();
            var moneyBag = new MoneyBagLedger(restraints, new MoneyBagSettings(0.5f, MaxDist));
            var carSeats = new CarSeats(new CarEscapeSettings(2f, MaxDist, 4));
            _inventory = new EquipmentInventory(restraints, moneyBag, carSeats,
                new EquipmentInventorySettings(2, 0.5f, MaxDist, 4));
            _traps = new TrapInventory(28);
        }

        private static ActorSnapshot Actor(int id, PlayerRole role)
            => new ActorSnapshot(id, role, 1f, true, IncapacitationKind.None, 100f);

        private void PickUp(int actorId, PlayerRole role, EquipmentKind kind)
        {
            EquipmentItem item = _inventory.CreateGroundItem(kind);
            Assert.That(_inventory.TryPickUp(Actor(actorId, role), item.ItemId, false).Allowed, Is.True, $"{kind} 획득 전제");
        }

        // --- 숫자키 ---

        [Test]
        public void 숫자1_기본무기_지급_전에는_EmptySlot()
        {
            bool ok = HandSelection.TrySelectSlot(_inventory, Homeowner, 1, out _, out InputDenyReason reason);

            Assert.That(ok, Is.False);
            Assert.That(reason, Is.EqualTo(InputDenyReason.EmptySlot));
        }

        [Test]
        public void 숫자1_기본무기가_있으면_BasicWeapon()
        {
            _inventory.GrantBasicWeapon(Homeowner, EquipmentKind.TranquilizerGun);

            bool ok = HandSelection.TrySelectSlot(_inventory, Homeowner, 1, out HandSlot slot, out InputDenyReason reason);

            Assert.That(ok, Is.True);
            Assert.That(slot, Is.EqualTo(HandSlot.BasicWeapon));
            Assert.That(reason, Is.EqualTo(InputDenyReason.None));
        }

        [Test]
        public void 숫자2_자유칸이_비면_EmptySlot()
        {
            _inventory.GrantBasicWeapon(Thief, EquipmentKind.TaserGun);

            bool ok = HandSelection.TrySelectSlot(_inventory, Thief, 2, out _, out InputDenyReason reason);

            Assert.That(ok, Is.False);
            Assert.That(reason, Is.EqualTo(InputDenyReason.EmptySlot));
        }

        [Test]
        public void 숫자2_자유칸의_도구도_손에_든다_다만_무기는_아니다()
        {
            _inventory.GrantBasicWeapon(Thief, EquipmentKind.TaserGun);
            PickUp(Thief, PlayerRole.Thief, EquipmentKind.Crowbar);

            Assert.That(HandSelection.TrySelectSlot(_inventory, Thief, 2, out HandSlot slot, out _), Is.True);
            Assert.That(slot, Is.EqualTo(HandSlot.FreeSlot));
            Assert.That(HandSelection.TryGetHeldWeapon(_inventory, Thief, HandSlot.FreeSlot, out _), Is.False);
        }

        [Test]
        public void 숫자3_4_예약칸은_EmptySlot()
        {
            _inventory.GrantBasicWeapon(Homeowner, EquipmentKind.TranquilizerGun);

            Assert.That(HandSelection.TrySelectSlot(_inventory, Homeowner, 3, out _, out InputDenyReason r3), Is.False);
            Assert.That(HandSelection.TrySelectSlot(_inventory, Homeowner, 4, out _, out InputDenyReason r4), Is.False);
            Assert.That(r3, Is.EqualTo(InputDenyReason.EmptySlot));
            Assert.That(r4, Is.EqualTo(InputDenyReason.EmptySlot));
        }

        // --- 함정 휠 ---

        [Test]
        public void 함정_보유_0이면_못_들고_있으면_든다()
        {
            Assert.That(HandSelection.CanHoldTrap(_traps, Homeowner, TrapKind.Lego), Is.False);
            Assert.That(HandSelection.CanHoldTrap(_traps, Homeowner, TrapKind.None), Is.False);

            _traps.Grant(Homeowner, TrapKind.Lego, 1);

            Assert.That(HandSelection.CanHoldTrap(_traps, Homeowner, TrapKind.Lego), Is.True);
            Assert.That(HandSelection.CanHoldTrap(_traps, Homeowner, TrapKind.Banana), Is.False);
            Assert.That(HandSelection.CanHoldTrap(_traps, Thief, TrapKind.Lego), Is.False);
        }

        // --- 재검증 ---

        [Test]
        public void 재검증_자유칸을_떨구면_기본무기로_돌아간다()
        {
            _inventory.GrantBasicWeapon(Homeowner, EquipmentKind.TranquilizerGun);
            PickUp(Homeowner, PlayerRole.Homeowner, EquipmentKind.FryingPan);
            TrapKind kind = TrapKind.None;
            Assert.That(HandSelection.Revalidate(_inventory, _traps, Homeowner, HandSlot.FreeSlot, ref kind),
                Is.EqualTo(HandSlot.FreeSlot));

            _inventory.TryDrop(Actor(Homeowner, PlayerRole.Homeowner), EquipmentKind.FryingPan, true);
            Assert.That(_inventory.TryGetDroppableItem(Homeowner, out _), Is.False, "드롭 전제");

            Assert.That(HandSelection.Revalidate(_inventory, _traps, Homeowner, HandSlot.FreeSlot, ref kind),
                Is.EqualTo(HandSlot.BasicWeapon));
        }

        [Test]
        public void 재검증_든_종류가_떨어지면_다음_보유_종류로_넘어간다()
        {
            _traps.Grant(Homeowner, TrapKind.Lego, 1);
            _traps.Grant(Homeowner, TrapKind.Slime, 2);
            TrapKind kind = TrapKind.Lego;
            Assert.That(HandSelection.Revalidate(_inventory, _traps, Homeowner, HandSlot.Trap, ref kind), Is.EqualTo(HandSlot.Trap));
            Assert.That(kind, Is.EqualTo(TrapKind.Lego));

            _traps.TryConsume(Homeowner, TrapKind.Lego);

            Assert.That(HandSelection.Revalidate(_inventory, _traps, Homeowner, HandSlot.Trap, ref kind), Is.EqualTo(HandSlot.Trap));
            Assert.That(kind, Is.EqualTo(TrapKind.Slime));
        }

        [Test]
        public void 재검증_앞_순서_종류만_남아도_돌아서_찾는다()
        {
            _traps.Grant(Homeowner, TrapKind.Lego, 1);
            _traps.Grant(Homeowner, TrapKind.Slime, 1);
            TrapKind kind = TrapKind.Slime;
            _traps.TryConsume(Homeowner, TrapKind.Slime);

            Assert.That(HandSelection.Revalidate(_inventory, _traps, Homeowner, HandSlot.Trap, ref kind), Is.EqualTo(HandSlot.Trap));
            Assert.That(kind, Is.EqualTo(TrapKind.Lego));
        }

        [Test]
        public void 재검증_함정이_다_떨어지면_기본무기로_돌아간다()
        {
            _traps.Grant(Homeowner, TrapKind.Banana, 1);
            TrapKind kind = TrapKind.Banana;
            _traps.TryConsume(Homeowner, TrapKind.Banana);

            Assert.That(HandSelection.Revalidate(_inventory, _traps, Homeowner, HandSlot.Trap, ref kind), Is.EqualTo(HandSlot.BasicWeapon));
            Assert.That(kind, Is.EqualTo(TrapKind.None));
        }

        [Test]
        public void 재검증_기본무기_손은_늘_그대로다()
        {
            TrapKind kind = TrapKind.Lego;

            Assert.That(HandSelection.Revalidate(_inventory, _traps, Homeowner, HandSlot.BasicWeapon, ref kind), Is.EqualTo(HandSlot.BasicWeapon));
            Assert.That(kind, Is.EqualTo(TrapKind.None));
        }

        // --- 든 무기 ---

        [Test]
        public void 든무기_기본칸은_기본무기_자유칸은_무기일_때만_함정은_없다()
        {
            _inventory.GrantBasicWeapon(Homeowner, EquipmentKind.TranquilizerGun);
            PickUp(Homeowner, PlayerRole.Homeowner, EquipmentKind.FryingPan);

            Assert.That(HandSelection.TryGetHeldWeapon(_inventory, Homeowner, HandSlot.BasicWeapon, out EquipmentItem basic), Is.True);
            Assert.That(basic.Kind, Is.EqualTo(EquipmentKind.TranquilizerGun));
            Assert.That(basic.IsBasicIssue, Is.True);
            Assert.That(HandSelection.TryGetHeldWeapon(_inventory, Homeowner, HandSlot.FreeSlot, out EquipmentItem pan), Is.True);
            Assert.That(pan.Kind, Is.EqualTo(EquipmentKind.FryingPan));
            Assert.That(HandSelection.TryGetHeldWeapon(_inventory, Homeowner, HandSlot.Trap, out _), Is.False);
        }

        [Test]
        public void 든무기_지급_전_기본칸은_무기가_없다()
        {
            Assert.That(HandSelection.TryGetHeldWeapon(_inventory, Homeowner, HandSlot.BasicWeapon, out _), Is.False);
        }

        [Test]
        public void null_장부는_거부한다()
        {
            Assert.Throws<ArgumentNullException>(() => HandSelection.TrySelectSlot(null, Homeowner, 1, out _, out _));
            Assert.Throws<ArgumentNullException>(() => HandSelection.CanHoldTrap(null, Homeowner, TrapKind.Lego));
            Assert.Throws<ArgumentNullException>(() => HandSelection.TryGetHeldWeapon(null, Homeowner, HandSlot.BasicWeapon, out _));
            TrapKind kind = TrapKind.None;
            Assert.Throws<ArgumentNullException>(() => HandSelection.Revalidate(null, _traps, Homeowner, HandSlot.FreeSlot, ref kind));
            Assert.Throws<ArgumentNullException>(() => HandSelection.Revalidate(_inventory, null, Homeowner, HandSlot.Trap, ref kind));
        }
    }
}
