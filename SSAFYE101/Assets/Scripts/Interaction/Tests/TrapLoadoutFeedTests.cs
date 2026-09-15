using System.Collections.Generic;
using GetOut.Core;
using GetOut.Interaction;
using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // 여섯 번째 표면. 다른 다섯과 같은 성질을 고정한다 — 「피어가 안 섞인다」와 「발행 전에도 안전하다」.
    public sealed class TrapLoadoutFeedTests
    {
        private const int PeerA = -101;
        private const int PeerB = -202;

        [SetUp]
        public void SetUp() => TrapLoadoutFeed.ClearAll();

        [TearDown]
        public void TearDown() => TrapLoadoutFeed.ClearAll();

        private static TrapLoadout Loadout(params (TrapKind kind, int count)[] entries)
        {
            var list = new List<TrapLoadoutEntry>();
            int total = 0;
            foreach ((TrapKind kind, int count) in entries)
            {
                list.Add(new TrapLoadoutEntry(kind, count));
                total += count;
            }
            return new TrapLoadout(true, list, TrapKind.None, total, 28);
        }

        [Test]
        public void 발행_전에는_감춰진다()
        {
            TrapLoadout loadout = TrapLoadoutFeed.Get(PeerA);

            Assert.IsFalse(loadout.IsShown);
            Assert.AreEqual(TrapKind.None, loadout.Selected);
        }

        [Test]
        public void 발행_전에도_목록은_비어_있지_null이_아니다()
        {
            // UI 가 IsShown 을 안 보고 목록부터 훑어도 터지지 않아야 한다.
            Assert.IsNotNull(TrapLoadoutFeed.Get(PeerA).Entries);
            Assert.AreEqual(0, TrapLoadoutFeed.Get(PeerA).Entries.Count);
            Assert.IsNotNull(TrapLoadout.Hidden.Entries);
        }

        [Test]
        public void 피어가_안_섞인다()
        {
            TrapLoadoutFeed.Publish(PeerA, Loadout((TrapKind.Lego, 4)));
            TrapLoadoutFeed.Publish(PeerB, Loadout((TrapKind.Slime, 2)));

            Assert.AreEqual(TrapKind.Lego, TrapLoadoutFeed.Get(PeerA).Entries[0].Kind);
            Assert.AreEqual(TrapKind.Slime, TrapLoadoutFeed.Get(PeerB).Entries[0].Kind);
        }

        [Test]
        public void 한_피어를_지워도_다른_피어는_남는다()
        {
            TrapLoadoutFeed.Publish(PeerA, Loadout((TrapKind.Lego, 4)));
            TrapLoadoutFeed.Publish(PeerB, Loadout((TrapKind.Banana, 1)));

            TrapLoadoutFeed.Clear(PeerA);

            Assert.IsFalse(TrapLoadoutFeed.Get(PeerA).IsShown);
            Assert.IsTrue(TrapLoadoutFeed.Get(PeerB).IsShown);
        }

        [Test]
        public void 마지막_발행이_그_피어의_값이다()
        {
            TrapLoadoutFeed.Publish(PeerA, Loadout((TrapKind.Lego, 4)));
            TrapLoadoutFeed.Publish(PeerA, Loadout((TrapKind.Banana, 2), (TrapKind.Slime, 1)));

            TrapLoadout loadout = TrapLoadoutFeed.Get(PeerA);

            Assert.AreEqual(2, loadout.Entries.Count);
            Assert.AreEqual(3, loadout.TotalCount);
        }

        [Test]
        public void 생성자에_null_목록을_줘도_비어_있는_목록이_된다()
        {
            var loadout = new TrapLoadout(true, null, TrapKind.Lego, 0, 28);

            Assert.IsNotNull(loadout.Entries);
            Assert.AreEqual(0, loadout.Entries.Count);
        }

        [Test]
        public void 쓸_수_있는데_가진_게_없는_것과_쓸_수_없는_것은_다르다()
        {
            // 집주인이 다 써버린 상태(IsShown 참 · 목록 빔)와 도둑(IsShown 거짓)은 다른 화면이다.
            var empty = new TrapLoadout(true, new List<TrapLoadoutEntry>(), TrapKind.None, 0, 28);
            TrapLoadoutFeed.Publish(PeerA, empty);

            Assert.IsTrue(TrapLoadoutFeed.Get(PeerA).IsShown);
            Assert.AreEqual(0, TrapLoadoutFeed.Get(PeerA).Entries.Count);
            Assert.IsFalse(TrapLoadoutFeed.Get(PeerB).IsShown);
        }

        [Test]
        public void 함정을_쓸_수_있는_역할은_집주인뿐이다()
        {
            // 「맵에서 획득하는 추가 함정은 집주인 전용 장비다」 — 휠을 띄울 자격이 이 문장이다.
            Assert.IsTrue(TrapPlacementRule.CanUseTraps(PlayerRole.Homeowner));
            Assert.IsFalse(TrapPlacementRule.CanUseTraps(PlayerRole.Thief));
        }
    }
}
