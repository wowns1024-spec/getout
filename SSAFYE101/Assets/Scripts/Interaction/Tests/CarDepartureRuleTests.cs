using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // GAME_RULES 자동차 절의 출발 홀드 조건 단위 검증.
    public class CarDepartureRuleTests
    {
        private const float Hold = 2f;
        private const float MaxDist = 3f;
        private const int Seats = 4;

        private CarSeats _seats;
        private CarDepartureRule _rule;

        [SetUp]
        public void SetUp()
        {
            _seats = new CarSeats(new CarEscapeSettings(Hold, MaxDist, Seats));
            _rule = new CarDepartureRule(_seats, new CarEscapeSettings(Hold, MaxDist, Seats));
        }

        private static ActorSnapshot Thief(
            int id,
            float distance = 1f,
            IncapacitationKind incapacitation = IncapacitationKind.None) =>
            new ActorSnapshot(id, PlayerRole.Thief, distance, hasLineOfSight: true, incapacitation);

        [Test]
        public void Constructor_DefaultSettings_Throws()
        {
            Assert.Throws<System.ArgumentException>(() => new CarDepartureRule(_seats, default));
        }

        [Test]
        public void Constructor_NullSeats_Throws()
        {
            Assert.Throws<System.ArgumentNullException>(
                () => new CarDepartureRule(null, new CarEscapeSettings(Hold, MaxDist, Seats)));
        }

        [Test]
        public void HoldSeconds_ComesFromSettings()
        {
            Assert.AreEqual(Hold, _rule.HoldSeconds);
        }

        // "첫 번째 탑승자이자 조수석 탑승자만 ... 출발시킬 수 있다"
        [Test]
        public void CanBegin_FrontPassenger_Allows()
        {
            _seats.TryBoard(Thief(1));

            Assert.IsTrue(_rule.CanBegin(Thief(1)).Allowed);
        }

        [Test]
        public void CanBegin_RearPassenger_DeniesNoDepartureAuthority()
        {
            _seats.TryBoard(Thief(1));
            _seats.TryBoard(Thief(2));

            HoldRuleVerdict verdict = _rule.CanBegin(Thief(2));

            Assert.IsFalse(verdict.Allowed);
            Assert.AreEqual(HoldDenyReason.NoDepartureAuthority, verdict.Reason);
        }

        [Test]
        public void CanBegin_NotAboard_DeniesNotAboard()
        {
            Assert.AreEqual(HoldDenyReason.NotAboard, _rule.CanBegin(Thief(1)).Reason);
        }

        [Test]
        public void CanBegin_Homeowner_DeniesWrongRole()
        {
            var homeowner = new ActorSnapshot(9, PlayerRole.Homeowner, 1f, true, IncapacitationKind.None);

            Assert.AreEqual(HoldDenyReason.WrongRole, _rule.CanBegin(homeowner).Reason);
        }

        // "유효 거리를 벗어나거나 ... 출발을 취소한다"
        [Test]
        public void CanContinue_TooFar_Denies()
        {
            _seats.TryBoard(Thief(1));

            Assert.AreEqual(
                HoldDenyReason.TooFar,
                _rule.CanContinue(Thief(1, distance: MaxDist + 0.1f)).Reason);
        }

        // "마취총 수면, 테이저건 행동 불가, 체력 소진 기절 중 하나가 발생하면 출발을 취소한다"
        [Test]
        public void CanContinue_Incapacitated_Denies(
            [Values(IncapacitationKind.Asleep, IncapacitationKind.Disabled, IncapacitationKind.KnockedOut)]
            IncapacitationKind kind)
        {
            _seats.TryBoard(Thief(1));

            Assert.AreEqual(
                HoldDenyReason.ActorIncapacitated,
                _rule.CanContinue(Thief(1, incapacitation: kind)).Reason);
        }

        // 홀드 도중 하차하면 그 시점에 취소된다
        [Test]
        public void CanContinue_AfterDisembark_DeniesNotAboard()
        {
            _seats.TryBoard(Thief(1));
            _seats.Disembark(1);

            Assert.AreEqual(HoldDenyReason.NotAboard, _rule.CanContinue(Thief(1)).Reason);
        }

        // 승계로 권한을 잃으면 진행 중이던 출발도 취소된다
        [Test]
        public void CanContinue_AfterLosingFrontSeat_DeniesNoDepartureAuthority()
        {
            _seats.TryBoard(Thief(1));
            _seats.TryBoard(Thief(2));
            _seats.ApplyIncapacitation(1, IncapacitationKind.KnockedOut);
            _seats.TryBoard(Thief(1));

            // 1번이 다시 탑승했지만 조수석은 2번이 승계했다
            Assert.AreEqual(HoldDenyReason.NoDepartureAuthority, _rule.CanContinue(Thief(1)).Reason);
            Assert.IsTrue(_rule.CanContinue(Thief(2)).Allowed);
        }

        [Test]
        public void CanBegin_AfterDeparted_DeniesTargetAlreadyUsed()
        {
            _seats.TryBoard(Thief(1));
            _rule.MarkDeparted();

            Assert.AreEqual(HoldDenyReason.TargetAlreadyUsed, _rule.CanBegin(Thief(1)).Reason);
        }
    }
}
