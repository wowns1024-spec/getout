using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    // Rule + Seats + Tracker + Authority를 함께 돌리는 조합 시나리오.
    // GAME_RULES 자동차 절의 흐름(탑승 → 조수석만 2초 출발 → 취소해도 탑승 유지 →
    // 홀드 중 추가 탑승 → 조수석 승계)을 그대로 재현한다.
    public class CarEscapeScenarioTests
    {
        private const int CarId = 200;

        private CarSeats _seats;
        private CarDepartureRule _rule;
        private LocalHoldAuthority _authority;

        [SetUp]
        public void SetUp()
        {
            _seats = new CarSeats(new CarEscapeSettings(holdSeconds: 2f, maxInteractDistance: 3f, seatCapacity: 4));
            _rule = new CarDepartureRule(_seats, new EscapeTimeWindow(300f, 360f));
            _authority = new LocalHoldAuthority();
        }

        private static ActorSnapshot Thief(
            int id,
            float distance = 1f,
            IncapacitationKind incapacitation = IncapacitationKind.None,
            float matchTime = 330f) =>
            new ActorSnapshot(id, PlayerRole.Thief, distance, hasLineOfSight: true, incapacitation, matchTime);

        // 어댑터가 하게 될 시작 절차: 규칙 판정 통과 후에만 트래커 시작
        private bool TryStartHold(HoldInteractionTracker tracker, in ActorSnapshot actor)
        {
            if (!_rule.CanBegin(actor).Allowed)
            {
                return false;
            }
            return tracker.TryStart(new HoldRequest(actor.ActorId, CarId), _rule.HoldSeconds);
        }

        [Test]
        public void FrontPassenger_TwoSecondsHold_DepartsWithAllOccupants()
        {
            _seats.TryBoard(Thief(1));
            _seats.TryBoard(Thief(2));
            var tracker = new HoldInteractionTracker(_authority);

            Assert.That(TryStartHold(tracker, Thief(1)), Is.True);
            tracker.Tick(1f);
            Assert.That(tracker.Tick(1f), Is.EqualTo(HoldState.Completed));

            Assert.That(_rule.TryMarkDeparted(Thief(1), out var departed), Is.True);
            Assert.That(departed, Is.EqualTo(new[] { 1, 2 }));
        }

        // "2초 상호작용 동안 다른 도둑도 추가로 탑승할 수 있으며
        //  출발 순간 탑승 중인 도둑만 자동차 탈출 결과에 포함한다"
        [Test]
        public void BoardingDuringHold_IsIncludedInDepartureResult()
        {
            _seats.TryBoard(Thief(1));
            var tracker = new HoldInteractionTracker(_authority);
            TryStartHold(tracker, Thief(1));

            tracker.Tick(1f);
            _seats.TryBoard(Thief(2)); // 홀드 도중 합류
            Assert.That(tracker.Tick(1f), Is.EqualTo(HoldState.Completed));

            Assert.That(_rule.TryMarkDeparted(Thief(1), out var departed), Is.True);
            Assert.That(departed, Is.EqualTo(new[] { 1, 2 }));
        }

        // "출발을 취소한다. 탑승 상태는 유지하며 다시 시도할 수 있다."
        [Test]
        public void CanceledDeparture_KeepsSeatAndAllowsRetry()
        {
            _seats.TryBoard(Thief(1));
            var tracker = new HoldInteractionTracker(_authority);
            TryStartHold(tracker, Thief(1));
            tracker.Tick(1.5f);

            tracker.Cancel(HoldCancelReason.Damaged); // 1.5초 진행 중 피격

            Assert.That(_seats.IsAboard(1), Is.True);
            Assert.That(_seats.HasDeparted, Is.False);

            var retry = new HoldInteractionTracker(_authority);
            Assert.That(TryStartHold(retry, Thief(1)), Is.True);
            retry.Tick(2f);
            Assert.That(retry.State, Is.EqualTo(HoldState.Completed));
        }

        // "조수석 도둑이 ... 체력 소진 기절로 강제 하차하면 현재 탑승자 중 가장 먼저
        //  탑승했던 도둑을 조수석으로 옮기고 출발 권한을 이전한다"
        [Test]
        public void FrontPassengerKnockedOutDuringHold_SuccessorDeparts()
        {
            _seats.TryBoard(Thief(1));
            _seats.TryBoard(Thief(2));
            var tracker = new HoldInteractionTracker(_authority);
            TryStartHold(tracker, Thief(1));
            tracker.Tick(1f);

            // 기절 → 강제 하차 → 진행 중이던 출발은 취소
            _seats.ApplyIncapacitation(1, IncapacitationKind.KnockedOut);
            Assert.That(_rule.CanContinue(Thief(1)).Reason, Is.EqualTo(HoldDenyReason.NotAboard));
            tracker.Cancel(HoldCancelReason.Stunned);

            // 승계받은 2번이 출발
            var successor = new HoldInteractionTracker(_authority);
            Assert.That(TryStartHold(successor, Thief(2)), Is.True);
            successor.Tick(2f);
            Assert.That(successor.State, Is.EqualTo(HoldState.Completed));
            Assert.That(_rule.TryMarkDeparted(Thief(2), out var departed), Is.True);
            Assert.That(departed, Is.EqualTo(new[] { 2 }));
        }

        // 유령 출발 방지 — 호출 측이 매 틱 재검증(취소 처리)을 빠뜨려 홀드가 완주돼 버려도,
        // 출발 확정 단계의 재검증이 좌석·권한을 잃은 출발자를 거부한다.
        [Test]
        public void AdapterMissedCancel_CompletedHold_StillCannotGhostDepart()
        {
            _seats.TryBoard(Thief(1));
            _seats.TryBoard(Thief(2));
            var tracker = new HoldInteractionTracker(_authority);
            TryStartHold(tracker, Thief(1));
            tracker.Tick(1f);

            // 1초 시점 기절 강제 하차 — 그런데 호출 측이 취소를 깜빡했다
            _seats.ApplyIncapacitation(1, IncapacitationKind.KnockedOut);
            Assert.That(tracker.Tick(1f), Is.EqualTo(HoldState.Completed)); // 홀드는 완주됨

            // 완료됐어도 출발은 확정되지 않는다
            Assert.That(_rule.TryMarkDeparted(Thief(1), out _), Is.False);
            Assert.That(_seats.HasDeparted, Is.False);

            // 자동차는 소모되지 않았으므로 승계자가 정상 출발한다
            var successor = new HoldInteractionTracker(_authority);
            Assert.That(TryStartHold(successor, Thief(2)), Is.True);
            successor.Tick(2f);
            Assert.That(_rule.TryMarkDeparted(Thief(2), out var departed), Is.True);
            Assert.That(departed, Is.EqualTo(new[] { 2 }));
        }

        // "조수석 도둑이 마취총 수면이나 테이저건 행동 불가 상태인 동안에는 출발 권한을
        //  이전하지 않는다. 해당 도둑이 회복하거나 하차할 때까지 기다려야 한다."
        [Test]
        public void FrontPassengerAsleep_NobodyElseCanDepart_UntilRecovery()
        {
            _seats.TryBoard(Thief(1));
            _seats.TryBoard(Thief(2));

            _seats.ApplyIncapacitation(1, IncapacitationKind.Asleep); // 좌석 유지

            // 뒷좌석은 여전히 출발할 수 없다
            Assert.That(
                _rule.CanBegin(Thief(2)).Reason,
                Is.EqualTo(HoldDenyReason.NoDepartureAuthority));
            // 수면 중인 조수석 본인도 못 한다
            Assert.That(
                _rule.CanBegin(Thief(1, incapacitation: IncapacitationKind.Asleep)).Reason,
                Is.EqualTo(HoldDenyReason.ActorIncapacitated));

            // 회복하면 본인이 그대로 출발한다
            var tracker = new HoldInteractionTracker(_authority);
            Assert.That(TryStartHold(tracker, Thief(1)), Is.True);
            tracker.Tick(2f);
            Assert.That(tracker.State, Is.EqualTo(HoldState.Completed));
        }

        // "탑승한 도둑이 연결 해제되면 즉시 좌석 점유를 해제한다.
        //  조수석 도둑이었다면 ... 조수석과 출발 권한을 이전한다."
        [Test]
        public void FrontPassengerDisconnected_AuthorityTransfersImmediately()
        {
            _seats.TryBoard(Thief(1));
            _seats.TryBoard(Thief(2));
            _seats.TryBoard(Thief(3));

            _seats.Disembark(1); // 연결 해제도 하차와 같은 처리

            Assert.That(_rule.CanBegin(Thief(2)).Allowed, Is.True);
            Assert.That(_rule.CanBegin(Thief(3)).Reason, Is.EqualTo(HoldDenyReason.NoDepartureAuthority));
        }
    }
}
