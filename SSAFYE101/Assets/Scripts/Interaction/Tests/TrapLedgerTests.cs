using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    // 함정 재고·설치 장부·정의 카탈로그의 단위 검증.
    public class TrapLedgerTests
    {
        private const int Homeowner = 9;

        [Test]
        public void Inventory_GrantStopsAtLimit()
        {
            var inventory = new TrapInventory(4);
            // "준비 시간에 집주인에게 레고 함정 4개를 지급한다" / "소지 한도는 4개"
            Assert.AreEqual(4, inventory.Grant(Homeowner, TrapKind.Lego, 4));
            Assert.IsTrue(inventory.IsFull(Homeowner));
            // 한도 도달 후 추가 획득은 거부 — 함정 슬롯은 자동 교환 대상이 아니다
            Assert.AreEqual(0, inventory.Grant(Homeowner, TrapKind.Lego, 2));
            Assert.IsFalse(inventory.TryStore(Homeowner, TrapKind.Lego));
            Assert.AreEqual(4, inventory.CountOf(Homeowner, TrapKind.Lego));
        }

        [Test]
        public void Inventory_ConsumeAndStoreRoundTrip()
        {
            var inventory = new TrapInventory(4);
            inventory.Grant(Homeowner, TrapKind.Lego, 1);

            Assert.IsTrue(inventory.TryConsume(Homeowner, TrapKind.Lego));
            Assert.AreEqual(0, inventory.CountOf(Homeowner, TrapKind.Lego));
            // 없는 수량은 소모되지 않는다 (이중 소모 방지)
            Assert.IsFalse(inventory.TryConsume(Homeowner, TrapKind.Lego));

            Assert.IsTrue(inventory.TryStore(Homeowner, TrapKind.Lego));
            Assert.AreEqual(1, inventory.CountOf(Homeowner, TrapKind.Lego));
        }

        [Test]
        public void Inventory_CountsPerOwner()
        {
            var inventory = new TrapInventory(4);
            inventory.Grant(Homeowner, TrapKind.Lego, 4);
            // 재고는 소유자별로 갈린다 — 남의 슬롯이 내 한도에 섞이지 않는다
            Assert.AreEqual(0, inventory.CountOf(3, TrapKind.Lego));
            Assert.AreEqual(0, inventory.TotalCount(3));
            Assert.IsFalse(inventory.IsFull(3));
            Assert.AreEqual(4, inventory.TotalCount(Homeowner));
        }

        [Test]
        public void Inventory_RejectsInvalidArguments()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new TrapInventory(0));
            var inventory = new TrapInventory(4);
            Assert.Throws<System.ArgumentException>(() => inventory.TryStore(Homeowner, TrapKind.None));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => inventory.Grant(Homeowner, TrapKind.Lego, -1));
        }

        [Test]
        public void PlacementLedger_HonorsActiveLimit()
        {
            var ledger = new TrapPlacementLedger(6);
            for (int i = 0; i < 6; i++)
            {
                Assert.AreNotEqual(0, ledger.Place(Homeowner, TrapKind.Lego, 0));
            }
            Assert.IsTrue(ledger.IsFull);
            // 한도를 넘긴 등록은 0 — 장부가 마지막 방어선이다
            Assert.AreEqual(0, ledger.Place(Homeowner, TrapKind.Lego, 0));
            Assert.AreEqual(6, ledger.Count);
        }

        [Test]
        public void PlacementLedger_IdsAreUniqueAndNonZero()
        {
            var ledger = new TrapPlacementLedger(6);
            int first = ledger.Place(Homeowner, TrapKind.Lego, 0);
            int second = ledger.Place(Homeowner, TrapKind.Lego, 0);
            Assert.AreNotEqual(0, first);
            Assert.AreNotEqual(first, second);

            // 제거해도 id를 재사용하지 않는다 — 사라진 함정을 가리키던 요청이 새 함정에 붙지 않게
            Assert.IsTrue(ledger.Remove(first));
            int third = ledger.Place(Homeowner, TrapKind.Lego, 0);
            Assert.AreNotEqual(first, third);
            Assert.AreNotEqual(second, third);
        }

        [Test]
        public void PlacementLedger_MarkArmedIsIdempotent()
        {
            var ledger = new TrapPlacementLedger(6);
            int id = ledger.Place(Homeowner, TrapKind.Lego, 0);
            Assert.IsTrue(ledger.TryGet(id, out TrapPlacement placement));
            Assert.AreEqual(TrapPlacementState.Arming, placement.State);

            Assert.IsTrue(ledger.MarkArmed(id));
            Assert.IsTrue(ledger.TryGet(id, out placement));
            Assert.AreEqual(TrapPlacementState.Active, placement.State);

            Assert.IsFalse(ledger.MarkArmed(id));
            Assert.IsFalse(ledger.MarkArmed(999));
        }

        [Test]
        public void PlacementLedger_RemoveIsIdempotent()
        {
            var ledger = new TrapPlacementLedger(6);
            int id = ledger.Place(Homeowner, TrapKind.Lego, 0);
            Assert.IsTrue(ledger.Remove(id));
            Assert.IsFalse(ledger.Remove(id));
        }

        [Test]
        public void Catalog_LooksUpDefinitions()
        {
            var catalog = new TrapCatalog();
            TrapDefinition lego = TrapPlacementRuleTests.LegoDefinition();
            catalog.Register(in lego);

            Assert.IsTrue(catalog.TryGet(TrapKind.Lego, out TrapDefinition found));
            Assert.AreEqual(0.75f, found.DetectionRadius);
            Assert.AreEqual(1f, found.ArmingSeconds);
            // 레고 효과 축: 피해 0, 둔화 30%, 3초, 기절 없음, 돈보따리 드롭, 발동 시 소모
            Assert.AreEqual(0f, found.OnTrigger.Damage);
            Assert.AreEqual(0.7f, found.OnTrigger.MoveSpeedMultiplier);
            Assert.AreEqual(3f, found.OnTrigger.EffectSeconds);
            Assert.AreEqual(IncapacitationKind.None, found.OnTrigger.IncapacitationOnTrigger);
            Assert.IsTrue(found.OnTrigger.DropsMoneyBag);
            Assert.IsTrue(found.OnTrigger.ConsumedOnTrigger);

            Assert.IsFalse(catalog.TryGet(TrapKind.None, out _));
        }

        [Test]
        public void Catalog_RejectsDuplicateAndDefault()
        {
            var catalog = new TrapCatalog();
            TrapDefinition lego = TrapPlacementRuleTests.LegoDefinition();
            catalog.Register(in lego);
            Assert.Throws<System.ArgumentException>(() => catalog.Register(in lego));

            TrapDefinition empty = default;
            Assert.Throws<System.ArgumentException>(() => catalog.Register(in empty));
            Assert.Throws<System.Collections.Generic.KeyNotFoundException>(() => catalog.Get(TrapKind.None));
        }

        [Test]
        public void Definition_RejectsInvalidValues()
        {
            TrapEffect effect = TrapPlacementRuleTests.LegoDefinition().OnTrigger;
            Assert.Throws<System.ArgumentException>(
                () => new TrapDefinition(TrapKind.None, 0.75f, TrapSurfaceKind.All, 1f, effect));
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => new TrapDefinition(TrapKind.Lego, 0f, TrapSurfaceKind.All, 1f, effect));
            Assert.Throws<System.ArgumentException>(
                () => new TrapDefinition(TrapKind.Lego, 0.75f, TrapSurfaceKind.None, 1f, effect));
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => new TrapDefinition(TrapKind.Lego, 0.75f, TrapSurfaceKind.All, -1f, effect));
        }

        // 채워지지 않은 효과 블록(default)은 이동속도 배수 0 = 완전 이동 불가 함정이 된다.
        // 중립값은 1이므로 정의가 그대로 받아들이면 안 된다.
        [Test]
        public void Definition_RejectsDefaultEffect()
        {
            Assert.Throws<System.ArgumentException>(
                () => new TrapDefinition(TrapKind.Lego, 0.75f, TrapSurfaceKind.All, 1f, default));
        }

        // 주먹 기계 — 벽에서 바깥으로 미는 첫 종류. 원점이 함정 자리여야 그 방향이 나온다.
        [Test]
        public void Definition_PunchPushesFromTrapAndHasNoLingering()
        {
            TrapEffect punch = new TrapEffect(
                true, 1f, 0f, IncapacitationKind.None, 0f, true, false,
                knockbackDistanceMeters: 4.5f,
                knockbackOrigin: TrapKnockbackOrigin.TrapPosition);
            TrapDefinition def = new TrapDefinition(
                TrapKind.Punch, 1.2f,
                TrapSurfaceKind.Wall | TrapSurfaceKind.FurnitureSide, 1f, punch);

            // 벽·가구 측면에만 붙는다 — 바닥은 거부해야 벽 함정의 뜻이 산다.
            Assert.IsTrue(def.Allows(TrapSurfaceKind.Wall));
            Assert.IsTrue(def.Allows(TrapSurfaceKind.FurnitureSide));
            Assert.IsFalse(def.Allows(TrapSurfaceKind.Floor));
            Assert.IsFalse(def.Allows(TrapSurfaceKind.Ceiling));

            // 원점이 진행 방향 반대면 벽을 따라 앞으로 미끄러져 벽 함정이 아니게 된다.
            Assert.AreEqual(TrapKnockbackOrigin.TrapPosition, def.OnTrigger.KnockbackOrigin);
            // 기절을 주지 않는다 — 밀려난 곳이 값이라 기절까지 주면 그 조합을 볼 수 없다.
            Assert.AreEqual(IncapacitationKind.None, def.OnTrigger.IncapacitationOnTrigger);
            // 팔이 들어간 뒤 같은 자리에 서 있어도 다시 맞지 않는다.
            Assert.IsFalse(def.HasLingering);
        }

        [Test]
        public void Effect_RejectsInvalidValues()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => new TrapEffect(true, 0f, 3f, IncapacitationKind.None, 0f, true, true));
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => new TrapEffect(true, 0.7f, -1f, IncapacitationKind.None, 0f, true, true));
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => new TrapEffect(true, 0.7f, 3f, IncapacitationKind.None, -1f, true, true));
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => new TrapEffect(true, 0.7f, 3f, IncapacitationKind.None, 0f, true, true, knockbackDistanceMeters: -1f));

            // 둔화가 없는 함정(배수 1)은 정상 — 정보만 만드는 함정이 있을 수 있다
            Assert.DoesNotThrow(
                () => new TrapEffect(true, 1f, 0f, IncapacitationKind.None, 0f, false, true));
        }

        // 넉백 축 — 중립값 0이 기본이라 기존 정의는 무변경으로 성립하고,
        // 값을 준 정의만 그 값을 나른다.
        [Test]
        public void Effect_CarriesKnockbackAndDropSpot()
        {
            TrapEffect lego = TrapPlacementRuleTests.LegoDefinition().OnTrigger;
            Assert.AreEqual(0f, lego.KnockbackDistanceMeters);

            TrapEffect banana = new TrapEffect(
                true, 1f, 0f, IncapacitationKind.None, 0f, true, true,
                knockbackDistanceMeters: 2f);
            Assert.AreEqual(2f, banana.KnockbackDistanceMeters);
            // 적지 않으면 바나나의 방식 — 기존 정의가 무변경으로 같은 동작을 낸다.
            Assert.AreEqual(TrapKnockbackOrigin.VictimMotion, banana.KnockbackOrigin);
            Assert.AreEqual(TrapKnockbackOrigin.VictimMotion, lego.KnockbackOrigin);

            // 보따리 자리도 값이다. 적지 않으면 맞은 사람 발밑 — 벽·천장에 붙은 종류도
            // 이것으로 해결된다(보따리는 함정에 붙는 것이 아니라 사람에게서 떨어진다).
            Assert.AreEqual(TrapMoneyBagDropSpot.VictimFeet, lego.MoneyBagDropSpot);
            Assert.AreEqual(TrapMoneyBagDropSpot.VictimFeet, banana.MoneyBagDropSpot);

            // 바닥이 꺼지는 종류만 테두리에 남긴다 — 운반자와 화물을 떼어 놓는 것이
            // 그 함정의 고유값이다.
            TrapEffect collapse = new TrapEffect(
                true, 1f, 0f, IncapacitationKind.None, 0f, true, false,
                moneyBagDropSpot: TrapMoneyBagDropSpot.HoleEdge);
            Assert.AreEqual(TrapMoneyBagDropSpot.HoleEdge, collapse.MoneyBagDropSpot);

            // 가려던 방향의 반대로 미는 종류 — 원점이 피해자 앞쪽이다. 바나나와 부호만
            // 반대인데 축이 갈린다(제동 상실 / 진행 차단).
            TrapEffect blockPush = new TrapEffect(
                true, 1f, 0f, IncapacitationKind.None, 0f, true, false,
                knockbackDistanceMeters: 6f,
                knockbackOrigin: TrapKnockbackOrigin.VictimMotionAhead);
            Assert.AreEqual(TrapKnockbackOrigin.VictimMotionAhead, blockPush.KnockbackOrigin);

            // 벽에 붙는 종류는 함정 자리에서 밀어낸다 — 원점이 곧 방향이다.
            TrapEffect wallPush = new TrapEffect(
                true, 1f, 0f, IncapacitationKind.None, 0f, true, false,
                knockbackDistanceMeters: 3f,
                knockbackOrigin: TrapKnockbackOrigin.TrapPosition);
            Assert.AreEqual(TrapKnockbackOrigin.TrapPosition, wallPush.KnockbackOrigin);
        }

        [Test]
        public void Definition_AllowsOnlyListedSurfaces()
        {
            TrapDefinition floorOnly = TrapPlacementRuleTests.LegoDefinition(TrapSurfaceKind.Floor | TrapSurfaceKind.Stairs);
            Assert.IsTrue(floorOnly.Allows(TrapSurfaceKind.Floor));
            Assert.IsTrue(floorOnly.Allows(TrapSurfaceKind.Stairs));
            Assert.IsFalse(floorOnly.Allows(TrapSurfaceKind.Wall));
            // 분류가 없는 표면은 어떤 정의도 받지 않는다
            Assert.IsFalse(floorOnly.Allows(TrapSurfaceKind.None));
            Assert.IsFalse(TrapPlacementRuleTests.LegoDefinition().Allows(TrapSurfaceKind.None));
        }
    }
}
