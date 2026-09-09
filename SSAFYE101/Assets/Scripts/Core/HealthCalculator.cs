// HealthCalculator.cs
using UnityEngine;

namespace GetOut.Core
{
    public static class HealthCalculator
    {
        public static HealthState Tick(HealthState state, HealthSettings settings, float deltaTime)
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
                        state.health = settings.MaxHealth * settings.ReviveHealthRatio;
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
                                              HealthSettings settings)
        {

            // 기절 중에는 추가 피해를 받지 않는다 (GAME_RULES). 판정은 kind 기준 —
            // health로 판정하면 ApplyIncapacitation으로 직접 걸린 기절(체력 남은 상태)을 놓친다.
            if (state.kind != IncapacitationKind.KnockedOut)
                if (state.kind != IncapacitationKind.KnockedOut) { 
                state.health = Mathf.Clamp(state.health - request.Amount, 0, settings.MaxHealth);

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