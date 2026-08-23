using System;
using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    public class HoldInteractionTrackerTests
    {
        private static readonly HoldRequest Thief1Sewer = new HoldRequest(actorId: 1, targetId: 100);

        private static HoldInteractionTracker NewTracker(out LocalHoldAuthority authority)
        {
            authority = new LocalHoldAuthority();
            return new HoldInteractionTracker(authority);
        }

        [Test]
        public void TryStart_FromIdle_EntersHolding()
        {
            var tracker = NewTracker(out _);

            Assert.That(tracker.TryStart(Thief1Sewer, 2f), Is.True);
            Assert.That(tracker.State, Is.EqualTo(HoldState.Holding));
            Assert.That(tracker.Progress01, Is.EqualTo(0f));
        }

        [Test]
        public void TryStart_WhileHolding_IsRejected()
        {
            var tracker = NewTracker(out _);
            tracker.TryStart(Thief1Sewer, 2f);

            Assert.That(tracker.TryStart(Thief1Sewer, 2f), Is.False);
            Assert.That(tracker.State, Is.EqualTo(HoldState.Holding));
        }

        [Test]
        public void TryStart_NonPositiveDuration_Throws()
        {
            var tracker = NewTracker(out _);

            Assert.Throws<ArgumentOutOfRangeException>(() => tracker.TryStart(Thief1Sewer, 0f));
        }

        [Test]
        public void Tick_BeforeRequiredSeconds_StaysHolding()
        {
            var tracker = NewTracker(out _);
            tracker.TryStart(Thief1Sewer, 2f);

            Assert.That(tracker.Tick(1.9f), Is.EqualTo(HoldState.Holding));
            Assert.That(tracker.Progress01, Is.EqualTo(0.95f).Within(0.0001f));
        }

        [Test]
        public void Tick_ReachingRequiredSeconds_Completes()
        {
            var tracker = NewTracker(out _);
            tracker.TryStart(Thief1Sewer, 2f);
            tracker.Tick(1.5f);

            Assert.That(tracker.Tick(0.5f), Is.EqualTo(HoldState.Completed));
            Assert.That(tracker.Progress01, Is.EqualTo(1f));
        }

        [Test]
        public void Tick_NegativeDelta_Throws()
        {
            var tracker = NewTracker(out _);
            tracker.TryStart(Thief1Sewer, 2f);

            Assert.Throws<ArgumentOutOfRangeException>(() => tracker.Tick(-0.1f));
        }

        [Test]
        public void Tick_AfterCompletion_KeepsCompletedState()
        {
            var tracker = NewTracker(out _);
            tracker.TryStart(Thief1Sewer, 1f);
            tracker.Tick(1f);

            Assert.That(tracker.Tick(1f), Is.EqualTo(HoldState.Completed));
        }

        // GAME_RULES 공통 취소 규칙: 어떤 사유든 취소는 진행도를 초기화한다.
        [TestCase(HoldCancelReason.InputReleased)]
        [TestCase(HoldCancelReason.OutOfRange)]
        [TestCase(HoldCancelReason.Damaged)]
        [TestCase(HoldCancelReason.Knockback)]
        [TestCase(HoldCancelReason.Sleep)]
        [TestCase(HoldCancelReason.Incapacitated)]
        [TestCase(HoldCancelReason.Stunned)]
        [TestCase(HoldCancelReason.TargetInvalid)]
        public void Cancel_WhileHolding_ResetsProgressAndRecordsReason(HoldCancelReason reason)
        {
            var tracker = NewTracker(out _);
            tracker.TryStart(Thief1Sewer, 2f);
            tracker.Tick(1f);

            tracker.Cancel(reason);

            Assert.That(tracker.State, Is.EqualTo(HoldState.Canceled));
            Assert.That(tracker.LastCancelReason, Is.EqualTo(reason));
            Assert.That(tracker.ElapsedSeconds, Is.EqualTo(0f));
        }

        [Test]
        public void Cancel_WhenNotHolding_IsIgnored()
        {
            var tracker = NewTracker(out _);

            tracker.Cancel(HoldCancelReason.Damaged);

            Assert.That(tracker.State, Is.EqualTo(HoldState.Idle));
            Assert.That(tracker.LastCancelReason, Is.EqualTo(HoldCancelReason.None));
        }

        // 하수구 규칙: 취소 후 사용권은 소모되지 않고 다시 시도할 수 있다.
        [Test]
        public void TryStart_AfterCancel_CanRetry()
        {
            var tracker = NewTracker(out _);
            tracker.TryStart(Thief1Sewer, 2f);
            tracker.Cancel(HoldCancelReason.InputReleased);

            Assert.That(tracker.TryStart(Thief1Sewer, 2f), Is.True);
            Assert.That(tracker.State, Is.EqualTo(HoldState.Holding));
            Assert.That(tracker.LastCancelReason, Is.EqualTo(HoldCancelReason.None));
        }

        // 하수구 규칙: 먼저 시작한 한 명이 예약을 가지면 다른 도둑은 시작할 수 없다.
        [Test]
        public void TryStart_TargetReservedByOther_CancelsWithReservationLost()
        {
            var authority = new LocalHoldAuthority();
            var first = new HoldInteractionTracker(authority);
            var second = new HoldInteractionTracker(authority);
            first.TryStart(new HoldRequest(actorId: 1, targetId: 100), 2f);

            Assert.That(second.TryStart(new HoldRequest(actorId: 2, targetId: 100), 2f), Is.False);
            Assert.That(second.State, Is.EqualTo(HoldState.Canceled));
            Assert.That(second.LastCancelReason, Is.EqualTo(HoldCancelReason.ReservationLost));
        }

        [Test]
        public void Cancel_ReleasesReservation_SoOtherActorCanStart()
        {
            var authority = new LocalHoldAuthority();
            var first = new HoldInteractionTracker(authority);
            var second = new HoldInteractionTracker(authority);
            first.TryStart(new HoldRequest(actorId: 1, targetId: 100), 2f);
            first.Cancel(HoldCancelReason.OutOfRange);

            Assert.That(second.TryStart(new HoldRequest(actorId: 2, targetId: 100), 2f), Is.True);
        }

        // 함정 설치·케이블타이 규칙: 완료 시점 재검증에 실패하면 완료 대신 취소로 확정한다.
        [Test]
        public void Tick_CompletionRejectedByAuthority_CancelsWithCompletionRejected()
        {
            var authority = new RejectingAuthority();
            var tracker = new HoldInteractionTracker(authority);
            tracker.TryStart(Thief1Sewer, 1f);

            Assert.That(tracker.Tick(1f), Is.EqualTo(HoldState.Canceled));
            Assert.That(tracker.LastCancelReason, Is.EqualTo(HoldCancelReason.CompletionRejected));
            Assert.That(tracker.ElapsedSeconds, Is.EqualTo(0f));
        }

        // 시작은 허용하지만 완료 재검증은 거부하는 테스트 대역.
        private sealed class RejectingAuthority : IHoldAuthority
        {
            public bool TryBeginHold(HoldRequest request) => true;
            public bool ValidateCompletion(HoldRequest request) => false;
            public void ReleaseHold(HoldRequest request) { }
        }
    }
}
