using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    // GAME_RULES 돈보따리 절의 소유권·드롭 조건 단위 검증.
    public class MoneyBagLedgerTests
    {
        private const int ThiefA = 1;
        private const int ThiefB = 2;
        private const int Homeowner = 9;
        private const float BlockSeconds = 0.5f;
        private const float MaxDist = 2f;

        private RestraintLedger _restraints;
        private MoneyBagLedger _bag;

        internal static MoneyBagSettings Settings() => new MoneyBagSettings(BlockSeconds, MaxDist);

        internal static ActorSnapshot Thief(
            int actorId,
            float distance = 1f,
            float atSeconds = 100f,
            IncapacitationKind incapacitation = IncapacitationKind.None) =>
            new ActorSnapshot(actorId, PlayerRole.Thief, distance, true, incapacitation, atSeconds);

        [SetUp]
        public void SetUp()
        {
            _restraints = new RestraintLedger();
            _bag = new MoneyBagLedger(_restraints, Settings());
        }

        [Test]
        public void Constructor_InvalidArguments_Throw()
        {
            Assert.Throws<System.ArgumentNullException>(() => new MoneyBagLedger(null, Settings()));
            Assert.Throws<System.ArgumentException>(() => new MoneyBagLedger(_restraints, default));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new MoneyBagSettings(-1f, MaxDist));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new MoneyBagSettings(BlockSeconds, 0f));
        }

        // "금고가 열리기 전에는 돈보따리를 획득할 수 없다"
        [Test]
        public void PickUp_BeforeSafeOpens_DeniesStillInSafe()
        {
            Assert.AreEqual(MoneyBagLocation.InSafe, _bag.Location);
            Assert.AreEqual(MoneyBagPickupDenyReason.StillInSafe, _bag.TryPickUp(Thief(ThiefA)).Reason);
        }

        // 금고에 다시 넣을 수는 없다 — 한 방향으로만 흐른다
        [Test]
        public void ReleaseFromSafe_IsOneWayAndIdempotent()
        {
            Assert.IsTrue(_bag.ReleaseFromSafe());
            Assert.AreEqual(MoneyBagLocation.OnGround, _bag.Location);
            Assert.IsFalse(_bag.ReleaseFromSafe());
            Assert.AreEqual(MoneyBagLocation.OnGround, _bag.Location);
        }

        [Test]
        public void PickUp_OnGround_TransfersOwnership()
        {
            _bag.ReleaseFromSafe();
            Assert.IsTrue(_bag.TryPickUp(Thief(ThiefA)).Allowed);
            Assert.AreEqual(MoneyBagLocation.Carried, _bag.Location);
            Assert.AreEqual(ThiefA, _bag.CarrierId);
        }

        // "여러 캐릭터가 동시에 요청하면 Host가 먼저 승인한 한 명에게만 소유권을 이전한다"
        [Test]
        public void PickUp_SameTick_OnlyFirstWins()
        {
            _bag.ReleaseFromSafe();
            Assert.IsTrue(_bag.TryPickUp(Thief(ThiefA)).Allowed);

            MoneyBagPickupResult second = _bag.TryPickUp(Thief(ThiefB));
            Assert.IsFalse(second.Allowed);
            Assert.AreEqual(MoneyBagPickupDenyReason.AlreadyCarried, second.Reason);
            Assert.AreEqual(ThiefA, _bag.CarrierId);
        }

        // "다른 캐릭터가 들고 있는 돈보따리를 직접 빼앗을 수 없다"
        [Test]
        public void PickUp_WhileCarried_CannotSteal()
        {
            _bag.ReleaseFromSafe();
            _bag.TryPickUp(Thief(ThiefA));
            Assert.AreEqual(MoneyBagPickupDenyReason.AlreadyCarried, _bag.TryPickUp(Thief(ThiefB, distance: 0.1f)).Reason);
        }

        [Test]
        public void PickUp_TooFar_Denies()
        {
            _bag.ReleaseFromSafe();
            Assert.AreEqual(MoneyBagPickupDenyReason.TooFar, _bag.TryPickUp(Thief(ThiefA, distance: MaxDist + 0.01f)).Reason);
            Assert.IsTrue(_bag.TryPickUp(Thief(ThiefA, distance: MaxDist)).Allowed);
        }

        // 수면·행동불가·기절은 모두 상호작용을 막는다
        [Test]
        public void PickUp_Incapacitated_Denies()
        {
            _bag.ReleaseFromSafe();
            Assert.AreEqual(
                MoneyBagPickupDenyReason.ActorIncapacitated,
                _bag.TryPickUp(Thief(ThiefA, incapacitation: IncapacitationKind.Asleep)).Reason);
        }

        // "속박된 도둑은 이동, 공격, 장비 사용, 상호작용을 할 수 없다"
        [Test]
        public void PickUp_Restrained_Denies()
        {
            _bag.ReleaseFromSafe();
            _restraints.Restrain(ThiefA);
            Assert.AreEqual(MoneyBagPickupDenyReason.ActorRestrained, _bag.TryPickUp(Thief(ThiefA)).Reason);
        }

        [Test]
        public void Drop_ByNonCarrier_Denies()
        {
            _bag.ReleaseFromSafe();
            _bag.TryPickUp(Thief(ThiefA));
            Assert.AreEqual(MoneyBagDropDenyReason.NotCarrier, _bag.TryDropVoluntarily(Thief(ThiefB), true).Reason);
            Assert.AreEqual(ThiefA, _bag.CarrierId);
        }

        // "유효한 위치를 확보할 수 없으면 요청을 거부하고 운반 상태를 유지한다"
        [Test]
        public void Drop_NoValidGround_KeepsCarrying()
        {
            _bag.ReleaseFromSafe();
            _bag.TryPickUp(Thief(ThiefA));

            MoneyBagDropResult result = _bag.TryDropVoluntarily(Thief(ThiefA), hasValidGroundSpot: false);
            Assert.IsFalse(result.Allowed);
            Assert.AreEqual(MoneyBagDropDenyReason.NoValidGround, result.Reason);
            Assert.AreEqual(MoneyBagLocation.Carried, _bag.Location);
            Assert.AreEqual(ThiefA, _bag.CarrierId);
        }

        // "자발적으로 내려놓은 캐릭터는 정확히 0.5초 동안 다시 획득할 수 없다"
        [Test]
        public void Drop_ThenRepickup_BlockedForDropperUntilExactly()
        {
            _bag.ReleaseFromSafe();
            _bag.TryPickUp(Thief(ThiefA, atSeconds: 100f));
            Assert.IsTrue(_bag.TryDropVoluntarily(Thief(ThiefA, atSeconds: 100f), true).Allowed);

            // 금지 구간 안 — 정확히 0.5초 직전까지 막힌다
            Assert.AreEqual(
                MoneyBagPickupDenyReason.RepickupBlocked,
                _bag.TryPickUp(Thief(ThiefA, atSeconds: 100.49f)).Reason);

            // 정확히 0.5초 시점은 허용 (금지는 그 앞까지)
            Assert.IsTrue(_bag.TryPickUp(Thief(ThiefA, atSeconds: 100.5f)).Allowed);
        }

        // "다른 유효 캐릭터의 즉시 획득은 막지 않는다"
        [Test]
        public void Drop_OtherActorCanPickUpImmediately()
        {
            _bag.ReleaseFromSafe();
            _bag.TryPickUp(Thief(ThiefA, atSeconds: 100f));
            _bag.TryDropVoluntarily(Thief(ThiefA, atSeconds: 100f), true);

            Assert.IsTrue(_bag.TryPickUp(Thief(ThiefB, atSeconds: 100f)).Allowed);
            Assert.AreEqual(ThiefB, _bag.CarrierId);
        }

        // 금지는 내려놓은 그 사람 것이다 — 동료가 한 번 집었다 놓아도 풀리지 않는다.
        // 풀린다면 A가 내려놓고 B가 줍고 놓기만 해도 0.5초를 통째로 건너뛴다.
        [Test]
        public void RepickupBlock_SurvivesAnotherActorPickingUpAndDropping()
        {
            _bag.ReleaseFromSafe();
            _bag.TryPickUp(Thief(ThiefA, atSeconds: 100f));
            Assert.IsTrue(_bag.TryDropVoluntarily(Thief(ThiefA, atSeconds: 100f), true).Allowed);

            // 동료가 주웠다가 테이저에 맞아 떨어뜨린다
            Assert.IsTrue(_bag.TryPickUp(Thief(ThiefB, atSeconds: 100.05f)).Allowed);
            Assert.IsTrue(_bag.ForceDrop(ThiefB, MoneyBagDropCause.Tasered));

            // A의 금지는 그대로 살아 있다
            Assert.AreEqual(
                MoneyBagPickupDenyReason.RepickupBlocked,
                _bag.TryPickUp(Thief(ThiefA, atSeconds: 100.15f)).Reason);
            // 시한이 지나면 자연히 풀린다
            Assert.IsTrue(_bag.TryPickUp(Thief(ThiefA, atSeconds: 100.5f)).Allowed);
        }

        // 동료가 자발적으로 내려놓아도 A의 금지가 살아 있다 (금지는 사람별로 갈린다)
        [Test]
        public void RepickupBlock_IsPerActor()
        {
            _bag.ReleaseFromSafe();
            _bag.TryPickUp(Thief(ThiefA, atSeconds: 100f));
            _bag.TryDropVoluntarily(Thief(ThiefA, atSeconds: 100f), true);

            Assert.IsTrue(_bag.TryPickUp(Thief(ThiefB, atSeconds: 100.05f)).Allowed);
            Assert.IsTrue(_bag.TryDropVoluntarily(Thief(ThiefB, atSeconds: 100.1f), true).Allowed);

            // 이제 금지는 B에게 걸리고, A는 자기 시한이 남아 있으면 여전히 막힌다
            Assert.AreEqual(
                MoneyBagPickupDenyReason.RepickupBlocked,
                _bag.TryPickUp(Thief(ThiefB, atSeconds: 100.3f)).Reason);
            Assert.IsTrue(_bag.TryPickUp(Thief(ThiefA, atSeconds: 100.6f)).Allowed);
        }

        // 강제 드롭에는 재획득 금지가 걸리지 않는다 — 원문이 그 금지를 자발에만 건다
        [Test]
        public void ForceDrop_NoRepickupBlock()
        {
            _bag.ReleaseFromSafe();
            _bag.TryPickUp(Thief(ThiefA, atSeconds: 100f));

            Assert.IsTrue(_bag.ForceDrop(ThiefA, MoneyBagDropCause.Trap));
            Assert.AreEqual(MoneyBagLocation.OnGround, _bag.Location);
            Assert.AreEqual(0, _bag.CarrierId);
            Assert.IsTrue(_bag.TryPickUp(Thief(ThiefA, atSeconds: 100f)).Allowed);
        }

        [Test]
        public void ForceDrop_ByNonCarrier_DoesNothing()
        {
            _bag.ReleaseFromSafe();
            _bag.TryPickUp(Thief(ThiefA));
            Assert.IsFalse(_bag.ForceDrop(ThiefB, MoneyBagDropCause.KnockedOut));
            Assert.AreEqual(ThiefA, _bag.CarrierId);
        }

        // 자발적 드롭을 강제 드롭 입구로 처리하면 재획득 금지가 조용히 사라진다
        [Test]
        public void ForceDrop_WithVoluntaryCause_Throws()
        {
            _bag.ReleaseFromSafe();
            _bag.TryPickUp(Thief(ThiefA));
            Assert.Throws<System.ArgumentException>(() => _bag.ForceDrop(ThiefA, MoneyBagDropCause.Voluntary));
        }

        // 하수구 반출 — 나가는 도둑 본인이 들고 있으면 반출
        [Test]
        public void Extract_BySewerEscapee_MarksExtracted()
        {
            _bag.ReleaseFromSafe();
            _bag.TryPickUp(Thief(ThiefA));

            Assert.IsTrue(_bag.TryExtractCarriedBy(ThiefA));
            Assert.IsTrue(_bag.IsExtracted);
            Assert.AreEqual(MoneyBagLocation.Extracted, _bag.Location);
            Assert.AreEqual(0, _bag.CarrierId);
        }

        [Test]
        public void Extract_ByNonCarrier_DoesNothing()
        {
            _bag.ReleaseFromSafe();
            _bag.TryPickUp(Thief(ThiefA));
            Assert.IsFalse(_bag.TryExtractCarriedBy(ThiefB));
            Assert.IsFalse(_bag.IsExtracted);
        }

        // 반출은 승패의 근거라 되돌아가지 않는다
        [Test]
        public void Extract_IsFinal()
        {
            _bag.ReleaseFromSafe();
            _bag.TryPickUp(Thief(ThiefA));
            _bag.TryExtractCarriedBy(ThiefA);

            Assert.AreEqual(MoneyBagPickupDenyReason.AlreadyExtracted, _bag.TryPickUp(Thief(ThiefB)).Reason);
            Assert.IsFalse(_bag.ReleaseFromSafe());
            Assert.IsFalse(_bag.ForceDrop(ThiefA, MoneyBagDropCause.KnockedOut));
            Assert.IsTrue(_bag.IsExtracted);
        }

        [Test]
        public void ExtractAny_NullList_Throws()
        {
            Assert.Throws<System.ArgumentNullException>(() => _bag.TryExtractCarriedByAny(null));
        }

        // 집주인도 떨어진 돈보따리를 들어 옮길 수 있다
        [Test]
        public void PickUp_ByHomeowner_Allowed()
        {
            _bag.ReleaseFromSafe();
            ActorSnapshot owner = new ActorSnapshot(Homeowner, PlayerRole.Homeowner, 1f, true, IncapacitationKind.None, 100f);

            Assert.IsTrue(_bag.TryPickUp(owner).Allowed);
            Assert.AreEqual(Homeowner, _bag.CarrierId);
            Assert.IsTrue(_bag.TryDropVoluntarily(owner, true).Allowed);
        }
    }
}
