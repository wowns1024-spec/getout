// HealthSettings.cs — PlayerMovementSettings와 같은 구조
using UnityEngine;

namespace GetOut.Core
{
    [CreateAssetMenu(fileName = "HealthSettings", menuName = "GetOut/Health Settings")]
    public class HealthSettings : ScriptableObject
    {
        [SerializeField] private float maxHealth = 100f;   // 테스트 전 임시값
        [SerializeField] private float knockoutDuration = 15f;
        [SerializeField] private float reviveHealthRatio = 0.5f;   // 기절 만료 부활 체력 비율

        public float MaxHealth => maxHealth;
        public float KnockoutDuration => knockoutDuration;
        public float ReviveHealthRatio => reviveHealthRatio;
    }
}