using GetOut.Core;
using GetOut.Interaction;
using GetOut.UI;
using NUnit.Framework;

namespace GetOut.Tests
{
    /// <summary>
    /// 관전 진입 조건 검사(B7).
    ///
    /// <para>
    /// <b>UI 가 탈출을 판정하지 않는다.</b> 여기서 고정하는 것은 「공급된 사본을 화면 on/off 로
    /// 옮기는 규칙」이고, 결과 종류로 갈래를 만들지 않는다는 것이다.
    /// </para>
    /// </summary>
    public sealed class SpectatorEntryRulesTests
    {
        private static MatchOutcomeState State(bool roster, bool thief, PersonalOutcome outcome,
            MatchEndReason end = MatchEndReason.None, bool homeownerWon = false)
            => new MatchOutcomeState(roster, thief, outcome, end, homeownerWon);

        [Test]
        public void 맵에_남지_않은_도둑이면_관전자다()
        {
            // 네 결과 전부가 「맵에 없다」다 — 탈출만 관전 진입이 아니다.
            foreach (var outcome in new[]
            {
                PersonalOutcome.Victory, PersonalOutcome.Escaped,
                PersonalOutcome.Arrested, PersonalOutcome.Disconnected
            })
            {
                Assert.IsTrue(SpectatorEntryRules.ShouldSpectate(State(true, true, outcome)), outcome.ToString());
            }
        }

        [Test]
        public void 아직_맵에_있으면_관전하지_않는다()
        {
            Assert.IsFalse(SpectatorEntryRules.ShouldSpectate(
                State(true, true, PersonalOutcome.Undetermined)));
        }

        [Test]
        public void 집주인은_관전하지_않는다()
        {
            // 집주인에게는 개인 결과가 없다. 명부가 왔는데 IsThief 가 거짓인 것이 그 뜻이다.
            Assert.IsFalse(SpectatorEntryRules.ShouldSpectate(
                State(true, false, PersonalOutcome.Undetermined)));
        }

        [Test]
        public void 명부가_오기_전에는_관전하지_않는다()
        {
            // 기본값은 전부 거짓·Undetermined 다. 「아직 맵에 있다」와 「아직 모른다」를
            // 가르지 않으면 로비에서 관전 화면이 뜬다.
            Assert.IsFalse(SpectatorEntryRules.ShouldSpectate(MatchOutcomeState.Hidden));
            Assert.IsFalse(SpectatorEntryRules.ShouldSpectate(
                State(false, true, PersonalOutcome.Escaped)), "명부 전 값은 믿지 않는다");
        }

        [Test]
        public void 경기가_끝나면_결과_화면에_넘긴다()
        {
            // 둘을 같이 띄우면 결과를 보는 동안 뒤에서 관전 입력이 살아 있다.
            foreach (var reason in new[]
            {
                MatchEndReason.AllOutcomesSettled, MatchEndReason.EscapeRoutesExhausted,
                MatchEndReason.AllThievesRestrained, MatchEndReason.PoliceArrived
            })
            {
                Assert.IsFalse(SpectatorEntryRules.ShouldSpectate(
                    State(true, true, PersonalOutcome.Escaped, reason)), reason.ToString());
            }
        }
    }
}
