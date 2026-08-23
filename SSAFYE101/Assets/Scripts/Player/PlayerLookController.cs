using UnityEngine;
using UnityEngine.InputSystem;

namespace GetOut.Player
{
    public class PlayerLookController : MonoBehaviour
    {
        [SerializeField] private InputActionReference lookAction;
        [SerializeField] private UnityEngine.Transform cameraTransform;
        [SerializeField] private float sensitivity = 0.1f;   // 임시값
        [SerializeField] private float pitchLimit = 85f;     // 상하 각도 제한

        private float pitch;

        private void OnEnable() => lookAction.action.Enable();
        private void OnDisable() => lookAction.action.Disable();

        private void Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Update()
        {
            Vector2 look = lookAction.action.ReadValue<Vector2>();

            transform.Rotate(0f, look.x * sensitivity, 0f);// 1. 좌우: 몸통(this.transform)을 Y축으로 회전

            pitch -= look.y * sensitivity;
            pitch = Mathf.Clamp(pitch, -pitchLimit, pitchLimit);
            cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);// 2. 상하: pitch에 누적하고 범위 제한, 카메라에 적용
        }
    }
}