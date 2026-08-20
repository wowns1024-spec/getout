using UnityEngine;

namespace GetOut.Core
{
    public struct MoveState
    {
        public float verticalVelocity;
        public bool isGrounded;
    }
    public struct MoveIntent
    {
        public float moveX;
        public float moveZ;
    }
    [CreateAssetMenu(fileName = "PlayerMovementCalculator", menuName = "Scriptable Objects/PlayerMovementCalculator")]
    public static class PlayerMovementCalculator
    {
        public static MoveState Calculate(
            MoveState state,
            MoveIntent intent,
            PlayerMovementSettings settings,
            float deltaTime,
            out Vector3 displacement)
            {
                float horizontalX=intent.moveX*settings.WalkSpeed;
                float horizontalZ = intent.moveZ * settings.WalkSpeed;// 1. 수평: 입력 방향 × walkSpeed
                float vertical;
                if (state.isGrounded)
                    vertical = settings.GroundedSnap;
                else
                    vertical = state.verticalVelocity + settings.Gravity * deltaTime;// 2. 수직: 접지면 groundedSnap, 아니면 gravity 누적
                displacement = new Vector3(horizontalX, vertical, horizontalZ) * deltaTime;// 3. displacement = (수평, 수직, 수평) × deltaTime
                state.verticalVelocity = vertical;
                return state;// 4. 갱신된 state 반환
            }
    }
    
}
