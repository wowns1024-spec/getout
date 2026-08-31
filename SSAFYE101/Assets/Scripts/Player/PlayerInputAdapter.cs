
using Fusion;
using GetOut.Network;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GetOut.Player
{
    // 입력 장치를 읽어 PlayerInputData 를 채우는 역할만 한다.
    // MonoBehaviour 그대로 — NetworkBehaviour 가 아니다.
    // 이 클래스는 네트워크 상태를 갖지 않고, 로컬 입력만 읽기 때문.
    public class PlayerInputAdapter : MonoBehaviour
    {
        [SerializeField] private InputActionReference moveAction;
        [SerializeField] private InputActionReference lookAction;
        [SerializeField] private InputActionReference jumpAction;
        [SerializeField] private InputActionReference sprintAction;
        [SerializeField] private InputActionReference interactAction;

        // PlayerLookSettings 참조 추가
        //         감도를 여기서 곱해야 하므로 필요하다
        [SerializeField] private PlayerLookSettings settings;
        // 프레임/틱 간극을 메우기 위한 큐.
        // Update 는 프레임마다, OnInput 은 틱마다 호출되므로
        // 짧은 입력이 틱 사이에 끼어 사라지는 것을 막는다.
        private bool jumpQueued;
        private bool interactQueued;
        //누적 필드 추가
        //         private Vector2 lookAccumulated;
        //         jumpQueued 옆에 두면 성격이 같아 읽기 좋다
        private Vector2 lookAccumulated;

        private void OnEnable()
        {
            // 모든 액션 Enable
            moveAction.action.Enable();
            sprintAction.action.Enable();
            jumpAction.action.Enable();
            interactAction.action.Enable();
            lookAction.action.Enable();
        }

        private void OnDisable()
        {
            // 모든 액션 Disable
            moveAction.action.Disable();
            sprintAction.action.Disable();
            jumpAction.action.Disable();
            interactAction.action.Disable();
            lookAction.action.Disable();
        }

        private void Update()
        {
            // 눌림 감지해서 큐에 세우기
            //         jumpAction.action.WasPressedThisFrame() 이면 jumpQueued = true
            //         interact 도 동일
            //         한 번 true 가 되면 OnInput 이 소비할 때까지 유지된다
            if (jumpAction.action.WasPressedThisFrame())
            {
                jumpQueued = true;
            }
            if (interactAction.action.WasPressedThisFrame())
            {
                interactQueued = true;
            }
            //마우스 델타를 매 프레임 누적
            //         lookAccumulated += lookAction.action.ReadValue<Vector2>();
            lookAccumulated += lookAction.action.ReadValue<Vector2>();
        }

        // J1 의 OnInput 콜백이 이 메서드를 호출한다.
        // NetworkInput 은 Fusion 이 제공하는 컨테이너이고,
        // 여기에 Set() 으로 구조체를 담으면 네트워크로 나간다.
        public void CollectInput(NetworkInput input)
        {
            // PlayerInputData 인스턴스 생성
            //         var data = new PlayerInputData();
            var data = new PlayerInputData();
            // 이동 방향 채우기
            //         moveAction 에서 Vector2 읽어서 data.MoveDirection 에
            data.MoveDirection = moveAction.action.ReadValue<Vector2>().normalized;

            // 시선 회전 — Update()에서 누적한 값을 사용한다.
            // 계약상 감도가 이미 곱해진 값을 보내야 하므로 여기서 곱한다.
            data.LookDelta = lookAccumulated * settings.Sensitivity;
            // 버튼 채우기
            //         Sprint 는 큐가 아니라 현재 눌림 상태 그대로
            //         Interact 는 Jump 와 동일하게 큐 사용
            data.Buttons.Set((int)PlayerInputButton.Jump, jumpQueued);
            data.Buttons.Set((int)PlayerInputButton.Interact, interactQueued);
            data.Buttons.Set((int)PlayerInputButton.Sprint, sprintAction.action.IsPressed());

            // 큐 비우기
            //     비우지 않으면 한 번 누른 점프가 계속 반복된다
            jumpQueued = false;
            interactQueued = false;
            // 누적값도 비운다
            //         Vector2.zero 로 초기화
            //         비우지 않으면 계속 더해져서 시점이 폭주한다
            lookAccumulated = Vector2.zero;

            input.Set(data);
        }
    }
}