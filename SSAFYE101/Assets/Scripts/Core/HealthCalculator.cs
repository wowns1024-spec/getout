// HealthCalculator.cs
using UnityEngine;

namespace GetOut.Core
{
    public static class HealthCalculator
    {
        // <b>최대 체력은 배우마다 다를 수 있다.</b> 집주인은 인원수에 따라 140~200 이고 도둑은
        // 설정값(100)이다 — 설정 자산 하나로는 그 둘을 못 적는다. 0 이면 설정값을 쓴다.
        //
        // 이 매개변수가 없던 동안 <b>집주인의 늘어난 체력이 첫 피격에 사라졌다</b>: 아래 Clamp 의
        // 상한이 설정값 100 이라 200 에서 20 을 맞으면 180 이 아니라 100 이 됐다. 부활 반피도
        // 같은 이유로 언제나 50 이었다(실측 검토 2026-09-21).
        private static float MaxOf(HealthSettings settings, float maxHealthOverride)
            => maxHealthOverride > 0f ? maxHealthOverride : settings.MaxHealth;

        public static HealthState Tick(HealthState state, HealthSettings settings, float deltaTime,
                                       float maxHealthOverride = 0f)
        {

            if (state.kind != IncapacitationKind.None)
            {
                state.timeSinceCc += deltaTime;
                if(state.ccDuration!=HealthRules.InfiniteDuration && state.timeSinceCc >= state.ccDuration)
                {
                    // 지우기 전에 잡아둔다 — 아래에서 kind를 None으로 바꾸면
                    // "뭐였는지"를 물을 수 없게 되므로 순서가 중요
                    bool wasKnockedOut = state.kind == IncapacitationKind.KnockedOut;
                    
                    state.kind = IncapacitationKind.None;
                    state.ccDuration = 0;
                    state.timeSinceCc = 0;

                    if (wasKnockedOut)   // 기절 만료 = 반피 부활
                        state.health = MaxOf(settings, maxHealthOverride) * settings.ReviveHealthRatio;
                }
            }

            if(state.speedMultiplier != 1f)
            {
                state.timeSinceModifier += deltaTime;
                if(state.modifierDuration!= HealthRules.InfiniteDuration && state.timeSinceModifier >= state.modifierDuration)
                {
                    state.speedMultiplier = 1f;
                    state.modifierDuration = 0;
                    state.timeSinceModifier = 0;
                }
            }
            return state;
        }

        public static HealthState ApplyDamage(HealthState state, in DamageRequest request,
                                              HealthSettings settings, float maxHealthOverride = 0f)
        {

            // 기절 중에는 추가 피해를 받지 않는다 (GAME_RULES). 판정은 kind 기준 —
            // health로 판정하면 ApplyIncapacitation으로 직접 걸린 기절(체력 남은 상태)을 놓친다.
            if (state.kind != IncapacitationKind.KnockedOut)
                if (state.kind != IncapacitationKind.KnockedOut) { 
                state.health = Mathf.Clamp(state.health - request.Amount, 0, MaxOf(settings, maxHealthOverride));

                if (state.health <= 0f)
                {
                    state.kind = IncapacitationKind.KnockedOut;
                   state.ccDuration = settings.KnockoutDuration;
                    state.timeSinceCc = 0f;
                }
            }

            return state;
        }

        public static HealthState ApplyIncapacitation(HealthState state,
                                                      IncapacitationKind kind, float seconds)
        {
        
            if(kind >= state.kind)
            {
                state.kind = kind;
                state.ccDuration = seconds;
                state.timeSinceCc = 0;
            }
            return state;
        }

        public static HealthState ApplyMoveSpeedModifier(HealthState state,
                                                         float multiplier, float seconds)
        {
           
            state.speedMultiplier = multiplier;
            state.modifierDuration = seconds;
            state.timeSinceModifier = 0;
            return state;
        }
    }
}