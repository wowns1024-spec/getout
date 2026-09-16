using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // 아홉 번째 표면. 다른 표면과 같은 성질(피어 격리·발행 전 Hidden·게시자 소유권)에 더해
    // 진행률이 <b>분모 없이는 0</b>이라는 것과 <b>1 에서 멈춘다</b>는 것을 고정한다.
    // 분모가 0인 구간이 실제로 존재한다 — 홀드가 시작되기 전에는 총 시간이 복제되지 않는다.
    public sealed class InteractionHoldFeedTests
    {
        private const int PeerA = -601;
        private const int PeerB = -602;

        [SetUp]
        public void SetUp() => InteractionHoldFeed.ClearAll();

        [TearDown]
        public void TearDown() => SetUp();

        [Test]
        public void 발행_전에는_감춰진다()
        {
            InteractionHold hold = InteractionHoldFeed.Get(PeerA);

            Assert.IsFalse(hold.IsShown);
            Assert.IsFalse(hold.IsHolding);
            Assert.AreEqual(InteractableKind.None, hold.Target);
            Assert.AreEqual(0f, hold.Progress01);
        }

        [Test]
        public void 진행률은_경과와_총시간에서_나온다()
        {
            var half = new InteractionHold(true, InteractableKind.Safe, 0, 1.5f, 3f);
            Assert.AreEqual(0.5f, half.Progress01, 1e-6f);
            Assert.IsTrue(half.IsHolding);

            var over = new InteractionHold(true, InteractableKind.Sewer, 0, 9f, 3f);
            Assert.AreEqual(1f, over.Progress01, 1e-6f, "총시간을 넘어도 1 에서 멈춘다");

            var negative = new InteractionHold(true, InteractableKind.Sewer, 0, -1f, 3f);
            Assert.AreEqual(0f, negative.Progress01, 1e-6f, "음수 경과도 0 아래로 안 간다");
        }

        [Test]
        public void 총시간이_아직_없으면_나누지_않는다()
        {
            // 홀드가 시작되기 전 한 틱 — 분모가 0이다. 여기서 나누면 NaN 이 UI 게이지로 나간다.
            var notStarted = new InteractionHold(true, InteractableKind.EscapeCar, 0, 0.4f, 0f);

            Assert.AreEqual(0f, notStarted.Progress01);
        }

        [Test]
        public void 붙들고_있지_않으면_게이지를_안_그린다()
        {
            // 릴레이는 홀드가 없어도 IsShown 참으로 발행한다(내 아바타는 있다). 가르는 것은 대상이다.
            var idle = new InteractionHold(true, InteractableKind.None, 0, 0f, 0f);

            Assert.IsTrue(idle.IsShown);
            Assert.IsFalse(idle.IsHolding);
        }

        [Test]
        public void 피어가_안_섞인다()
        {
            InteractionHoldFeed.Publish(PeerA, new InteractionHold(true, InteractableKind.Safe, 0, 1f, 2f));
            InteractionHoldFeed.Publish(PeerB, new InteractionHold(true, InteractableKind.PlacedTrap, 9, 0.2f, 1f));

            Assert.AreEqual(InteractableKind.Safe, InteractionHoldFeed.Get(PeerA).Target);
            Assert.AreEqual(InteractableKind.PlacedTrap, InteractionHoldFeed.Get(PeerB).Target);
            Assert.AreEqual(9, InteractionHoldFeed.Get(PeerB).TargetId);
        }

        [Test]
        public void 마지막_게시자만_지운다()
        {
            object owner = new object();
            object other = new object();
            InteractionHoldFeed.Publish(PeerA, new InteractionHold(true, InteractableKind.Sewer, 0, 1f, 5f), owner);

            InteractionHoldFeed.Clear(PeerA, other);
            Assert.AreEqual(InteractableKind.Sewer, InteractionHoldFeed.Get(PeerA).Target, "남의 Clear 는 안 듣는다");

            InteractionHoldFeed.Clear(PeerA, owner);
            Assert.IsFalse(InteractionHoldFeed.Get(PeerA).IsShown);
        }
    }
}
