using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // 통지 어휘의 짝(Kind ↔ 사유 enum)과 피드의 예외 격리를 고정한다.
    public class InteractionDenialTests
    {
        [SetUp]
        [TearDown]
        public void ClearFeed()
        {
            // 정적 이벤트 — 테스트 간 구독이 새지 않게 전부 뗀다.
            InteractionDenialFeed.ClearSubscribers();
        }

        [Test]
        public void Factory_PairsKindWithReasonEnum()
        {
            InteractionDenial hold = InteractionDenial.HoldBegin(HoldDenyReason.NoLineOfSight);
            Assert.AreEqual(InteractionDenialKind.HoldBegin, hold.Kind);
            Assert.AreEqual(HoldDenyReason.NoLineOfSight, hold.ReasonAs<HoldDenyReason>());

            InteractionDenial cancel = InteractionDenial.HoldCanceled(HoldCancelReason.Knockback);
            Assert.AreEqual(InteractionDenialKind.HoldCanceled, cancel.Kind);
            Assert.AreEqual(HoldCancelReason.Knockback, cancel.ReasonAs<HoldCancelReason>());

            InteractionDenial input = InteractionDenial.Input(InputDenyReason.NoValidGround);
            Assert.AreEqual(InteractionDenialKind.Input, input.Kind);
            Assert.AreEqual(InputDenyReason.NoValidGround, input.ReasonAs<InputDenyReason>());
        }

        [Test]
        public void Factory_SurvivesByteRoundTrip()
        {
            // 네트워크로는 (Kind, Code) 두 바이트만 간다 — 되살린 것이 원본과 같아야 한다.
            InteractionDenial original = InteractionDenial.HoldBegin(HoldDenyReason.TargetBusy);
            InteractionDenial revived = new InteractionDenial((InteractionDenialKind)(byte)original.Kind, original.Code);
            Assert.AreEqual(original.Kind, revived.Kind);
            Assert.AreEqual(HoldDenyReason.TargetBusy, revived.ReasonAs<HoldDenyReason>());
        }

        [Test]
        public void Feed_DeliversToSubscribers()
        {
            var received = new List<InteractionDenial>();
            InteractionDenialFeed.Denied += (_, denial) => received.Add(denial);

            InteractionDenialFeed.Publish(SceneHandle, InteractionDenial.HoldCanceled(HoldCancelReason.OutOfRange));

            Assert.AreEqual(1, received.Count);
            Assert.AreEqual(InteractionDenialKind.HoldCanceled, received[0].Kind);
            Assert.AreEqual(HoldCancelReason.OutOfRange, received[0].ReasonAs<HoldCancelReason>());
        }

        [Test]
        public void Feed_ThrowingSubscriber_DoesNotBlockOthers_AndIsReported()
        {
            var reported = new List<Exception>();
            var received = new List<InteractionDenial>();
            InteractionDenialFeed.SubscriberFailed += reported.Add;
            InteractionDenialFeed.Denied += (_, _) => throw new InvalidOperationException("boom");
            InteractionDenialFeed.Denied += (_, denial) => received.Add(denial);

            Assert.DoesNotThrow(() => InteractionDenialFeed.Publish(SceneHandle, InteractionDenial.Input(InputDenyReason.NoTarget)));

            Assert.AreEqual(1, received.Count);
            Assert.AreEqual(1, reported.Count);
            Assert.AreEqual("boom", reported[0].Message);
        }

        [Test]
        public void Feed_NoSubscribers_IsNoOp()
        {
            Assert.DoesNotThrow(() => InteractionDenialFeed.Publish(SceneHandle, InteractionDenial.Input(InputDenyReason.NoTarget)));
        }

        // 씬 없이 도는 EditMode 검사라 아무 값이나 된다 — 갈라 보는 것은 멀티피어 실측의 몫이다.
        private const int SceneHandle = 1;
    }
}
