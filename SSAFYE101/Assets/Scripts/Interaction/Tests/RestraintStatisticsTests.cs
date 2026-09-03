using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    // 속박 통계의 집계 규칙 검증 — 실제 전환만 센다 / 중복·실패는 안 센다 / 구조는 전환 시 1회 /
    // 종료 시 체포 변환은 안 센다 / 종료 시 속박 여부는 종료 순간 값을 보존한다.
    public class RestraintStatisticsTests
    {
        private const int Homeowner = 9;
        private const int ThiefA = 1;
        private const int ThiefB = 2;
        private const int Rescuer = 3;

        private RestraintLedger _ledger;
        private RestraintStatistics _stats;

        [SetUp]
        public void SetUp()
        {
            _ledger = new RestraintLedger();
            _stats = _ledger.Statistics;
        }

        // 실제 전환 — 적용자와 대상 양쪽에 1씩
        [Test]
        public void Restrain_ActualTransition_CountsHomeownerAndTarget()
        {
            Assert.IsTrue(_ledger.Restrain(ThiefA, Homeowner));

            Assert.AreEqual(1, _stats.GetRestrainCount(Homeowner));
            Assert.AreEqual(1, _stats.GetRestrainedCount(ThiefA));
            Assert.AreEqual(1, _stats.TotalRestrainCount);
        }

        // "이미 속박된 대상에 대한 중복 적용은 세지 않는다"
        [Test]
        public void Restrain_AlreadyRestrained_NotCounted()
        {
            _ledger.Restrain(ThiefA, Homeowner);

            Assert.IsFalse(_ledger.Restrain(ThiefA, Homeowner));
            Assert.AreEqual(1, _stats.GetRestrainCount(Homeowner));
            Assert.AreEqual(1, _stats.GetRestrainedCount(ThiefA));
        }

        // 구조된 뒤 다시 묶이면 다시 센다 — 전환이 실제로 두 번 일어났다
        [Test]
        public void Restrain_AfterRescue_CountsAgain()
        {
            _ledger.Restrain(ThiefA, Homeowner);
            _ledger.Release(ThiefA, Rescuer);
            _ledger.Restrain(ThiefA, Homeowner);

            Assert.AreEqual(2, _stats.GetRestrainCount(Homeowner));
            Assert.AreEqual(2, _stats.GetRestrainedCount(ThiefA));
        }

        // "구조 완료는 속박→자유 전환 시 1회" — 구조자에게 귀속
        [Test]
        public void Release_ActualTransition_CountsRescuer()
        {
            _ledger.Restrain(ThiefA, Homeowner);

            Assert.IsTrue(_ledger.Release(ThiefA, Rescuer));
            Assert.AreEqual(1, _stats.GetRescueCount(Rescuer));
            Assert.AreEqual(0, _stats.GetRescueCount(ThiefA));
        }

        // 묶여 있지 않은 대상의 해제는 전환이 아니다
        [Test]
        public void Release_NotRestrained_NotCounted()
        {
            Assert.IsFalse(_ledger.Release(ThiefA, Rescuer));
            Assert.AreEqual(0, _stats.GetRescueCount(Rescuer));
        }

        // 귀속 없는 판(테스트 셋업용)은 적용자·구조자 횟수를 세지 않는다 — 대상 횟수만
        [Test]
        public void UnattributedCalls_DoNotCountActorSide()
        {
            _ledger.Restrain(ThiefA);
            _ledger.Release(ThiefA);

            Assert.AreEqual(1, _stats.GetRestrainedCount(ThiefA));
            Assert.AreEqual(0, _stats.GetRestrainCount(Homeowner));
            Assert.AreEqual(0, _stats.TotalRestrainCount);
            Assert.AreEqual(0, _stats.GetRescueCount(Rescuer));
        }

        // 규칙 경로 — 완료 재검증에 실패한 적용은 전환이 아니므로 세지 않는다 ("실패·취소는 세지 않는다")
        [Test]
        public void CableTieRule_FailedCompletion_NotCounted()
        {
            var knockouts = new KnockoutSourceStub();
            knockouts.SetKnockedOut(ThiefA, remainingSeconds: 15f);
            var rule = new CableTieRestrainRule(_ledger, knockouts, ThiefA, PlayerRole.Thief, new CableTieSettings(3f, 3f));
            knockouts.EndKnockout(ThiefA);

            Assert.IsFalse(rule.TryCompleteRestrain(HomeownerSnapshot()));
            Assert.AreEqual(0, _stats.GetRestrainCount(Homeowner));
            Assert.AreEqual(0, _stats.GetRestrainedCount(ThiefA));
        }

        // 규칙 경로 — 완료 확정은 요청자(집주인)에게 귀속된다
        [Test]
        public void CableTieRule_Completion_AttributedToRequester()
        {
            var knockouts = new KnockoutSourceStub();
            knockouts.SetKnockedOut(ThiefA, remainingSeconds: 15f);
            var rule = new CableTieRestrainRule(_ledger, knockouts, ThiefA, PlayerRole.Thief, new CableTieSettings(3f, 3f));

            Assert.IsTrue(rule.TryCompleteRestrain(HomeownerSnapshot()));
            Assert.AreEqual(1, _stats.GetRestrainCount(Homeowner));
        }

        // 규칙 경로 — 구조 확정은 요청자(구조자)에게 귀속된다
        [Test]
        public void ScissorsRule_Completion_AttributedToRescuer()
        {
            _ledger.Restrain(ThiefA, Homeowner);
            var rule = new ScissorsRescueRule(_ledger, ThiefA, new ScissorsRescueSettings(3f, 3f));

            Assert.IsTrue(rule.TryCompleteRescue(RescuerSnapshot()));
            Assert.AreEqual(1, _stats.GetRescueCount(Rescuer));
        }

        // 종료 전에는 종료 시 속박 여부가 없다
        [Test]
        public void BeforeEnd_NoEndCapture()
        {
            _ledger.Restrain(ThiefA, Homeowner);

            Assert.IsFalse(_stats.IsEndCaptured);
            Assert.IsFalse(_stats.WasRestrainedAtEnd(ThiefA));
        }

        // "종료 시 속박 여부는 변환 직전 상태를 보존한다" / "종료 시 속박→체포됨 변환은 세지 않는다"
        [Test]
        public void MatchEnd_CapturesRestraintAndArrestDoesNotCount()
        {
            MatchResolution match = NewMatch();
            _ledger.Restrain(ThiefA, Homeowner);

            Assert.AreEqual(MatchEndReason.PoliceArrived, match.ResolvePoliceArrival());

            Assert.IsTrue(_stats.IsEndCaptured);
            Assert.IsTrue(_stats.WasRestrainedAtEnd(ThiefA));
            Assert.IsFalse(_stats.WasRestrainedAtEnd(ThiefB));
            Assert.AreEqual(PersonalOutcome.Arrested, match.GetOutcome(ThiefA));
            Assert.AreEqual(1, _stats.GetRestrainedCount(ThiefA)); // 체포 변환은 추가 적용이 아니다
        }

        // 종료 뒤 장부가 바뀌어도 종료 순간의 값은 그대로다
        [Test]
        public void MatchEnd_CaptureIsFrozenAgainstLaterLedgerChanges()
        {
            MatchResolution match = NewMatch();
            _ledger.Restrain(ThiefA, Homeowner);
            match.ResolvePoliceArrival();

            _ledger.Release(ThiefA, Rescuer);
            _ledger.Restrain(ThiefB, Homeowner);

            Assert.IsTrue(_stats.WasRestrainedAtEnd(ThiefA));
            Assert.IsFalse(_stats.WasRestrainedAtEnd(ThiefB));
        }

        // 전원 속박 조기 종료 경로도 같은 자리에서 찍힌다
        [Test]
        public void MatchEnd_AllRestrained_CapturesEveryone()
        {
            MatchResolution match = NewMatch();
            _ledger.Restrain(ThiefA, Homeowner);
            _ledger.Restrain(ThiefB, Homeowner);

            Assert.AreEqual(MatchEndReason.AllThievesRestrained, match.EvaluateEnd());
            Assert.IsTrue(_stats.WasRestrainedAtEnd(ThiefA));
            Assert.IsTrue(_stats.WasRestrainedAtEnd(ThiefB));
            Assert.AreEqual(2, _stats.GetRestrainCount(Homeowner));
        }

        private MatchResolution NewMatch()
        {
            var bag = new MoneyBagLedger(_ledger, new MoneyBagSettings(0.5f, 2f));
            return new MatchResolution(new[] { ThiefA, ThiefB }, bag, _ledger);
        }

        private static ActorSnapshot HomeownerSnapshot() =>
            new ActorSnapshot(Homeowner, PlayerRole.Homeowner, 1f, true, IncapacitationKind.None, 100f, EquipmentFlags.CableTie);

        private static ActorSnapshot RescuerSnapshot() =>
            new ActorSnapshot(Rescuer, PlayerRole.Thief, 1f, true, IncapacitationKind.None, 330f, EquipmentFlags.Scissors);
    }
}
