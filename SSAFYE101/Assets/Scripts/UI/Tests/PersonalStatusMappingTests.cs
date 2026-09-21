using GetOut.Core;
using GetOut.Interaction;
using GetOut.UI;
using NUnit.Framework;

namespace GetOut.Tests
{
    /// <summary>
    /// 개인 상태 표시의 판단(B4a). <b>알약은 한 번에 하나</b>라 무엇을 보일지 고르는 규칙이 전부다.
    /// </summary>
    public sealed class PersonalStatusMappingTests
    {
        private PersonalStatusMapping _mapping;

        private static ActorStatusState State(IncapacitationKind kind, bool restrained = false,
            bool hasRemaining = false, float remaining = 0f,
            IncapacitationCause cause = IncapacitationCause.Unknown, bool ready = true)
            => new ActorStatusState(ready, kind, hasRemaining, remaining, restrained, cause);

        [SetUp]
        public void SetUp() => _mapping = new PersonalStatusMapping();

        [Test]
        public void 정상이면_아무것도_띄우지_않는다()
        {
            var reading = _mapping.Read(State(IncapacitationKind.None));

            Assert.IsFalse(reading.Active);
            Assert.AreEqual(PersonalStatusEffect.Normal, reading.Effect);
        }

        [Test]
        public void 공급이_서기_전에는_띄우지_않는다()
        {
            // 아바타가 아직 없거나 내려간 상태다. 여기서 알약이 뜨면 로비에도 뜬다.
            var reading = _mapping.Read(State(IncapacitationKind.KnockedOut, ready: false));

            Assert.IsFalse(reading.Active);
        }

        [Test]
        public void 종류마다_제_화면을_고른다()
        {
            Assert.AreEqual(PersonalStatusEffect.Knockdown,
                _mapping.Read(State(IncapacitationKind.KnockedOut)).Effect);
            Assert.AreEqual(PersonalStatusEffect.Sleep,
                new PersonalStatusMapping().Read(State(IncapacitationKind.Asleep)).Effect);
            Assert.AreEqual(PersonalStatusEffect.Taser,
                new PersonalStatusMapping().Read(State(IncapacitationKind.Disabled)).Effect);
            Assert.AreEqual(PersonalStatusEffect.Bound,
                new PersonalStatusMapping().Read(State(IncapacitationKind.None, restrained: true)).Effect);
        }

        [Test]
        public void 묶인_채_기절하면_기절을_보인다()
        {
            var reading = _mapping.Read(State(IncapacitationKind.KnockedOut, restrained: true));

            Assert.AreEqual(PersonalStatusEffect.Knockdown, reading.Effect,
                "행동 불가가 먼저다 — 스스로 풀리는 쪽을 먼저 알린다");
        }

        [Test]
        public void 기절이_풀리면_속박이_드러난다()
        {
            _mapping.Read(State(IncapacitationKind.KnockedOut, restrained: true));

            var reading = _mapping.Read(State(IncapacitationKind.None, restrained: true));

            Assert.AreEqual(PersonalStatusEffect.Bound, reading.Effect,
                "속박은 동료가 와야 풀리므로 바닥으로 남는다");
        }

        [Test]
        public void 속박은_시간을_그리지_않는다()
        {
            var reading = _mapping.Read(
                State(IncapacitationKind.None, restrained: true, hasRemaining: true, remaining: 9f));

            Assert.IsFalse(reading.HasTimer, "시간으로 풀리는 상태가 아니다");
        }

        [Test]
        public void 무한_지속이면_시간을_그리지_않는다()
        {
            var reading = _mapping.Read(State(IncapacitationKind.Asleep,
                hasRemaining: true, remaining: float.PositiveInfinity));

            Assert.IsFalse(reading.HasTimer, "0.0초는 곧 풀린다는 거짓말이고 ∞ 는 시안에 없다");
        }

        [Test]
        public void 남은_시간이_없다고_오면_그리지_않는다()
        {
            var reading = _mapping.Read(State(IncapacitationKind.Disabled));

            Assert.IsFalse(reading.HasTimer);
        }

        [Test]
        public void 수면은_걸린_순간에만_원인을_말한다()
        {
            var asleep = State(IncapacitationKind.Asleep, hasRemaining: true, remaining: 5f,
                cause: IncapacitationCause.TranquilizerGun);

            Assert.IsTrue(_mapping.Read(asleep).ShowSleepEntry, "걸린 순간");

            var later = State(IncapacitationKind.Asleep, hasRemaining: true, remaining: 4.6f,
                cause: IncapacitationCause.TranquilizerGun);

            Assert.IsFalse(_mapping.Read(later).ShowSleepEntry,
                "그 뒤로는 남은 시간을 말한다 — 진입 화면이 되풀이되면 타이머를 못 본다");
        }

        [Test]
        public void 자는_동안_또_맞으면_다시_말한다()
        {
            _mapping.Read(State(IncapacitationKind.Asleep, hasRemaining: true, remaining: 2f,
                cause: IncapacitationCause.TranquilizerGun));

            // 남은 시간이 늘었다 = 다시 걸렸다. 공급값에 그 표시가 따로 없다.
            var again = _mapping.Read(State(IncapacitationKind.Asleep, hasRemaining: true, remaining: 6f,
                cause: IncapacitationCause.TranquilizerGun));

            Assert.IsTrue(again.ShowSleepEntry);
        }

        [Test]
        public void 남은_시간이_줄어드는_동안에는_같은_회차다()
        {
            int first = _mapping.Read(State(IncapacitationKind.Asleep, hasRemaining: true, remaining: 5f)).Episode;
            int second = _mapping.Read(State(IncapacitationKind.Asleep, hasRemaining: true, remaining: 4.2f)).Episode;

            Assert.AreEqual(first, second, "매 틱 회차가 오르면 뷰가 계속 처음부터 다시 그린다");
        }

        [Test]
        public void 다른_상태로_갈아타면_회차가_오른다()
        {
            int first = _mapping.Read(State(IncapacitationKind.Disabled)).Episode;
            int second = _mapping.Read(State(IncapacitationKind.KnockedOut)).Episode;

            Assert.AreNotEqual(first, second);
        }

        // ── 행동 불가의 원인 줄(사용자 요청 2026-09-21). 그 화면으로 오는 길이 다섯이라
        //    이름과 시간만으로는 테이저인지 레고인지 알 수 없다.
        [Test]
        public void 행동_불가는_걸려_있는_동안_내내_원인을_말한다()
        {
            var first = _mapping.Read(State(IncapacitationKind.Disabled, hasRemaining: true, remaining: .9f,
                cause: IncapacitationCause.TrapPunch));

            Assert.IsTrue(first.ShowCause);
            Assert.AreEqual(IncapacitationCause.TrapPunch, first.Cause);

            // 수면 진입과 다른 축이다 — 시간이 흘러도 원인 줄이 내려가지 않는다.
            var later = _mapping.Read(State(IncapacitationKind.Disabled, hasRemaining: true, remaining: .4f,
                cause: IncapacitationCause.TrapPunch));

            Assert.IsTrue(later.ShowCause, "0.3초짜리 레고까지 있어서, 진입 창으로 끊으면 아무것도 못 읽는다");
            Assert.IsTrue(later.HasTimer, "원인 줄이 타이머를 밀어내지 않는다");
        }

        [Test]
        public void 함정마다_다른_원인이_그대로_나간다()
        {
            foreach (var cause in new[]
                     {
                         IncapacitationCause.TaserGun, IncapacitationCause.TrapLego, IncapacitationCause.TrapPunch,
                         IncapacitationCause.TrapFlour, IncapacitationCause.TrapBounce, IncapacitationCause.Trap,
                     })
            {
                var reading = new PersonalStatusMapping().Read(State(IncapacitationKind.Disabled, cause: cause));

                Assert.IsTrue(reading.ShowCause, cause.ToString());
                Assert.AreEqual(cause, reading.Cause, "판단은 원인을 고르지 않는다 — 그대로 넘긴다");
            }
        }

        [Test]
        public void 원인을_모르는_행동_불가는_줄을_비운다()
        {
            // 우리가 걸지 않은 전이. 지어내는 것보다 덜 말하는 쪽이다.
            var reading = _mapping.Read(State(IncapacitationKind.Disabled, hasRemaining: true, remaining: 3f));

            Assert.IsFalse(reading.ShowCause);
        }

        [Test]
        public void 수면_기절_포박은_지속_원인_줄이_없다()
        {
            // 수면은 거는 것이 마취총뿐이라 진입 화면이 이미 말했고, 기절·포박은 승인 시안에 원인 줄이 없다.
            Assert.IsFalse(new PersonalStatusMapping().Read(State(IncapacitationKind.Asleep,
                cause: IncapacitationCause.TranquilizerGun)).ShowCause);
            Assert.IsFalse(new PersonalStatusMapping().Read(State(IncapacitationKind.KnockedOut,
                cause: IncapacitationCause.CableTie)).ShowCause);
            Assert.IsFalse(new PersonalStatusMapping().Read(State(IncapacitationKind.None, restrained: true,
                cause: IncapacitationCause.CableTie)).ShowCause);
        }

        [Test]
        public void 정상이면_원인_줄도_없다()
        {
            var reading = _mapping.Read(State(IncapacitationKind.None, cause: IncapacitationCause.TrapLego));

            Assert.IsFalse(reading.ShowCause, "상태가 없으면 그릴 알약 자체가 없다");
        }

        [Test]
        public void 체력_소진_기절은_원인을_모른다()
        {
            // Player 의 계산기 안에서 일어나는 전이라 Interaction 이 걸지 않는다.
            // 승인 시안도 그 화면에 원인 줄이 없다.
            var reading = _mapping.Read(State(IncapacitationKind.KnockedOut, hasRemaining: true, remaining: 12.8f));

            Assert.AreEqual(IncapacitationCause.Unknown, reading.Cause);
            Assert.IsFalse(reading.ShowSleepEntry, "기절에는 진입 화면이 없다");
            Assert.IsTrue(reading.HasTimer);
        }
    }
}
