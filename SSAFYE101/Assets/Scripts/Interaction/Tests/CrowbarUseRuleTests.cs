using System;
using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    // GAME_RULES 금고 절 빠루 조항의 단위 검증.
    public class CrowbarUseRuleTests
    {
        private const int Operator = 1;   // 금고 조작 권한을 가진 도둑
        private const int Other = 2;      // 권한 없는 다른 도둑
        private const int Homeowner = 9;

        private const float MaxDist = 2f;

        private SafeOperatorSourceStub _operators;
        private SafeCrackingProgress _progress;
        private RestraintLedger _restraints;
        private CrowbarUseRule _rule;

        internal static SafeCrackingSettings SafeSettings() => new SafeCrackingSettings(
            dialDigitCount: 4, dialPoolMin: 1, dialPoolMax: 9,
            dialMissesPerBeep: 3, lockRequiredStreak: 4, openGaugeAmount: 3f);

        internal static CrowbarSettings Settings() => new CrowbarSettings(MaxDist);

        // 기본값은 "쓸 수 있는 상태" — 각 테스트는 어긋내고 싶은 조건 하나만 바꾼다.
        internal static ActorSnapshot Thief(
            int actorId = Operator,
            float distance = 1f,
            IncapacitationKind incapacitation = IncapacitationKind.None,
            EquipmentFlags equipment = EquipmentFlags.Crowbar,
            PlayerRole role = PlayerRole.Thief) =>
            new ActorSnapshot(actorId, role, distance, true, incapacitation, 100f, equipment);

        [SetUp]
        public void SetUp()
        {
            _operators = new SafeOperatorSourceStub();
            _operators.Grant(Operator);
            _progress = new SafeCrackingProgress(SafeSettings(), "1234");
            _restraints = new RestraintLedger();
            _rule = new CrowbarUseRule(_progress, _operators, _restraints, Settings());
        }

        [Test]
        public void Constructor_InvalidArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new CrowbarUseRule(null, _operators, _restraints, Settings()));
            Assert.Throws<ArgumentNullException>(() => new CrowbarUseRule(_progress, null, _restraints, Settings()));
            Assert.Throws<ArgumentNullException>(() => new CrowbarUseRule(_progress, _operators, null, Settings()));
            Assert.Throws<ArgumentException>(() => new CrowbarUseRule(_progress, _operators, _restraints, default));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CrowbarSettings(0f));
        }

        [Test]
        public void 즉시형이라_홀드_규칙이_아니다()
        {
            // "빠루·락픽 단계 생략은 Host가 요청을 승인하는 즉시 해당 단계를 완료 처리한다"(GAME_RULES).
            // 홀드 규칙이면 홀드 엔진이 시간을 재는데, 빠루는 판정 한 번과 커밋 한 번이 전부다.
            Assert.IsFalse(typeof(IHoldInteractionRule).IsAssignableFrom(typeof(CrowbarUseRule)));
        }

        [Test]
        public void OperatorWithCrowbar_CanUse()
        {
            Assert.IsTrue(_rule.CanUse(Thief()).Allowed);
        }

        // "빠루와 락픽은 도둑 전용 장비다. 집주인은 줍거나 옮기거나 사용할 수 없다."
        [Test]
        public void Homeowner_IsDenied()
        {
            _operators.Grant(Homeowner); // 권한까지 가진 상황을 가정해도 역할에서 막힌다
            HoldRuleVerdict verdict = _rule.CanUse(Thief(Homeowner, role: PlayerRole.Homeowner));

            Assert.IsFalse(verdict.Allowed);
            Assert.AreEqual(HoldDenyReason.WrongRole, verdict.Reason);
        }

        // "현재 금고 조작 권한을 가진 도둑만 빠루와 락픽을 사용할 수 있다."
        [Test]
        public void NonOperatorThief_IsDenied()
        {
            HoldRuleVerdict verdict = _rule.CanUse(Thief(Other));

            Assert.IsFalse(verdict.Allowed);
            Assert.AreEqual(HoldDenyReason.NotSafeOperator, verdict.Reason);
        }

        [Test]
        public void NoOperatorAtAll_IsDenied()
        {
            _operators.Release();

            Assert.AreEqual(HoldDenyReason.NotSafeOperator, _rule.CanUse(Thief()).Reason);
        }

        [Test]
        public void WithoutCrowbar_IsDenied()
        {
            HoldRuleVerdict verdict = _rule.CanUse(Thief(equipment: EquipmentFlags.None));

            Assert.IsFalse(verdict.Allowed);
            Assert.AreEqual(HoldDenyReason.MissingEquipment, verdict.Reason);
        }

        // 가위를 들었다고 금고 단계가 생략되지는 않는다.
        [Test]
        public void WithOtherEquipmentOnly_IsDenied()
        {
            Assert.AreEqual(
                HoldDenyReason.MissingEquipment,
                _rule.CanUse(Thief(equipment: EquipmentFlags.Scissors)).Reason);
        }

        // "속박된 도둑은 이동, 공격, 장비 사용, 상호작용을 할 수 없다" — 금고 앞에서 묶이면
        // 기절이 끝나 상태이상이 풀려도 권한과 빠루를 그대로 쥔 채 남는다.
        [Test]
        public void RestrainedOperator_IsDeniedAndCannotComplete()
        {
            _restraints.Restrain(Operator);

            HoldRuleVerdict verdict = _rule.CanUse(Thief());
            Assert.IsFalse(verdict.Allowed);
            Assert.AreEqual(HoldDenyReason.ActorRestrained, verdict.Reason);

            Assert.IsFalse(_rule.TryCompleteUse(Thief()));
            Assert.AreEqual(SafeStage.Dial, _progress.Stage);

            // 구조되면 다시 쓸 수 있다.
            _restraints.Release(Operator);
            Assert.IsTrue(_rule.TryCompleteUse(Thief()));
        }

        [Test]
        public void TooFarOrIncapacitated_IsDenied()
        {
            Assert.AreEqual(HoldDenyReason.TooFar, _rule.CanUse(Thief(distance: MaxDist + 0.1f)).Reason);
            Assert.AreEqual(
                HoldDenyReason.ActorIncapacitated,
                _rule.CanUse(Thief(incapacitation: IncapacitationKind.Asleep)).Reason);
        }

        // "이미 완료되거나 다른 장비로 생략된 단계에는 빠루와 락픽을 사용할 수 없으며
        //  아이템도 소모하지 않는다."
        [Test]
        public void OpenedSafe_IsDeniedAndConsumesNothing()
        {
            OpenTheSafe();

            HoldRuleVerdict verdict = _rule.CanUse(Thief());
            Assert.IsFalse(verdict.Allowed);
            Assert.AreEqual(HoldDenyReason.SafeAlreadyOpened, verdict.Reason);
            // false = 소모하지 않는다
            Assert.IsFalse(_rule.TryCompleteUse(Thief()));
        }

        [Test]
        public void Complete_AtDialStage_SkipsToLock()
        {
            Assert.IsTrue(_rule.TryCompleteUse(Thief()));

            Assert.AreEqual(SafeStage.Lock, _progress.Stage);
        }

        // 자물쇠 단계를 생략하면 연속 성공 기록도 함께 정리된다.
        [Test]
        public void Complete_AtLockStage_SkipsToOpenAndClearsStreak()
        {
            _progress.SubmitDialGuess("1234");
            _progress.ApplyLockAttempt(hit: true);
            Assert.AreEqual(1, _progress.LockStreak);

            Assert.IsTrue(_rule.TryCompleteUse(Thief()));

            Assert.AreEqual(SafeStage.Open, _progress.Stage);
            Assert.AreEqual(0, _progress.LockStreak);
        }

        [Test]
        public void Complete_AtOpenStage_OpensTheSafe()
        {
            _progress.SubmitDialGuess("1234");
            for (int i = 0; i < 4; i++)
            {
                _progress.ApplyLockAttempt(hit: true);
            }
            Assert.AreEqual(SafeStage.Open, _progress.Stage);

            Assert.IsTrue(_rule.TryCompleteUse(Thief()));

            Assert.IsTrue(_progress.IsOpened);
        }

        // 홀드 도중 빠루가 손을 떠나면(드롭·전달·자동 교환) 완료가 확정되지 않는다.
        [Test]
        public void Complete_WithoutCrowbar_FailsAndLeavesStageUntouched()
        {
            Assert.IsFalse(_rule.TryCompleteUse(Thief(equipment: EquipmentFlags.None)));

            Assert.AreEqual(SafeStage.Dial, _progress.Stage);
        }

        // 홀드 도중 조작 권한이 넘어가도 마찬가지다 — 완료 재검증이 마지막 방어선이다.
        [Test]
        public void Complete_AfterOperatorChanged_FailsAndLeavesStageUntouched()
        {
            _operators.Grant(Other);

            Assert.IsFalse(_rule.TryCompleteUse(Thief()));

            Assert.AreEqual(SafeStage.Dial, _progress.Stage);
        }

        private void OpenTheSafe()
        {
            _progress.SubmitDialGuess("1234");
            for (int i = 0; i < 4; i++)
            {
                _progress.ApplyLockAttempt(hit: true);
            }
            _progress.AddOpenProgress(SafeSettings().OpenGaugeAmount);
            Assert.IsTrue(_progress.IsOpened);
        }
    }
}
