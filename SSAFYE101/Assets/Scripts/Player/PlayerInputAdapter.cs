using UnityEngine;
using UnityEngine.InputSystem;
using GetOut.Core;

namespace GetOut.Player
{
    public class PlayerInputAdapter : MonoBehaviour
    {
        [SerializeField] private InputActionReference moveAction;

        public MoveIntent ReadIntent()
        {
            Vector2 input = moveAction.action.ReadValue<Vector2>(); // Move에서 Vector2 읽기
            MoveIntent intent;
            intent.moveX = input.x;
            intent.moveZ = input.y;
            return intent;// MoveIntent로 변환해서 반환
        }
        private void OnEnable() => moveAction.action.Enable();
        private void OnDisable() => moveAction.action.Disable();
    }
}