using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    public class SewerEscapeRuleTests
    {
        private const float Hold = 2f;
        private const float MaxDist = 3f;

        private const float WindowOpens = 300f;
        private const float WindowCloses = 360f;
        private const float InWindow = 330f; // 창 안의 기본 판정 시각

        private static SewerEscapeRule NewRule() =>
            new SewerEscapeRule(
                new SewerEscapeSettings(holdSeconds: Hold, maxInteractDistance: MaxDist),
                new EscapeTimeWindow(WindowOpens, WindowCloses));

        private static ActorSnapshot Thief(
            float distance = 1f,
            bool lineOfSight = true,
            IncapacitationKind incapacitation = IncapacitationKind.None,
            float matchTime = InWindow) =>
            new ActorSnapshot(actorId: 1, PlayerRole.Thief, distance, lineOfSight, incapacitation, matchTime);

        private static ActorSnapshot Homeowner(float distance = 1f) =>
            new ActorSnapshot(actorId: 9, PlayerRole.Homeowner, distance, hasLineOfSight: true, IncapacitationKind.None, InWindow);

        // struct는 default 생성으로 Settings 생성자 검증을 우회할 수 있다 — 규칙 입구에서 잡는다
        [Test]
        public void Constructor_DefaultSettings_Throws()
        {
            Assert.Throws<System.ArgumentException>(
                () => new SewerEscapeRule(default, new EscapeTimeWindow(WindowOpens, WindowCloses)));
        }

        // 창도 default 생성으로 검증을 우회할 수 있다 — 규칙 입구에서 잡는다
        [Test]
        public void Constructor_DefaultWindow_Throws()
        {
            Assert.Throws<System.ArgumentException>(
                () => new SewerEscapeRule(
                    new SewerEscapeSettings(holdSeconds: Hold, maxInteractDistance: MaxDist), default));
        }

        // "5분 전에는 어떤 방법으로도 탈출할 수 없다" — 개방 직전 거부, 정각 허용
        [Test]
        public void CanBegin_BeforeWindowOpens_IsDeniedWithEscapeNotOpen()
        {
            Assert.AreEqual(
                HoldDenyReason.EscapeNotOpen,
                NewRule().CanBegin(Thief(matchTime: WindowOpens - 1f)).Reason);
            Assert.IsTrue(NewRule().CanBegin(Thief(matchTime: WindowOpens)).Allowed);
        }

        // "완료 시각이 6분과 같거나 빠를 때만 성공" — 마감 정각 허용, 이후 거부
        [Test]
        public void CanContinue_AfterWindowCloses_IsDeniedWithEscapeClosed()
        {
            Assert.IsTrue(NewRule().CanContinue(Thief(matchTime: WindowCloses)).Allowed);
            Assert.AreEqual(
                HoldDenyReason.EscapeClosed,
                NewRule().CanContinue(Thief(matchTime: WindowCloses + 0.01f)).Reason);
        }

        [Test]
        public void CanBegin_ThiefInRangeWithSight_IsAllowed()
        {
            var verdict = NewRule().CanBegin(Thief());

            Assert.That(verdict.Allowed, Is.True);
            Assert.That(verdict.Reason, Is.EqualTo(HoldDenyReason.None));
        }

        // "도둑이 하수구에서 ... 누르면 탈출한다" — 집주인은 불가
        [Test]
        public void CanBegin_Homeowner_IsDeniedWithWrongRole()
        {
            var verdict = NewRule().CanBegin(Homeowner());

            Assert.That(verdict.Allowed, Is.False);
            Assert.That(verdict.Reason, Is.EqualTo(HoldDenyReason.WrongRole));
        }

        // "유효 거리" 경계: 정확히 최대 거리는 허용, 그보다 멀면 거부
        [Test]
        public void CanBegin_AtExactMaxDistance_IsAllowed()
        {
            Assert.That(NewRule().CanBegin(Thief(distance: MaxDist)).Allowed, Is.True);
        }

        [Test]
        public void CanBegin_BeyondMaxDistance_IsDeniedWithTooFar()
        {
            var verdict = NewRule().CanBegin(Thief(distance: MaxDist + 0.01f));

            Assert.That(verdict.Reason, Is.EqualTo(HoldDenyReason.TooFar));
        }

        // "환경 장애물 기준의 시야 조건을 만족하면" — 시야가 막히면 시작 불가
        [Test]
        public void CanBegin_WithoutLineOfSight_IsDeniedWithNoLineOfSight()
        {
            var verdict = NewRule().CanBegin(Thief(lineOfSight: false));

            Assert.That(verdict.Reason, Is.EqualTo(HoldDenyReason.NoLineOfSight));
        }

        [Test]
        public void CanBegin_IncapacitatedThief_IsDenied()
        {
            var verdict = NewRule().CanBegin(Thief(incapacitation: IncapacitationKind.KnockedOut));

            Assert.That(verdict.Reason, Is.EqualTo(HoldDenyReason.ActorIncapacitated));
        }

        // "하수구는 한 판에 한 번, 도둑 한 명만 사용할 수 있다."
        [Test]
        public void CanBegin_AfterMarkUsed_IsDeniedWithTargetAlreadyUsed()
        {
            var rule = NewRule();
            rule.MarkUsed();

            var verdict = rule.CanBegin(Thief());

            Assert.That(verdict.Reason, Is.EqualTo(HoldDenyReason.TargetAlreadyUsed));
        }

        // 진행 중 "유효 거리를 벗어나거나" → 계속 불가
        [Test]
        public void CanContinue_MovedOutOfRange_IsDeniedWithTooFar()
        {
            var rule = NewRule();
            Assert.That(rule.CanBegin(Thief()).Allowed, Is.True);

            var verdict = rule.CanContinue(Thief(distance: 99f));

            Assert.That(verdict.Reason, Is.EqualTo(HoldDenyReason.TooFar));
        }

        // 진행 중 상태이상 → 계속 불가
        [Test]
        public void CanContinue_BecameIncapacitated_IsDenied()
        {
            var verdict = NewRule().CanContinue(Thief(incapacitation: IncapacitationKind.KnockedOut));

            Assert.That(verdict.Reason, Is.EqualTo(HoldDenyReason.ActorIncapacitated));
        }

        [Test]
        public void Settings_NonPositiveValues_Throw()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => new SewerEscapeSettings(holdSeconds: 0f, maxInteractDistance: 3f));
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => new SewerEscapeSettings(holdSeconds: 2f, maxInteractDistance: 0f));
        }
    }
}
