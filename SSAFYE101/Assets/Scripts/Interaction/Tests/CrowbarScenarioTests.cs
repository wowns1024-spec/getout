using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    // 빠루를 금고 진행도·돈보따리와 함께 굴리는 조합 시나리오.
    // 확인하려는 것은 "생략이 팀 진행도에 어떻게 얹히는가"다.
    public class CrowbarScenarioTests
    {
        private const int ThiefA = 1;
        private const int ThiefB = 2;
        private const int ThiefC = 3;

        private SafeOperatorSourceStub _operators;
        private SafeCrackingProgress _progress;
        private RestraintLedger _restraints;
        private CrowbarUseRule _rule;

        [SetUp]
        public void SetUp()
        {
            _operators = new SafeOperatorSourceStub();
            _progress = new SafeCrackingProgress(CrowbarUseRuleTests.SafeSettings(), "1234");
            _restraints = new RestraintLedger();
            _rule = new CrowbarUseRule(_progress, _operators, _restraints, CrowbarUseRuleTests.Settings());
        }

        private static ActorSnapshot Thief(int actorId) =>
            new ActorSnapshot(actorId, PlayerRole.Thief, 1f, true, IncapacitationKind.None, 100f, EquipmentFlags.Crowbar);

        // 빠루 한 명이 조작 권한을 받아 한 단계를 생략한다.
        private void SkipOneStageAs(int actorId)
        {
            _operators.Grant(actorId);
            Assert.That(_rule.TryCompleteUse(Thief(actorId)), Is.True);
        }

        // 빠루 세 개가 모이면 미니게임 없이 금고가 열린다 (스폰 1~3개라 성립 가능한 판이다).
        // "한 도둑은 빠루와 락픽 중 하나만 소지할 수 있다"라 세 개는 세 명이 나눠 든다.
        [Test]
        public void ThreeCrowbars_OpenTheSafeWithoutMinigame()
        {
            SkipOneStageAs(ThiefA);
            Assert.That(_progress.Stage, Is.EqualTo(SafeStage.Lock));

            SkipOneStageAs(ThiefB);
            Assert.That(_progress.Stage, Is.EqualTo(SafeStage.Open));

            SkipOneStageAs(ThiefC);
            Assert.That(_progress.IsOpened, Is.True);

            // 열린 뒤에는 네 번째 빠루가 있어도 쓸 곳이 없다.
            _operators.Grant(ThiefA);
            Assert.That(_rule.TryCompleteUse(Thief(ThiefA)), Is.False);
        }

        // "완료된 금고 단계는 도둑 개인이 아니라 도둑팀 전체의 진행도로 공유하며 다른
        //  도둑이 이어서 진행할 수 있다" — 생략도 같은 진행도에 얹힌다.
        [Test]
        public void SkippedStage_IsSharedWithTheTeam()
        {
            SkipOneStageAs(ThiefA);

            // 빠루가 없는 다른 도둑이 생략된 다음 단계부터 이어받는다.
            _operators.Grant(ThiefB);
            Assert.That(_progress.Stage, Is.EqualTo(SafeStage.Lock));
            for (int i = 0; i < 4; i++)
            {
                _progress.ApplyLockAttempt(hit: true);
            }
            Assert.That(_progress.Stage, Is.EqualTo(SafeStage.Open));
        }

        // 조작이 취소돼도 이미 생략한 단계는 유지된다 — "이미 완료한 단계는 유지하지만
        // 진행 중이던 현재 단계의 진행도는 초기화한다".
        [Test]
        public void SkippedStage_SurvivesOperationCancel()
        {
            SkipOneStageAs(ThiefA);
            _progress.ApplyLockAttempt(hit: true);

            _progress.ResetTransientState(); // 조작자 교대·취소

            Assert.That(_progress.Stage, Is.EqualTo(SafeStage.Lock));
            Assert.That(_progress.LockStreak, Is.EqualTo(0));
        }

        // 금고가 열려야 돈보따리가 나온다 — "금고가 열리기 전에는 돈보따리를 획득할 수 없다".
        [Test]
        public void SafeOpenedByCrowbars_ReleasesTheMoneyBag()
        {
            var bag = new MoneyBagLedger(_restraints, MoneyBagLedgerTests.Settings());
            Assert.That(bag.TryPickUp(Thief(ThiefA)).Allowed, Is.False);

            SkipOneStageAs(ThiefA);
            SkipOneStageAs(ThiefB);
            SkipOneStageAs(ThiefC);

            Assert.That(bag.ReleaseFromSafe(), Is.True);
            Assert.That(bag.TryPickUp(Thief(ThiefA)).Allowed, Is.True);
        }
    }
}
