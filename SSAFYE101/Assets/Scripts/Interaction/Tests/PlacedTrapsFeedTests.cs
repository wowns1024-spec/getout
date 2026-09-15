using GetOut.Interaction;
using NUnit.Framework;
using UnityEngine;

namespace GetOut.Interaction.Tests
{
    // 아홉 번째 표면 — 씬의 실물 함정 목록. Vector3 를 쓰므로 Unity EditMode 에서 돈다.
    public sealed class PlacedTrapsFeedTests
    {
        private const int PeerA = -601;
        private const int PeerB = -602;

        [SetUp]
        public void SetUp() => PlacedTrapsFeed.ClearAll();

        [TearDown]
        public void TearDown() => PlacedTrapsFeed.ClearAll();

        private static PlacedTrapView View(int id, PlacedTrapState state = PlacedTrapState.Arming, float remaining = 0.5f, bool own = true) =>
            new PlacedTrapView(id, TrapKind.Lego, new Vector3(id, 0f, 0f), Quaternion.identity, state, remaining, 1f, own);

        [Test]
        public void 발행_전에는_빈_목록이지_null이_아니다()
        {
            Assert.IsNotNull(PlacedTrapsFeed.Get(PeerA));
            Assert.AreEqual(0, PlacedTrapsFeed.Get(PeerA).Count);
        }

        [Test]
        public void 등록_갱신_제거가_목록에_반영된다()
        {
            PlacedTrapsFeed.Set(PeerA, View(1));
            PlacedTrapsFeed.Set(PeerA, View(2));
            Assert.AreEqual(2, PlacedTrapsFeed.Get(PeerA).Count);

            PlacedTrapsFeed.Set(PeerA, View(1, PlacedTrapState.Armed, 0f));
            Assert.AreEqual(2, PlacedTrapsFeed.Get(PeerA).Count, "같은 실물의 갱신은 항목을 늘리지 않는다");
            Assert.IsTrue(PlacedTrapsFeed.TryGet(PeerA, 1, out PlacedTrapView updated));
            Assert.AreEqual(PlacedTrapState.Armed, updated.State);

            PlacedTrapsFeed.Remove(PeerA, 1);
            Assert.AreEqual(1, PlacedTrapsFeed.Get(PeerA).Count);
            Assert.IsFalse(PlacedTrapsFeed.TryGet(PeerA, 1, out _));
        }

        [Test]
        public void 피어가_안_섞인다()
        {
            PlacedTrapsFeed.Set(PeerA, View(1));
            PlacedTrapsFeed.Set(PeerB, View(1));
            PlacedTrapsFeed.Set(PeerB, View(2));

            Assert.AreEqual(1, PlacedTrapsFeed.Get(PeerA).Count);
            Assert.AreEqual(2, PlacedTrapsFeed.Get(PeerB).Count);
        }

        [Test]
        public void 준비_진행률은_남은_시간에서_나오고_준비_뒤엔_1이다()
        {
            Assert.AreEqual(0.5f, View(1, PlacedTrapState.Arming, 0.5f).ArmProgress01, 1e-6f);
            Assert.AreEqual(1f, View(1, PlacedTrapState.Armed, 0f).ArmProgress01, 1e-6f);
            Assert.AreEqual(1f, View(1, PlacedTrapState.Revealed, 0f).ArmProgress01, 1e-6f);
        }

        [Test]
        public void 씬_정리와_전체_정리()
        {
            PlacedTrapsFeed.Set(PeerA, View(1));
            PlacedTrapsFeed.Set(PeerB, View(1));

            PlacedTrapsFeed.ClearScene(PeerA);
            Assert.AreEqual(0, PlacedTrapsFeed.Get(PeerA).Count);
            Assert.AreEqual(1, PlacedTrapsFeed.Get(PeerB).Count);

            PlacedTrapsFeed.ClearAll();
            Assert.AreEqual(0, PlacedTrapsFeed.Get(PeerB).Count);
        }
    }
}
