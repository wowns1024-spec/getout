using GetOut.Interaction;
using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // 금고 발견 표면. 다른 피드와 같은 성질(피어가 안 섞인다 · 발행 전에도 안전하다)에 더해,
    // "발행마다 개정 번호가 오른다"를 고정한다 — 소스는 그 번호 변화로만 새 발견을 가르므로,
    // 같은 발견자로 두 번 발행해도 개정이 올라야 두 번째 발견이 배너로 뜬다(금고가 여럿일 때).
    public sealed class SafeDiscoveryFeedTests
    {
        private const int PeerA = -111;
        private const int PeerB = -222;

        [SetUp]
        public void SetUp() => SafeDiscoveryFeed.ClearAll();

        [TearDown]
        public void TearDown() => SafeDiscoveryFeed.ClearAll();

        [Test]
        public void 발행_전에는_개정이_0이고_발견자가_없다()
        {
            SafeDiscoveryState state = SafeDiscoveryFeed.Get(PeerA);

            Assert.AreEqual(0, state.Revision);
            Assert.AreEqual(0, state.DiscovererActorId);
        }

        [Test]
        public void 발행하면_개정이_오르고_발견자를_싣는다()
        {
            SafeDiscoveryFeed.Publish(PeerA, discovererActorId: 7);

            SafeDiscoveryState state = SafeDiscoveryFeed.Get(PeerA);
            Assert.AreEqual(1, state.Revision);
            Assert.AreEqual(7, state.DiscovererActorId);
        }

        [Test]
        public void 발행마다_개정이_누적된다()
        {
            SafeDiscoveryFeed.Publish(PeerA, 7);
            SafeDiscoveryFeed.Publish(PeerA, 7);   // 같은 발견자라도(금고가 여럿) 개정은 올라야 새 배너가 뜬다

            Assert.AreEqual(2, SafeDiscoveryFeed.Get(PeerA).Revision);
        }

        [Test]
        public void 피어가_안_섞인다()
        {
            SafeDiscoveryFeed.Publish(PeerA, 7);
            SafeDiscoveryFeed.Publish(PeerB, 9);

            Assert.AreEqual(7, SafeDiscoveryFeed.Get(PeerA).DiscovererActorId);
            Assert.AreEqual(9, SafeDiscoveryFeed.Get(PeerB).DiscovererActorId);
        }

        [Test]
        public void 한_피어를_지워도_다른_피어는_남는다()
        {
            SafeDiscoveryFeed.Publish(PeerA, 7);
            SafeDiscoveryFeed.Publish(PeerB, 9);

            SafeDiscoveryFeed.Clear(PeerA);

            Assert.AreEqual(0, SafeDiscoveryFeed.Get(PeerA).Revision);
            Assert.AreEqual(1, SafeDiscoveryFeed.Get(PeerB).Revision);
        }
    }
}
