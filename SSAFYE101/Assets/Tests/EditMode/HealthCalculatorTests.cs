using GetOut.Core;
using NUnit.Framework;
using UnityEngine;

// HealthCalculator 시나리오 16종 (2026-09-02 설계 세션에서 도출)
// 원칙: 누적이 필요한 상태는 직접 조립해 넣는다 (누적 자체는 별도 테스트가 증명)
public class HealthCalculatorTests
{
    private HealthSettings settings;

    private HealthState NormalState(float health = 70f) => new HealthState
    {
        health = health,
        kind = IncapacitationKind.None,
        speedMultiplier = 1f    // 스폰 초기화 규칙(ⓐ)과 동일한 조립
    };

    [SetUp]
    public void SetUp()
    {
        settings = ScriptableObject.CreateInstance<HealthSettings>();
    }

    // ───────── Tick — 축 1 (행동불능) ─────────

    [Test] // 버그 "조건 뒤집기(== None일 때 타이머 돎)"의 전담 테스트
    public void None상태에서_Tick을_돌려도_아무것도_변하지_않는다()
    {
        HealthState next = HealthCalculator.Tick(NormalState(), settings, 0.02f);

        Assert.AreEqual(70f, next.health, 0.001f);
        Assert.AreEqual(IncapacitationKind.None, next.kind);
        Assert.AreEqual(0f, next.timeSinceCc, 0.001f);
        Assert.AreEqual(1f, next.speedMultiplier, 0.001f);
    }

    [Test]
    public void 기절_지속시간_전에는_풀리지_않는다()
    {
        HealthState state = NormalState();
        state.kind = IncapacitationKind.Asleep;
        state.ccDuration = 3f;
        state.timeSinceCc = 0f;

        HealthState next = HealthCalculator.Tick(state, settings, 2f); // 2초 경과

        Assert.AreEqual(IncapacitationKind.Asleep, next.kind);
        Assert.AreEqual(2f, next.timeSinceCc, 0.001f);   // 누적도 겸사 검증
    }

    [Test] // >= 경계 — 정확히 duration 시점에 풀린다
    public void 경과가_정확히_duration이면_풀린다()
    {
        HealthState state = NormalState();
        state.kind = IncapacitationKind.Asleep;
        state.ccDuration = 3f;
        state.timeSinceCc = 2f;

        HealthState next = HealthCalculator.Tick(state, settings, 1f); // 정확히 3.0

        Assert.AreEqual(IncapacitationKind.None, next.kind);
        Assert.AreEqual(0f, next.ccDuration, 0.001f);
        Assert.AreEqual(0f, next.timeSinceCc, 0.001f);
    }

    [Test] // 버그 "무한 비교 누락"의 전담 테스트
    public void 무한_duration은_아무리_Tick해도_풀리지_않는다()
    {
        HealthState state = NormalState();
        state.kind = IncapacitationKind.Asleep;
        state.ccDuration = HealthRules.InfiniteDuration;

        HealthState next = HealthCalculator.Tick(state, settings, 999f); // 순수 함수라 큰 dt 한 방이면 충분

        Assert.AreEqual(IncapacitationKind.Asleep, next.kind);
    }

    [Test] // 부활 경로 — KnockedOut 만료 시 반피
    public void 기절_만료시_체력이_부활_비율만큼_회복된다()
    {
        HealthState state = NormalState(health: 0f);
        state.kind = IncapacitationKind.KnockedOut;
        state.ccDuration = settings.KnockoutDuration;
        state.timeSinceCc = settings.KnockoutDuration;   // 만료 시점 직접 조립

        HealthState next = HealthCalculator.Tick(state, settings, 0.02f);

        Assert.AreEqual(IncapacitationKind.None, next.kind);
        Assert.AreEqual(settings.MaxHealth * settings.ReviveHealthRatio,
                        next.health, 0.001f);
    }

    [Test] // 부활은 KnockedOut 전용 — wasKnockedOut 분기의 반대쪽
    public void 수면_만료시_체력은_변하지_않는다()
    {
        HealthState state = NormalState(health: 40f);
        state.kind = IncapacitationKind.Asleep;
        state.ccDuration = 3f;
        state.timeSinceCc = 3f;

        HealthState next = HealthCalculator.Tick(state, settings, 0.02f);

        Assert.AreEqual(IncapacitationKind.None, next.kind);
        Assert.AreEqual(40f, next.health, 0.001f);
    }

    // ───────── Tick — 축 2 (배율) + 축 독립성 ─────────

    [Test] // 버그 "자기비교(즉시 만료)"의 전담 테스트
    public void 둔화_지속시간_전에는_배율이_유지된다()
    {
        HealthState state = NormalState();
        state.speedMultiplier = 0.5f;
        state.modifierDuration = 10f;
        state.timeSinceModifier = 0f;

        HealthState next = HealthCalculator.Tick(state, settings, 0.02f);

        Assert.AreEqual(0.5f, next.speedMultiplier, 0.001f); // 자기비교 버그였다면 여기서 1f
    }

    [Test] // ⓒ 경로 — 만료 시 정확히 1f 복귀
    public void 둔화_만료시_배율이_1로_복귀한다()
    {
        HealthState state = NormalState();
        state.speedMultiplier = 0.5f;
        state.modifierDuration = 5f;
        state.timeSinceModifier = 5f;

        HealthState next = HealthCalculator.Tick(state, settings, 0.02f);

        Assert.AreEqual(1f, next.speedMultiplier, 0.001f);
        Assert.AreEqual(0f, next.timeSinceModifier, 0.001f);
    }

    [Test] // 버그 "타이머 오집기(기절이 축 2 리셋)"의 전담 테스트 — 축 독립성
    public void 기절이_걸려도_진행중인_둔화_타이머는_영향받지_않는다()
    {
        HealthState state = NormalState(health: 10f);
        state.speedMultiplier = 0.5f;
        state.modifierDuration = 10f;
        state.timeSinceModifier = 4f;    // 둔화 진행 중

        var lethal = new DamageRequest(10f, Vector3.zero, DamageSourceKind.Trap, 0f);
        HealthState next = HealthCalculator.ApplyDamage(state, in lethal, settings);

        Assert.AreEqual(IncapacitationKind.KnockedOut, next.kind); // 기절은 걸리고
        Assert.AreEqual(4f, next.timeSinceModifier, 0.001f);       // 축 2는 그대로
        Assert.AreEqual(0.5f, next.speedMultiplier, 0.001f);
    }

    // ───────── ApplyDamage ─────────

    [Test]
    public void 데미지로_체력이_줄고_0_밑으로_내려가지_않는다()
    {
        var request = new DamageRequest(9999f, Vector3.zero, DamageSourceKind.OwnerAttack, 0f);

        HealthState next = HealthCalculator.ApplyDamage(NormalState(), in request, settings);

        Assert.AreEqual(0f, next.health, 0.001f);
        Assert.GreaterOrEqual(next.health, 0f);
    }

    [Test] // 손잡이 2: 기절 분기의 거짓 쪽
    public void 체력이_남으면_kind는_None_그대로다()
    {
        var request = new DamageRequest(30f, Vector3.zero, DamageSourceKind.Trap, 0f);

        HealthState next = HealthCalculator.ApplyDamage(NormalState(), in request, settings);

        Assert.AreEqual(40f, next.health, 0.001f);
        Assert.AreEqual(IncapacitationKind.None, next.kind);
    }

    [Test] // <= 0 경계 + duration/타이머 세팅까지 (버그 "타이머 오집기"의 축 1 쪽 검증)
    public void 체력이_정확히_0이면_기절하고_기절시간이_세팅된다()
    {
        var request = new DamageRequest(70f, Vector3.zero, DamageSourceKind.Trap, 0f);

        HealthState next = HealthCalculator.ApplyDamage(NormalState(), in request, settings);

        Assert.AreEqual(IncapacitationKind.KnockedOut, next.kind);
        Assert.AreEqual(settings.KnockoutDuration, next.ccDuration, 0.001f);
        Assert.AreEqual(0f, next.timeSinceCc, 0.001f);
    }

    // ───────── 남은 시간은 종류를 가리지 않고 적힌다 (개인 상태 알약 타이머의 전제) ─────────
    //
    // 전에는 행동 불가·수면 알약에 숫자가 뜨지 않았는데, 원인은 시간을 안 재서가 아니라
    // 내주는 입구(TryGetKnockoutRemaining)가 기절만 통과시켜서였다. 그 입구는 케이블타이
    // 규칙의 판정식이라 넓힐 수 없어 표시용 질의를 따로 냈다(2026-09-21).
    // 이 테스트는 <b>시간이 실제로 적혀 있다</b>는 그 전제를 못 박는다.

    [Test]
    public void 행동_불가에도_지속시간이_적힌다()
    {
        HealthState next = HealthCalculator.ApplyIncapacitation(
            NormalState(), IncapacitationKind.Disabled, 0.3f);

        Assert.AreEqual(IncapacitationKind.Disabled, next.kind);
        Assert.AreEqual(0.3f, next.ccDuration, 1e-4f, "레고 0.3초 — 재지 않으면 화면이 셀 수 없다");
        Assert.AreEqual(0f, next.timeSinceCc, 1e-4f);
    }

    [Test]
    public void 수면에도_지속시간이_적힌다()
    {
        HealthState next = HealthCalculator.ApplyIncapacitation(
            NormalState(), IncapacitationKind.Asleep, 5f);

        Assert.AreEqual(5f, next.ccDuration, 1e-4f);
    }

    [Test]
    public void 행동_불가_시간은_Tick으로_흐른다()
    {
        HealthState state = HealthCalculator.ApplyIncapacitation(
            NormalState(), IncapacitationKind.Disabled, 3f);

        state = HealthCalculator.Tick(state, settings, 1f);

        Assert.AreEqual(IncapacitationKind.Disabled, state.kind, "아직 안 풀렸다");
        // 화면이 그리는 값은 ccDuration - timeSinceCc 다. 2.0초가 남아야 한다.
        Assert.AreEqual(2f, state.ccDuration - state.timeSinceCc, 1e-3f);
    }

    // ───────── ApplyIncapacitation — 우선순위 가드 3방향 ─────────

    [Test]
    public void 상위_상태이상이_하위를_덮는다()
    {
        HealthState state = NormalState();
        state.kind = IncapacitationKind.Asleep;
        state.ccDuration = 5f;
        state.timeSinceCc = 2f;

        HealthState next = HealthCalculator.ApplyIncapacitation(
            state, IncapacitationKind.KnockedOut, 15f);

        Assert.AreEqual(IncapacitationKind.KnockedOut, next.kind);
        Assert.AreEqual(15f, next.ccDuration, 0.001f);
        Assert.AreEqual(0f, next.timeSinceCc, 0.001f);
    }

    [Test]
    public void 하위_상태이상은_상위를_덮지_못한다()
    {
        HealthState state = NormalState();
        state.kind = IncapacitationKind.KnockedOut;
        state.ccDuration = 15f;
        state.timeSinceCc = 7f;

        HealthState next = HealthCalculator.ApplyIncapacitation(
            state, IncapacitationKind.Asleep, 5f);

        Assert.AreEqual(IncapacitationKind.KnockedOut, next.kind); // 그대로
        Assert.AreEqual(7f, next.timeSinceCc, 0.001f);             // 타이머도 그대로
    }

    [Test]
    public void 동급_상태이상은_타이머를_리셋한다()
    {
        HealthState state = NormalState();
        state.kind = IncapacitationKind.Asleep;
        state.ccDuration = 5f;
        state.timeSinceCc = 4f;   // 거의 다 깬 상태에서

        HealthState next = HealthCalculator.ApplyIncapacitation(
            state, IncapacitationKind.Asleep, 5f);   // 또 맞음

        Assert.AreEqual(0f, next.timeSinceCc, 0.001f); // 처음부터 다시
    }

    // ───────── ApplyMoveSpeedModifier ─────────

    [Test] // J3 합의: 최신 우선 — 배율·타이머 둘 다 덮인다
    public void 둔화_중_새_둔화가_오면_최신_것으로_덮인다()
    {
        HealthState state = NormalState();
        state.speedMultiplier = 0.7f;
        state.modifierDuration = 10f;
        state.timeSinceModifier = 8f;

        HealthState next = HealthCalculator.ApplyMoveSpeedModifier(state, 0.3f, 2f);

        Assert.AreEqual(0.3f, next.speedMultiplier, 0.001f);
        Assert.AreEqual(2f, next.modifierDuration, 0.001f);
        Assert.AreEqual(0f, next.timeSinceModifier, 0.001f);
    }
    //-------------------
    [Test] // GAME_RULES: 마취총 수면은 테이저건 행동 불가보다 우선 (-212)
    public void 테이저_중_마취총에_맞으면_수면으로_전환된다()
    {

        HealthState state = NormalState();
        state.kind = IncapacitationKind.Disabled;
        state.ccDuration = 3f;
        state.timeSinceCc = 1f;


        HealthState next = HealthCalculator.ApplyIncapacitation(state, IncapacitationKind.Asleep, 5f);


        Assert.AreEqual(IncapacitationKind.Asleep, next.kind);
        Assert.AreEqual(5f, next.ccDuration, 0.001f);
        Assert.AreEqual(0f, next.timeSinceCc, 0.001f);
    }

    [Test]// GAME_RULES: 수면 중 테이저건은 추가·예약하지 않는다 (-212)
    public void 수면_중_테이저에_맞아도_무시된다()
    {

        HealthState state = NormalState();
        state.kind = IncapacitationKind.Asleep;
        state.ccDuration = 5f;
        state.timeSinceCc = 1f;


        HealthState next = HealthCalculator.ApplyIncapacitation(state, IncapacitationKind.Disabled, 3f);


        Assert.AreEqual(IncapacitationKind.Asleep, next.kind);
        Assert.AreEqual(5f, next.ccDuration, 0.001f);
        Assert.AreEqual(1f, next.timeSinceCc, 0.001f);
    }

    // TODO: 기절_중에는_추가_피해를_받지_않는다
    //   kind=KnockedOut, health를 0이 아닌 값(예: 70)으로 조립 ← health 기준 가드였다면 여기서 실패
    //   피해 30 적용 → health 70 그대로, ccDuration·timeSinceCc도 불변
    [Test]
    public void 기절_중에는_추가_피해를_받지_않는다()
    {
        HealthState state = NormalState();
        state.kind = IncapacitationKind.KnockedOut;
        state.ccDuration = 15f;
        state.timeSinceCc = 3f;

        DamageRequest req = new DamageRequest(30f, Vector3.zero, DamageSourceKind.OwnerAttack, 0f);

        HealthState next = HealthCalculator.ApplyDamage(state, in req, settings);

        Assert.AreEqual(state.health, next.health, 0.001f);
        Assert.AreEqual(state.ccDuration, next.ccDuration, 0.001f);
        Assert.AreEqual(state.timeSinceCc, next.timeSinceCc, 0.001f);
    }
    // TODO: 수면_중_피해로_체력이_0이_되면_기절로_전환된다
    //   kind=Asleep, ccDuration=5f, timeSinceCc=2f, health=30
    //   피해 30 → kind=KnockedOut, ccDuration=KnockoutDuration, timeSinceCc=0
    //   (수면이 "즉시 종료"됐다는 증거 = ccDuration이 5에서 기절값으로 교체)
    [Test]
    public void 수면_중_피해로_체력이_0이_되면_기절로_전환된다()
    {
        HealthState state = NormalState();
        state.health = 30f;
        state.kind = IncapacitationKind.Asleep;
        state.ccDuration = 5f;
        state.timeSinceCc = 2f;

        DamageRequest req = new DamageRequest(30f, Vector3.zero, DamageSourceKind.OwnerAttack, 0f);

        HealthState next = HealthCalculator.ApplyDamage(state, in req, settings);

        Assert.AreEqual(IncapacitationKind.KnockedOut, next.kind);
        Assert.AreEqual(settings.KnockoutDuration, next.ccDuration, 0.001f);
        Assert.AreEqual(0f, next.timeSinceCc, 0.001f);

    }
    // TODO: 수면_중_피해는_정상_적용된다
    //   kind=Asleep, health=70, 피해 30 → health 40, kind는 Asleep 유지
    [Test]
    public void 수면_중_피해는_정상_적용된다()
    {
        HealthState state = NormalState();
        state.kind = IncapacitationKind.Asleep;
        state.ccDuration = 5f;
        state.timeSinceCc = 2f;

        DamageRequest req = new DamageRequest(30f, Vector3.zero, DamageSourceKind.OwnerAttack, 0f);

        HealthState next = HealthCalculator.ApplyDamage(state, in req, settings);

        Assert.AreEqual(state.health-req.Amount,next.health,0.001f);
    }


    [Test]// GAME_RULES: 기절·수면은 넉백 면역, 테이저는 규정 없어 허용 (-199)
    public void 넉백_면역은_기절과_수면에만_적용된다()
    {
        Assert.IsFalse(HealthRules.IsKnockbackImmune(IncapacitationKind.None));
        Assert.IsFalse(HealthRules.IsKnockbackImmune(IncapacitationKind.Disabled));
        Assert.IsTrue(HealthRules.IsKnockbackImmune(IncapacitationKind.Asleep));
        Assert.IsTrue(HealthRules.IsKnockbackImmune(IncapacitationKind.KnockedOut));
    }

    // ───────── 역할별 최대 체력 (2026-09-21) ─────────
    //
    // 집주인은 인원수에 따라 140~200 이고 도둑은 설정값 100 이다. 설정 자산 하나로는 그 둘을
    // 못 적어서 최대치를 인자로 받는다. 이게 없던 동안 집주인의 늘어난 체력이 첫 피격에
    // 설정값으로 잘렸다.

    [Test]
    public void 최대치를_넘기면_그_값으로_자른다()
    {
        HealthState state = NormalState(health: 200f);
        var request = new DamageRequest(20f, Vector3.zero, DamageSourceKind.Trap, 0f);

        HealthState capped = HealthCalculator.ApplyDamage(state, in request, settings);
        Assert.AreEqual(100f, capped.health, 0.001f, "인자가 없으면 예전처럼 설정값(100)으로 잘린다");

        HealthState owner = HealthCalculator.ApplyDamage(state, in request, settings, 200f);
        Assert.AreEqual(180f, owner.health, 0.001f, "집주인 최대치를 넘기면 깎인 만큼만 준다");
    }

    [Test]
    public void 기절_만료_부활은_넘긴_최대치의_반이다()
    {
        HealthState state = NormalState(health: 0f);
        state.kind = IncapacitationKind.KnockedOut;
        state.ccDuration = 15f;
        state.timeSinceCc = 14f;

        HealthState revived = HealthCalculator.Tick(state, settings, 2f, 200f);

        Assert.AreEqual(IncapacitationKind.None, revived.kind);
        Assert.AreEqual(100f, revived.health, 0.001f, "200 의 반 — 설정값 100 의 반(50)이 아니다");
    }
}