using System.Linq;
using System.Text;
using GetOut.Network;
using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// <see cref="DisplayNameToken"/> 의 표다.
    ///
    /// <para>
    /// 이 표가 보는 것은 둘이다 — <b>보낸 이름이 그대로 돌아오는가</b>와
    /// <b>이상한 토큰이 들어왔을 때 이름이 안 되는가.</b> 뒤쪽이 더 중요하다.
    /// 토큰은 상대가 만든 바이트 배열이라 <b>우리 클라이언트가 보냈다는 보장이 없다.</b>
    /// </para>
    /// </summary>
    public class DisplayNameTokenTests
    {
        private static string Repeat(string unit, int count)
            => string.Concat(Enumerable.Repeat(unit, count));

        /// <summary>이모지 하나. <c>char</c> 둘(서로게이트 쌍)이고 UTF-8 로는 4바이트다.</summary>
        private static readonly string Emoji = char.ConvertFromUtf32(0x1F600);

        // ────────────────────────────────────────────────────────────
        //  왕복
        // ────────────────────────────────────────────────────────────

        [TestCase("집주인", TestName = "한글이 왕복한다")]
        [TestCase("SwiftFox42", TestName = "영문·숫자가 왕복한다")]
        [TestCase("a b c", TestName = "가운데 공백은 남는다")]
        public void 왕복한다(string name)
        {
            Assert.That(DisplayNameToken.Decode(DisplayNameToken.Encode(name)), Is.EqualTo(name));
        }

        [Test]
        public void 이모지도_왕복한다()
        {
            string name = "도둑" + Emoji;

            Assert.That(DisplayNameToken.Decode(DisplayNameToken.Encode(name)), Is.EqualTo(name));
        }

        // ────────────────────────────────────────────────────────────
        //  실을 것이 없는 경우 — null 이다. 빈 배열이 아니다
        // ────────────────────────────────────────────────────────────

        [TestCase(null, TestName = "null 이름은 토큰이 없다")]
        [TestCase("", TestName = "빈 이름은 토큰이 없다")]
        [TestCase("   ", TestName = "공백뿐인 이름은 토큰이 없다")]
        public void 실을_것이_없으면_null(string name)
        {
            Assert.That(DisplayNameToken.Encode(name), Is.Null,
                "StartGameArgs.ConnectionToken 의 기본값이 null(빈 토큰)이다");
        }

        [Test]
        public void 토큰이_없으면_빈_이름이다()
        {
            Assert.That(DisplayNameToken.Decode(null), Is.Empty);
            Assert.That(DisplayNameToken.Decode(new byte[0]), Is.Empty);
        }

        // ────────────────────────────────────────────────────────────
        //  보내는 쪽 — 상한을 모르는 통로에 필요 이상을 싣지 않는다
        // ────────────────────────────────────────────────────────────

        [Test]
        public void 긴_이름은_잘려서_실린다()
        {
            string over = Repeat("가", 100);

            byte[] token = DisplayNameToken.Encode(over);

            Assert.That(token.Length, Is.LessThanOrEqualTo(DisplayNameToken.MaxBytes));
            Assert.That(DisplayNameToken.Decode(token),
                Is.EqualTo(DisplayNameRules.Cut(over)), "자르는 규칙이 한 벌이어야 한다");
        }

        /// <summary>
        /// ★ 상한이 정말로 「규칙을 지킨 최대 이름」을 담는지 본다.
        /// 4바이트 문자 32개가 정확히 <see cref="DisplayNameToken.MaxBytes"/> 다.
        /// </summary>
        [Test]
        public void 가장_큰_합법_이름이_상한에_딱_든다()
        {
            string biggest = Repeat(Emoji, DisplayNameRules.MaxCodePoints);

            byte[] token = DisplayNameToken.Encode(biggest);

            Assert.That(token.Length, Is.EqualTo(DisplayNameToken.MaxBytes));
            Assert.That(DisplayNameToken.Decode(token), Is.EqualTo(biggest));
        }

        // ────────────────────────────────────────────────────────────
        //  ★★ 받는 쪽 — 보내는 쪽을 믿지 않는다
        // ────────────────────────────────────────────────────────────

        /// <summary>
        /// ★ 상한을 지킨 토큰이어도 전선 상한은 넘을 수 있다 —
        /// ASCII 는 글자당 1바이트라 128바이트가 코드포인트 128개다.
        /// <b>받는 쪽이 자르지 않으면 여기서 샌다.</b>
        /// </summary>
        [Test]
        public void 상한_안의_토큰도_전선_길이로_자른다()
        {
            byte[] token = Encoding.UTF8.GetBytes(Repeat("a", DisplayNameToken.MaxBytes));

            Assert.That(token.Length, Is.EqualTo(DisplayNameToken.MaxBytes), "전제 — 상한을 지킨 토큰이다");
            Assert.That(DisplayNameToken.Decode(token).Length,
                Is.EqualTo(DisplayNameRules.MaxCodePoints));
        }

        [Test]
        public void 상한을_넘는_토큰은_버린다()
        {
            byte[] token = Encoding.UTF8.GetBytes(Repeat("a", DisplayNameToken.MaxBytes + 1));

            Assert.That(DisplayNameToken.Decode(token), Is.Empty,
                "우리 규칙으로 만든 토큰이 아니다 — 부르는 쪽이 대체 이름으로 떨어진다");
        }

        /// <summary>
        /// ★ <c>Encoding.UTF8</c> 을 그대로 썼으면 이 토큰이 <b>물음표가 섞인 이름</b>이 되어
        /// 명부에 오른다. 못 읽으면 못 읽었다고 해야 한다.
        /// </summary>
        [Test]
        public void 깨진_바이트는_이름이_되지_않는다()
        {
            byte[] token = { 0xFF, 0xFE, 0xFD };

            Assert.That(DisplayNameToken.Decode(token), Is.Empty);
        }

        [Test]
        public void 쌍이_잘린_UTF8_도_버린다()
        {
            // 한글 한 글자(3바이트)의 앞 2바이트만 보낸다. 중간에서 끊긴 전송처럼 보이는 꼴이다.
            byte[] full = Encoding.UTF8.GetBytes("가");
            byte[] truncated = { full[0], full[1] };

            Assert.That(DisplayNameToken.Decode(truncated), Is.Empty);
        }

        [Test]
        public void 널바이트가_섞여도_던지지_않는다()
        {
            // 0x00 은 합법 UTF-8 이라 해석은 된다. 여기서 보는 것은 ★ 예외가 안 나가는 것이다 —
            // 제어문자를 버리는 일은 UI 가 이미 한다(DisplayNameRules 주석).
            byte[] token = { 0x61, 0x00, 0x62 };

            Assert.That(() => DisplayNameToken.Decode(token), Throws.Nothing);
        }
    }
}
