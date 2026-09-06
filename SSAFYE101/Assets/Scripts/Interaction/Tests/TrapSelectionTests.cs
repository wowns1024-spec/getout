using System;
using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // 재고 소진 뒤 손이 넘어갈 "다음 보유 종류"(TrapSelection) 단위 검증.
    public class TrapSelectionTests
    {
        private const int Homeowner = 1;

        [Test]
        public void Selection_NothingCarriedYieldsNone()
        {
            var inventory = new TrapInventory(28);

            Assert.That(TrapSelection.NextCarriedKind(inventory, Homeowner, TrapKind.None), Is.EqualTo(TrapKind.None));
            Assert.That(TrapSelection.NextCarriedKind(inventory, Homeowner, TrapKind.Lego), Is.EqualTo(TrapKind.None));
        }

        [Test]
        public void Selection_StartsAtFirstCarriedKind()
        {
            var inventory = new TrapInventory(28);
            inventory.Grant(Homeowner, TrapKind.Banana, 1);
            inventory.Grant(Homeowner, TrapKind.Slime, 1);

            Assert.That(TrapSelection.NextCarriedKind(inventory, Homeowner, TrapKind.None), Is.EqualTo(TrapKind.Banana));
        }

        [Test]
        public void Selection_SkipsKindsWithZeroCount()
        {
            var inventory = new TrapInventory(28);
            inventory.Grant(Homeowner, TrapKind.Lego, 1);
            inventory.Grant(Homeowner, TrapKind.Slime, 1);

            // 바나나가 0개라 레고 다음은 슬라임이다.
            Assert.That(TrapSelection.NextCarriedKind(inventory, Homeowner, TrapKind.Lego), Is.EqualTo(TrapKind.Slime));
        }

        [Test]
        public void Selection_AfterLastKindYieldsNone()
        {
            var inventory = new TrapInventory(28);
            inventory.Grant(Homeowner, TrapKind.Lego, 4);
            inventory.Grant(Homeowner, TrapKind.Banana, 4);
            inventory.Grant(Homeowner, TrapKind.Slime, 4);

            Assert.That(TrapSelection.NextCarriedKind(inventory, Homeowner, TrapKind.Lego), Is.EqualTo(TrapKind.Banana));
            Assert.That(TrapSelection.NextCarriedKind(inventory, Homeowner, TrapKind.Banana), Is.EqualTo(TrapKind.Slime));
            Assert.That(TrapSelection.NextCarriedKind(inventory, Homeowner, TrapKind.Slime), Is.EqualTo(TrapKind.None));
        }

        [Test]
        public void Selection_ContinuesPastExhaustedCurrentKind()
        {
            var inventory = new TrapInventory(28);
            inventory.Grant(Homeowner, TrapKind.Slime, 1);

            // 현재 종류(레고)를 방금 다 썼어도 그 다음부터 이어서 찾는다.
            Assert.That(TrapSelection.NextCarriedKind(inventory, Homeowner, TrapKind.Lego), Is.EqualTo(TrapKind.Slime));
        }

        [Test]
        public void Selection_IsPerOwner()
        {
            var inventory = new TrapInventory(28);
            inventory.Grant(Homeowner, TrapKind.Lego, 1);

            Assert.That(TrapSelection.NextCarriedKind(inventory, 2, TrapKind.None), Is.EqualTo(TrapKind.None));
        }

        [Test]
        public void Selection_RejectsNullInventory()
        {
            Assert.Throws<ArgumentNullException>(() => TrapSelection.NextCarriedKind(null, Homeowner, TrapKind.None));
        }
    }
}
