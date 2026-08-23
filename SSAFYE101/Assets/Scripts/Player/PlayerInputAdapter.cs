using UnityEngine;
using UnityEngine.InputSystem;
using GetOut.Core;

namespace GetOut.Player
{
    public class PlayerInputAdapter : MonoBehaviour
    {
        [SerializeField] private InputActionReference moveAction;
        [SerializeField] private InputActionReference sprintAction;
        [SerializeField] private InputActionReference jumpAction;
        public MoveIntent ReadIntent()
        {
            Vector2 input = moveAction.action.ReadValue<Vector2>().normalized; ; // Move에서 Vector2 읽기 normalized=대각선시 두번눌러져 이동속도 루트2증가 방지(체이닝)
            MoveIntent intent;
            intent.moveX = input.x;
            intent.moveZ = input.y;
            intent.sprintHeld = sprintAction.action.IsPressed();
            intent.jumpPressed = jumpQueued;
            jumpQueued = false;

            return intent;// MoveIntent로 변환해서 반환
        }
        private bool jumpQueued;

        private void Update()
        {
            if (jumpAction.action.WasPressedThisFrame())
                jumpQueued = true;
        }
        private void OnEnable()
        {
            moveAction.action.Enable();
            sprintAction.action.Enable();
            jumpAction.action.Enable();
        }
        private void OnDisable()
        {
            moveAction.action.Disable();
            sprintAction.action.Disable();
            jumpAction.action.Disable();
        }

    }
}