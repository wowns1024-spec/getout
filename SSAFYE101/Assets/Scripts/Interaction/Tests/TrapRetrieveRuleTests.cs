using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    // GAME_RULES 함정 운용 절의 회수 조건 단위 검증.
    public class TrapRetrieveRuleTests
    {
        private const int Homeowner = 9;
        private const int OtherActor = 7;
        private const float MaxDist = 3f;
        private const int MaxCarried = 4;
        private const int MaxActive = 6;

        private TrapPlacementLedger _placements;
        private TrapInventory _inventory;
        private int _placementId;
        private TrapRetrieveRule _rule;

        [SetUp]
        public void SetUp()
        {
            _placements = new TrapPlacementLedger(MaxActive);
            _inventory = new TrapInventory(MaxCarried);
            // 4개를 지급받아 하나를 이미 설치한 상태 — 손에 3개, 맵에 1개
            _inventory.Grant(Homeowner, TrapKind.Lego, 4);
            Assert.IsTrue(_inventory.TryConsume(Homeowner, TrapKind.Lego));
            _placementId = _placements.Place(Homeowner, TrapKind.Lego, 0);
            _rule = new TrapRetrieveRule(_placements, _inventory, _placementId, TrapPlacementRuleTests.Settings());
        }

        private static ActorSnapshot Owner(
            int actorId = Homeowner,
            float distance = 1f,
            IncapacitationKind incapacitation = IncapacitationKind.None,
            PlayerRole role = PlayerRole.Homeowner,
            bool lineOfSight = true) =>
            new ActorSnapshot(actorId, role, distance, lineOfSight, incapacitation, 100f);

        [Test]
        public void HoldSeconds_MatchesSettings()
        {
            // "정확히 1초 동안 회수 상호작용을 완료하면 인벤토리로 돌아온다"
            Assert.AreEqual(1f, _rule.HoldSeconds);
        }

        [Test]
        public void Constructor_InvalidArguments_Throw()
        {
            TrapPlacementSettings settings = TrapPlacementRuleTests.Settings();
            Assert.Throws<System.ArgumentNullException>(
                () => new TrapRetrieveRule(null, _inventory, _placementId, settings));
            Assert.Throws<System.ArgumentNullException>(
                () => new TrapRetrieveRule(_placements, null, _placementId, settings));
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => new TrapRetrieveRule(_placements, _inventory, 0, settings));
            Assert.Throws<System.ArgumentException>(
                () => new TrapRetrieveRule(_placements, _inventory, _placementId, default));
        }

        [Test]
        public void CanBegin_OwnerNearby_Allows()
        {
            Assert.IsTrue(_rule.CanBegin(Owner()).Allowed);
        }

        // 벽 너머 회수 방지 — 회수는 조준 지점 공급자가 없어 거리만으로는 벽 반대편에서도 성립한다
        [Test]
        public void CanBegin_NoLineOfSight_Denies()
        {
            Assert.AreEqual(HoldDenyReason.NoLineOfSight, _rule.CanBegin(Owner(lineOfSight: false)).Reason);
        }

        // 시야는 시작 조건에만 둔다 (하수구·구조·케이블타이와 같은 기준)
        [Test]
        public void CanContinue_NoLineOfSight_StillAllows()
        {
            Assert.IsTrue(_rule.CanContinue(Owner(lineOfSight: false)).Allowed);
        }

        [Test]
        public void CanBegin_Thief_DeniesWrongRole()
        {
            Assert.AreEqual(HoldDenyReason.WrongRole, _rule.CanBegin(Owner(role: PlayerRole.Thief)).Reason);
        }

        // 설치자와 소유권은 원래 집주인으로 유지된다
        [Test]
        public void CanBegin_NotOwner_DeniesNotTrapOwner()
        {
            Assert.AreEqual(HoldDenyReason.NotTrapOwner, _rule.CanBegin(Owner(actorId: OtherActor)).Reason);
        }

        // 발동해 소모됐거나 부모와 함께 소멸한 함정 — 진행 중이던 회수는 취소된다
        [Test]
        public void CanContinue_PlacementGone_DeniesTargetAlreadyUsed()
        {
            Assert.IsTrue(_placements.Remove(_placementId));
            Assert.AreEqual(HoldDenyReason.TargetAlreadyUsed, _rule.CanContinue(Owner()).Reason);
        }

        [Test]
        public void CanContinue_OutOfRange_DeniesTooFar()
        {
            // "부모의 움직임으로 유효 거리를 벗어나면 회수를 취소하고 진행도를 초기화한다"
            Assert.AreEqual(HoldDenyReason.TooFar, _rule.CanContinue(Owner(distance: MaxDist + 0.01f)).Reason);
        }

        [Test]
        public void CanContinue_Incapacitated_Denies()
        {
            Assert.AreEqual(
                HoldDenyReason.ActorIncapacitated,
                _rule.CanContinue(Owner(incapacitation: IncapacitationKind.KnockedOut)).Reason);
        }

        // 소지 한도가 가득 차면 돌려받을 자리가 없다 — 홀드를 시작하기 전에 막는다
        [Test]
        public void CanBegin_SlotFull_DeniesTrapSlotFull()
        {
            Assert.IsTrue(_inventory.TryStore(Homeowner, TrapKind.Lego)); // 손에 4개
            Assert.AreEqual(HoldDenyReason.TrapSlotFull, _rule.CanBegin(Owner()).Reason);
        }

        [Test]
        public void TryCompleteRetrieve_Valid_ReturnsExactlyOneAndRemoves()
        {
            Assert.IsTrue(_rule.TryCompleteRetrieve(Owner()));
            Assert.AreEqual(4, _inventory.CountOf(Homeowner, TrapKind.Lego));
            Assert.AreEqual(0, _placements.Count);
            Assert.IsFalse(_placements.TryGet(_placementId, out _));
        }

        [Test]
        public void TryCompleteRetrieve_InvalidAtCompletion_ReturnsNothing()
        {
            Assert.IsFalse(_rule.TryCompleteRetrieve(Owner(distance: MaxDist + 1f)));
            Assert.AreEqual(3, _inventory.CountOf(Homeowner, TrapKind.Lego));
            Assert.AreEqual(1, _placements.Count);
        }

        // 이미 사라진 함정은 재고를 늘리지 않는다 (유령 반환 방지)
        [Test]
        public void TryCompleteRetrieve_PlacementGone_ReturnsNothing()
        {
            Assert.IsTrue(_placements.Remove(_placementId));
            Assert.IsFalse(_rule.TryCompleteRetrieve(Owner()));
            Assert.AreEqual(3, _inventory.CountOf(Homeowner, TrapKind.Lego));
        }

        // 준비 상태든 활성 상태든 발동 전이라면 회수할 수 있다
        [Test]
        public void TryCompleteRetrieve_ArmedPlacement_Succeeds()
        {
            Assert.IsTrue(_placements.MarkArmed(_placementId));
            Assert.IsTrue(_rule.TryCompleteRetrieve(Owner()));
            Assert.AreEqual(4, _inventory.CountOf(Homeowner, TrapKind.Lego));
        }
    }
}
