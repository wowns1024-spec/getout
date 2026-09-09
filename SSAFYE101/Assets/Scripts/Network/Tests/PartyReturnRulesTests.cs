using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 전원 파티 로비 복귀를 받아들일지 판정하는 규칙 테스트.
    ///
    /// <para>
    /// <b>이 판정을 <c>NetworkServices</c> 안에 두면 표를 그릴 수 없다.</b>
    /// <c>AddComponent</c> 가 <c>Awake</c> 를 부르지 않아 세션이 서지 않고,
    /// 그러면 닿을 수 있는 갈래가 <b>러너가 없는 것 하나뿐</b>이다.
    /// 그 하나는 <c>NetworkServicesWiringTests</c> 가 덮는다 — 거짓을 돌려주면서
    /// 던지지 않는지까지.
    /// </para>
    ///
    /// <para>
    /// 그래서 <c>S15P21E101-259</c> 는 실측 7회로 검증했고, 그 7회가 <b>전부 준비
    /// 국면에서 부른 것</b>이었다. 「종료 뒤에만 동작한다」를 한 번도 시험하지
    /// 못했고 리뷰에서 잡혔다(MR !243). 그 구멍을 메우는 표가 아래에 있다.
    /// </para>
    /// </summary>
    public sealed class PartyReturnRulesTests
    {
        /// <summary>
        /// 기본값을 <b>허용되는 경우</b>로 둔다. 그래야 아래 테스트들이 하나씩만
        /// 뒤집어 「그 하나 때문에 거절됐다」를 보인다.
        /// <b>이름을 붙여 넘긴다</b> — 참·거짓이 넷이라 순서로 넘기면 조용히 틀린다.
        /// </summary>
        private static bool Can(
            bool isServer = true,
            bool returnInFlight = false,
            bool preGameSceneValid = true,
            bool matchPhaseReady = true,
            MatchPhase phase = MatchPhase.Ended)
            => PartyReturnRules.CanReturn(
                isServer: isServer,
                returnInFlight: returnInFlight,
                preGameSceneValid: preGameSceneValid,
                matchPhaseReady: matchPhaseReady,
                phase: phase);

        [TestCase(MatchPhase.Preparation, false)]
        [TestCase(MatchPhase.Intrusion, false)]
        [TestCase(MatchPhase.Escape, false)]
        [TestCase(MatchPhase.Ended, true)]
        public void 종료된_경기에서만_복귀한다(MatchPhase phase, bool expected)
            => Assert.That(Can(phase: phase), Is.EqualTo(expected));

        /// <summary>
        /// <b>러너가 없는 것과 비Host 를 한 값으로 받는다.</b> 호출부가 둘을 합쳐
        /// 넣는다 — 따로 받았더니 「그쪽이 막아 주겠지」라며 호출부의 null 검사를
        /// 지우게 되는 모양이었다. 인자는 호출 전에 평가되므로 그러면 이 함수에
        /// 들어오기도 전에 터진다.
        /// </summary>
        [Test]
        public void 러너가_없거나_비Host_면_거절한다()
            => Assert.That(Can(isServer: false), Is.False);

        /// <summary>두 번 누르면 전파가 두 번 나가고 세운 로비가 다시 사라진다.</summary>
        [Test]
        public void 이미_보냈으면_거절한다()
            => Assert.That(Can(returnInFlight: true), Is.False);

        /// <summary>경기에 간 적이 없으면 되돌아갈 씬이 없다.</summary>
        [Test]
        public void 되돌아갈_씬이_없으면_거절한다()
            => Assert.That(Can(preGameSceneValid: false), Is.False);

        /// <summary>
        /// <b>국면이 「종료」로 보여도 거절한다.</b> 못 읽을 때 돌려주는 기본값이
        /// 「준비」라서 아래 검사만으로도 걸리지만, 그러면 이 함수가 <b>기본값에
        /// 조용히 의존</b>한다. 기본값이 언젠가 바뀌면 그때 여기가 틀린다.
        /// 이 테스트가 그 의존을 드러낸 상태로 고정한다.
        /// </summary>
        [Test]
        public void 국면을_못_읽으면_종료로_보여도_거절한다()
            => Assert.That(Can(matchPhaseReady: false, phase: MatchPhase.Ended), Is.False);

        /// <summary>
        /// <b>종료가 Host 검사를 풀어주지 않는다.</b> 아래 중복 쪽과 <b>따로 둔다</b> —
        /// 한 테스트에 단정을 둘 넣으면 앞이 깨질 때 뒤가 실행되지 않아, 어느 가드가
        /// 살아 있는지 구분되지 않는다. 실제로 역방향 대조에서 그 구분이 필요했다.
        /// </summary>
        [Test]
        public void 종료여도_비Host_는_거절한다()
            => Assert.That(Can(phase: MatchPhase.Ended, isServer: false), Is.False);

        /// <summary><b>종료가 중복 요청 가드를 풀어주지 않는다.</b></summary>
        [Test]
        public void 종료여도_중복_요청은_거절한다()
            => Assert.That(Can(phase: MatchPhase.Ended, returnInFlight: true), Is.False);
    }
}
