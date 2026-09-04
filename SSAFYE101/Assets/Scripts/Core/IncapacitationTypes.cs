namespace GetOut.Core
{
    // 선언 순서 = 심각도 = 우선순위. GAME_RULES 기준: 기절 > 수면 > 테이저 > 정상
    // (속박은 이 축이 아님 — J3 RestraintLedger)
    // 순서 변경 금지 — 비교 연산(덮어쓰기 규칙)이 이 순서에 의존한다. 변경 시 -212 참조
    public enum IncapacitationKind { None, Disabled, Asleep,  KnockedOut }
    // DamageSourceKind enum 이동 (맨 뒤 append 규칙 주석 유지)
    //추가는 맨 뒤 append, 기존 순서 보존
    public enum DamageSourceKind { Trap, OwnerAttack, Fall }

    // THealthRules(InfiniteDuration) 이동 — 셋 다 Fusion·UnityEngine 무의존인지 확인
    public static class HealthRules
    {
        public const float InfiniteDuration = -1f;

        // GAME_RULES: 기절·수면 중에는 넉백을 받지 않는다. 테이저는 규정 없어 허용(-199).
        public static bool IsKnockbackImmune(IncapacitationKind kind)
            => kind == IncapacitationKind.KnockedOut || kind == IncapacitationKind.Asleep;
    }


}