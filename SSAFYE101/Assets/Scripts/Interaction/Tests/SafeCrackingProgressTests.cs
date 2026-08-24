using System;
using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    public class SafeCrackingProgressTests
    {
        // 확정값: 4자리 1~9, 3미스마다 삑, 4연속, 게이지 3초
        private static SafeCrackingSettings Settings() => new SafeCrackingSettings(
            dialDigitCount: 4, dialPoolMin: 1, dialPoolMax: 9,
            dialMissesPerBeep: 3, lockRequiredStreak: 4, openGaugeAmount: 3f);

        private static SafeCrackingProgress NewProgress(string secret = "1234") =>
            new SafeCrackingProgress(Settings(), secret);

        private static SafeCrackingProgress AtLockStage()
        {
            var p = NewProgress();
            p.SubmitDialGuess("1234");
            return p;
        }

        private static SafeCrackingProgress AtOpenStage()
        {
            var p = AtLockStage();
            for (int i = 0; i < 4; i++)
            {
                p.ApplyLockAttempt(hit: true);
            }
            return p;
        }

        // ---------- 설정·정답 검증 ----------

        [Test]
        public void Settings_DigitCountLargerThanPool_Throws()
        {
            // 중복 없는 코드라 자릿수 > 풀 크기면 정답이 성립 불가
            Assert.Throws<ArgumentOutOfRangeException>(() => new SafeCrackingSettings(
                dialDigitCount: 5, dialPoolMin: 1, dialPoolMax: 4,
                dialMissesPerBeep: 3, lockRequiredStreak: 4, openGaugeAmount: 10f));
        }

        [TestCase("123")]     // 자릿수 부족
        [TestCase("12345")]   // 자릿수 초과
        [TestCase("1204")]    // 풀(1~9) 밖의 0
        [TestCase("1123")]    // 중복
        public void Constructor_InvalidSecret_Throws(string secret)
        {
            Assert.Throws<ArgumentException>(() => NewProgress(secret));
        }

        // struct는 default 생성으로 생성자 검증을 우회할 수 있다 — 코어 입구에서 잡는다 (J1 리뷰)
        [Test]
        public void Constructor_DefaultSettings_Throws()
        {
            Assert.Throws<ArgumentException>(() => new SafeCrackingProgress(default, ""));
        }

        [Test]
        public void CreateSecret_DefaultSettings_Throws()
        {
            Assert.Throws<ArgumentException>(() => SafeCrackingProgress.CreateSecret(default, new Random(1)));
        }

        [Test]
        public void CreateSecret_ProducesValidCode()
        {
            // 뽑힌 정답이 그대로 생성자 검증을 통과하면 형식(자릿수·풀·중복 없음)이 보장된 것
            var secret = SafeCrackingProgress.CreateSecret(Settings(), new Random(7));

            Assert.DoesNotThrow(() => NewProgress(secret));
        }

        // ---------- 1단계: 숫자야구 판정 ----------

        [TestCase("1234", 4, 0)]
        [TestCase("1243", 2, 2)]
        [TestCase("4321", 0, 4)]
        [TestCase("5678", 0, 0)]
        [TestCase("1567", 1, 0)]
        public void SubmitDialGuess_ScoresStrikesAndBalls(string guess, int strikes, int balls)
        {
            var result = NewProgress("1234").SubmitDialGuess(guess);

            Assert.That(result.Strikes, Is.EqualTo(strikes));
            Assert.That(result.Balls, Is.EqualTo(balls));
        }

        [Test]
        public void SubmitDialGuess_Solved_AdvancesToLockStage()
        {
            var p = NewProgress();

            var result = p.SubmitDialGuess("1234");

            Assert.That(result.Solved, Is.True);
            Assert.That(result.BeepEmitted, Is.False); // 삑은 미스에만 과금
            Assert.That(p.Stage, Is.EqualTo(SafeStage.Lock));
        }

        // "누적 미스 3회마다 삑" — 1·2회 무음, 3회째 삑, 4·5회 무음, 6회째 삑
        [Test]
        public void SubmitDialGuess_BeepsEveryThirdMiss()
        {
            var p = NewProgress();

            Assert.That(p.SubmitDialGuess("5678").BeepEmitted, Is.False);
            Assert.That(p.SubmitDialGuess("5679").BeepEmitted, Is.False);
            Assert.That(p.SubmitDialGuess("5681").BeepEmitted, Is.True);
            Assert.That(p.SubmitDialGuess("5682").BeepEmitted, Is.False);
            Assert.That(p.SubmitDialGuess("5683").BeepEmitted, Is.False);
            Assert.That(p.SubmitDialGuess("5687").BeepEmitted, Is.True);
            Assert.That(p.DialMissCount, Is.EqualTo(6));
        }

        [Test]
        public void SubmitDialGuess_InvalidGuess_ThrowsWithoutCountingMiss()
        {
            var p = NewProgress();

            Assert.Throws<ArgumentException>(() => p.SubmitDialGuess("1123"));
            Assert.That(p.DialMissCount, Is.EqualTo(0));
            Assert.That(p.DialHistory.Count, Is.EqualTo(0));
        }

        [Test]
        public void SubmitDialGuess_AfterSolve_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => AtLockStage().SubmitDialGuess("5678"));
        }

        // ---------- 2단계: 4연속 타이밍 ----------

        [Test]
        public void ApplyLockAttempt_FourConsecutiveHits_Unlocks()
        {
            var p = AtLockStage();

            for (int i = 0; i < 3; i++)
            {
                Assert.That(p.ApplyLockAttempt(hit: true).Unlocked, Is.False);
            }
            var last = p.ApplyLockAttempt(hit: true);

            Assert.That(last.Unlocked, Is.True);
            Assert.That(last.Streak, Is.EqualTo(4));
            Assert.That(p.Stage, Is.EqualTo(SafeStage.Open));
        }

        // "미스 시 1연속부터" + 미스는 매회 삑
        [Test]
        public void ApplyLockAttempt_Miss_ResetsStreakAndBeeps()
        {
            var p = AtLockStage();
            p.ApplyLockAttempt(hit: true);
            p.ApplyLockAttempt(hit: true);
            p.ApplyLockAttempt(hit: true);

            var miss = p.ApplyLockAttempt(hit: false);

            Assert.That(miss.BeepEmitted, Is.True);
            Assert.That(miss.Streak, Is.EqualTo(0));
            Assert.That(p.LockStreak, Is.EqualTo(0));
            Assert.That(p.Stage, Is.EqualTo(SafeStage.Lock));
        }

        [Test]
        public void ApplyLockAttempt_Hit_DoesNotBeep()
        {
            Assert.That(AtLockStage().ApplyLockAttempt(hit: true).BeepEmitted, Is.False);
        }

        [Test]
        public void ApplyLockAttempt_InDialStage_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => NewProgress().ApplyLockAttempt(hit: true));
        }

        // ---------- 3단계: 연타 개방 ----------

        [Test]
        public void AddOpenProgress_AccumulatesAndOpensAtGauge()
        {
            var p = AtOpenStage();

            var half = p.AddOpenProgress(1.5f);
            Assert.That(half.Opened, Is.False);
            Assert.That(half.Progress01, Is.EqualTo(0.5f).Within(0.0001f));

            var done = p.AddOpenProgress(1.5f);
            Assert.That(done.Opened, Is.True);
            Assert.That(done.Progress01, Is.EqualTo(1f));
            Assert.That(p.IsOpened, Is.True);
        }

        [Test]
        public void AddOpenProgress_NegativeAmount_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => AtOpenStage().AddOpenProgress(-0.1f));
        }

        // deltaTime 0 프레임(로드 직후·timeScale 0)은 정상 상황 — no-op으로 통과 (J1 리뷰)
        [Test]
        public void AddOpenProgress_ZeroAmount_IsNoOp()
        {
            var p = AtOpenStage();
            p.AddOpenProgress(1.5f);

            var result = p.AddOpenProgress(0f);

            Assert.That(result.Opened, Is.False);
            Assert.That(result.Progress01, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(p.OpenGauge, Is.EqualTo(1.5f));
        }

        // "한 번 열리면 재잠금 없음" — 열린 뒤에는 어떤 단계 조작도 불가
        [Test]
        public void AddOpenProgress_AfterOpened_Throws()
        {
            var p = AtOpenStage();
            p.AddOpenProgress(3f);

            Assert.Throws<InvalidOperationException>(() => p.AddOpenProgress(1f));
        }

        // ---------- 진행도 이원화 ----------

        // 취소·교대 시: 다이얼 문제·기록·누적 미스는 유지 — 교대가 릴레이가 된다
        [Test]
        public void ResetTransientState_KeepsDialHistoryAndMissCount()
        {
            var p = NewProgress();
            p.SubmitDialGuess("5678");
            p.SubmitDialGuess("5679");

            p.ResetTransientState();

            Assert.That(p.DialHistory.Count, Is.EqualTo(2));
            Assert.That(p.DialMissCount, Is.EqualTo(2));
            // 유지된 미스 누적 위에서 3회째 미스가 삑 — 티커가 교대를 넘어 이어진다
            Assert.That(p.SubmitDialGuess("5681").BeepEmitted, Is.True);
        }

        [Test]
        public void ResetTransientState_ClearsLockStreak()
        {
            var p = AtLockStage();
            p.ApplyLockAttempt(hit: true);
            p.ApplyLockAttempt(hit: true);

            p.ResetTransientState();

            Assert.That(p.LockStreak, Is.EqualTo(0));
            Assert.That(p.Stage, Is.EqualTo(SafeStage.Lock)); // 단계 자체는 유지
        }

        [Test]
        public void ResetTransientState_ClearsOpenGauge()
        {
            var p = AtOpenStage();
            p.AddOpenProgress(2.5f);

            p.ResetTransientState();

            Assert.That(p.OpenGauge, Is.EqualTo(0f));
            Assert.That(p.Stage, Is.EqualTo(SafeStage.Open));
        }

        // ---------- 빠루 생략 ----------

        [Test]
        public void SkipCurrentStage_AdvancesThroughAllStages()
        {
            var p = NewProgress();

            p.SkipCurrentStage();
            Assert.That(p.Stage, Is.EqualTo(SafeStage.Lock));
            p.SkipCurrentStage();
            Assert.That(p.Stage, Is.EqualTo(SafeStage.Open));
            p.SkipCurrentStage(); // 3빠루런 — 개방 단계 생략 = 즉시 개방
            Assert.That(p.IsOpened, Is.True);
        }

        [Test]
        public void SkipCurrentStage_WhenOpened_Throws()
        {
            var p = NewProgress();
            p.SkipCurrentStage();
            p.SkipCurrentStage();
            p.SkipCurrentStage();

            Assert.Throws<InvalidOperationException>(() => p.SkipCurrentStage());
        }

        // ---------- 릴레이 시나리오: 신참이 쌓은 기록을 에이스가 이어받아 마무리 ----------

        [Test]
        public void Scenario_HandoffRelay_SecondOperatorFinishesFromSharedHistory()
        {
            var p = NewProgress("1234");
            // 신참: 미스 2회 쌓고 취소당함 (조작 일시 상태만 초기화)
            p.SubmitDialGuess("5678");
            p.SubmitDialGuess("4321");
            p.ResetTransientState();

            // 에이스: 공유 기록(2줄) 위에서 이어서 풀고 자물쇠·개방까지 완료
            Assert.That(p.DialHistory.Count, Is.EqualTo(2));
            Assert.That(p.SubmitDialGuess("1234").Solved, Is.True);
            for (int i = 0; i < 4; i++)
            {
                p.ApplyLockAttempt(hit: true);
            }
            p.AddOpenProgress(3f);

            Assert.That(p.IsOpened, Is.True);
            Assert.That(p.DialMissCount, Is.EqualTo(2)); // 총 삑 0회 — 3미스 문턱을 안 넘음
        }
    }
}
