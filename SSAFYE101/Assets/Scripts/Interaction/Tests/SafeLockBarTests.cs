using System;
using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // 2단계 타이밍 바의 순수 규칙 — 바 위치(삼각파), 존 판정, 허용 오차, 존 중심 범위. Host 판정(사용자 확정 2026-09-07).
    public class SafeLockBarTests
    {
        private const int TickRate = 64;
        private static SafeLockBarSettings Settings(float period = 1.6f, float half = 0.08f, int tolerance = 2) =>
            new SafeLockBarSettings(period, half, tolerance);

        [Test]
        public void Position_TriangleWave()
        {
            // 주기 1초 = 64틱: 0 → 16틱 0.5 → 32틱 1.0 → 48틱 0.5 → 64틱 0.
            Assert.AreEqual(0f, SafeLockBar.Position01(100, 100, TickRate, 1f), 1e-4f);
            Assert.AreEqual(0.5f, SafeLockBar.Position01(116, 100, TickRate, 1f), 1e-4f);
            Assert.AreEqual(1f, SafeLockBar.Position01(132, 100, TickRate, 1f), 1e-4f);
            Assert.AreEqual(0.5f, SafeLockBar.Position01(148, 100, TickRate, 1f), 1e-4f);
            Assert.AreEqual(0f, SafeLockBar.Position01(164, 100, TickRate, 1f), 1e-4f);
            Assert.AreEqual(0.5f, SafeLockBar.Position01(180, 100, TickRate, 1f), 1e-4f); // 다음 주기
        }

        [Test]
        public void Position_BeforeStartOrBadRate_IsZero()
        {
            Assert.AreEqual(0f, SafeLockBar.Position01(90, 100, TickRate, 1f));
            Assert.AreEqual(0f, SafeLockBar.Position01(120, 100, 0, 1f));
            Assert.AreEqual(0f, SafeLockBar.Position01(120, 100, TickRate, 0f));
        }

        [TestCase(0.50f, 0.50f, 0.08f, true)]
        [TestCase(0.58f, 0.50f, 0.08f, true)]   // 경계 포함
        [TestCase(0.581f, 0.50f, 0.08f, false)]
        [TestCase(0.42f, 0.50f, 0.08f, true)]
        [TestCase(0.41f, 0.50f, 0.08f, false)]
        public void IsInZone_Edges(float position, float center, float half, bool expected)
        {
            Assert.AreEqual(expected, SafeLockBar.IsInZone(position, center, half));
        }

        [Test]
        public void Judge_HitAtZone_MissFarAway()
        {
            // 주기 1초·시작 100: 116틱이 0.5. 존 중심 0.5, 반폭 0.08(≈±2.6틱), 오차 0.
            SafeLockBarSettings settings = Settings(1f, 0.08f, 0);
            Assert.IsTrue(SafeLockBar.Judge(116, 100, TickRate, in settings, 0.5f));
            Assert.IsTrue(SafeLockBar.Judge(118, 100, TickRate, in settings, 0.5f));  // 0.5625 — 존 안
            Assert.IsFalse(SafeLockBar.Judge(122, 100, TickRate, in settings, 0.5f)); // 0.6875 — 존 밖
            Assert.IsFalse(SafeLockBar.Judge(100, 100, TickRate, in settings, 0.5f)); // 출발점 0
        }

        [Test]
        public void Judge_ToleranceRescuesNearMiss()
        {
            SafeLockBarSettings tight = Settings(1f, 0.08f, 0);
            SafeLockBarSettings loose = Settings(1f, 0.08f, 2);
            // 120틱 = 0.625 — 존(0.42~0.58) 밖. 오차 2틱이면 118틱(0.5625)이 존 안이라 성공.
            Assert.IsFalse(SafeLockBar.Judge(120, 100, TickRate, in tight, 0.5f));
            Assert.IsTrue(SafeLockBar.Judge(120, 100, TickRate, in loose, 0.5f));
            // 122틱은 오차 2로도 120이 한계 — 여전히 실패.
            Assert.IsFalse(SafeLockBar.Judge(122, 100, TickRate, in loose, 0.5f));
        }

        [Test]
        public void RandomZoneCenter_StaysInsideBar()
        {
            Random random = new Random(7);
            for (int i = 0; i < 200; i++)
            {
                float center = SafeLockBar.RandomZoneCenter(random, 0.08f);
                Assert.GreaterOrEqual(center, 0.08f);
                Assert.LessOrEqual(center, 0.92f);
            }
            Assert.Throws<ArgumentNullException>(() => SafeLockBar.RandomZoneCenter(null, 0.08f));
        }

        [Test]
        public void Settings_Validation()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SafeLockBarSettings(0f, 0.08f, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SafeLockBarSettings(1f, 0f, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SafeLockBarSettings(1f, 0.5f, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SafeLockBarSettings(1f, 0.08f, -1));
            Assert.DoesNotThrow(() => new SafeLockBarSettings(1.6f, 0.08f, 0));
        }
    }
}
