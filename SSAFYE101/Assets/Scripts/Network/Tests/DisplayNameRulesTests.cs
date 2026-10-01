using System.Linq;
using GetOut.Network;
using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// <see cref="DisplayNameRules.Cut"/> 의 표다.
    ///
    /// <para>
    /// 이 함수가 막는 것은 하나다 — <b>전선(<c>NetworkString&lt;_32&gt;</c>)보다 긴 이름이
    /// 올라가 Fusion 이 말없이 자르는 것.</b> Steam 이름은 최대 128 UTF-8 바이트라
    /// 넘치는 이름이 실제로 온다.
    /// </para>
    ///
    /// <para>
    /// ★ 제어문자·리치텍스트·빈 이름 대체는 <b>여기서 보지 않는다.</b> UI 가 이미 하고 있고
    /// 단언도 있다. 두 곳이 같은 일을 하면 어긋났을 때 어느 쪽이 맞는지 모르게 된다.
    /// </para>
    /// </summary>
    public class DisplayNameRulesTests
    {
        private static string Repeat(string unit, int count)
            => string.Concat(Enumerable.Repeat(unit, count));

        /// <summary>이모지 하나. <c>char</c> 둘(서로게이트 쌍)이지만 코드포인트는 하나다.</summary>
        private static readonly string Emoji = char.ConvertFromUtf32(0x1F600);

        [TestCase(null, "", TestName = "null 은 빈 문자열")]
        [TestCase("", "", TestName = "빈 문자열은 그대로")]
        [TestCase("   ", "", TestName = "공백뿐이면 빈 문자열")]
        [TestCase("집주인", "집주인", TestName = "짧은 이름은 그대로")]
        [TestCase("  집주인  ", "집주인", TestName = "앞뒤 공백은 뗀다")]
        public void 표_기본(string raw, string expected)
        {
            Assert.That(DisplayNameRules.Cut(raw), Is.EqualTo(expected));
        }

        [Test]
        public void 상한과_같으면_그대로_둔다()
        {
            string exact = Repeat("가", DisplayNameRules.MaxCodePoints);

            Assert.That(DisplayNameRules.Cut(exact), Is.EqualTo(exact), "32개는 자를 이유가 없다");
        }

        [Test]
        public void 상한을_넘으면_상한까지만_남는다()
        {
            string over = Repeat("가", DisplayNameRules.MaxCodePoints + 1);

            string cut = DisplayNameRules.Cut(over);

            Assert.That(cut.Length, Is.EqualTo(DisplayNameRules.MaxCodePoints));
            Assert.That(over.StartsWith(cut), Is.True, "앞에서부터 남긴다");
        }

        /// <summary>
        /// ★ 이 테스트가 이 파일의 이유다. <c>char</c> 로 세면 여기서 깨진다.
        /// </summary>
        [Test]
        public void 이모지는_하나로_세고_쌍을_가르지_않는다()
        {
            // 코드포인트 33개 = 이모지 33개. char 로는 66개다.
            string over = Repeat(Emoji, DisplayNameRules.MaxCodePoints + 1);

            string cut = DisplayNameRules.Cut(over);

            Assert.That(cut.Length, Is.EqualTo(DisplayNameRules.MaxCodePoints * 2),
                "코드포인트 32개 = char 64개여야 한다 — char 로 셌으면 32가 된다");
            Assert.That(char.IsLowSurrogate(cut[cut.Length - 1]), Is.True,
                "쌍의 뒷글자로 끝나야 한다 — 앞글자에서 끊기면 깨진 글자가 남는다");
        }

        [Test]
        public void 상한_직전에_쌍이_와도_가르지_않는다()
        {
            // 앞에 31개, 그 다음이 이모지. 32번째가 쌍이라 통째로 들어가야 한다.
            string raw = Repeat("가", DisplayNameRules.MaxCodePoints - 1) + Emoji + "뒤";

            string cut = DisplayNameRules.Cut(raw);

            Assert.That(cut.EndsWith(Emoji), Is.True, "32번째 이모지가 통째로 들어간다");
            Assert.That(cut.Contains("뒤"), Is.False, "33번째는 버린다");
        }

        /// <summary>
        /// Steam 이름의 상한(128 UTF-8 바이트)이 들어와도 전선 상한 아래로 떨어지는지 본다.
        /// <b>이 수가 토큰에 싣는 양의 상한이기도 하다.</b>
        /// </summary>
        [Test]
        public void 자른_뒤에는_UTF8_로도_충분히_작다()
        {
            // 한글은 UTF-8 로 글자당 3바이트다. 128바이트를 넘기도록 넉넉히 만든다.
            string long이름 = Repeat("가", 100);

            string cut = DisplayNameRules.Cut(long이름);

            Assert.That(DisplayNameRules.Utf8ByteCount(cut), Is.LessThanOrEqualTo(128),
                "32 코드포인트면 UTF-8 로도 128바이트를 넘지 않는다");
        }
    }
}
