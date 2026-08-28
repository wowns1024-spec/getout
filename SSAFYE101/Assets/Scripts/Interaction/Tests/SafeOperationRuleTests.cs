using System;
using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // GAME_RULES 금고 해제 절의 조작 권한 조항 단위 검증.
    public class SafeOperationRuleTests
    {
        private const int ThiefA = 1;
        private const int ThiefB = 2;
        private const int Homeowner = 9;
        private const float MaxDist = 2f;

        private RestraintLedger _restraints;
        private SafeCrackingProgress _progress;
        private SafeOperationRule _rule;

        internal static SafeOperationSettings Settings() => new SafeOperationSettings(MaxDist);

        internal static ActorSnapshot Thief(
            int actorId = ThiefA,
            float distance = 1f,
            bool hasLineOfSight = true,
            IncapacitationKind incapacitation = IncapacitationKind.None,
            PlayerRole role = PlayerRole.Thief) =>
            new ActorSnapshot(actorId, role, distance, hasLineOfSight, incapacitation, 100f);

        [SetUp]
        public void SetUp()
        {
            _restraints = new RestraintLedger();
            _progress = new SafeCrackingProgress(CrowbarUseRuleTests.SafeSettings(), "1234");
            _rule = new SafeOperationRule(_progress, _restraints, Settings());
        }

        [Test]
        public void Constructor_InvalidArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new SafeOperationRule(null, _restraints, Settings()));
            Assert.Throws<ArgumentNullException>(() => new SafeOperationRule(_progress, null, Settings()));
            Assert.Throws<ArgumentException>(() => new SafeOperationRule(_progress, _restraints, default));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SafeOperationSettings(0f));
        }

        [Test]
        public void FreshSafe_HasNoOperator()
        {
            Assert.IsFalse(_rule.HasOperator);
            Assert.IsFalse(_rule.TryGetOperator(out _));
        }

        [Test]
        public void Thief_CanBeginAndBecomesOperator()
        {
            Assert.IsTrue(_rule.TryBeginOperation(Thief()).Allowed);

            Assert.IsTrue(_rule.TryGetOperator(out int operatorId));
            Assert.AreEqual(ThiefA, operatorId);
        }

        // "한 번에 한 명의 도둑만 금고를 조작할 수 있다" —
        // 두 번째 요청은 이미 예약된 상태를 만나 거부된다.
        [Test]
        public void SecondThief_IsDeniedWhileReserved()
        {
            _rule.TryBeginOperation(Thief(ThiefA));

            SafeOperationResult result = _rule.TryBeginOperation(Thief(ThiefB));

            Assert.IsFalse(result.Allowed);
            Assert.AreEqual(SafeOperationDenyReason.AlreadyReserved, result.Reason);
            Assert.IsTrue(_rule.TryGetOperator(out int operatorId));
            Assert.AreEqual(ThiefA, operatorId);
        }

        // 본인의 중복 요청은 남의 요청과 다른 사유로 답한다 (UI 문구가 갈린다).
        [Test]
        public void SameThief_RequestingTwice_GetsAlreadyOperating()
        {
            _rule.TryBeginOperation(Thief(ThiefA));

            Assert.AreEqual(
                SafeOperationDenyReason.AlreadyOperating,
                _rule.TryBeginOperation(Thief(ThiefA)).Reason);
        }

        // "예약이 취소되면 다른 도둑이 즉시 요청할 수 있다."
        [Test]
        public void AfterRelease_AnotherThiefCanBeginImmediately()
        {
            _rule.TryBeginOperation(Thief(ThiefA));

            Assert.IsTrue(_rule.ReleaseOperation(ThiefA));

            Assert.IsTrue(_rule.TryBeginOperation(Thief(ThiefB)).Allowed);
            Assert.IsTrue(_rule.TryGetOperator(out int operatorId));
            Assert.AreEqual(ThiefB, operatorId);
        }

        // 조작자가 아닌 배우의 해제 요청은 남의 조작을 끊지 못한다.
        [Test]
        public void Release_ByNonOperator_IsIgnored()
        {
            _rule.TryBeginOperation(Thief(ThiefA));

            Assert.IsFalse(_rule.ReleaseOperation(ThiefB));
            Assert.IsTrue(_rule.HasOperator);
            // 아무도 조작 중이 아닐 때의 해제도 조용히 무시된다 (멱등).
            _rule.ReleaseOperation(ThiefA);
            Assert.IsFalse(_rule.ReleaseOperation(ThiefA));
        }

        // "집주인은 금고 미니게임을 조작하거나 금고를 직접 열 수 없다."
        [Test]
        public void Homeowner_IsDenied()
        {
            SafeOperationResult result = _rule.TryBeginOperation(Thief(Homeowner, role: PlayerRole.Homeowner));

            Assert.IsFalse(result.Allowed);
            Assert.AreEqual(SafeOperationDenyReason.WrongRole, result.Reason);
        }

        // 원문 금고 절에는 시야 문장이 없다 — 그대로 두면 얇은 벽 너머 조작이 성립한다.
        [Test]
        public void BehindWall_IsDenied()
        {
            SafeOperationResult result = _rule.TryBeginOperation(Thief(hasLineOfSight: false));

            Assert.IsFalse(result.Allowed);
            Assert.AreEqual(SafeOperationDenyReason.NoLineOfSight, result.Reason);
        }

        [Test]
        public void TooFarIncapacitatedOrRestrained_AreDenied()
        {
            Assert.AreEqual(
                SafeOperationDenyReason.TooFar,
                _rule.TryBeginOperation(Thief(distance: MaxDist + 0.1f)).Reason);
            Assert.AreEqual(
                SafeOperationDenyReason.ActorIncapacitated,
                _rule.TryBeginOperation(Thief(incapacitation: IncapacitationKind.KnockedOut)).Reason);

            _restraints.Restrain(ThiefA);
            Assert.AreEqual(
                SafeOperationDenyReason.ActorRestrained,
                _rule.TryBeginOperation(Thief()).Reason);
        }

        [Test]
        public void OpenedSafe_IsDenied()
        {
            OpenTheSafe();

            Assert.AreEqual(
                SafeOperationDenyReason.AlreadyOpened,
                _rule.TryBeginOperation(Thief()).Reason);
        }

        // "조작자가 ... 유효 거리를 벗어나거나 ... 현재 단계 조작을 취소하고 진행도를 초기화한다."
        [Test]
        public void Tick_WhenOperatorWalksAway_ReleasesAndResetsProgress()
        {
            _rule.TryBeginOperation(Thief());
            _progress.SubmitDialGuess("1234");
            _progress.ApplyLockAttempt(hit: true);
            Assert.AreEqual(1, _progress.LockStreak);

            SafeOperationDenyReason deny = _rule.TickOperator(Thief(distance: MaxDist + 0.1f));

            Assert.AreEqual(SafeOperationDenyReason.TooFar, deny);
            Assert.IsFalse(_rule.HasOperator);
            // 완료한 단계는 유지되고 진행 중이던 단계의 진행도만 초기화된다.
            Assert.AreEqual(SafeStage.Lock, _progress.Stage);
            Assert.AreEqual(0, _progress.LockStreak);
        }

        [Test]
        public void Tick_WhenOperatorIsIncapacitatedOrRestrained_Releases()
        {
            _rule.TryBeginOperation(Thief());
            Assert.AreEqual(
                SafeOperationDenyReason.ActorIncapacitated,
                _rule.TickOperator(Thief(incapacitation: IncapacitationKind.Asleep)));
            Assert.IsFalse(_rule.HasOperator);

            _rule.TryBeginOperation(Thief());
            _restraints.Restrain(ThiefA);
            Assert.AreEqual(SafeOperationDenyReason.ActorRestrained, _rule.TickOperator(Thief()));
            Assert.IsFalse(_rule.HasOperator);
        }

        [Test]
        public void Tick_WhileConditionsHold_KeepsOperating()
        {
            _rule.TryBeginOperation(Thief());

            Assert.AreEqual(SafeOperationDenyReason.None, _rule.TickOperator(Thief()));
            Assert.IsTrue(_rule.HasOperator);
        }

        // 시야는 시작 조건이다 — 조작 중 잠깐 가려졌다고 끊기지 않는다.
        [Test]
        public void Tick_WithoutLineOfSight_KeepsOperating()
        {
            _rule.TryBeginOperation(Thief());

            Assert.AreEqual(SafeOperationDenyReason.None, _rule.TickOperator(Thief(hasLineOfSight: false)));
            Assert.IsTrue(_rule.HasOperator);
        }

        // 엉뚱한 배우로 매 틱을 돌려도 남의 조작을 끊지 않는다.
        [Test]
        public void Tick_ByNonOperator_DoesNothing()
        {
            _rule.TryBeginOperation(Thief(ThiefA));

            Assert.AreEqual(
                SafeOperationDenyReason.None,
                _rule.TickOperator(Thief(ThiefB, distance: MaxDist + 5f)));
            Assert.IsTrue(_rule.HasOperator);
        }

        // 금고가 열리면 조작할 것이 없으므로 권한이 풀린다. 다만 이때는 초기화할
        // 진행 중 단계가 없다 — 초기화하면 열린 금고의 진행도가 0%로 보인다.
        [Test]
        public void Tick_AfterSafeOpened_ReleasesWithoutResettingGauge()
        {
            _rule.TryBeginOperation(Thief());
            OpenTheSafe();

            Assert.AreEqual(SafeOperationDenyReason.AlreadyOpened, _rule.TickOperator(Thief()));

            Assert.IsFalse(_rule.HasOperator);
            Assert.IsTrue(_progress.IsOpened);
            Assert.AreEqual(1f, _progress.OpenProgress01);
        }

        private void OpenTheSafe()
        {
            _progress.SubmitDialGuess("1234");
            for (int i = 0; i < 4; i++)
            {
                _progress.ApplyLockAttempt(hit: true);
            }
            _progress.AddOpenProgress(CrowbarUseRuleTests.SafeSettings().OpenGaugeAmount);
            Assert.IsTrue(_progress.IsOpened);
        }
    }
}
