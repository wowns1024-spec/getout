using GetOut.Network;
using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// <see cref="PhotonErrorCode"/> 의 표다.
    ///
    /// <para>
    /// ★ <b>이 표가 보는 것은 「속지 않는가」다.</b> 읽는 대상인 실패 문장이
    /// <b>UserID 를 품고</b>, UserID 는 <b>클라이언트가 주장하는 문자열</b>이다.
    /// 그래서 이름에 꼬리표를 통째로 심을 수 있다 — <b>양성보다 음성이 많은 이유다.</b>
    /// </para>
    ///
    /// <para>
    /// 실측 문장은 <b>로그에서 떠 왔다</b>(식별자만 가린다). 형식이 바뀌면
    /// <b>이 표가 먼저 깨지는 것이 목적이다.</b>
    /// </para>
    /// </summary>
    public class PhotonErrorCodeTests
    {
        // ────────────────────────────────────────────────────────────
        //  실측 문장 — 2026-10-02 로그에서 떠 왔다
        // ────────────────────────────────────────────────────────────

        private const string AlreadyJoined =
            "Join failed: UserId 'dev:집주인' already joined the specified game (JoinMode=0). (ErrorCode: 32746)";

        private const string FoundInactive =
            "Found inactive UserId 'dev:도둑A', but not rejoining (JoinMode=0). (ErrorCode: 32749)";

        private const string GameFull = "Game full (ErrorCode: 32765)";
        private const string GameClosed = "Game closed (ErrorCode: 32764)";
        private const string GameMissing = "Game does not exist (ErrorCode: 32758)";

        /// <summary>
        /// ★ 생성 경로에서 나온 실측 문장이다 (t20-0028). <c>ShutdownReason</c> 으로
        /// 먼저 갈려 <b>운영에서는 이 함수까지 오지 않는다.</b> 그래도 표에 두는 것은
        /// <b>모양의 근거가 실측 문장 전부라는 것을 여기서 고정하기 위해서다.</b>
        /// </summary>
        private const string GameIdTaken = "A game with the specified id already exist. (ErrorCode: 32766)";

        /// <summary>★ 코드가 아예 없는 실측 사례. 「표식 누락」이 가정이 아니라 실재다.</summary>
        private const string NoCode = "Connection Refused";

        // ────────────────────────────────────────────────────────────
        //  양성 — 끝에 붙은 코드를 읽는다
        // ────────────────────────────────────────────────────────────

        [TestCase(AlreadyJoined, 32746, TestName = "이미 참가 중 — 32746")]
        [TestCase(FoundInactive, 32749, TestName = "비활성 자리 남음 — 32749")]
        [TestCase(GameFull, 32765, TestName = "정원 초과 — 32765")]
        [TestCase(GameClosed, 32764, TestName = "방이 닫힘 — 32764")]
        [TestCase(GameMissing, 32758, TestName = "방 없음 — 32758")]
        [TestCase(GameIdTaken, 32766, TestName = "★ 생성 경로 — 방 코드 충돌 32766")]
        public void 끝에_붙은_코드를_읽는다(string message, int expected)
        {
            Assert.That(PhotonErrorCode.TryReadTrailing(message, out int code), Is.True);
            Assert.That(code, Is.EqualTo(expected));
        }

        [Test]
        public void 끝의_공백은_떼고_읽는다()
        {
            Assert.That(PhotonErrorCode.TryReadTrailing(GameFull + "   \r\n", out int code), Is.True);
            Assert.That(code, Is.EqualTo(32765));
        }

        // ────────────────────────────────────────────────────────────
        //  음성 — 읽지 못하면 false 다
        // ────────────────────────────────────────────────────────────

        [TestCase(null, TestName = "null")]
        [TestCase("", TestName = "빈 문자열")]
        [TestCase("   ", TestName = "공백뿐")]
        [TestCase(NoCode, TestName = "★ 코드가 아예 없다 (실측)")]
        [TestCase("Game full (ErrorCode: )", TestName = "숫자가 비었다")]
        [TestCase("Game full (ErrorCode: 서른둘)", TestName = "숫자가 아니다")]
        [TestCase("Game full (ErrorCode: 32765", TestName = "닫는 괄호가 없다")]
        public void 못_읽으면_거짓이다(string message)
        {
            Assert.That(PhotonErrorCode.TryReadTrailing(message, out int code), Is.False);
            Assert.That(code, Is.Zero, "실패했으면 값을 남기지 않는다");
        }

        // ────────────────────────────────────────────────────────────
        //  ★★ 여기가 이 표의 목적이다 — 식별자에 심은 가짜 표식
        //
        //  UserID 는 클라이언트가 주장하는 값이라 이런 이름을 쓸 수 있다.
        //  「포함」으로 찾으면 ★ 앞쪽의 가짜를 읽고 오판한다.
        // ────────────────────────────────────────────────────────────

        /// <summary>이름 안에 꼬리표를 통째로 심고, 진짜 코드는 다른 값인 경우.</summary>
        private const string FakeInsideRealDifferent =
            "Join failed: UserId 'x(ErrorCode: 32746)x' already joined the specified game (JoinMode=0). (ErrorCode: 32765)";

        /// <summary>이름 안에만 꼬리표가 있고 끝에는 없는 경우.</summary>
        private const string FakeInsideNoneAtEnd =
            "Join failed: UserId 'x(ErrorCode: 32746)x' already joined the specified game (JoinMode=0)";

        [Test]
        public void 식별자_안의_가짜를_읽지_않는다()
        {
            Assert.That(PhotonErrorCode.TryReadTrailing(FakeInsideRealDifferent, out int code), Is.True);
            Assert.That(code, Is.EqualTo(32765),
                "★ 끝에 붙은 진짜 코드를 읽어야 한다. 앞쪽 가짜(32746)가 아니다");
        }

        [Test]
        public void 끝에_없으면_가짜가_있어도_거짓이다()
        {
            Assert.That(PhotonErrorCode.TryReadTrailing(FakeInsideNoneAtEnd, out int code), Is.False,
                "★ 꼬리표가 있어도 끝이 아니면 못 읽은 것이다");
            Assert.That(code, Is.Zero);
        }
    }
}
