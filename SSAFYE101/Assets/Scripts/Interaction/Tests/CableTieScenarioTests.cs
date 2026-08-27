using System.Collections.Generic;
using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // 케이블타이 적용 + 가위 구조를 같은 장부 위에서 함께 돌리는 조합 시나리오.
    // GAME_RULES의 속박 왕복(기절 → 묶기 → 구조 → 재기절 → 다시 묶기)을 재현한다.
    public class CableTieScenarioTests
    {
        private const int Homeowner = 9;
        private const int DownedThief = 4;
        private const int RescuerThief = 1;

        private sealed class KnockoutStub : IKnockoutSource
        {
            public readonly HashSet<int> KnockedOut = new HashSet<int>();
            public bool IsKnockedOut(int actorId) => KnockedOut.Contains(actorId);
        }

        private RestraintLedger _ledger;
        private KnockoutStub _knockouts;
        private CableTieRestrainRule _restrainRule;
        private ScissorsRescueRule _rescueRule;
        private LocalHoldAuthority _authority;

        [SetUp]
        public void SetUp()
        {
            _ledger = new RestraintLedger();
            _knockouts = new KnockoutStub();
            _knockouts.KnockedOut.Add(DownedThief);
            _restrainRule = new CableTieRestrainRule(
                _ledger, _knockouts, DownedThief, new CableTieSettings(holdSeconds: 3f, maxInteractDistance: 3f));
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

        private bool TryStartHold(HoldInteractionTracker tracker, IHoldInteractionRule rule, in ActorSnapshot actor, int targetId)
        {
            if (!rule.CanBegin(actor).Allowed)
            {
                return false;
            }
            return tracker.TryStart(new HoldRequest(actor.ActorId, targetId), rule.HoldSeconds);
        }

        // 묶기 완주 → 장부 기록 → 가위 구조가 그 대상을 풀 수 있다 (티켓 DoD)
        [Test]
        public void RestrainThenRescue_RoundTripOnSharedLedger()
        {
            // 집주인이 3초 적용 완주
            var restrain = new HoldInteractionTracker(_authority);
            Assert.That(TryStartHold(restrain, _restrainRule, HomeownerActor(), DownedThief), Is.True);
            Assert.That(restrain.Tick(3f), Is.EqualTo(HoldState.Completed));
            Assert.That(_restrainRule.TryCompleteRestrain(HomeownerActor()), Is.True); // 소모 통보
            Assert.That(_ledger.IsRestrained(DownedThief), Is.True);

            // 기절이 끝나도 속박은 유지된다 ("기절 시간이 지나도 자동 복귀하지 않으며")
            _knockouts.KnockedOut.Remove(DownedThief);
            Assert.That(_ledger.IsRestrained(DownedThief), Is.True);

            // 가위 든 도둑이 3초 구조 완주 → 해제
            var rescue = new HoldInteractionTracker(_authority);
            Assert.That(TryStartHold(rescue, _rescueRule, Rescuer(), _rescueRule.TargetActorId), Is.True);
            Assert.That(rescue.Tick(3f), Is.EqualTo(HoldState.Completed));
            Assert.That(_rescueRule.TryCompleteRescue(Rescuer()), Is.True);
            Assert.That(_ledger.IsRestrained(DownedThief), Is.False);

            // 다시 기절하면 다시 묶을 수 있다 — 왕복 성립
            _knockouts.KnockedOut.Add(DownedThief);
            Assert.That(_restrainRule.CanBegin(HomeownerActor()).Allowed, Is.True);
        }

        // "기절 종료 시각 이내에 3초 적용을 완료해야 한다" — 도중 기절 종료 시 취소·미소모
        [Test]
        public void KnockoutEndsMidHold_CancelsWithoutConsuming()
        {
            var tracker = new HoldInteractionTracker(_authority);
            TryStartHold(tracker, _restrainRule, HomeownerActor(), DownedThief);
            tracker.Tick(2f);

            _knockouts.KnockedOut.Remove(DownedThief); // 2초 시점 기절 종료

            HoldRuleVerdict verdict = _restrainRule.CanContinue(HomeownerActor());
            Assert.That(verdict.Reason, Is.EqualTo(HoldDenyReason.TargetNotKnockedOut));
            tracker.Cancel(HoldReasonMapping.ToCancelReason(verdict.Reason, IncapacitationKind.None));

            Assert.That(tracker.LastCancelReason, Is.EqualTo(HoldCancelReason.TargetInvalid));
            Assert.That(_ledger.IsRestrained(DownedThief), Is.False); // 미기록 = 미소모
        }

        // 유령 속박 방지 — 취소가 새어 홀드가 완주돼도 완료 재검증이 막는다
        [Test]
        public void AdapterMissedCancel_CompletedHold_StillCannotGhostRestrain()
        {
            var tracker = new HoldInteractionTracker(_authority);
            TryStartHold(tracker, _restrainRule, HomeownerActor(), DownedThief);
            tracker.Tick(2f);

            _knockouts.KnockedOut.Remove(DownedThief); // 기절 종료 — 그런데 취소를 깜빡했다
            Assert.That(tracker.Tick(1f), Is.EqualTo(HoldState.Completed)); // 홀드는 완주됨

            Assert.That(_restrainRule.TryCompleteRestrain(HomeownerActor()), Is.False);
            Assert.That(_ledger.IsRestrained(DownedThief), Is.False);
        }

        // 적용과 구조는 같은 대상 ID를 쓰므로 예약도 자연히 상호 배타다 —
        // 집주인이 묶는 중엔 구조 예약이 잡히지 않는다 (같은 authority를 쓰는 경우)
        [Test]
        public void RestrainHoldBlocksRescueReservation_OnSameTarget()
        {
            var restrain = new HoldInteractionTracker(_authority);
            Assert.That(TryStartHold(restrain, _restrainRule, HomeownerActor(), DownedThief), Is.True);

            // 대상이 아직 안 묶여 구조 규칙은 시작 거부(TargetNotRestrained)지만,
            // 규칙을 통과하더라도 예약 단계에서 막힌다는 것을 트래커로 확인
            var rescue = new HoldInteractionTracker(_authority);
            Assert.That(
                rescue.TryStart(new HoldRequest(RescuerThief, DownedThief), 3f),
                Is.False);
            Assert.That(rescue.LastCancelReason, Is.EqualTo(HoldCancelReason.ReservationLost));
        }
    }
}
