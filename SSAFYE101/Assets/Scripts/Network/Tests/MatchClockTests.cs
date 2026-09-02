using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 경과 시간 계산 테스트. Fusion 없이 Tick 숫자만으로 검증한다.
    ///
    /// <para>
    /// 국면 경계가 이 값 위에 얹히므로(<see cref="MatchPhaseRules"/>) 여기가 한 틱만
    /// 어긋나도 60초·300초·360초 판정이 통째로 밀린다.
    /// </para>
    /// </summary>
    public class MatchClockTests
    {
        /// <summary>60Hz 시뮬레이션의 한 틱.</summary>
        private const float Delta = 1f / 60f;

        [Test]
        public void 시작_Tick_이_없으면_0초다()
        {
            Assert.That(MatchClock.HasStarted(MatchClock.NoTick), Is.False);
            Assert.That(MatchClock.ElapsedSeconds(1000, MatchClock.NoTick, Delta), Is.EqualTo(0f));
        }

        /// <summary>
        /// <c>Runner.Tick</c> 은 0 부터 시작한다. 0 을 "없음" 으로 쓰면 세션 첫 틱에
        /// 스폰된 백엔드가 영원히 시계 없음이 된다.
        /// </summary>
        [Test]
        public void 시작_Tick_이_0_이어도_시작한_것이다()
        {
            Assert.That(MatchClock.HasStarted(0), Is.True);
            Assert.That(MatchClock.ElapsedSeconds(60, 0, Delta), Is.EqualTo(1f).Within(0.0001f));
        }

        // ─── 복제 필드에 담는 방식 ──────────────────────────────────

        /// <summary>
        /// <b>Fusion 의 <c>[Networked]</c> 기본값 0 이 곧 「안 찍힘」이어야 한다.</b>
        ///
        /// <para>
        /// 처음에는 -1 을 「없음」으로 두었는데, 복제 기본값이 0 이라 아무도 -1 을 넣지
        /// 않아 가드가 있는 척만 했다 (2026-09-02 리뷰 지적). 1 을 더해 담으면
        /// 잘못된 상태를 표현할 수가 없다.
        /// </para>
        /// </summary>
        [Test]
        public void 복제_기본값_0_은_시작하지_않은_것이다()
        {
            Assert.That(MatchClock.FromStored(0), Is.EqualTo(MatchClock.NoTick));
            Assert.That(MatchClock.HasStarted(MatchClock.FromStored(0)), Is.False);
        }

        /// <summary>Tick 0 도 유효한 시작점이다. 여기가 무너지면 세션 첫 틱을 잃는다.</summary>
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(3600)]
        [TestCase(25200)]
        public void 담았다_꺼내면_같은_Tick_이다(int tick)
        {
            var stored = MatchClock.ToStored(tick);

            Assert.That(stored, Is.Not.EqualTo(0), "담은 값이 0 이면 「안 찍힘」과 구분이 안 된다");
            Assert.That(MatchClock.FromStored(stored), Is.EqualTo(tick));
            Assert.That(MatchClock.HasStarted(MatchClock.FromStored(stored)), Is.True);
        }

        [Test]
        public void 시작한_틱에는_0초다()
        {
            Assert.That(MatchClock.ElapsedSeconds(500, 500, Delta), Is.EqualTo(0f));
        }

        [Test]
        public void 초당_60틱에서_3600틱이면_60초다()
        {
            Assert.That(MatchClock.ElapsedSeconds(3600, 0, Delta), Is.EqualTo(60f).Within(0.001f));
        }

        [Test]
        public void 시작_Tick_이_0_이_아니어도_차이만_센다()
        {
            Assert.That(MatchClock.ElapsedSeconds(4200, 600, Delta), Is.EqualTo(60f).Within(0.001f));
        }

        /// <summary>
        /// 리시뮬레이션에서 지난 Tick 을 다시 돈다. 음수를 그대로 돌려주면
        /// 국면이 되돌아가려 한다.
        /// </summary>
        [Test]
        public void 현재_Tick_이_시작보다_앞서면_0초다()
        {
            Assert.That(MatchClock.ElapsedSeconds(499, 500, Delta), Is.EqualTo(0f));
            Assert.That(MatchClock.ElapsedSeconds(0, 500, Delta), Is.EqualTo(0f));
        }

        // ─── 국면 경계와 맞물리는지 ──────────────────────────────────

        /// <summary>
        /// 준비 60초가 끝나는 틱. 이 값이 한 틱만 밀려도 침입 진입이 밀린다.
        /// </summary>
        [Test]
        public void 준비가_끝나는_틱에서_국면이_침입으로_간다()
        {
            var session = MatchClock.ElapsedSeconds(3600, 0, Delta);

            Assert.That(
                MatchPhaseRules.ResolveByTime(MatchPhase.Preparation, session),
                Is.EqualTo(MatchPhase.Intrusion));
        }

        [Test]
        public void 준비가_끝나기_한_틱_전에는_준비_그대로다()
        {
            var session = MatchClock.ElapsedSeconds(3599, 0, Delta);

            Assert.That(
                MatchPhaseRules.ResolveByTime(MatchPhase.Preparation, session),
                Is.EqualTo(MatchPhase.Preparation));
        }

        /// <summary>본게임 300초 = 세션 360초 = 60Hz 21600틱.</summary>
        [Test]
        public void 본게임_5분_틱에서_탈출로_간다()
        {
            var session = MatchClock.ElapsedSeconds(21600, 0, Delta);

            Assert.That(
                MatchPhaseRules.ResolveByTime(MatchPhase.Intrusion, session),
                Is.EqualTo(MatchPhase.Escape));
        }

        /// <summary>
        /// <b>60Hz 에서 정각 420초 틱은 존재하지 않는다.</b> float 이 1/60 을 정확히
        /// 담지 못해 25200틱이 420.0 보다 아주 조금 크게 나온다.
        ///
        /// <para>
        /// 이 사실을 테스트로 못박아 둔다. 모르고 "정각에는 안 끝난다" 를 기대하면
        /// 실패하는데, 그때 부등호를 고치려 들면 진짜 규칙이 깨진다.
        /// </para>
        /// </summary>
        [Test]
        public void 초당_60틱에서는_정각_틱이_존재하지_않는다()
        {
            var session = MatchClock.ElapsedSeconds(25200, 0, Delta);

            Assert.That(session, Is.Not.EqualTo(420f));
            Assert.That(session, Is.EqualTo(420f).Within(0.001f), "오차는 1밀리초 안이어야 한다");
        }

        /// <summary>
        /// <b>이것이 진짜 지켜야 할 불변식이다.</b> 국면 전이와 탈출 창 판정이
        /// 같은 값을 보고 같은 답을 내는가.
        ///
        /// <para>
        /// <b>60Hz 만 넣으면 이 테스트는 아무것도 못 잡는다.</b> float 이 1/60 을 정확히
        /// 담지 못해 경과가 정각 420.0 을 비껴가는데, 둘이 갈리는 자리가 바로 그 정각이다.
        /// 실제로 부등호를 <c>&gt;=</c> 로 바꿔놓고 60Hz 로만 돌렸더니 그대로 통과했다
        /// (2026-09-02 음성 대조).
        /// </para>
        ///
        /// <para>
        /// 그래서 <b>경계가 이진수로 정확히 떨어지는 틱레이트를 같이 넣는다.</b>
        /// 0.5초(2Hz)와 0.125초(8Hz)에서는 정각 틱이 실재하므로 갈림이 드러난다.
        /// </para>
        /// </summary>
        [TestCase(60, 25198)]
        [TestCase(60, 25199)]
        [TestCase(60, 25200)]
        [TestCase(60, 25201)]
        [TestCase(2, 839)]
        [TestCase(2, 840)]      // 정각 420.0 — 60Hz 에는 없는 자리다
        [TestCase(2, 841)]
        [TestCase(8, 3359)]
        [TestCase(8, 3360)]     // 정각 420.0
        [TestCase(8, 3361)]
        public void 국면_종료와_탈출창_마감이_같은_틱에_일어난다(int tickRate, int tick)
        {
            var delta = 1f / tickRate;
            var session = MatchClock.ElapsedSeconds(tick, 0, delta);
            var matchElapsed = MatchPhaseRules.ToMatchElapsedSeconds(session);

            var phaseEnded =
                MatchPhaseRules.ResolveByTime(MatchPhase.Escape, session) == MatchPhase.Ended;

            // EscapeTimeWindow.JudgeAt 의 마감 조건과 같은 식이다.
            var windowClosed = matchElapsed > MatchPhaseRules.PoliceArrivesAtSeconds;

            Assert.That(phaseEnded, Is.EqualTo(windowClosed),
                $"{tickRate}Hz 틱 {tick} 에서 국면과 탈출 창이 갈렸다. 본게임 경과 {matchElapsed}");
        }

        /// <summary>
        /// 탈출 개방도 같은 불변식을 지켜야 한다. 여기는 이상(<c>&gt;=</c>)이라
        /// 정각에 열린다 — 마감과 반대다.
        /// </summary>
        [TestCase(60, 21599)]
        [TestCase(60, 21600)]
        [TestCase(60, 21601)]
        [TestCase(2, 719)]
        [TestCase(2, 720)]      // 정각 360.0
        [TestCase(2, 721)]
        [TestCase(8, 2879)]
        [TestCase(8, 2880)]     // 정각 360.0
        [TestCase(8, 2881)]
        public void 국면_탈출과_탈출창_개방이_같은_틱에_일어난다(int tickRate, int tick)
        {
            var delta = 1f / tickRate;
            var session = MatchClock.ElapsedSeconds(tick, 0, delta);
            var matchElapsed = MatchPhaseRules.ToMatchElapsedSeconds(session);

            var phaseEscape =
                MatchPhaseRules.ResolveByTime(MatchPhase.Intrusion, session) == MatchPhase.Escape;

            // JudgeAt 의 개방 조건과 같은 식이다.
            var windowOpen = matchElapsed >= MatchPhaseRules.EscapeOpensAtSeconds;

            Assert.That(phaseEscape, Is.EqualTo(windowOpen),
                $"{tickRate}Hz 틱 {tick} 에서 국면과 탈출 창이 갈렸다. 본게임 경과 {matchElapsed}");
        }
    }
}
