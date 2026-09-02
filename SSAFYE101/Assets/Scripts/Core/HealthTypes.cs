using UnityEngine;
// HealthTypes.cs — 계약 v2의 타입들 + HealthState
namespace GetOut.Core
{
    //선언 순서 = 심각도 = 우선순위 (2026-09-02 J3 합의: 수면<테이저<기절). 비교 연산에 사용 — 순서 변경 금지
    public enum IncapacitationKind { None, Asleep, Disabled, KnockedOut }
    //추가는 맨 뒤 append, 기존 순서 보존
    public enum DamageSourceKind { Trap, OwnerAttack, Fall }
    
    //readonly struct DamageRequest — 계약 v2의 필드 4개, 행동불능,둔화는 별도 메서드로 분리
    //         readonly 필드 + 생성자로 전부 받기
    public readonly struct DamageRequest
    {
        
        public readonly float Amount;                 // 0 = 넉백만
        public readonly Vector3 SourcePosition;
        public readonly DamageSourceKind SourceKind;
        public readonly float KnockbackPower;

        public DamageRequest(float amount, Vector3 sourcePosition,
                     DamageSourceKind sourceKind, float knockbackPower)
        {
            Amount = amount;
            SourcePosition = sourcePosition;
            SourceKind = sourceKind;
            KnockbackPower = knockbackPower;
        }
    }
    
    public interface IDamageable { 
        void ApplyDamage(in DamageRequest request);
        void ApplyIncapacitation(IncapacitationKind kind, float seconds, DamageSourceKind source);
        void ApplyMoveSpeedModifier(float multiplier, float seconds);
    }
   
    public struct HealthState
    {
        public float health;
        // 축 1: 행동불능 (원인 + 시간)
        public IncapacitationKind kind;
        public float ccDuration;          // InfiniteDuration 가능
        public float timeSinceCc;
        // 축 2: 이동속도 배율 (독립 타이머!)
        public float speedMultiplier;     // 1 = 정상
        public float modifierDuration;
        public float timeSinceModifier;
    }
    public static class HealthRules
    {
        public const float InfiniteDuration = -1f;
    }
    
}