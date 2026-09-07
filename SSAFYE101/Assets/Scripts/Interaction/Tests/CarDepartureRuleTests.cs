using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    // GAME_RULES 자동차 절의 출발 홀드 조건 단위 검증.
    public class CarDepartureRuleTests
    {
        private const float Hold = 2f;
        private const float MaxDist = 3f;
        private const int Seats = 4;
        private const float WindowOpens = 300f;
        private const float WindowCloses = 360f;

        private CarSeats _seats;
        private CarDepartureRule _rule;

        [SetUp]
        public void SetUp()
        {
            _seats = new CarSeats(new CarEscapeSettings(Hold, MaxDist, Seats));
            _rule = new CarDepartureRule(_seats, new EscapeTimeWindow(WindowOpens, WindowCloses));
        }

        private static ActorSnapshot Thief(
            int id,
            float distance = 1f,
            IncapacitationKind incapacitation = IncapacitationKind.None,
            float matchTime = 330f) =>
            new ActorSnapshot(id, PlayerRole.Thief, distance, hasLineOfSight: true, incapacitation, matchTime);

        [Test]
        public void Constructor_NullSeats_Throws()
        {
            Assert.Throws<System.ArgumentNullException>(
                () => new CarDepartureRule(null, new EscapeTimeWindow(WindowOpens, WindowCloses)));
        }

        // 설정은 CarSeats의 것을 그대로 읽는다 (이중 보관 금지)
        [Test]
        public void HoldSeconds_ComesFromSeatsSettings()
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
            var homeowner = new ActorSnapshot(9, PlayerRole.Homeowner, 1f, true, IncapacitationKind.None, 330f);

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
            Assert.IsTrue(_rule.TryMarkDeparted(Thief(1), out _));

            Assert.AreEqual(HoldDenyReason.TargetAlreadyUsed, _rule.CanBegin(Thief(1)).Reason);
        }

        // 출발 확정은 완료 순간의 스냅샷으로 규칙 전체를 재검증한다 — 정상 경로
        [Test]
        public void TryMarkDeparted_FrontPassengerStillValid_Succeeds()
        {
            _seats.TryBoard(Thief(1));
            _seats.TryBoard(Thief(2));

            Assert.IsTrue(_rule.TryMarkDeparted(Thief(1), out var departed));
            Assert.AreEqual(new[] { 1, 2 }, departed);
        }

        // 완료 순간 유효 거리 밖이면 출발이 확정되지 않는다
        [Test]
        public void TryMarkDeparted_TooFarAtCompletion_FailsWithoutDeparting()
        {
            _seats.TryBoard(Thief(1));

            Assert.IsFalse(_rule.TryMarkDeparted(Thief(1, distance: MaxDist + 0.1f), out var departed));

            Assert.IsEmpty(departed);
            Assert.IsFalse(_seats.HasDeparted);
        }

        // 완료 순간 상태이상이면 출발이 확정되지 않는다
        [Test]
        public void TryMarkDeparted_IncapacitatedAtCompletion_Fails()
        {
            _seats.TryBoard(Thief(1));

            Assert.IsFalse(_rule.TryMarkDeparted(Thief(1, incapacitation: IncapacitationKind.Asleep), out _));
            Assert.IsFalse(_seats.HasDeparted);
        }

        // "완료 시각이 6분과 같거나 빠를 때만 성공" — 마감 정각 성공, 이후 확정 거부
        [Test]
        public void TryMarkDeparted_AtExactClose_Succeeds_AfterClose_Fails()
        {
            _seats.TryBoard(Thief(1));

            Assert.IsFalse(_rule.TryMarkDeparted(Thief(1, matchTime: WindowCloses + 0.01f), out _));
            Assert.IsFalse(_seats.HasDeparted);

            Assert.IsTrue(_rule.TryMarkDeparted(Thief(1, matchTime: WindowCloses), out _));
        }

        // "5분 전에는 어떤 방법으로도 탈출할 수 없다" — 탑승은 되지만 출발은 거부
        [Test]
        public void CanBegin_BeforeWindowOpens_DeniesEscapeNotOpen()
        {
            _seats.TryBoard(Thief(1, matchTime: 100f)); // 탑승은 창과 무관 (탈출이 아니다)

            Assert.AreEqual(
                HoldDenyReason.EscapeNotOpen,
                _rule.CanBegin(Thief(1, matchTime: 100f)).Reason);
        }

        // 기절 강제 하차로 좌석·권한을 잃은 출발자의 완료는 확정되지 않는다 — 유령 출발 방지
        [Test]
        public void TryMarkDeparted_AfterKnockoutDisembark_Fails()
        {
            _seats.TryBoard(Thief(1));
            _seats.TryBoard(Thief(2));
            _seats.ApplyIncapacitation(1, IncapacitationKind.KnockedOut);

            Assert.IsFalse(_rule.TryMarkDeparted(Thief(1), out _));

            Assert.IsFalse(_seats.HasDeparted);
            Assert.IsTrue(_seats.IsAboard(2)); // 승계자는 그대로 출발할 수 있다
        }
    }
}
