namespace GetOut.Core
{
    // TODO: HealthTypes.cs에서 IncapacitationKind enum 이동 (순서 = 심각도, 변경 금지 주석 유지)
    //선언 순서 = 심각도 = 우선순위 (2026-09-02 J3 합의: 수면<테이저<기절). 비교 연산에 사용 — 순서 변경 금지
    public enum IncapacitationKind { None, Asleep, Disabled, KnockedOut }
    // TODO: DamageSourceKind enum 이동 (맨 뒤 append 규칙 주석 유지)
    //추가는 맨 뒤 append, 기존 순서 보존
    public enum DamageSourceKind { Trap, OwnerAttack, Fall }

    // TODO: HealthRules(InfiniteDuration) 이동 — 셋 다 Fusion·UnityEngine 무의존인지 확인
    public static class HealthRules
    {
        public const float InfiniteDuration = -1f;
    }
}