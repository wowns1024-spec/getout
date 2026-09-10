using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    public class LocalHoldAuthorityTests
    {
        [Test]
        public void TryBeginHold_FirstActor_Succeeds()
        {
            var authority = new LocalHoldAuthority();

            Assert.That(authority.TryBeginHold(new HoldRequest(1, 100)), Is.True);
        }

        [Test]
        public void TryBeginHold_SecondActorSameTarget_Fails()
        {
            var authority = new LocalHoldAuthority();
            authority.TryBeginHold(new HoldRequest(1, 100));

            Assert.That(authority.TryBeginHold(new HoldRequest(2, 100)), Is.False);
        }

        [Test]
        public void TryBeginHold_SameActorRetry_IsIdempotent()
        {
            var authority = new LocalHoldAuthority();
            authority.TryBeginHold(new HoldRequest(1, 100));

            Assert.That(authority.TryBeginHold(new HoldRequest(1, 100)), Is.True);
        }

        [Test]
        public void TryBeginHold_DifferentTargets_AreIndependent()
        {
            var authority = new LocalHoldAuthority();
            authority.TryBeginHold(new HoldRequest(1, 100));

            Assert.That(authority.TryBeginHold(new HoldRequest(2, 200)), Is.True);
        }

        [Test]
        public void ReleaseHold_ByOwner_FreesTargetForOthers()
        {
            var authority = new LocalHoldAuthority();
            authority.TryBeginHold(new HoldRequest(1, 100));
            authority.ReleaseHold(new HoldRequest(1, 100));

            Assert.That(authority.TryBeginHold(new HoldRequest(2, 100)), Is.True);
        }

        [Test]
        public void ReleaseHold_ByNonOwner_IsIgnored()
        {
            var authority = new LocalHoldAuthority();
            authority.TryBeginHold(new HoldRequest(1, 100));
            authority.ReleaseHold(new HoldRequest(2, 100));

            Assert.That(authority.TryBeginHold(new HoldRequest(2, 100)), Is.False);
            Assert.That(authority.ValidateCompletion(new HoldRequest(1, 100)), Is.True);
        }

        [Test]
        public void ValidateCompletion_WithoutReservation_Fails()
        {
            var authority = new LocalHoldAuthority();

            Assert.That(authority.ValidateCompletion(new HoldRequest(1, 100)), Is.False);
        }

        [Test]
        public void ValidateCompletion_ByNonOwner_Fails()
        {
            var authority = new LocalHoldAuthority();
            authority.TryBeginHold(new HoldRequest(1, 100));

            Assert.That(authority.ValidateCompletion(new HoldRequest(2, 100)), Is.False);
        }
    }
}
