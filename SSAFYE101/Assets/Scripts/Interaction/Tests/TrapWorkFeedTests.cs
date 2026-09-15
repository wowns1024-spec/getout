using System;
using System.Collections.Generic;
using GetOut.Interaction;
using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // 여덟 번째 표면. 다른 표면과 같은 성질(피어 격리·발행 전 Hidden·게시자 소유권)에 더해
    // 결과가 「사건이면서 최신값」이라는 것과 순번이 결과를 한 번씩 가른다는 것을 고정한다.
    public sealed class TrapWorkFeedTests
    {
        private const int PeerA = -501;
        private const int PeerB = -502;

        [SetUp]
        public void SetUp()
        {
            TrapWorkFeed.ClearAll();
            TrapWorkFeed.ClearSubscribers();
        }

        [TearDown]
        public void TearDown() => SetUp();

        private static TrapWorkResult Result(int sequence, TrapWorkOutcome outcome = TrapWorkOutcome.Completed) =>
            new TrapWorkResult(sequence, TrapWorkKind.Placing, TrapKind.Lego, 7, outcome, HoldDenyReason.None, HoldCancelReason.None);

        [Test]
        public void 발행_전에는_감춰지고_결과도_없다()
        {
            TrapWork work = TrapWorkFeed.Get(PeerA);

            Assert.IsFalse(work.IsShown);
            Assert.IsFalse(work.IsWorking);
            Assert.IsFalse(work.LastResult.HasValue);
            Assert.AreEqual(0f, work.Progress01);
        }

        [Test]
        public void 진행률은_경과와_총시간에서_나온다()
        {
            var work = new TrapWork(true, TrapWorkKind.Placing, TrapKind.Lego, 0, 0.5f, 2f, TrapWorkResult.None);
            Assert.AreEqual(0.25f, work.Progress01, 1e-6f);
            Assert.IsTrue(work.IsWorking);

            var over = new TrapWork(true, TrapWorkKind.Retrieving, TrapKind.Lego, 3, 5f, 1f, TrapWorkResult.None);
            Assert.AreEqual(1f, over.Progress01, 1e-6f, "총시간을 넘어도 1 에서 멈춘다");
        }

        [Test]
        public void 피어가_안_섞인다()
        {
            TrapWorkFeed.Publish(PeerA, new TrapWork(true, TrapWorkKind.Placing, TrapKind.Lego, 0, 1f, 2f, TrapWorkResult.None));
            TrapWorkFeed.Publish(PeerB, new TrapWork(true, TrapWorkKind.Retrieving, TrapKind.Banana, 9, 0.2f, 1f, TrapWorkResult.None));

            Assert.AreEqual(TrapWorkKind.Placing, TrapWorkFeed.Get(PeerA).Kind);
            Assert.AreEqual(TrapWorkKind.Retrieving, TrapWorkFeed.Get(PeerB).Kind);
            Assert.AreEqual(9, TrapWorkFeed.Get(PeerB).PlacementId);
        }

        [Test]
        public void 결과는_사건으로_오고_최신값에도_남는다()
        {
            var received = new List<(int scene, TrapWorkResult result)>();
            TrapWorkFeed.Completed += (scene, result) => received.Add((scene, result));
            TrapWorkFeed.Publish(PeerA, new TrapWork(true, TrapWorkKind.Placing, TrapKind.Lego, 0, 1.9f, 2f, TrapWorkResult.None));

            TrapWorkFeed.Raise(PeerA, Result(1));

            Assert.AreEqual(1, received.Count);
            Assert.AreEqual(PeerA, received[0].scene);
            Assert.AreEqual(1, TrapWorkFeed.Get(PeerA).LastResult.Sequence, "늦게 구독한 UI 가 읽는 자리");
            Assert.AreEqual(TrapWorkOutcome.Completed, TrapWorkFeed.Get(PeerA).LastResult.Outcome);
            Assert.AreEqual(7, TrapWorkFeed.Get(PeerA).LastResult.PlacementId);
            Assert.AreEqual(1.9f, TrapWorkFeed.Get(PeerA).ElapsedSeconds, 1e-6f, "결과는 진행값을 지우지 않는다 — 다음 발행이 정리한다");
        }

        [Test]
        public void 발행_전_결과도_최신값에_남는다()
        {
            // 설치 완료가 한 틱에 끝나 진행 발행이 한 번도 없었어도 결과는 남는다.
            TrapWorkFeed.Raise(PeerA, Result(1));

            Assert.AreEqual(1, TrapWorkFeed.Get(PeerA).LastResult.Sequence);
        }

        [Test]
        public void 같은_종류의_연속_결과는_순번으로_갈린다()
        {
            var sequences = new List<int>();
            TrapWorkFeed.Completed += (scene, result) => sequences.Add(result.Sequence);

            TrapWorkFeed.Raise(PeerA, Result(1));
            TrapWorkFeed.Raise(PeerA, Result(2));
            TrapWorkFeed.Raise(PeerA, Result(3, TrapWorkOutcome.Canceled));

            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, sequences);
            Assert.AreEqual(3, TrapWorkFeed.Get(PeerA).LastResult.Sequence);
            Assert.AreEqual(TrapWorkOutcome.Canceled, TrapWorkFeed.Get(PeerA).LastResult.Outcome);
        }

        [Test]
        public void 구독자가_던져도_다른_구독자는_받는다()
        {
            int good = 0;
            Exception reported = null;
            TrapWorkFeed.Completed += (scene, result) => throw new InvalidOperationException("UI 버그");
            TrapWorkFeed.Completed += (scene, result) => good++;
            TrapWorkFeed.SubscriberFailed += exception => reported = exception;

            TrapWorkFeed.Raise(PeerA, Result(1));

            Assert.AreEqual(1, good);
            Assert.IsInstanceOf<InvalidOperationException>(reported);
        }

        [Test]
        public void 남의_늦은_정리는_새_값을_안_지운다()
        {
            object oldRelay = new object();
            object newRelay = new object();
            TrapWorkFeed.Publish(PeerA, new TrapWork(true, TrapWorkKind.None, TrapKind.None, 0, 0f, 0f, TrapWorkResult.None), oldRelay);
            TrapWorkFeed.Publish(PeerA, new TrapWork(true, TrapWorkKind.None, TrapKind.None, 0, 0f, 0f, TrapWorkResult.None), newRelay);

            TrapWorkFeed.Clear(PeerA, oldRelay);
            Assert.IsTrue(TrapWorkFeed.Get(PeerA).IsShown);

            TrapWorkFeed.Clear(PeerA, newRelay);
            Assert.IsFalse(TrapWorkFeed.Get(PeerA).IsShown);
        }
    }
}
