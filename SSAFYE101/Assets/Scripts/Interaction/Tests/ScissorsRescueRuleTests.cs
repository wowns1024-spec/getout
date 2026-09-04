using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    // GAME_RULES 케이블타이·가위 절의 구조 조건 단위 검증.
    public class ScissorsRescueRuleTests
    {
        private const float Hold = 3f;
        private const float MaxDist = 3f;
        private const int BoundThief = 4; // 속박된 구조 대상

        private RestraintLedger _ledger;
        private ScissorsRescueRule _rule;

        [SetUp]
        public void SetUp()
        {
            _ledger = new RestraintLedger();
            _ledger.Restrain(BoundThief);
            _rule = new ScissorsRescueRule(_ledger, BoundThief, new ScissorsRescueSettings(Hold, MaxDist));
        }

        private static ActorSnapshot Rescuer(
            int id = 1,
            float distance = 1f,
            IncapacitationKind incapacitation = IncapacitationKind.None,
            EquipmentFlags equipment = EquipmentFlags.Scissors,
            bool lineOfSight = true) =>
            new ActorSnapshot(id, PlayerRole.Thief, distance, lineOfSight, incapacitation, 330f, equipment);

        [Test]
        public void Constructor_DefaultSettings_Throws()
        {
            Assert.Throws<System.ArgumentException>(
                () => new ScissorsRescueRule(_ledger, BoundThief, default));
        }

        [Test]
        public void Constructor_NullLedger_Throws()
        {
            Assert.Throws<System.ArgumentNullException>(
                () => new ScissorsRescueRule(null, BoundThief, new ScissorsRescueSettings(Hold, MaxDist)));
        }

        [Test]
        public void HoldSeconds_ComesFromSettings()
        {
            Assert.AreEqual(Hold, _rule.HoldSeconds);
        }

        // "가위를 가진 도둑이 정확히 3초 동안 상호작용을 완료하면" — 정상 경로
        [Test]
        public void CanBegin_FreeThiefWithScissors_Allows()
        {
            Assert.IsTrue(_rule.CanBegin(Rescuer()).Allowed);
        }

        // "집주인은 가위를 줍거나 옮기거나 사용할 수 없다"
        [Test]
        public void CanBegin_Homeowner_DeniesWrongRole()
        {
            var homeowner = new ActorSnapshot(
                9, PlayerRole.Homeowner, 1f, hasLineOfSight: true,
                IncapacitationKind.None, 330f, EquipmentFlags.Scissors);

            Assert.AreEqual(HoldDenyReason.WrongRole, _rule.CanBegin(homeowner).Reason);
        }

        // 벽 너머 구조 방지 — 시야는 시작 조건 (하수구와 같은 기준, 원문 보완 제안은 팀 확인 대기)
        [Test]
        public void CanBegin_WithoutLineOfSight_DeniesNoLineOfSight()
        {
            Assert.AreEqual(
                HoldDenyReason.NoLineOfSight,
                _rule.CanBegin(Rescuer(lineOfSight: false)).Reason);
        }

        // "가위가 없는 도둑은 속박 해제 상호작용을 시작할 수 없다"
        [Test]
        public void CanBegin_WithoutScissors_DeniesMissingEquipment()
        {
            Assert.AreEqual(
                HoldDenyReason.MissingEquipment,
                _rule.CanBegin(Rescuer(equipment: EquipmentFlags.None)).Reason);
        }

        // 다른 장비만 있어도 안 된다 — 비트 검사 확인
        [Test]
        public void CanBegin_WithOnlyCrowbar_DeniesMissingEquipment()
        {
            Assert.AreEqual(
                HoldDenyReason.MissingEquipment,
                _rule.CanBegin(Rescuer(equipment: EquipmentFlags.Crowbar)).Reason);
        }

        // "속박된 본인은 가위를 사용할 수 없다" — 묶인 구조자
        [Test]
        public void CanBegin_RestrainedRescuer_DeniesActorRestrained()
        {
            _ledger.Restrain(1);

            Assert.AreEqual(HoldDenyReason.ActorRestrained, _rule.CanBegin(Rescuer(id: 1)).Reason);
        }

        // "혼자 속박을 풀거나 탈출할 수 없다" — 자기 자신 구조 시도
        [Test]
        public void CanBegin_SelfRescue_DeniesActorRestrained()
        {
            Assert.AreEqual(
                HoldDenyReason.ActorRestrained,
                _rule.CanBegin(Rescuer(id: BoundThief)).Reason);
        }

        // 대상이 안 묶여 있으면 구조할 것이 없다
        [Test]
        public void CanBegin_TargetNotRestrained_Denies()
        {
            _ledger.Release(BoundThief);

            Assert.AreEqual(HoldDenyReason.TargetNotRestrained, _rule.CanBegin(Rescuer()).Reason);
        }

        // "구조 중 구조자가 유효 거리를 벗어나거나 ... 상태이상을 받으면 구조를 취소"
        [Test]
        public void CanContinue_TooFar_Denies()
        {
            Assert.AreEqual(
                HoldDenyReason.TooFar,
                _rule.CanContinue(Rescuer(distance: MaxDist + 0.1f)).Reason);
        }

        [Test]
        public void CanContinue_Incapacitated_Denies(
            [Values(IncapacitationKind.Asleep, IncapacitationKind.Disabled, IncapacitationKind.KnockedOut)]
            IncapacitationKind kind)
        {
            Assert.AreEqual(
                HoldDenyReason.ActorIncapacitated,
                _rule.CanContinue(Rescuer(incapacitation: kind)).Reason);
        }

        // 홀드 도중 가위를 잃으면(드롭·전달) 그 시점에 취소된다
        [Test]
        public void CanContinue_ScissorsLostMidHold_DeniesMissingEquipment()
        {
            Assert.AreEqual(
                HoldDenyReason.MissingEquipment,
                _rule.CanContinue(Rescuer(equipment: EquipmentFlags.None)).Reason);
        }

        // 역할 검사는 CanContinue에 있다 — 완료 재검증이 같은 판정을 지나므로
        // 집주인 스냅샷으로는 완료 확정도 불가능하다 (규칙 전체 재검증의 근거)
        [Test]
        public void TryCompleteRescue_HomeownerSnapshot_FailsAndStaysRestrained()
        {
            var homeowner = new ActorSnapshot(
                9, PlayerRole.Homeowner, 1f, hasLineOfSight: true,
                IncapacitationKind.None, 330f, EquipmentFlags.Scissors);

            Assert.IsFalse(_rule.TryCompleteRescue(homeowner));
            Assert.IsTrue(_ledger.IsRestrained(BoundThief));
        }

        // 완료 확정 — 속박이 풀린다. "가위는 사용해도 소모되지 않으며" 소모 통보도 없다
        [Test]
        public void TryCompleteRescue_Valid_ReleasesTarget()
        {
            Assert.IsTrue(_rule.TryCompleteRescue(Rescuer()));

            Assert.IsFalse(_ledger.IsRestrained(BoundThief));
        }

        // 완료 순간 유효하지 않으면 확정되지 않는다 — 유령 구조 방지
        [Test]
        public void TryCompleteRescue_TooFarAtCompletion_FailsAndStaysRestrained()
        {
            Assert.IsFalse(_rule.TryCompleteRescue(Rescuer(distance: MaxDist + 0.1f)));

            Assert.IsTrue(_ledger.IsRestrained(BoundThief));
        }

        // 이미 풀린 대상의 재확정은 실패한다 (멱등)
        [Test]
        public void TryCompleteRescue_Twice_FailsSecondTime()
        {
            Assert.IsTrue(_rule.TryCompleteRescue(Rescuer()));

            Assert.IsFalse(_rule.TryCompleteRescue(Rescuer()));
        }

        // 장부 멱등성 — 재속박·재해제는 각각 한 번만 유효
        [Test]
        public void Ledger_RestrainAndRelease_AreIdempotent()
        {
            var ledger = new RestraintLedger();

            Assert.IsTrue(ledger.Restrain(7));
            Assert.IsFalse(ledger.Restrain(7));
            Assert.IsTrue(ledger.IsRestrained(7));
            Assert.IsTrue(ledger.Release(7));
            Assert.IsFalse(ledger.Release(7));
        }
    }
}
