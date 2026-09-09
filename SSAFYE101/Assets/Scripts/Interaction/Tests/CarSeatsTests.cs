using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    // GAME_RULES 자동차 절의 좌석 배치와 조수석 승계 규칙 단위 검증.
    public class CarSeatsTests
    {
        private const float Hold = 2f;
        private const float MaxDist = 3f;
        private const int Seats = 4;

        private static CarSeats NewSeats() =>
            new CarSeats(new CarEscapeSettings(Hold, MaxDist, Seats));

        private static ActorSnapshot Thief(
            int id,
            float distance = 1f,
            IncapacitationKind incapacitation = IncapacitationKind.None,
            float matchTime = 330f) =>
            new ActorSnapshot(id, PlayerRole.Thief, distance, hasLineOfSight: true, incapacitation, matchTime);

        private static ActorSnapshot Homeowner(int id = 9) =>
            new ActorSnapshot(id, PlayerRole.Homeowner, 1f, hasLineOfSight: true, IncapacitationKind.None, 330f);

        // struct는 default 생성으로 Settings 생성자 검증을 우회할 수 있다 — 입구에서 잡는다
        [Test]
        public void Constructor_DefaultSettings_Throws()
        {
            Assert.Throws<System.ArgumentException>(() => new CarSeats(default));
        }

        // 설정의 원천은 CarSeats 하나 — 규칙이 같은 값을 읽는 통로
        [Test]
        public void Settings_ExposesConstructorValues()
        {
            CarSeats seats = NewSeats();

            Assert.AreEqual(Hold, seats.Settings.HoldSeconds);
            Assert.AreEqual(MaxDist, seats.Settings.MaxInteractDistance);
            Assert.AreEqual(Seats, seats.Settings.SeatCapacity);
        }

        // "첫 번째 탑승 도둑은 조수석에 배치하고 이후 탑승자는 뒷좌석에 순서대로 배치한다"
        [Test]
        public void Board_AssignsSeatsInBoardingOrder()
        {
            CarSeats seats = NewSeats();

            Assert.AreEqual(0, seats.TryBoard(Thief(1)).SeatIndex);
            Assert.AreEqual(1, seats.TryBoard(Thief(2)).SeatIndex);
            Assert.AreEqual(2, seats.TryBoard(Thief(3)).SeatIndex);
            Assert.IsTrue(seats.TryGetFrontPassenger(out int front));
            Assert.AreEqual(1, front);
        }

        // "정원은 도둑 전원인 최대 4명"
        [Test]
        public void Board_BeyondCapacity_DeniesSeatsFull()
        {
            CarSeats seats = NewSeats();
            for (int id = 1; id <= Seats; id++)
            {
                Assert.IsTrue(seats.TryBoard(Thief(id)).Allowed);
            }

            CarBoardingResult result = seats.TryBoard(Thief(5));

            Assert.IsFalse(result.Allowed);
            Assert.AreEqual(CarBoardingDenyReason.SeatsFull, result.Reason);
        }

        [Test]
        public void Board_Homeowner_DeniesWrongRole()
        {
            CarBoardingResult result = NewSeats().TryBoard(Homeowner());

            Assert.AreEqual(CarBoardingDenyReason.WrongRole, result.Reason);
        }

        [Test]
        public void Board_SameThiefTwice_DeniesAlreadyAboard()
        {
            CarSeats seats = NewSeats();
            seats.TryBoard(Thief(1));

            Assert.AreEqual(CarBoardingDenyReason.AlreadyAboard, seats.TryBoard(Thief(1)).Reason);
            Assert.AreEqual(1, seats.OccupantCount);
        }

        [Test]
        public void Board_TooFar_Denies()
        {
            Assert.AreEqual(
                CarBoardingDenyReason.TooFar,
                NewSeats().TryBoard(Thief(1, distance: MaxDist + 0.1f)).Reason);
        }

        [Test]
        public void Board_Incapacitated_Denies()
        {
            Assert.AreEqual(
                CarBoardingDenyReason.ActorIncapacitated,
                NewSeats().TryBoard(Thief(1, incapacitation: IncapacitationKind.Asleep)).Reason);
        }

        // "조수석 도둑이 자발적으로 하차하거나 ... 현재 탑승자 중 가장 먼저 탑승했던 도둑을
        //  조수석으로 옮기고 출발 권한을 이전한다"
        [Test]
        public void Disembark_FrontPassenger_PromotesEarliestRemaining()
        {
            CarSeats seats = NewSeats();
            seats.TryBoard(Thief(1));
            seats.TryBoard(Thief(2));
            seats.TryBoard(Thief(3));

            Assert.IsTrue(seats.Disembark(1));

            Assert.IsTrue(seats.TryGetFrontPassenger(out int front));
            Assert.AreEqual(2, front);
        }

        [Test]
        public void Disembark_RearPassenger_KeepsFrontPassenger()
        {
            CarSeats seats = NewSeats();
            seats.TryBoard(Thief(1));
            seats.TryBoard(Thief(2));

            seats.Disembark(2);

            Assert.IsTrue(seats.TryGetFrontPassenger(out int front));
            Assert.AreEqual(1, front);
            Assert.AreEqual(1, seats.OccupantCount);
        }

        // 탑승하지 않은 도둑의 하차 요청은 무시한다 (멱등)
        [Test]
        public void Disembark_NotAboard_IsIgnored()
        {
            CarSeats seats = NewSeats();
            seats.TryBoard(Thief(1));

            Assert.IsFalse(seats.Disembark(7));
            Assert.AreEqual(1, seats.OccupantCount);
        }

        // 자발 하차(하차 키)는 좌석을 즉시 비우고 승계까지 같은 처리다
        [Test]
        public void TryDisembark_Aboard_LeavesSeatAndPromotes()
        {
            CarSeats seats = NewSeats();
            seats.TryBoard(Thief(1));
            seats.TryBoard(Thief(2));

            Assert.IsTrue(seats.TryDisembark(Thief(1), out CarBoardingDenyReason reason));
            Assert.AreEqual(CarBoardingDenyReason.None, reason);
            Assert.IsTrue(seats.TryGetFrontPassenger(out int front));
            Assert.AreEqual(2, front);
        }

        // "수면 중에는 … 상호작용을 모두 막고" / 테이저 중 "상호작용을 막지만" — 자발 하차도 상호작용이다.
        // 좌석을 유지한 채 회복을 기다린다(ApplyIncapacitation의 "수면·테이저는 좌석 유지"와 같은 문장).
        [Test]
        public void TryDisembark_Incapacitated_DeniesAndKeepsSeat()
        {
            CarSeats seats = NewSeats();
            seats.TryBoard(Thief(1));
            seats.TryBoard(Thief(2));

            Assert.IsFalse(seats.TryDisembark(Thief(1, incapacitation: IncapacitationKind.Asleep), out CarBoardingDenyReason asleep));
            Assert.AreEqual(CarBoardingDenyReason.ActorIncapacitated, asleep);
            Assert.IsFalse(seats.TryDisembark(Thief(1, incapacitation: IncapacitationKind.Disabled), out CarBoardingDenyReason disabled));
            Assert.AreEqual(CarBoardingDenyReason.ActorIncapacitated, disabled);
            Assert.AreEqual(2, seats.OccupantCount);
            Assert.IsTrue(seats.TryGetFrontPassenger(out int front));
            Assert.AreEqual(1, front, "조수석이 그대로다 — 승계 없음");
        }

        [Test]
        public void TryDisembark_NotAboardOrDeparted_Denies()
        {
            CarSeats seats = NewSeats();
            seats.TryBoard(Thief(1));

            Assert.IsFalse(seats.TryDisembark(Thief(7), out CarBoardingDenyReason notAboard));
            Assert.AreEqual(CarBoardingDenyReason.NotAboard, notAboard);

            Assert.IsTrue(seats.TryMarkDeparted(1, out _));
            Assert.IsFalse(seats.TryDisembark(Thief(1), out CarBoardingDenyReason departed));
            Assert.AreEqual(CarBoardingDenyReason.AlreadyDeparted, departed);
        }

        // "체력 소진 기절로 강제 하차하면 ... 출발 권한을 이전한다"
        [Test]
        public void KnockedOut_ForcesDisembarkAndPromotes()
        {
            CarSeats seats = NewSeats();
            seats.TryBoard(Thief(1));
            seats.TryBoard(Thief(2));

            Assert.IsTrue(seats.ApplyIncapacitation(1, IncapacitationKind.KnockedOut));

            Assert.IsFalse(seats.IsAboard(1));
            Assert.IsTrue(seats.TryGetFrontPassenger(out int front));
            Assert.AreEqual(2, front);
        }

        // "조수석 도둑이 마취총 수면이나 테이저건 행동 불가 상태인 동안에는
        //  출발 권한을 이전하지 않는다. 해당 도둑이 회복하거나 하차할 때까지 기다려야 한다."
        [Test]
        public void AsleepOrDisabled_KeepsSeatAndAuthority(
            [Values(IncapacitationKind.Asleep, IncapacitationKind.Disabled)] IncapacitationKind kind)
        {
            CarSeats seats = NewSeats();
            seats.TryBoard(Thief(1));
            seats.TryBoard(Thief(2));

            Assert.IsFalse(seats.ApplyIncapacitation(1, kind));

            Assert.IsTrue(seats.IsAboard(1));
            Assert.IsTrue(seats.TryGetFrontPassenger(out int front));
            Assert.AreEqual(1, front);
        }

        // "출발 순간 탑승 중인 도둑만 자동차 탈출 결과에 포함한다"
        // + 떠난 차에는 좌석이 없다 — 조회 계열은 전부 "빈 차"로 답한다
        [Test]
        public void TryMarkDeparted_ByFrontPassenger_FreezesResultAndClearsSeats()
        {
            CarSeats seats = NewSeats();
            seats.TryBoard(Thief(1));
            seats.TryBoard(Thief(2));

            Assert.IsTrue(seats.TryMarkDeparted(1, out var departed));

            Assert.AreEqual(new[] { 1, 2 }, departed);
            Assert.AreEqual(new[] { 1, 2 }, seats.DepartedOccupants);
            Assert.IsTrue(seats.HasDeparted);
            Assert.IsFalse(seats.IsAboard(1));
            Assert.AreEqual(0, seats.OccupantCount);
            Assert.IsFalse(seats.TryGetFrontPassenger(out _));
        }

        // "조수석 탑승자만 출발시킬 수 있다"의 마지막 방어선 — 뒷좌석 출발자는 거부
        [Test]
        public void TryMarkDeparted_ByRearPassenger_FailsWithoutDeparting()
        {
            CarSeats seats = NewSeats();
            seats.TryBoard(Thief(1));
            seats.TryBoard(Thief(2));

            Assert.IsFalse(seats.TryMarkDeparted(2, out var departed));

            Assert.IsEmpty(departed);
            Assert.IsFalse(seats.HasDeparted);
            Assert.AreEqual(2, seats.OccupantCount);
        }

        // 탑승자가 아예 아닌 출발자(기절 하차 후 등)도 거부
        [Test]
        public void TryMarkDeparted_ByNonOccupant_Fails()
        {
            CarSeats seats = NewSeats();
            seats.TryBoard(Thief(1));

            Assert.IsFalse(seats.TryMarkDeparted(7, out _));
            Assert.IsFalse(seats.HasDeparted);
        }

        // "자동차는 한 판에 한 번만 출발할 수 있고"
        [Test]
        public void TryMarkDeparted_Twice_FailsSecondTime()
        {
            CarSeats seats = NewSeats();
            seats.TryBoard(Thief(1));
            Assert.IsTrue(seats.TryMarkDeparted(1, out _));

            Assert.IsFalse(seats.TryMarkDeparted(1, out var departed));
            Assert.IsEmpty(departed);
        }

        [Test]
        public void Board_AfterDeparted_Denies()
        {
            CarSeats seats = NewSeats();
            seats.TryBoard(Thief(1));
            seats.TryMarkDeparted(1, out _);

            Assert.AreEqual(CarBoardingDenyReason.AlreadyDeparted, seats.TryBoard(Thief(2)).Reason);
        }
    }
}
