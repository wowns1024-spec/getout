using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    // 조작 권한을 빠루·진행도와 함께 굴리는 조합 시나리오.
    // 여기서 확인하려는 것은 권한이 실제 공급자로 물렸을 때의 동작이다 —
    // 빠루 규칙은 지금까지 스텁으로만 검증됐다.
    public class SafeOperationScenarioTests
    {
        private const int ThiefA = 1;
        private const int ThiefB = 2;

        private RestraintLedger _restraints;
        private SafeCrackingProgress _progress;
        private SafeOperationRule _operation;
        private CrowbarUseRule _crowbar;

        [SetUp]
        public void SetUp()
        {
            _restraints = new RestraintLedger();
            _progress = new SafeCrackingProgress(CrowbarUseRuleTests.SafeSettings(), "1234");
            _operation = new SafeOperationRule(_progress, _restraints, SafeOperationRuleTests.Settings());
            // 조작 권한 규칙이 그대로 빠루의 권한 공급자가 된다.
            _crowbar = new CrowbarUseRule(_progress, _operation, _restraints, CrowbarUseRuleTests.Settings());
        }

        private static ActorSnapshot WithCrowbar(int actorId) =>
            new ActorSnapshot(actorId, PlayerRole.Thief, 1f, true, IncapacitationKind.None, 100f, EquipmentFlags.Crowbar);

        // "현재 금고 조작 권한을 가진 도둑만 빠루와 락픽을 사용할 수 있다."
        [Test]
        public void OnlyTheOperator_CanUseTheCrowbar()
        {
            Assert.That(_operation.TryBeginOperation(WithCrowbar(ThiefA)).Allowed, Is.True);

            // 권한 없는 도둑은 빠루를 들고 있어도 거부된다.
            Assert.That(_crowbar.CanBegin(WithCrowbar(ThiefB)).Reason, Is.EqualTo(HoldDenyReason.NotSafeOperator));
            Assert.That(_crowbar.TryCompleteUse(WithCrowbar(ThiefB)), Is.False);

            Assert.That(_crowbar.TryCompleteUse(WithCrowbar(ThiefA)), Is.True);
            Assert.That(_progress.Stage, Is.EqualTo(SafeStage.Lock));
        }

        // 조작자가 바뀌면 빠루 사용권도 따라 넘어간다.
        [Test]
        public void OperatorHandover_MovesCrowbarEligibility()
        {
            _operation.TryBeginOperation(WithCrowbar(ThiefA));
            _operation.ReleaseOperation(ThiefA);
            _operation.TryBeginOperation(WithCrowbar(ThiefB));

            Assert.That(_crowbar.CanBegin(WithCrowbar(ThiefA)).Reason, Is.EqualTo(HoldDenyReason.NotSafeOperator));
            Assert.That(_crowbar.TryCompleteUse(WithCrowbar(ThiefB)), Is.True);
        }

        // 조작 중 묶이면 권한이 풀리고, 빠루도 함께 막힌다 — 두 겹이 같은 방향으로 걸린다.
        [Test]
        public void RestrainedOperator_LosesAuthorityAndCrowbar()
        {
            _operation.TryBeginOperation(WithCrowbar(ThiefA));
            _restraints.Restrain(ThiefA);

            Assert.That(
                _operation.TickOperator(WithCrowbar(ThiefA), out SafeOperationDenyReason reason),
                Is.EqualTo(SafeOperationTickResult.Cancelled));
            Assert.That(reason, Is.EqualTo(SafeOperationDenyReason.ActorRestrained));
            Assert.That(_crowbar.TryCompleteUse(WithCrowbar(ThiefA)), Is.False);
            Assert.That(_progress.Stage, Is.EqualTo(SafeStage.Dial));
        }

        // "미니게임에 실패하거나 조작을 중단하거나 조작자가 바뀌어도 이미 완료한 단계는
        //  유지하지만 진행 중이던 현재 단계의 진행도는 초기화한다."
        [Test]
        public void Handover_KeepsFinishedStages_AndResetsCurrentOne()
        {
            _operation.TryBeginOperation(WithCrowbar(ThiefA));
            _progress.SubmitDialGuess("1234");          // 1단계 완료 (팀 공유)
            _progress.ApplyLockAttempt(hit: true);      // 2단계 진행 중
            _progress.ApplyLockAttempt(hit: true);
            Assert.That(_progress.LockStreak, Is.EqualTo(2));

            _operation.ReleaseOperation(ThiefA);
            Assert.That(_operation.TryBeginOperation(WithCrowbar(ThiefB)).Allowed, Is.True);

            Assert.That(_progress.Stage, Is.EqualTo(SafeStage.Lock)); // 완료한 1단계는 유지
            Assert.That(_progress.LockStreak, Is.EqualTo(0));         // 진행 중이던 2단계는 초기화
        }

        // 빠루로 마지막 단계를 생략해 금고가 열리면 조작 자체가 끝난다.
        [Test]
        public void SafeOpenedByCrowbar_EndsOperation()
        {
            _operation.TryBeginOperation(WithCrowbar(ThiefA));
            _crowbar.TryCompleteUse(WithCrowbar(ThiefA)); // 다이얼 생략
            _crowbar.TryCompleteUse(WithCrowbar(ThiefA)); // 자물쇠 생략
            _crowbar.TryCompleteUse(WithCrowbar(ThiefA)); // 개방 생략
            Assert.That(_progress.IsOpened, Is.True);

            Assert.That(
                _operation.TickOperator(WithCrowbar(ThiefA), out _),
                Is.EqualTo(SafeOperationTickResult.Completed));
            Assert.That(_operation.HasOperator, Is.False);
            // 열린 금고는 다시 조작할 수 없다.
            Assert.That(
                _operation.TryBeginOperation(WithCrowbar(ThiefB)).Reason,
                Is.EqualTo(SafeOperationDenyReason.AlreadyOpened));
        }
    }
}
