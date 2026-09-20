using GetOut.Core;
using GetOut.Interaction;
using GetOut.UI;
using NUnit.Framework;

namespace GetOut.Tests
{
    /// <summary>
    /// 인게임 메뉴가 서는 조건 검사.
    ///
    /// <para>
    /// <b>재는 것은 「관전자가 나갈 수 있는가」다.</b> 아바타 카메라만 보면 탈출·체포로 아바타가
    /// 디스폰된 사람은 메뉴를 못 열고, <b>경기를 나갈 방법이 앱 강제 종료뿐이 된다.</b>
    /// </para>
    /// </summary>
    public sealed class InGameMenuSeatTests
    {
        private const int Scene = 9191;

        private static MatchOutcomeState Settled(MatchEndReason end = MatchEndReason.None)
            => new MatchOutcomeState(true, true, PersonalOutcome.Escaped, end, false);

        [SetUp]
        public void SetUp()
        {
            LocalAvatarCamera.ResetForTests();
            MatchOutcomeFeed.ClearAll();
        }

        [TearDown]
        public void TearDown()
        {
            LocalAvatarCamera.ResetForTests();
            MatchOutcomeFeed.ClearAll();
        }

        [Test]
        public void 아바타가_있으면_자리가_있다()
        {
            LocalAvatarCamera.SetReady(Scene, true);
            Assert.IsTrue(InGameMenuNetworkContext.HasSeat(Scene));
        }

        [Test]
        public void 아바타가_사라져도_관전_중이면_자리가_남는다()
        {
            // 탈출·체포로 디스폰된 상태. 이 사람은 여전히 세션 안에 있다.
            LocalAvatarCamera.SetReady(Scene, false);
            MatchOutcomeFeed.Publish(Scene, Settled());

            Assert.IsTrue(InGameMenuNetworkContext.HasSeat(Scene),
                "관전자가 메뉴를 못 열면 경기를 나갈 방법이 없다");
        }

        [Test]
        public void 아바타도_관전도_없으면_자리가_없다()
        {
            // 로비이거나 스폰 전이다. 여기서 메뉴가 서면 안 된다.
            Assert.IsFalse(InGameMenuNetworkContext.HasSeat(Scene));
        }

        [Test]
        public void 경기가_끝나면_결과_화면에_넘긴다()
        {
            LocalAvatarCamera.SetReady(Scene, false);
            MatchOutcomeFeed.Publish(Scene, Settled(MatchEndReason.AllOutcomesSettled));

            // 결과 화면이 제 나가기를 갖고 있다. 둘이 같이 뜨면 나가기가 두 곳이 된다.
            Assert.IsFalse(InGameMenuNetworkContext.HasSeat(Scene));
        }

        [Test]
        public void 다른_씬의_상태를_보지_않는다()
        {
            LocalAvatarCamera.SetReady(Scene + 1, true);
            MatchOutcomeFeed.Publish(Scene + 1, Settled());

            Assert.IsFalse(InGameMenuNetworkContext.HasSeat(Scene),
                "멀티피어에서 씬 핸들이 피어를 가른다");
        }
    }
}
