using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    // 케이블타이 적용 + 가위 구조를 같은 장부 위에서 함께 돌리는 조합 시나리오.
    // GAME_RULES의 속박 왕복(기절 → 묶기 → 구조 → 재기절 → 다시 묶기)을 재현한다.
    public class CableTieScenarioTests
    {
        private const int Homeowner = 9;
        private const int DownedThief = 4;
        private const int RescuerThief = 1;

        private RestraintLedger _ledger;
        private KnockoutSourceStub _knockouts;
        private CableTieRestrainRule _restrainRule;
        private ScissorsRescueRule _rescueRule;
        private LocalHoldAuthority _authority;

        [SetUp]
        public void SetUp()
        {
            _ledger = new RestraintLedger();
            _knockouts = new KnockoutSourceStub();
            _knockouts.SetKnockedOut(DownedThief, remainingSeconds: 15f);
            _restrainRule = new CableTieRestrainRule(
                _ledger, _knockouts, DownedThief, PlayerRole.Thief,
                new CableTieSettings(holdSeconds: 3f, maxInteractDistance: 3f));
            _rescueRule = new ScissorsRescueRule(
                _ledger, DownedThief, new ScissorsRescueSettings(holdSeconds: 3f, maxInteractDistance: 3f));
            _authority = new LocalHoldAuthority();
        }

        private static ActorSnapshot HomeownerActor(EquipmentFlags equipment = EquipmentFlags.CableTie) =>
            new ActorSnapshot(Homeowner, PlayerRole.Homeowner, 1f, hasLineOfSight: true,
                IncapacitationKind.None, 100f, equipment);

        private static ActorSnapshot Rescuer() =>
            new ActorSnapshot(RescuerThief, PlayerRole.Thief, 1f, hasLineOfSight: true,
                IncapacitationKind.None, 100f, EquipmentFlags.Scissors);

        // 어댑터가 하게 될 시작 절차. 예약 대상 ID는 항상 규칙이 가리키는 대상에서 얻는다 —
        // 손으로 딴 값을 쓰면 규칙과 예약이 서로 다른 대상을 가리키는 사고가 난다.
        private bool TryStartRestrain(HoldInteractionTracker tracker, in ActorSnapshot actor)
        {
            if (!_restrainRule.CanBegin(actor).Allowed)
            {
                return false;
            }
            return tracker.TryStart(
                new HoldRequest(actor.ActorId, _restrainRule.TargetActorId), _restrainRule.HoldSeconds);
        }

        private bool TryStartRescue(HoldInteractionTracker tracker, in ActorSnapshot actor)
        {
            if (!_rescueRule.CanBegin(actor).Allowed)
            {
                return false;
            }
            return tracker.TryStart(
                new HoldRequest(actor.ActorId, _rescueRule.TargetActorId), _rescueRule.HoldSeconds);
        }

        // 묶기 완주 → 장부 기록 → 가위 구조가 그 대상을 풀 수 있다 (티켓 DoD)
        [Test]
        public void RestrainThenRescue_RoundTripOnSharedLedger()
        {
            // 집주인이 3초 적용 완주
            var restrain = new HoldInteractionTracker(_authority);
            Assert.That(TryStartRestrain(restrain, HomeownerActor()), Is.True);
            Assert.That(restrain.Tick(3f), Is.EqualTo(HoldState.Completed));
            Assert.That(_restrainRule.TryCompleteRestrain(HomeownerActor()), Is.True); // 소모 통보
            Assert.That(_ledger.IsRestrained(DownedThief), Is.True);

            // 기절이 끝나도 속박은 유지된다 ("기절 시간이 지나도 자동 복귀하지 않으며")
            _knockouts.EndKnockout(DownedThief);
            Assert.That(_ledger.IsRestrained(DownedThief), Is.True);

            // 가위 든 도둑이 3초 구조 완주 → 해제
            var rescue = new HoldInteractionTracker(_authority);
            Assert.That(TryStartRescue(rescue, Rescuer()), Is.True);
            Assert.That(rescue.Tick(3f), Is.EqualTo(HoldState.Completed));
            Assert.That(_rescueRule.TryCompleteRescue(Rescuer()), Is.True);
            Assert.That(_ledger.IsRestrained(DownedThief), Is.False);

            // 다시 기절하면 다시 묶을 수 있다 — 왕복 성립
            _knockouts.SetKnockedOut(DownedThief, remainingSeconds: 15f);
            Assert.That(_restrainRule.CanBegin(HomeownerActor()).Allowed, Is.True);
        }

        // "기절 종료 시각 이내에 3초 적용을 완료해야 한다" — 도중 기절 종료 시 취소·미소모
        [Test]
        public void KnockoutEndsMidHold_CancelsWithoutConsuming()
        {
            var tracker = new HoldInteractionTracker(_authority);
            TryStartRestrain(tracker, HomeownerActor());
            tracker.Tick(2f);

            _knockouts.EndKnockout(DownedThief); // 2초 시점 기절 종료

            HoldRuleVerdict verdict = _restrainRule.CanContinue(HomeownerActor());
            Assert.That(verdict.Reason, Is.EqualTo(HoldDenyReason.TargetNotKnockedOut));
            tracker.Cancel(HoldReasonMapping.ToCancelReason(verdict.Reason, IncapacitationKind.None));

            Assert.That(tracker.LastCancelReason, Is.EqualTo(HoldCancelReason.TargetInvalid));
            Assert.That(_ledger.IsRestrained(DownedThief), Is.False); // 미기록 = 미소모
        }

        // "기절 시간이 3초 미만 남았다면 적용을 시작할 수 없다" — 완주 불가능한 홀드는 열리지 않는다
        [Test]
        public void KnockoutRemainingTooShort_HoldNeverStarts()
        {
            _knockouts.SetKnockedOut(DownedThief, remainingSeconds: 1f);
            var tracker = new HoldInteractionTracker(_authority);

            Assert.That(TryStartRestrain(tracker, HomeownerActor()), Is.False);
            Assert.That(tracker.State, Is.EqualTo(HoldState.Idle)); // 예약 시도조차 없음
        }

        // 유령 속박 방지 — 취소가 새어 홀드가 완주돼도 완료 재검증이 막는다
        [Test]
        public void AdapterMissedCancel_CompletedHold_StillCannotGhostRestrain()
        {
            var tracker = new HoldInteractionTracker(_authority);
            TryStartRestrain(tracker, HomeownerActor());
            tracker.Tick(2f);

            _knockouts.EndKnockout(DownedThief); // 기절 종료 — 그런데 취소를 깜빡했다
            Assert.That(tracker.Tick(1f), Is.EqualTo(HoldState.Completed)); // 홀드는 완주됨

            Assert.That(_restrainRule.TryCompleteRestrain(HomeownerActor()), Is.False);
            Assert.That(_ledger.IsRestrained(DownedThief), Is.False);
        }

        // 적용과 구조의 상호 배타는 규칙 층에서 성립한다 — 예약 층 가정이 아니다
        // (예약 authority는 기믹별 분리가 원칙이라, 배타의 근거는 장부 상태다:
        //  안 묶였으면 구조가 TargetNotRestrained, 묶였으면 적용이 TargetAlreadyRestrained)
        [Test]
        public void RestrainAndRescue_MutuallyExclusiveAtRuleLevel()
        {
            // 아직 안 묶임 — 구조는 시작 불가
            Assert.That(_rescueRule.CanBegin(Rescuer()).Reason, Is.EqualTo(HoldDenyReason.TargetNotRestrained));

            // 묶인 뒤 — 재적용은 시작 불가, 구조는 가능
            _restrainRule.TryCompleteRestrain(HomeownerActor());
            Assert.That(_restrainRule.CanBegin(HomeownerActor()).Reason, Is.EqualTo(HoldDenyReason.TargetAlreadyRestrained));
            Assert.That(_rescueRule.CanBegin(Rescuer()).Allowed, Is.True);
        }
    }
}
