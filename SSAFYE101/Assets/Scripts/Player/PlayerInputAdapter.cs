
using Fusion;
using GetOut.Core;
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
        [SerializeField] private InputActionReference fireAction;
        [SerializeField] private InputActionReference altFireAction;
        [SerializeField] private InputActionReference dropAction;

        [SerializeField] private InputActionReference[] slotActions;   // 1~4
        [SerializeField] private InputActionReference trapWheelAction; // G

        // PlayerLookSettings 참조 추가
        //         감도를 여기서 곱해야 하므로 필요하다
        [SerializeField] private PlayerLookSettings settings;
        // 프레임/틱 간극을 메우기 위한 큐.
        // Update 는 프레임마다, OnInput 은 틱마다 호출되므로
        // 짧은 입력이 틱 사이에 끼어 사라지는 것을 막는다.(Jump전용)
        private bool jumpQueued;
        //누적 필드 추가
        //         private Vector2 lookAccumulated;
        //         jumpQueued 옆에 두면 성격이 같아 읽기 좋다
        private Vector2 lookAccumulated;

        // 액션은 공용 에셋 객체라 아바타 5개가 같은 인스턴스를 공유한다(-306).
        // OnEnable/OnDisable로 켜고 끄면 남의 아바타가 디스폰될 때 내 입력까지 꺼진다.
        // 켜고 끄는 시점은 소유자(PlayerMovementController)가 입력 권한을 확인한 뒤 지정한다.
        private bool actionsEnabled;

        public void EnableActions()
        {
            if (actionsEnabled) return;

            moveAction.action.Enable();
            sprintAction.action.Enable();
            jumpAction.action.Enable();
            interactAction.action.Enable();
            lookAction.action.Enable();
            fireAction.action.Enable();
            altFireAction.action.Enable();
            dropAction.action.Enable();
            if (slotActions != null)
                foreach (var a in slotActions) a?.action.Enable();
            trapWheelAction?.action.Enable();

            if (slotActions == null || slotActions.Length < 4)
                Debug.LogError("[Input] slotActions 배선 누락 - 슬롯 전환이 동작하지 않습니다.", this);
            if (trapWheelAction == null)
                Debug.LogError("[Input] trapWheelAction 배선 누락 - 함정 휠이 동작하지 않습니다.",this);

            actionsEnabled = true;
        }
        public void DisableActions()
        {
            // 내가 켜지 않았으면 남의 액션이다 — 끄지 않는다. 이 가드가 -306의 핵심
            if (!actionsEnabled) return;
            actionsEnabled = false;

            moveAction.action.Disable();
            sprintAction.action.Disable();
            jumpAction.action.Disable();
            interactAction.action.Disable();
            lookAction.action.Disable();
            fireAction.action.Disable();
            altFireAction.action.Disable();
            dropAction.action.Disable();
            if (slotActions != null)
                foreach (var a in slotActions) a?.action.Disable();
            trapWheelAction?.action.Disable();

        }
        private void OnDestroy()
        {
            // 씬 전환 등 Despawned가 오지 않는 파괴 경로 대비. 플래그 가드로 남의 것은 건드리지 않는다
            DisableActions();
        }
        private void Update()
        {
            // 눌림 감지해서 큐에 세우기 — 순간 입력인 Jump 전용.
            // 한 번 true 가 되면 OnInput 이 소비할 때까지 유지된다.
            // (지속 입력들은 CollectInput 에서 IsPressed 로 직접 읽는다)
            if (jumpAction.action.WasPressedThisFrame())
            {
                jumpQueued = true;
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
            // UI 포커스 등급에 따라 다르게 막는다 (-407)
            //   Modal — 이동·시점·버튼 전부 0. 로비·설정 같은 전체 화면 UI
            //   Panel — 이동·시점·Slot1~4만 0, 게임플레이 키는 통과.
            //           금고 키패드·함정 휠처럼 화면 일부만 덮는 UI
            bool panelFocused = false;
            if (InputFocus.TryGetKind(gameObject.scene.handle, out var focusKind))
            {
                if (focusKind == InputFocusKind.Modal)
                {
                    // 누적값도 비운다 — 안 비우면 모달 닫는 순간 쌓인 마우스 델타가 한 번에 터진다
                    jumpQueued = false;
                    lookAccumulated = Vector2.zero;
                    input.Set(new PlayerInputData());
                    return;
                }
                panelFocused = true;
            }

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
            //   Jump 만 큐 (틱 사이 짧은 탭 보존이 필요한 순간 입력)
            //   나머지는 현재 눌림 상태 그대로 — 즉시형 판정은 소비자가
            //   GetPressed(previousButtons) 에지 검출로 (S15P21E101-129)
            data.Buttons.Set((int)PlayerInputButton.Jump, jumpQueued);
            data.Buttons.Set((int)PlayerInputButton.Interact,interactAction.action.IsPressed());
            data.Buttons.Set((int)PlayerInputButton.Sprint, sprintAction.action.IsPressed());
            data.Buttons.Set((int)PlayerInputButton.Fire, fireAction.action.IsPressed());
            data.Buttons.Set((int)PlayerInputButton.AltFire, altFireAction.action.IsPressed());
            data.Buttons.Set((int)PlayerInputButton.Drop, dropAction.action.IsPressed());

            // v1.2 — 전송은 상태, 에지 판정은 소비자(Interaction)가 GetPressed로 한다
            if (slotActions != null)
            {
                int count = Mathf.Min(slotActions.Length, 4);
                for (int i = 0; i < count; i++)
                {
                    if (slotActions[i] == null) continue;
                    data.Buttons.Set((int)PlayerInputButton.Slot1 + i, slotActions[i].action.IsPressed());
                }
            }
            if (trapWheelAction != null)
                data.Buttons.Set((int)PlayerInputButton.TrapWheel, trapWheelAction.action.IsPressed());

            // 큐 비우기
            //     비우지 않으면 한 번 누른 점프가 계속 반복된다
            jumpQueued = false;

            // 누적값도 비운다
            //         Vector2.zero 로 초기화
            //         비우지 않으면 계속 더해져서 시점이 폭주한다
            lookAccumulated = Vector2.zero;

            input.Set(data);
        }
    }
}