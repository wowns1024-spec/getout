using GetOut.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GetOut.Player
{
    public class PlayerLookController : MonoBehaviour
    {
        [SerializeField] private InputActionReference lookAction;
        [SerializeField] private UnityEngine.Transform cameraTransform;
        [SerializeField] private PlayerLookSettings settings;


        private void OnEnable() => lookAction.action.Enable();
        private void OnDisable() => lookAction.action.Disable();

        private void Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        private LookState lookState;
        private void Update()
        {
            Vector2 look = lookAction.action.ReadValue<Vector2>();

            // TODO 1: Vector2를 LookIntent로 변환
            //         LookIntent는 float 두 개를 받는 생성자가 있다.
            LookIntent intent = new LookIntent(look.x, look.y);

            // TODO 2: Calculator 호출
            //         현재 상태 + intent + Settings에서 꺼낸 값 세 개s
            //         결과를 다시 lookState에 대입한다.
            lookState=PlayerLookCalculator.Apply(lookState, intent, settings.Sensitivity, settings.MinPitch, settings.MaxPitch);

            // TODO 3: 결과를 트랜스폼에 적용
            //         lookState.Yaw, lookState.Pitch 를 사용
            transform.localRotation = Quaternion.Euler(0f, lookState.Yaw, 0f);
            cameraTransform.localRotation = Quaternion.Euler(lookState.Pitch, 0f, 0f);
        }
    }
}