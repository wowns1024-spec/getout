using UnityEngine;
using GetOut.Core;

namespace GetOut.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovementController : MonoBehaviour
    {
        [SerializeField] private PlayerMovementSettings settings;
        [SerializeField] private PlayerInputAdapter inputAdapter;
        [SerializeField] private MoveState state;
        private CharacterController controller;
        

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            state.stamina = settings.MaxStamina;
        }

        private void FixedUpdate()
        {
            MoveIntent intent = inputAdapter.ReadIntent();// 1. 어댑터에서 intent 읽기
            state.isGrounded = controller.isGrounded;// 2. state.isGrounded를 controller.isGrounded로 갱신
            state = PlayerMovementCalculator.Calculate(state,intent,settings,Time.fixedDeltaTime,out Vector3 displacement);// 3. 계산기 호출 → 새 state와 displacement
            controller.Move(transform.TransformDirection(displacement)); ;// 4. controller.Move(displacement)
        }
        private void OnGUI()
        {
            GUI.Label(new Rect(10, 10, 300, 20), $"스태미나: {state.stamina:F1}");
            GUI.Label(new Rect(10, 30, 300, 20), $"접지: {state.isGrounded}");
            GUI.Label(new Rect(10, 50, 300, 20), $"수직속도: {state.verticalVelocity:F2}");
        }
    }
}