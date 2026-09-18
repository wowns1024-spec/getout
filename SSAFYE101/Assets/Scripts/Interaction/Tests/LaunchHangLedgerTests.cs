using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // 천장 매달림 장부 — 그 구간에는 넉백이 안 들어간다(LaunchHangLedger 주석).
    public class LaunchHangLedgerTests
    {
        private const int Thief = 7;
        private LaunchHangLedger _ledger;

        [SetUp]
        public void SetUp()
        {
            _ledger = new LaunchHangLedger();
        }

        [Test]
        public void 시작_전에는_매달려_있지_않다()
        {
            Assert.That(_ledger.IsHanging(Thief, 10f), Is.False);
        }

        [Test]
        public void 끝나는_시각까지만_매달린다()
        {
            _ledger.Begin(Thief, 11f);

            Assert.That(_ledger.IsHanging(Thief, 10.0f), Is.True, "아직 매달린 중");
            Assert.That(_ledger.IsHanging(Thief, 10.99f), Is.True, "끝나기 직전");
            Assert.That(_ledger.IsHanging(Thief, 11f), Is.False, "그 시각이 되면 끝");
            Assert.That(_ledger.IsHanging(Thief, 12f), Is.False);
        }

        [Test]
        public void 충돌을_되살리면_그_자리에서_끝난다()
        {
            _ledger.Begin(Thief, 11f);

            _ledger.End(Thief);

            Assert.That(_ledger.IsHanging(Thief, 10f), Is.False);
        }

        // 겹친 패드로 천장을 두 번 치면 늦게 끝나는 쪽이 이겨야 한다 — 먼저 끝나는 값이
        // 덮으면 아직 매달린 사람이 밀린다.
        [Test]
        public void 다시_걸면_늦은_쪽으로_늘어난다()
        {
            _ledger.Begin(Thief, 11f);
            _ledger.Begin(Thief, 12f);
            Assert.That(_ledger.IsHanging(Thief, 11.5f), Is.True);

            _ledger.Begin(Thief, 10.5f);
            Assert.That(_ledger.IsHanging(Thief, 11.5f), Is.True, "짧은 값이 덮지 않는다");
        }

        [Test]
        public void 배우별로_따로_센다()
        {
            _ledger.Begin(Thief, 11f);

            Assert.That(_ledger.IsHanging(Thief + 1, 10f), Is.False);
        }
    }
}
