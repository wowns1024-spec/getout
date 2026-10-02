using System.Linq;
using System.Text;
using GetOut.Network;
using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// <see cref="DisplayNameRules.Cut"/> 의 표다.
    ///
    /// <para>
    /// 이 함수가 막는 것은 둘이다.
    /// <list type="number">
    /// <item><b>전선(<c>NetworkString&lt;_32&gt;</c>)보다 긴 이름이 올라가 Fusion 이
    /// 말없이 자르는 것.</b> Steam 이름은 최대 128 UTF-8 바이트라 넘치는 이름이 실제로 온다.</item>
    /// <item><b>제어문자가 명부에 오르는 것.</b> 로비 경로에는 그것을 버리는 자리가
    /// 여기 말고 없다 — <c>ThiefHudView.Clean</c> 은 본게임 도둑 HUD 의 다른 타입을 다룬다.</item>
    /// </list>
    /// </para>
    ///
    /// <para>
    /// ★ 리치텍스트와 칸 넘침은 <b>여기서 보지 않는다.</b> 로비 이름 라벨이
    /// <c>richText = false</c> 와 <c>Ellipsis</c> 로 이미 막는다.
    /// 두 곳이 같은 일을 하면 어긋났을 때 어느 쪽이 맞는지 모르게 된다.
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

        // ────────────────────────────────────────────────────────────
        //  제어문자 — 로비 경로에서는 여기가 유일한 자리다
        // ────────────────────────────────────────────────────────────

        [TestCase("집\n주인", "집주인", TestName = "줄바꿈을 버린다")]
        [TestCase("집\t주인", "집주인", TestName = "탭을 버린다")]
        [TestCase("집\u0007주인", "집주인", TestName = "벨 문자를 버린다")]
        [TestCase("\u0001집주인", "집주인", TestName = "앞에 붙은 것도 버린다")]
        public void 제어문자를_버린다(string raw, string expected)
        {
            Assert.That(DisplayNameRules.Cut(raw), Is.EqualTo(expected));
        }

        [Test]
        public void 제어문자뿐이면_빈_문자열이다()
        {
            Assert.That(DisplayNameRules.Cut("\u0001\u0002\u0003"), Is.Empty,
                "부르는 쪽이 대체 이름으로 떨어진다");
        }

        /// <summary>
        /// ★ 세고 나서 버리면 제어문자를 섞은 만큼 이름이 짧아진다.
        /// <b>남긴 글자만 상한을 먹어야 한다.</b>
        /// </summary>
        [Test]
        public void 버린_글자는_상한을_먹지_않는다()
        {
            // 「가\u0001」 를 40번 — 제어문자를 세면 20자에서 끊긴다.
            string raw = Repeat("가\u0001", 40);

            string cut = DisplayNameRules.Cut(raw);

            Assert.That(cut, Is.EqualTo(Repeat("가", DisplayNameRules.MaxCodePoints)));
        }

        /// <summary>
        /// ★ 제어문자가 공백을 막고 있으면 처음 <c>Trim</c> 이 그 공백에 닿지 못한다.
        /// </summary>
        [Test]
        public void 제어문자_뒤에_가려졌던_공백도_뗀다()
        {
            Assert.That(DisplayNameRules.Cut("\u0001  집주인  \u0001"), Is.EqualTo("집주인"));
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

        // ────────────────────────────────────────────────────────────
        //  ★ 짝 없는 서로게이트 — 쌍이 아니라 「반쪽만 들어온」 경우다
        //
        //  쌍을 안 가르는 것과 반쪽을 버리는 것은 다른 일이다. 앞은 우리가
        //  만들지 않겠다는 약속이고, 뒤는 ★ 들어온 것을 치우는 일이다.
        //  !708 리뷰(2026-10-02)에서 뒤쪽이 비어 있는 것이 나왔다 —
        //  반쪽은 쌍도 아니고 IsControl 도 거짓이라 그대로 통과했다.
        // ────────────────────────────────────────────────────────────

        /// <summary>쌍의 앞글자만. 뒤에 짝이 없다.</summary>
        private const char LoneHigh = '\uD800';

        /// <summary>쌍의 뒷글자만. 앞에 짝이 없다.</summary>
        private const char LoneLow = '\uDC00';

        [Test]
        public void 짝_없는_high_서로게이트를_버린다()
        {
            Assert.That(DisplayNameRules.Cut(LoneHigh + "집주인"), Is.EqualTo("집주인"));
        }

        [Test]
        public void 짝_없는_low_서로게이트를_버린다()
        {
            Assert.That(DisplayNameRules.Cut("집주인" + LoneLow), Is.EqualTo("집주인"));
        }

        /// <summary>
        /// ★ 둘이 같이 성립해야 한다. 반쪽을 버리면서 온전한 쌍까지 버리면
        /// 이모지가 든 이름이 조용히 망가진다.
        /// </summary>
        [Test]
        public void 쌍은_그대로_두고_반쪽만_버린다()
        {
            string raw = Emoji + LoneHigh + "도둑";

            Assert.That(DisplayNameRules.Cut(raw), Is.EqualTo(Emoji + "도둑"));
        }

        /// <summary>
        /// ★ 순서가 중요하다. <c>high + low</c> 로 붙이면 그것은 <b>정상 쌍</b>이고
        /// (U+D800 U+DC00 = U+10000) 버리면 안 된다. 처음에 그렇게 썼다가
        /// 이 표가 실패해서 알았다 — <b>코드가 아니라 표가 틀린 것이었다.</b>
        /// 반쪽만 둘을 만들려면 <c>low</c> 를 앞에 둔다.
        /// </summary>
        [Test]
        public void 반쪽뿐이면_빈_문자열이다()
        {
            Assert.That(DisplayNameRules.Cut(LoneLow.ToString() + LoneHigh), Is.Empty,
                "부르는 쪽이 대체 이름으로 떨어진다");
        }

        [Test]
        public void 정상_쌍은_반쪽_취급하지_않는다()
        {
            // 위 표의 반례. 같은 두 글자를 ★ 순서만 바꾸면 버리면 안 되는 값이다.
            string pair = LoneHigh.ToString() + LoneLow;

            Assert.That(DisplayNameRules.Cut(pair), Is.EqualTo(pair),
                "U+D800 U+DC00 은 U+10000 한 글자다");
        }

        [Test]
        public void 버린_반쪽은_상한을_먹지_않는다()
        {
            // 제어문자와 같은 규칙이다. 버린 글자는 세지 않는다.
            string raw = LoneHigh + Repeat("가", DisplayNameRules.MaxCodePoints);

            Assert.That(DisplayNameRules.Cut(raw),
                Is.EqualTo(Repeat("가", DisplayNameRules.MaxCodePoints)));
        }

        /// <summary>
        /// ★★ 이 표가 보는 진짜 결과. <c>DisplayNameToken.Encode</c> 는 엄격한 UTF-8 로
        /// 굽기 때문에 반쪽이 남아 있으면 <c>EncoderFallbackException</c> 을 던지고,
        /// 그 예외가 <c>SessionCoordinator</c> 에서 「네트워크 오류」로 둔갑한다.
        /// <b>여기서 버리면 그 경로가 아예 생기지 않는다.</b>
        /// </summary>
        [Test]
        public void 잘라_낸_값은_엄격한_UTF8_로_구울_수_있다()
        {
            var strict = new UTF8Encoding(false, throwOnInvalidBytes: true);
            string cut = DisplayNameRules.Cut(LoneHigh + "집주인" + LoneLow);

            Assert.That(() => strict.GetBytes(cut), Throws.Nothing);
        }
    }
}
