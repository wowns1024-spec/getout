using GetOut.UI;
using NUnit.Framework;

namespace GetOut.Tests
{
    /// <summary>
    /// 명부 줄 수가 <b>규칙에서 나온 값인가.</b>
    ///
    /// <para>
    /// 세 줄은 임의로 자른 값이 아니다. <c>GAME_RULES</c> 15행이 「집주인 1명 대 도둑 4명, 총 5명」이라
    /// <b>한 도둑이 보는 동료는 정확히 셋</b>이고, 승인 시안도 전부 세 줄이다.
    /// </para>
    ///
    /// <para>
    /// <b>이 검사가 지키는 것은 숫자가 아니라 유도다.</b> 정원이 바뀌면 이 검사가 먼저 걸리고,
    /// 그때 줄 수와 승인 시안을 같이 고쳐야 한다는 것을 알려 준다 — 숫자만 조용히 바꾸면
    /// 화면과 시안이 어긋난 채로 남는다.
    /// </para>
    /// </summary>
    public sealed class ThiefRosterRowsTests
    {
        private const int TotalPlayers = 5;   // GAME_RULES 15행
        private const int Homeowners = 1;     // GAME_RULES 15행

        [Test]
        public void 명부_줄_수는_정원에서_나온다()
        {
            int teammates = TotalPlayers - Homeowners - 1;   // 나를 뺀 도둑

            Assert.AreEqual(teammates, ThiefHudView.TeammateRows,
                "정원이 바뀌었다면 명부 줄 수와 승인 시안을 같이 고쳐야 한다. " +
                "숫자만 바꾸면 화면과 시안이 어긋난 채로 남는다.");
        }
    }
}
