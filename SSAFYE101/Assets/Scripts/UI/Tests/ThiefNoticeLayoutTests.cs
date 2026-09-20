using GetOut.UI;
using NUnit.Framework;

namespace GetOut.Tests
{
    /// <summary>
    /// 도둑 공지가 <b>위 공지를 피하는가.</b>
    ///
    /// <para>
    /// 상단 중앙에 공지를 그리는 곳이 둘이다 — 탈출 배너(<c>EscapeObjectiveHudView</c>, <c>y=-144</c>)와
    /// 도둑 공지(<c>ThiefHudView</c>). 도둑 쪽이 <c>-140</c> 에 고정돼 있어 <b>둘이 겹쳤다.</b>
    /// 집주인 함정 공지는 이미 <see cref="HudFeedbackLayout"/> 으로 그 자리를 피하고 있었다.
    /// </para>
    ///
    /// <para>
    /// 여기서 재는 것은 <b>규칙</b>이다 — 위 공지가 서면 아래 공지의 자리가 내려가는가.
    /// 실제 화면에서 겹치지 않는지는 실기(E5)가 본다.
    /// </para>
    /// </summary>
    public sealed class ThiefNoticeLayoutTests
    {
        private const int Scene = 7321;
        private readonly object _owner = new object();

        [TearDown]
        public void TearDown() => HudFeedbackLayout.Release(Scene, _owner);

        [Test]
        public void 위_공지가_없으면_기본_자리다()
        {
            Assert.AreEqual(-150f, HudFeedbackLayout.TrapNoticeTop(Scene));
        }

        [Test]
        public void 위_공지가_서면_그_아래로_내려간다()
        {
            // 탈출 배너가 y=-144 에 높이 106 으로 서면 아랫변은 -250 이다.
            HudFeedbackLayout.SetTopNotice(Scene, _owner, -250f);

            float top = HudFeedbackLayout.TrapNoticeTop(Scene);

            Assert.Less(top, -250f, "위 공지의 아랫변보다 더 내려가야 겹치지 않는다");
        }

        [Test]
        public void 위_공지가_사라지면_되돌아온다()
        {
            HudFeedbackLayout.SetTopNotice(Scene, _owner, -250f);
            HudFeedbackLayout.SetTopNotice(Scene, _owner, null);

            Assert.AreEqual(-150f, HudFeedbackLayout.TrapNoticeTop(Scene),
                "돌아오지 않으면 공지가 계속 아래에 남는다");
        }

        [Test]
        public void 다른_씬의_공지를_보지_않는다()
        {
            HudFeedbackLayout.SetTopNotice(Scene + 1, _owner, -400f);

            Assert.AreEqual(-150f, HudFeedbackLayout.TrapNoticeTop(Scene),
                "멀티피어에서 씬 핸들이 피어를 가른다");

            HudFeedbackLayout.Release(Scene + 1, _owner);
        }
    }
}
