using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    // GAME_RULES 케이블타이 절의 적용 조건 단위 검증.
    public class CableTieRestrainRuleTests
    {
        private const float Hold = 3f;
        private const float MaxDist = 3f;
        private const int DownedThief = 4; // 기절한 적용 대상

        private RestraintLedger _ledger;
        private KnockoutSourceStub _knockouts;
        private CableTieRestrainRule _rule;

        [SetUp]
        public void SetUp()
        {
            _ledger = new RestraintLedger();
            _knockouts = new KnockoutSourceStub();
            _knockouts.SetKnockedOut(DownedThief, remainingSeconds: 15f);
            _rule = NewRule();
        }

        private CableTieRestrainRule NewRule(PlayerRole targetRole = PlayerRole.Thief) =>
            new CableTieRestrainRule(
                _ledger, _knockouts, DownedThief, targetRole, new CableTieSettings(Hold, MaxDist));

        private static ActorSnapshot Homeowner(
            float distance = 1f,
            IncapacitationKind incapacitation = IncapacitationKind.None,
            EquipmentFlags equipment = EquipmentFlags.CableTie,
            bool lineOfSight = true) =>
            new ActorSnapshot(9, PlayerRole.Homeowner, distance, lineOfSight, incapacitation, 100f, equipment);

        [Test]
        public void Constructor_DefaultSettings_Throws()
        {
            Assert.Throws<System.ArgumentException>(
                () => new CableTieRestrainRule(
                    _ledger, _knockouts, DownedThief, PlayerRole.Thief, default));
        }

        [Test]
        public void Constructor_NullDependencies_Throw()
        {
            var settings = new CableTieSettings(Hold, MaxDist);
            Assert.Throws<System.ArgumentNullException>(
                () => new CableTieRestrainRule(null, _knockouts, DownedThief, PlayerRole.Thief, settings));
            Assert.Throws<System.ArgumentNullException>(
                () => new CableTieRestrainRule(_ledger, null, DownedThief, PlayerRole.Thief, settings));
        }

        // "케이블타이는 ... 도둑에게만 적용할 수 있다" — 집주인 대상 인스턴스는 배선 오류라 즉시 던진다
        [Test]
        public void Constructor_HomeownerTarget_Throws()
        {
            Assert.Throws<System.ArgumentException>(() => NewRule(targetRole: PlayerRole.Homeowner));
        }

        [Test]
        public void HoldSeconds_ComesFromSettings()
        {
            Assert.AreEqual(Hold, _rule.HoldSeconds);
        }

        // 정상 경로 — 케이블타이 든 집주인이 기절한 도둑에게
        [Test]
        public void CanBegin_HomeownerWithCableTie_OnDownedThief_Allows()
        {
            Assert.IsTrue(_rule.CanBegin(Homeowner()).Allowed);
        }

        // 케이블타이는 집주인 전용 장비 — 도둑은 적용 불가
        [Test]
        public void CanBegin_Thief_DeniesWrongRole()
        {
            var thief = new ActorSnapshot(
                1, PlayerRole.Thief, 1f, hasLineOfSight: true,
                IncapacitationKind.None, 100f, EquipmentFlags.CableTie);

            Assert.AreEqual(HoldDenyReason.WrongRole, _rule.CanBegin(thief).Reason);
        }

        // 벽 너머 적용 방지 — 시야는 시작 조건 (구조와 동일 기준)
        [Test]
        public void CanBegin_WithoutLineOfSight_DeniesNoLineOfSight()
        {
            Assert.AreEqual(
                HoldDenyReason.NoLineOfSight,
                _rule.CanBegin(Homeowner(lineOfSight: false)).Reason);
        }

        // "대상의 체력 소진 기절 시간이 3초 미만 남았다면 케이블타이 적용을 시작할 수 없다"
        // — 경계: 정확히 3초 남음은 허용(미만만 금지)
        [Test]
        public void CanBegin_KnockoutRemainingBelowHold_DeniesTooShort()
        {
            _knockouts.SetKnockedOut(DownedThief, remainingSeconds: Hold - 0.1f);
            Assert.AreEqual(HoldDenyReason.TargetKnockoutTooShort, _rule.CanBegin(Homeowner()).Reason);

            _knockouts.SetKnockedOut(DownedThief, remainingSeconds: Hold);
            Assert.IsTrue(_rule.CanBegin(Homeowner()).Allowed);
        }

        // 잔여 시간은 시작 조건일 뿐 — 진행 중에는 기절 여부만 본다
        // ("기절이 끝나 적용 대상이 아니게 되면 취소" — 잔여가 줄어드는 것 자체는 취소 사유가 아님)
        [Test]
        public void CanContinue_RemainingBelowHold_StillAllows()
        {
            _knockouts.SetKnockedOut(DownedThief, remainingSeconds: 1f);

            Assert.IsTrue(_rule.CanContinue(Homeowner()).Allowed);
        }

        // "케이블타이에 묶인 도둑은 게임 종료까지 속박이 유지된다" — 재적용 거부(소모 방지)
        [Test]
        public void CanBegin_TargetAlreadyRestrained_Denies()
        {
            _ledger.Restrain(DownedThief);

            Assert.AreEqual(HoldDenyReason.TargetAlreadyRestrained, _rule.CanBegin(Homeowner()).Reason);
        }

        // 기절 상태가 아니면 적용 대상이 아니다
        [Test]
        public void CanBegin_TargetNotKnockedOut_Denies()
        {
            _knockouts.EndKnockout(DownedThief);

            Assert.AreEqual(HoldDenyReason.TargetNotKnockedOut, _rule.CanBegin(Homeowner()).Reason);
        }

        [Test]
        public void CanBegin_WithoutCableTie_DeniesMissingEquipment()
        {
            Assert.AreEqual(
                HoldDenyReason.MissingEquipment,
                _rule.CanBegin(Homeowner(equipment: EquipmentFlags.None)).Reason);
        }

        // "유효 거리를 벗어나면 상호작용을 취소한다"
        [Test]
        public void CanContinue_TooFar_Denies()
        {
            Assert.AreEqual(
                HoldDenyReason.TooFar,
                _rule.CanContinue(Homeowner(distance: MaxDist + 0.1f)).Reason);
        }

        // "대상의 체력 소진 기절이 끝나 적용 대상이 아니게 되면 상호작용을 취소한다"
        [Test]
        public void CanContinue_KnockoutEndsMidHold_DeniesTargetNotKnockedOut()
        {
            Assert.IsTrue(_rule.CanContinue(Homeowner()).Allowed);

            _knockouts.EndKnockout(DownedThief); // 홀드 도중 기절 종료

            Assert.AreEqual(HoldDenyReason.TargetNotKnockedOut, _rule.CanContinue(Homeowner()).Reason);
        }

        // 완료 확정 — 장부에 기록되고 반환값 true = 소모 통보
        [Test]
        public void TryCompleteRestrain_Valid_RestrainsTarget()
        {
            Assert.IsTrue(_rule.TryCompleteRestrain(Homeowner()));

            Assert.IsTrue(_ledger.IsRestrained(DownedThief));
        }

        // 완료 순간 기절이 끝났으면 확정되지 않는다 — 미소모 ("검증 실패 시 소모하지 않는다")
        [Test]
        public void TryCompleteRestrain_KnockoutEndedAtCompletion_FailsWithoutRestraining()
        {
            _knockouts.EndKnockout(DownedThief);

            Assert.IsFalse(_rule.TryCompleteRestrain(Homeowner()));
            Assert.IsFalse(_ledger.IsRestrained(DownedThief));
        }

        // 이미 묶인 대상의 재확정은 실패한다 — 이중 소모 방지
        [Test]
        public void TryCompleteRestrain_Twice_FailsSecondTime()
        {
            Assert.IsTrue(_rule.TryCompleteRestrain(Homeowner()));

            Assert.IsFalse(_rule.TryCompleteRestrain(Homeowner()));
        }
    }
}
