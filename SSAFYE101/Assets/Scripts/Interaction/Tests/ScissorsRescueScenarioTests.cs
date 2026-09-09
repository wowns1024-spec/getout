using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    // Rule + Ledger + Tracker + Authority를 함께 돌리는 조합 시나리오.
    // GAME_RULES 가위 절의 흐름(구조 완주 → 해제, 대상별 선점, 이어받기는 처음부터)을 재현한다.
    public class ScissorsRescueScenarioTests
    {
        private const int BoundThief = 4;   // 속박된 구조 대상 — 대상 ID로도 쓴다
        private const int OtherBound = 5;

        private RestraintLedger _ledger;
        private ScissorsRescueRule _rule;
        private LocalHoldAuthority _authority;

        [SetUp]
        public void SetUp()
        {
            _ledger = new RestraintLedger();
            _ledger.Restrain(BoundThief);
            _rule = new ScissorsRescueRule(_ledger, BoundThief, new ScissorsRescueSettings(holdSeconds: 3f, maxInteractDistance: 3f));
            _authority = new LocalHoldAuthority();
        }

        private static ActorSnapshot Rescuer(
            int id,
            float distance = 1f,
            EquipmentFlags equipment = EquipmentFlags.Scissors) =>
            new ActorSnapshot(id, PlayerRole.Thief, distance, hasLineOfSight: true, IncapacitationKind.None, 330f, equipment);

        // 어댑터가 하게 될 시작 절차: 규칙 판정 통과 후에만 트래커 시작.
        // 대상 ID = 속박된 도둑의 ActorId — 첫 "플레이어가 대상"인 기믹.
        private bool TryStartHold(HoldInteractionTracker tracker, in ActorSnapshot actor)
        {
            if (!_rule.CanBegin(actor).Allowed)
            {
                return false;
            }
            return tracker.TryStart(new HoldRequest(actor.ActorId, _rule.TargetActorId), _rule.HoldSeconds);
        }

        [Test]
        public void FullRescue_ThreeSecondsHold_ReleasesBoundThief()
        {
            var tracker = new HoldInteractionTracker(_authority);

            Assert.That(TryStartHold(tracker, Rescuer(1)), Is.True);
            tracker.Tick(1.5f);
            Assert.That(tracker.Tick(1.5f), Is.EqualTo(HoldState.Completed));

            Assert.That(_rule.TryCompleteRescue(Rescuer(1)), Is.True);
            Assert.That(_ledger.IsRestrained(BoundThief), Is.False);
        }

        // "여러 도둑이 동시에 구조를 요청하면 Host가 먼저 승인한 한 명에게 구조 권한을 예약한다"
        // — 두 번째 도둑에게는 "다른 도둑이 구조 중"(ReservationLost) 사유가 남는다 (UI 문구용)
        [Test]
        public void TwoRescuers_SecondCannotStartWhileFirstHolds()
        {
            var first = new HoldInteractionTracker(_authority);
            var second = new HoldInteractionTracker(_authority);

            Assert.That(TryStartHold(first, Rescuer(1)), Is.True);
            Assert.That(TryStartHold(second, Rescuer(2)), Is.False);
            Assert.That(second.LastCancelReason, Is.EqualTo(HoldCancelReason.ReservationLost));
        }

        // "예약자의 구조가 취소되면 다른 도둑이 즉시 구조를 시도할 수 있다"
        // + "해제 시간이 단축되거나 진행도가 합산되지 않는다" — 이어받아도 3초 처음부터
        [Test]
        public void FirstCanceled_SecondStartsImmediately_FromZero()
        {
            var first = new HoldInteractionTracker(_authority);
            var second = new HoldInteractionTracker(_authority);
            TryStartHold(first, Rescuer(1));
            first.Tick(2.5f); // 2.5초 진행 후

            first.Cancel(HoldCancelReason.Damaged); // 피격으로 취소

            Assert.That(TryStartHold(second, Rescuer(2)), Is.True);
            Assert.That(second.ElapsedSeconds, Is.EqualTo(0f)); // 처음부터
            second.Tick(2.5f);
            Assert.That(second.State, Is.EqualTo(HoldState.Holding)); // 아직 미완 — 합산 안 됨
            Assert.That(second.Tick(0.5f), Is.EqualTo(HoldState.Completed));
        }

        // 선점은 대상별이다 — 다른 속박자를 구조하는 것은 동시에 가능하다
        [Test]
        public void ReservationIsPerTarget_DifferentBoundThievesRescuedConcurrently()
        {
            _ledger.Restrain(OtherBound);
            var otherRule = new ScissorsRescueRule(
                _ledger, OtherBound, new ScissorsRescueSettings(holdSeconds: 3f, maxInteractDistance: 3f));
            var first = new HoldInteractionTracker(_authority);
            var second = new HoldInteractionTracker(_authority);

            Assert.That(TryStartHold(first, Rescuer(1)), Is.True);
            // 2번 도둑은 다른 대상(OtherBound)에게 — 예약 충돌 없음
            Assert.That(otherRule.CanBegin(Rescuer(2)).Allowed, Is.True);
            Assert.That(
                second.TryStart(new HoldRequest(2, otherRule.TargetActorId), otherRule.HoldSeconds),
                Is.True);
        }

        // 유령 구조 방지 — 호출 측이 취소를 빠뜨려 홀드가 완주돼도,
        // 완료 확정 재검증이 가위 잃은 구조자를 거부하고 속박은 유지된다.
        [Test]
        public void AdapterMissedCancel_CompletedHold_StillCannotGhostRescue()
        {
            var tracker = new HoldInteractionTracker(_authority);
            TryStartHold(tracker, Rescuer(1));
            tracker.Tick(1.5f);

            // 1.5초 시점 가위를 떨어뜨렸다 — 그런데 호출 측이 취소를 깜빡했다
            Assert.That(tracker.Tick(1.5f), Is.EqualTo(HoldState.Completed)); // 홀드는 완주됨

            Assert.That(_rule.TryCompleteRescue(Rescuer(1, equipment: EquipmentFlags.None)), Is.False);
            Assert.That(_ledger.IsRestrained(BoundThief), Is.True); // 여전히 묶여 있다

            // 구조는 소모되지 않았으므로 가위를 되찾아 다시 완주하면 풀린다
            var retry = new HoldInteractionTracker(_authority);
            Assert.That(TryStartHold(retry, Rescuer(1)), Is.True);
            retry.Tick(3f);
            Assert.That(_rule.TryCompleteRescue(Rescuer(1)), Is.True);
        }
    }
}
