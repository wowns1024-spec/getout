using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // 탈출 시간 창 경계 검증. GAME_RULES: "5분이 되면 사용 가능" — 개방 정각 포함,
    // "완료 시각이 6분과 같거나 빠를 때만 성공" — 마감 정각 포함.
    public class EscapeTimeWindowTests
    {
        private static readonly EscapeTimeWindow Window = new EscapeTimeWindow(300f, 360f);

        [Test]
        public void BeforeOpen_DeniesEscapeNotOpen()
        {
            Assert.AreEqual(HoldDenyReason.EscapeNotOpen, Window.JudgeAt(299f));
        }

        // "5분이 되면 사용 가능" — 개방 정각부터 허용
        [Test]
        public void AtExactOpen_Allows()
        {
            Assert.AreEqual(HoldDenyReason.None, Window.JudgeAt(300f));
        }

        [Test]
        public void InsideWindow_Allows()
        {
            Assert.AreEqual(HoldDenyReason.None, Window.JudgeAt(330f));
        }

        // "같거나 빠를 때만 성공" — 마감 정각까지 허용
        [Test]
        public void AtExactClose_Allows()
        {
            Assert.AreEqual(HoldDenyReason.None, Window.JudgeAt(360f));
        }

        [Test]
        public void AfterClose_DeniesEscapeClosed()
        {
            Assert.AreEqual(HoldDenyReason.EscapeClosed, Window.JudgeAt(360.01f));
        }

        [Test]
        public void Constructor_NegativeOpen_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new EscapeTimeWindow(-1f, 360f));
        }

        // 마감이 개방보다 빠르거나 같으면 창이 성립하지 않는다 (default 우회 방지 근거)
        [Test]
        public void Constructor_CloseNotAfterOpen_Throws(
            [Values(300f, 299f)] float closesAt)
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new EscapeTimeWindow(300f, closesAt));
        }
    }
}
