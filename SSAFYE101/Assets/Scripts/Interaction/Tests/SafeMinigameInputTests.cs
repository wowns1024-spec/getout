using System;
using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // 금고 미니게임 클라→Host 입구의 순수 규칙 — 추측 형식 검사(던지지 않는 판), 기록 코덱, 연타 간격.
    // RPC 배달·권한자 검증은 Fusion에 묶여 있어 다중 아바타 하네스(HarnessScenarios G)가 실측한다.
    public class SafeMinigameInputTests
    {
        private static SafeCrackingSettings Settings(int poolMin = 1, int poolMax = 9, int digits = 4) =>
            new SafeCrackingSettings(digits, poolMin, poolMax, 3, 4, 3f);

        [Test]
        public void IsValidCode_WellFormed_True()
        {
            SafeCrackingSettings settings = Settings();
            Assert.IsTrue(SafeCrackingProgress.IsValidCode(in settings, "1234"));
            Assert.IsTrue(SafeCrackingProgress.IsValidCode(in settings, "9871"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("123")]     // 자릿수 부족
        [TestCase("12345")]   // 자릿수 초과
        [TestCase("0123")]    // 풀(1~9) 밖의 0
        [TestCase("1123")]    // 중복
        [TestCase("12a4")]    // 숫자 아님
        public void IsValidCode_Malformed_False(string code)
        {
            SafeCrackingSettings settings = Settings();
            Assert.IsFalse(SafeCrackingProgress.IsValidCode(in settings, code));
        }

        // 던지는 검증과 같은 규칙 — 코어가 받아 주는 것만 참이어야 RPC 입구가 예외를 만나지 않는다.
        [TestCase("1234", true)]
        [TestCase("1123", false)]
        [TestCase("0123", false)]
        public void IsValidCode_AgreesWithSubmitDialGuess(string code, bool expected)
        {
            SafeCrackingSettings settings = Settings();
            SafeCrackingProgress progress = new SafeCrackingProgress(settings, "5678");
            Assert.AreEqual(expected, SafeCrackingProgress.IsValidCode(in settings, code));
            if (expected)
            {
                Assert.DoesNotThrow(() => progress.SubmitDialGuess(code));
            }
            else
            {
                Assert.Throws<ArgumentException>(() => progress.SubmitDialGuess(code));
            }
        }

        [TestCase("1234", 1, 2)]
        [TestCase("9876", 4, 0)]
        [TestCase("0123", 0, 3)]        // 앞자리 0이 살아남아야 한다
        [TestCase("0000000000", 0, 0)]  // 최대 10자리, 전부 0
        [TestCase("9", 0, 0)]           // 1자리
        public void Codec_RoundTrip(string guess, int strikes, int balls)
        {
            long packed = SafeDialHistoryCodec.Pack(guess, strikes, balls);
            SafeDialGuessRecord record = SafeDialHistoryCodec.Unpack(packed);
            Assert.AreEqual(guess, record.Guess);
            Assert.AreEqual(strikes, record.Strikes);
            Assert.AreEqual(balls, record.Balls);
        }

        [Test]
        public void Codec_DistinctRecords_DistinctValues()
        {
            Assert.AreNotEqual(SafeDialHistoryCodec.Pack("1234", 1, 2), SafeDialHistoryCodec.Pack("1234", 2, 1));
            Assert.AreNotEqual(SafeDialHistoryCodec.Pack("0123", 0, 0), SafeDialHistoryCodec.Pack("123", 0, 0));
        }

        [Test]
        public void Codec_RejectsBadInput()
        {
            Assert.Throws<ArgumentNullException>(() => SafeDialHistoryCodec.Pack(null, 0, 0));
            Assert.Throws<ArgumentException>(() => SafeDialHistoryCodec.Pack("", 0, 0));
            Assert.Throws<ArgumentException>(() => SafeDialHistoryCodec.Pack("12345678901", 0, 0));
            Assert.Throws<ArgumentException>(() => SafeDialHistoryCodec.Pack("12x4", 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => SafeDialHistoryCodec.Pack("1234", 16, 0));
        }

        [Test]
        public void TapRule_FirstTapAlwaysAllowed()
        {
            Assert.IsTrue(SafeOpenTapRule.CanTap(-1, 0, 6));
            Assert.IsTrue(SafeOpenTapRule.CanTap(-1, 1000, 6));
        }

        [TestCase(100, 105, 6, false)] // 간격 미만
        [TestCase(100, 106, 6, true)]  // 정각
        [TestCase(100, 107, 6, true)]
        [TestCase(100, 100, 6, false)] // 같은 틱
        [TestCase(100, 101, 0, true)]  // 간격 0은 틱당 1회
        [TestCase(100, 100, 0, false)]
        public void TapRule_Interval(int lastTick, int nowTick, int interval, bool expected)
        {
            Assert.AreEqual(expected, SafeOpenTapRule.CanTap(lastTick, nowTick, interval));
        }
    }
}
