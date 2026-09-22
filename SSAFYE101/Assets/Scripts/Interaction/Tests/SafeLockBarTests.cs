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
            Assert.IsTrue(SafeLockBar.Judge(116, 100, TickRate, in settings, 0.5f, 0.08f));
            Assert.IsTrue(SafeLockBar.Judge(118, 100, TickRate, in settings, 0.5f, 0.08f));  // 0.5625 — 존 안
            Assert.IsFalse(SafeLockBar.Judge(122, 100, TickRate, in settings, 0.5f, 0.08f)); // 0.6875 — 존 밖
            Assert.IsFalse(SafeLockBar.Judge(100, 100, TickRate, in settings, 0.5f, 0.08f)); // 출발점 0
        }

        [Test]
        public void Judge_ToleranceRescuesNearMiss()
        {
            SafeLockBarSettings tight = Settings(1f, 0.08f, 0);
            SafeLockBarSettings loose = Settings(1f, 0.08f, 2);
            // 120틱 = 0.625 — 존(0.42~0.58) 밖. 오차 2틱이면 118틱(0.5625)이 존 안이라 성공.
            Assert.IsFalse(SafeLockBar.Judge(120, 100, TickRate, in tight, 0.5f, 0.08f));
            Assert.IsTrue(SafeLockBar.Judge(120, 100, TickRate, in loose, 0.5f, 0.08f));
            // 122틱은 오차 2로도 120이 한계 — 여전히 실패.
            Assert.IsFalse(SafeLockBar.Judge(122, 100, TickRate, in loose, 0.5f, 0.08f));
        }

        // 존 전체가 반환점(0·1)에서 자기 폭만큼 떨어져야 한다 — 끝에 닿으면 바가 왕복하며 창 두 개가 붙어
        // 사실상 두 배가 되고, 폭을 좁혀 난이도를 만드는 설계가 무의미해진다.
        [Test]
        public void RandomZoneCenter_KeepsZoneAwayFromTurningPoints()
        {
            Random random = new Random(7);
            for (int i = 0; i < 500; i++)
            {
                float center = SafeLockBar.RandomZoneCenter(random, 0.08f);
                Assert.GreaterOrEqual(center, 0.16f);
                Assert.LessOrEqual(center, 0.84f);
            }
            Assert.Throws<ArgumentNullException>(() => SafeLockBar.RandomZoneCenter(null, 0.08f));
            // 반폭이 0.25 이상이면 배제할 구간이 없다 — 조용히 중앙으로 몰지 않고 던진다.
            Assert.Throws<ArgumentOutOfRangeException>(() => SafeLockBar.RandomZoneCenter(random, 0.25f));
        }

        [Test]
        public void Settings_Validation()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SafeLockBarSettings(0f, 0.08f, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SafeLockBarSettings(1f, 0f, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SafeLockBarSettings(1f, 0.5f, 2));
            // 상한은 0.25 — 그 이상이면 반환점 배제가 성립하지 않는다.
            Assert.Throws<ArgumentOutOfRangeException>(() => new SafeLockBarSettings(1f, 0.25f, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SafeLockBarSettings(1f, 0.08f, -1));
            Assert.DoesNotThrow(() => new SafeLockBarSettings(1.6f, 0.08f, 0));
            // 곡선이 비면 판정이 쓸 반폭이 없다.
            Assert.Throws<ArgumentException>(() => new SafeLockBarSettings(1.6f, new float[0], 1));
            Assert.Throws<ArgumentException>(() => new SafeLockBarSettings(1.6f, null, 1));
            // 곡선 한 칸이라도 범위를 벗어나면 던진다.
            Assert.Throws<ArgumentOutOfRangeException>(() => new SafeLockBarSettings(1.6f, new[] { 0.10f, 0.30f }, 1));
        }

        // 연속 성공 수가 곧 난이도다 — 인덱스 = 이번 시도 직전까지의 연속 수.
        [Test]
        public void ZoneHalfWidth_ShrinksWithStreak()
        {
            SafeLockBarSettings settings = new SafeLockBarSettings(1.6f, new[] { 0.10f, 0.08f, 0.06f, 0.045f }, 1);
            Assert.AreEqual(4, settings.ZoneHalfWidthCount);
            Assert.AreEqual(0.10f, settings.ZoneHalfWidthAt(0), 1e-6f);
            Assert.AreEqual(0.08f, settings.ZoneHalfWidthAt(1), 1e-6f);
            Assert.AreEqual(0.06f, settings.ZoneHalfWidthAt(2), 1e-6f);
            Assert.AreEqual(0.045f, settings.ZoneHalfWidthAt(3), 1e-6f);
            // 곡선보다 연속이 길어지면 마지막 값을 계속 쓴다 — 연속 요구가 곡선보다 길게 설정돼도 판정이 멎지 않게.
            Assert.AreEqual(0.045f, settings.ZoneHalfWidthAt(4), 1e-6f);
            Assert.AreEqual(0.045f, settings.ZoneHalfWidthAt(99), 1e-6f);
            // 음수는 첫 칸으로 — 연속이 0으로 초기화되는 경로에서 -1이 새어 들어와도 존이 사라지지 않게.
            Assert.AreEqual(0.10f, settings.ZoneHalfWidthAt(-1), 1e-6f);
        }

        // 좁아진 폭이 실제로 판정을 좁히는가 — 곡선이 숫자만 바뀌고 판정에 안 닿으면 의미가 없다.
        [Test]
        public void NarrowerZone_RejectsWhatWiderZoneAccepts()
        {
            SafeLockBarSettings settings = new SafeLockBarSettings(1f, new[] { 0.10f, 0.045f }, 0);
            // 118틱 = 0.5625, 존 중심 0.5. 반폭 0.10이면 안, 0.045면 밖.
            Assert.IsTrue(SafeLockBar.Judge(118, 100, TickRate, in settings, 0.5f, settings.ZoneHalfWidthAt(0)));
            Assert.IsFalse(SafeLockBar.Judge(118, 100, TickRate, in settings, 0.5f, settings.ZoneHalfWidthAt(1)));
        }

        // 생성자를 거치지 않은 값은 조용히 0을 돌려주면 존이 사라진 채로 돈다 — 시끄럽게 실패시킨다.
        [Test]
        public void DefaultSettings_ThrowsOnLookup()
        {
            SafeLockBarSettings uninitialized = default;
            Assert.AreEqual(0, uninitialized.ZoneHalfWidthCount);
            Assert.Throws<InvalidOperationException>(() => uninitialized.ZoneHalfWidthAt(0));
        }
    }
}
