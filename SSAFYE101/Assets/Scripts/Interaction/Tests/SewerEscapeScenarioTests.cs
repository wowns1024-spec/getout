using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // Rule + Tracker + Authority를 함께 돌리는 조합 시나리오.
    // GAME_RULES 하수구 절의 흐름(동시 요청 선점 → 취소 시 미소모·재예약 → 완료 시 소모)을 그대로 재현한다.
    public class SewerEscapeScenarioTests
    {
        private const int SewerId = 100;

        private SewerEscapeRule _rule;
        private LocalHoldAuthority _authority;

        [SetUp]
        public void SetUp()
        {
            _rule = new SewerEscapeRule(new SewerEscapeSettings(holdSeconds: 2f, maxInteractDistance: 3f));
            _authority = new LocalHoldAuthority();
        }

        private static ActorSnapshot Thief(int id, float distance = 1f) =>
            new ActorSnapshot(id, PlayerRole.Thief, distance, hasLineOfSight: true, IncapacitationKind.None);

        // 어댑터가 하게 될 시작 절차: 규칙 판정 통과 후에만 트래커 시작
        private bool TryStartHold(HoldInteractionTracker tracker, in ActorSnapshot actor)
        {
            if (!_rule.CanBegin(actor).Allowed)
            {
                return false;
            }
            return tracker.TryStart(new HoldRequest(actor.ActorId, SewerId), _rule.HoldSeconds);
        }

        [Test]
        public void FullEscape_TwoSecondsHold_CompletesAndConsumesSewer()
        {
            var tracker = new HoldInteractionTracker(_authority);
            var thief = Thief(id: 1);

            Assert.That(TryStartHold(tracker, thief), Is.True);
            tracker.Tick(1f);
            Assert.That(tracker.Tick(1f), Is.EqualTo(HoldState.Completed));

            _rule.MarkUsed(); // 탈출 확정 → "한 판에 한 번" 소모

            Assert.That(_rule.CanBegin(Thief(id: 2)).Reason, Is.EqualTo(HoldDenyReason.TargetAlreadyUsed));
        }

        // "여러 도둑이 동시에 사용하려 하면 ... 먼저 유효한 상호작용을 시작한 한 명에게 예약"
        [Test]
        public void TwoThieves_SecondCannotStartWhileFirstHolds()
        {
            var first = new HoldInteractionTracker(_authority);
            var second = new HoldInteractionTracker(_authority);

            Assert.That(TryStartHold(first, Thief(id: 1)), Is.True);
            Assert.That(TryStartHold(second, Thief(id: 2)), Is.False);
            Assert.That(second.LastCancelReason, Is.EqualTo(HoldCancelReason.ReservationLost));
        }

        // "예약자의 상호작용이 취소되면 하수구를 소모하지 않고 다른 도둑이 즉시 예약할 수 있다"
        [Test]
        public void FirstThiefCanceled_SewerNotConsumed_SecondCanReserveImmediately()
        {
            var first = new HoldInteractionTracker(_authority);
            var second = new HoldInteractionTracker(_authority);
            TryStartHold(first, Thief(id: 1));
            first.Tick(1.5f);

            first.Cancel(HoldCancelReason.Damaged); // 1.5초 진행 중 피격

            Assert.That(_rule.IsUsed, Is.False);
            Assert.That(TryStartHold(second, Thief(id: 2)), Is.True);
        }

        // 진행 중 거리 이탈 → CanContinue 거부를 어댑터가 Cancel로 옮기는 흐름
        [Test]
        public void MidHold_MovedOutOfRange_CancelsWithoutConsuming()
        {
            var tracker = new HoldInteractionTracker(_authority);
            TryStartHold(tracker, Thief(id: 1));
            tracker.Tick(1f);

            var moved = Thief(id: 1, distance: 5f);
            var verdict = _rule.CanContinue(moved);
            Assert.That(verdict.Allowed, Is.False);

            tracker.Cancel(HoldCancelReason.OutOfRange);

            Assert.That(tracker.State, Is.EqualTo(HoldState.Canceled));
            Assert.That(tracker.ElapsedSeconds, Is.EqualTo(0f)); // 진행도 초기화
            Assert.That(_rule.IsUsed, Is.False);                 // 사용권 미소모
        }

        // 사용된 하수구는 다시 홀드를 시작할 수 없다 (닫힌 외형으로만 남음)
        [Test]
        public void UsedSewer_NoOneCanStart()
        {
            _rule.MarkUsed();
            var tracker = new HoldInteractionTracker(_authority);

            Assert.That(TryStartHold(tracker, Thief(id: 1)), Is.False);
            Assert.That(tracker.State, Is.EqualTo(HoldState.Idle)); // 규칙 단계에서 걸러져 예약 시도조차 없음
        }
    }
}
