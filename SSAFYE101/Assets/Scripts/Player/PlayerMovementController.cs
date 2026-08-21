using UnityEngine;
using GetOut.Core;

namespace GetOut.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovementController : MonoBehaviour
    {
        [SerializeField] private PlayerMovementSettings settings;
        [SerializeField] private PlayerInputAdapter inputAdapter;

        private CharacterController controller;
        private MoveState state;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
        }

        private void FixedUpdate()
        {
            MoveIntent intent = inputAdapter.ReadIntent();// 1. 어댑터에서 intent 읽기
            state.isGrounded = controller.isGrounded;// 2. state.isGrounded를 controller.isGrounded로 갱신
            state = PlayerMovementCalculator.Calculate(state,intent,settings,Time.fixedDeltaTime,out Vector3 displacement);// 3. 계산기 호출 → 새 state와 displacement
            controller.Move(displacement);// 4. controller.Move(displacement)
        }
    }
}