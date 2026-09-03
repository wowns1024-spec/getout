using System;
using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 경기 국면 전이 테스트. 씬도 Fusion 도 없이 국면과 초만으로 검증한다.
    ///
    /// <para>
    /// <b>이 파일이 있는 이유.</b> 같은 종류의 계산을 손으로 표를 그려 짚다가
    /// 회귀를 만든 적이 있다 (Task 125, 2026-09-01). 국면 전이는 경우가 더 많고
    /// 경계값이 셋이라 같은 실수를 반복할 여지가 크다. 그 표를 여기로 옮긴다.
    /// </para>
    /// </summary>
    public class MatchPhaseRulesTests
    {
        // ─── 읽기 쉽게 만드는 도구 ──────────────────────────────────

        private const MatchPhase Prep = MatchPhase.Preparation;
        private const MatchPhase Intru = MatchPhase.Intrusion;
        private const MatchPhase Esc = MatchPhase.Escape;
        private const MatchPhase End = MatchPhase.Ended;

        /// <summary>전이표에 없는 국면. 국면을 늘렸는데 규칙을 안 고친 상태를 흉내낸다.</summary>
        private const MatchPhase Unknown = (MatchPhase)99;

        /// <summary>본게임 경과 초를 세션 경과 초로 옮긴다. 테스트는 본게임 기준으로 읽는 것이 쉽다.</summary>
        private static float Match(float matchElapsedSeconds)
            => matchElapsedSeconds + MatchPhaseRules.PreparationSeconds;

        /// <summary>준비 시작부터의 초. 준비 구간을 직접 가리킬 때 쓴다.</summary>
        private static float Session(float sessionElapsedSeconds) => sessionElapsedSeconds;

        // ─── 준비 → 침입. 경계는 60.0 ────────────────────────────────

        [Test]
        public void 준비_60초_전에는_침입으로_가지_않는다()
        {
            Assert.That(MatchPhaseRules.ResolveByTime(Prep, Session(59.9f)), Is.EqualTo(Prep));
        }

        [Test]
        public void 준비_정각_60초에_침입으로_간다()
        {
            Assert.That(MatchPhaseRules.ResolveByTime(Prep, Session(60f)), Is.EqualTo(Intru));
        }

        [Test]
        public void 준비_시작_직후에는_준비_그대로다()
        {
            Assert.That(MatchPhaseRules.ResolveByTime(Prep, Session(0f)), Is.EqualTo(Prep));
        }

        // ─── 침입 → 탈출. 경계는 본게임 300.0 ────────────────────────

        [Test]
        public void 본게임_5분_전에는_탈출로_가지_않는다()
        {
            Assert.That(MatchPhaseRules.ResolveByTime(Intru, Match(299.9f)), Is.EqualTo(Intru));
        }

        [Test]
        public void 본게임_정각_300초에_탈출로_간다()
        {
            Assert.That(MatchPhaseRules.ResolveByTime(Intru, Match(300f)), Is.EqualTo(Esc));
        }

        // ─── 탈출 → 종료. 경계는 본게임 360.0 이고 여기만 초과다 ──────

        /// <summary>
        /// GAME_RULES 150행 "완료 시각이 6분 경찰 도착 시각과 같거나 빠를 때만 성공".
        /// 정각에 끝내면 그 틱에 탈출한 도둑이 체포로 뒤집힌다.
        /// </summary>
        [Test]
        public void 본게임_정각_360초에는_종료로_가지_않는다()
        {
            Assert.That(MatchPhaseRules.ResolveByTime(Esc, Match(360f)), Is.EqualTo(Esc));
        }

        [Test]
        public void 본게임_360초를_넘기면_종료로_간다()
        {
            Assert.That(MatchPhaseRules.ResolveByTime(Esc, Match(360.1f)), Is.EqualTo(End));
        }

        /// <summary>
        /// <c>EscapeTimeWindow.JudgeAt</c> 과 부등호가 맞물리는지. 탈출 개방은 이상,
        /// 종료는 초과다. 한쪽만 바꾸면 국면과 홀드 판정이 갈린다.
        /// </summary>
        [Test]
        public void 두_경계의_부등호가_서로_반대다()
        {
            Assert.That(MatchPhaseRules.ResolveByTime(Intru, Match(300f)), Is.EqualTo(Esc),
                "탈출 개방은 이상이어야 한다 — JudgeAt 이 t < 300 만 막는다");
            Assert.That(MatchPhaseRules.ResolveByTime(Esc, Match(360f)), Is.EqualTo(Esc),
                "종료는 초과여야 한다 — JudgeAt 이 t > 360 만 막는다");
        }

        // ─── 이미 종료면 시간 판정을 하지 않는다 ─────────────────────

        [Test]
        public void 종료된_뒤에는_시간이_아무리_흘러도_종료_그대로다()
        {
            Assert.That(MatchPhaseRules.ResolveByTime(End, Match(1000f)), Is.EqualTo(End));
        }

        [Test]
        public void 조기_종료된_판은_360초를_넘겨도_종료_그대로다()
        {
            Assert.That(MatchPhaseRules.ResolveByTime(End, Match(360.1f)), Is.EqualTo(End));
        }

        // ─── 한 틱에 한 단계만 올라간다 ─────────────────────────────

        /// <summary>
        /// 호스트가 멈췄다 살아나면 경과가 훌쩍 뛴다. 그때 건너뛰면 침입 진입과
        /// "5분 탈출 단계" 자막(GAME_RULES 154행)이 통째로 사라진다.
        /// </summary>
        [Test]
        public void 준비에서_경과가_훌쩍_뛰어도_침입까지만_간다()
        {
            Assert.That(MatchPhaseRules.ResolveByTime(Prep, Match(500f)), Is.EqualTo(Intru));
        }

        [Test]
        public void 세_틱이면_준비에서_종료까지_따라잡는다()
        {
            var phase = Prep;
            phase = MatchPhaseRules.ResolveByTime(phase, Match(500f));
            phase = MatchPhaseRules.ResolveByTime(phase, Match(500f));
            phase = MatchPhaseRules.ResolveByTime(phase, Match(500f));

            Assert.That(phase, Is.EqualTo(End));
        }

        // ─── 되돌아가지 않는다 ──────────────────────────────────────

        [Test]
        public void 경과가_거꾸로_와도_국면이_내려가지_않는다()
        {
            Assert.That(MatchPhaseRules.ResolveByTime(Esc, Match(10f)), Is.EqualTo(Esc));
            Assert.That(MatchPhaseRules.ResolveByTime(Intru, Session(0f)), Is.EqualTo(Intru));
        }

        // ─── 전이 허용표 ────────────────────────────────────────────

        [TestCase(Prep, Intru)]
        [TestCase(Intru, Esc)]
        [TestCase(Esc, End)]
        public void 한_단계_앞으로는_갈_수_있다(MatchPhase from, MatchPhase to)
        {
            Assert.That(MatchPhaseRules.CanTransition(from, to), Is.True);
        }

        /// <summary>전원 이탈·탈출로 소진·전원 속박은 준비 중에도 일어난다.</summary>
        [TestCase(Prep)]
        [TestCase(Intru)]
        [TestCase(Esc)]
        public void 어느_국면에서든_종료로는_갈_수_있다(MatchPhase from)
        {
            Assert.That(MatchPhaseRules.CanTransition(from, End), Is.True);
        }

        [TestCase(Prep, Esc)]
        [TestCase(Intru, Prep)]
        [TestCase(Esc, Prep)]
        [TestCase(Esc, Intru)]
        public void 건너뛰거나_되돌아가는_전이는_거부된다(MatchPhase from, MatchPhase to)
        {
            Assert.That(MatchPhaseRules.CanTransition(from, to), Is.False);
        }

        [TestCase(End, Prep)]
        [TestCase(End, Intru)]
        [TestCase(End, Esc)]
        public void 종료에서_나가는_전이는_없다(MatchPhase from, MatchPhase to)
        {
            Assert.That(MatchPhaseRules.CanTransition(from, to), Is.False);
        }

        [TestCase(Prep)]
        [TestCase(Intru)]
        [TestCase(Esc)]
        [TestCase(End)]
        public void 같은_국면으로의_전이는_전이가_아니다(MatchPhase phase)
        {
            Assert.That(MatchPhaseRules.CanTransition(phase, phase), Is.False);
        }

        // ─── 시간 변환 ──────────────────────────────────────────────

        [Test]
        public void 준비_시간은_본게임_경과에_들어가지_않는다()
        {
            Assert.That(MatchPhaseRules.ToMatchElapsedSeconds(60f), Is.EqualTo(0f));
            Assert.That(MatchPhaseRules.ToMatchElapsedSeconds(0f), Is.EqualTo(-60f));
            Assert.That(MatchPhaseRules.ToMatchElapsedSeconds(360f), Is.EqualTo(300f));
        }

        // ─── ResolveByTime 이 낸 국면은 언제나 CanTransition 을 통과한다 ──

        /// <summary>
        /// 두 함수가 어긋나면 "규칙이 낸 다음 국면인데 규칙이 거부한다"가 된다.
        /// 전이 판정이 한 곳에 있어야 하는데 두 곳이 되는 셈이다.
        /// </summary>
        [TestCase(Prep)]
        [TestCase(Intru)]
        [TestCase(Esc)]
        public void 시간이_낸_다음_국면은_전이표도_허용한다(MatchPhase from)
        {
            var next = MatchPhaseRules.ResolveByTime(from, Match(500f));

            Assert.That(next, Is.Not.EqualTo(from), "500초면 어디서든 한 단계는 올라간다");
            Assert.That(MatchPhaseRules.CanTransition(from, next), Is.True);
        }

        // ─── 모르는 국면은 조용히 넘어가지 않는다 ────────────────────

        /// <summary>
        /// 국면을 늘렸는데 <c>TryAdvance</c> 를 안 고치면 경기가 조용히 멈추거나
        /// 조용히 끝난다. 새 국면을 모르는 테스트는 하나도 안 깨지므로 알아챌 방법이
        /// 없다 — 그래서 던져야 한다.
        /// </summary>
        [Test]
        public void 시간_판정이_모르는_국면은_예외로_알린다()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => MatchPhaseRules.ResolveByTime(Unknown, Match(500f)));
        }

        /// <summary>
        /// <b>종료로 가는 경로도 검사를 받아야 한다.</b> 짧은 답부터 돌려주면
        /// <c>to == Ended</c> 가 전이표를 부르기 전에 true 로 빠져나가, 조기 종료
        /// 경로만 모르는 국면을 통과시킨다. 안전망에 구멍이 나는 자리다.
        /// </summary>
        [TestCase(MatchPhase.Preparation)]
        [TestCase(MatchPhase.Intrusion)]
        [TestCase(MatchPhase.Escape)]
        [TestCase(MatchPhase.Ended)]
        public void 어느_국면으로_가든_모르는_출발_국면은_예외로_알린다(MatchPhase to)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => MatchPhaseRules.CanTransition(Unknown, to));
        }

        // ─── 시작 차단 ──────────────────────────────────────────────

        /// <summary>
        /// "유효 후보가 없으면 오류를 표시하고 경기를 시작하지 않는다"(GAME_RULES).
        /// 준비 60초가 지나도 침입으로 넘어가지 않아야 한다.
        /// </summary>
        [Test]
        public void 시작이_막히면_준비에서_침입으로_안_간다()
        {
            Assert.That(
                MatchPhaseRules.ResolveByTime(Prep, Session(60f), startBlocked: true),
                Is.EqualTo(Prep));
        }

        /// <summary>경과가 훌쩍 뛰어도 마찬가지다. 한 단계씩 올라가므로 침입이 첫 관문이다.</summary>
        [Test]
        public void 시작이_막히면_경과가_아무리_흘러도_준비다()
        {
            Assert.That(
                MatchPhaseRules.ResolveByTime(Prep, Match(500f), startBlocked: true),
                Is.EqualTo(Prep));
        }

        /// <summary>
        /// <b>이미 시작한 판은 멈추지 않는다.</b> 시작을 막는 것과 진행 중인 판을
        /// 얼리는 것은 다른 일이다.
        /// </summary>
        [Test]
        public void 시작이_막혀도_침입_이후_전이는_돈다()
        {
            Assert.That(
                MatchPhaseRules.ResolveByTime(Intru, Match(300f), startBlocked: true),
                Is.EqualTo(Esc));

            Assert.That(
                MatchPhaseRules.ResolveByTime(Esc, Match(360.1f), startBlocked: true),
                Is.EqualTo(End));
        }

        /// <summary>
        /// <b>조기 종료는 이 함수를 지나지 않는다.</b> 시작을 못 한 판에서 전원이 나가면
        /// 끝나야 하므로 전이표는 준비 → 종료를 여전히 허용한다.
        /// </summary>
        [Test]
        public void 시작이_막혀도_종료로는_갈_수_있다()
        {
            Assert.That(MatchPhaseRules.CanTransition(Prep, End), Is.True);
        }

        /// <summary>
        /// <b>기본값은 통과다.</b> 인자를 생략한 기존 호출부와 테스트가 그대로 돌아야 한다.
        /// 기본값이 true 로 뒤집히면 경기가 아무데서도 시작되지 않는다.
        /// </summary>
        [Test]
        public void 인자를_생략하면_막지_않는다()
        {
            Assert.That(
                MatchPhaseRules.ResolveByTime(Prep, Session(60f)),
                Is.EqualTo(Intru));

            Assert.That(
                MatchPhaseRules.ResolveByTime(Prep, Session(60f), startBlocked: false),
                Is.EqualTo(Intru));
        }
    }
}
