using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    // 드롭 키 한 번의 대상 조회 — 기본 무기는 절대 후보가 아니고, 자유 칸의 것만 나온다.
    public class EquipmentDropQueryTests
    {
        private const int ThiefA = 2;
        private const float MaxDist = 3f;

        private EquipmentInventory _inventory;

        [SetUp]
        public void SetUp()
        {
            RestraintLedger restraints = new RestraintLedger();
            MoneyBagLedger moneyBag = new MoneyBagLedger(restraints, new MoneyBagSettings(0.5f, MaxDist));
            CarSeats carSeats = new CarSeats(new CarEscapeSettings(2f, MaxDist, 4));
            _inventory = new EquipmentInventory(restraints, moneyBag, carSeats,
                new EquipmentInventorySettings(2, 0.5f, MaxDist, 4));
        }

        private static ActorSnapshot Thief() =>
            new ActorSnapshot(ThiefA, PlayerRole.Thief, 1f, true, IncapacitationKind.None, 100f);

        [Test]
        public void 아무것도_없으면_거짓()
        {
            Assert.That(_inventory.TryGetDroppableItem(ThiefA, out _), Is.False);
        }

        [Test]
        public void 기본_무기만_들었으면_거짓()
        {
            _inventory.GrantBasicWeapon(ThiefA, EquipmentKind.TaserGun);

            Assert.That(_inventory.TryGetDroppableItem(ThiefA, out _), Is.False);
        }

        [Test]
        public void 기본_무기와_가위를_들었으면_가위가_나온다()
        {
            _inventory.GrantBasicWeapon(ThiefA, EquipmentKind.TaserGun);
            EquipmentItem scissors = _inventory.CreateGroundItem(EquipmentKind.Scissors);
            _inventory.TryPickUp(Thief(), scissors.ItemId, false);

            Assert.That(_inventory.TryGetDroppableItem(ThiefA, out EquipmentItem item), Is.True);
            Assert.That(item.ItemId, Is.EqualTo(scissors.ItemId));
            Assert.That(item.Kind, Is.EqualTo(EquipmentKind.Scissors));
        }

        [Test]
        public void 조회한_것을_드롭하면_더는_나오지_않는다()
        {
            _inventory.GrantBasicWeapon(ThiefA, EquipmentKind.TaserGun);
            EquipmentItem pan = _inventory.CreateGroundItem(EquipmentKind.FryingPan);
            _inventory.TryPickUp(Thief(), pan.ItemId, false);
            _inventory.TryGetDroppableItem(ThiefA, out EquipmentItem item);

            EquipmentDropResult drop = _inventory.TryDrop(Thief(), item.Kind, true);

            Assert.That(drop.Allowed, Is.True);
            Assert.That(_inventory.TryGetDroppableItem(ThiefA, out _), Is.False);
        }
    }
}
