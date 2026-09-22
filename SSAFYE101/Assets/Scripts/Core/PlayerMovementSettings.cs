using UnityEngine;

namespace GetOut.Core
{
    [CreateAssetMenu(fileName = "PlayerMovementSettings", menuName = "GetOut/Player Movement Settings")]
    public class PlayerMovementSettings : ScriptableObject
    {
        [SerializeField] private float walkSpeed = 6f;  //테스트 전 임시값
        [SerializeField] private float gravity = -9.81f;    // 아래 방향이라 음수
        [SerializeField] private float groundedSnap = -2f;

        [SerializeField] private float runSpeed = 10f;
        [SerializeField] private float jumpImpulse = 4.5f;         // 점프 초기 속도
        [SerializeField] private float maxStamina = 100f;
        [SerializeField] private float staminaDrainPerSecond = 5f;   // 달릴 때 초당 소모
        [SerializeField] private float jumpStaminaCost = 0;        // 점프 1회 소모
        [SerializeField] private float staminaRecoverPerSecond = 3f; // 초당 회복
        [SerializeField] private float staminaRecoverDelay = 3f;     // 회복 시작까지 대기(초)
        // [주의] Interaction의 InteractionLedgerContext.KnockbackSpeedPerMeter(= ln(1/damping) ≈ 6.91)가
        // 이 값에서 유도된 사본이다. 변경 시 J3 통보 필요 (S15P21E101-205).
        [SerializeField] private float knockbackDamping=0.001f;
        [SerializeField] private float knockbackStopThreshold=0.1f;
        [SerializeField] private float terminalVelocity = -50f;   // 낙하 속도 하한 (음수). 무한 낙하 시 좌표 정밀도 붕괴 방지 (-93)
        [SerializeField] private float killFloorY = -50f;   // 이 Y 아래로 떨어지면 마지막 접지 위치로 복귀 (-93). 맵 최저점보다 충분히 낮게
        [SerializeField] private float safeGroundConfirmSeconds = 1f;
        // 속박 중 걷기 속도 배율 (-494). WalkSpeed 6 기준 1.5m/s.
        // 슬라임 0.5(3m/s)·보따리 0.75와 확실히 구분되는 「기어가는」 속도여야
        // 다른 둔화와 헷갈리지 않는다.
        [SerializeField] private float restrainedSpeedMultiplier = 0.25f;

        public float WalkSpeed => walkSpeed;
        public float Gravity => gravity;
        public float GroundedSnap => groundedSnap;  //이게 C#접근자 국룰
        public float RunSpeed => runSpeed;
        public float JumpImpulse => jumpImpulse;
        public float MaxStamina => maxStamina;
        public float StaminaDrainPerSecond => staminaDrainPerSecond;
        public float JumpStaminaCost => jumpStaminaCost;
        public float StaminaRecoverPerSecond => staminaRecoverPerSecond;
        public float StaminaRecoverDelay => staminaRecoverDelay;
        public float KnockbackDamping => knockbackDamping;
        public float KnockbackStopThreshold => knockbackStopThreshold;
        public float TerminalVelocity => terminalVelocity;
        public float KillFloorY => killFloorY;
        public float SafeGroundConfirmSeconds => safeGroundConfirmSeconds;
        public float RestrainedSpeedMultiplier => restrainedSpeedMultiplier;
    }
}
