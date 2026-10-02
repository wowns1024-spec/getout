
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
        // 절대 시선(PlayerInputData.LookYaw/LookPitch 주석). 스폰·시선 차단 중에는 PlayerLookController 가 SeedLook 으로 맞춘다.
        private float absYaw;
        private float absPitch;
        // 입력 권한을 가진 아바타(내 아바타)의 어댑터. EnableActions 에서만 세운다.
        // ⚠️ Awake 에서 세우면 안 된다 — 이 컴포넌트는 남의 아바타에도 붙어 있어, 마지막에 생성된
        // 아바타가 자리를 차지한다. 그러면 스폰 각도(SeedLook)가 남의 어댑터에 들어가고 화면은 그
        // 어댑터의 각도를 그려, 참가자 화면에서 카메라와 이동 방향이 스폰 각도만큼 어긋났다.
        private static PlayerInputAdapter active;

        // 렌더에서 프레임마다 읽는다 — 틱(64Hz)이 아니라 프레임마다 시선을 싣기 위해(PlayerLookController.Render).
        public static bool TryGetLook(out float yaw, out float pitch)
        {
            if (active == null) { yaw = 0f; pitch = 0f; return false; }
            yaw = active.absYaw; pitch = active.absPitch; return true;
        }

        public static void SeedLook(float yaw, float pitch)
        {
            if (active == null) return;
            active.Seed(yaw, pitch);
        }

        // 절대 시선의 출발점을 맞춘다. 자기 아바타의 어댑터를 아는 쪽(PlayerLookController)은 이것을 부른다 —
        // 같은 아바타의 Spawned 순서상 EnableActions 보다 먼저 불릴 수 있어 active 를 거치면 값이 버려진다.
        public void Seed(float yaw, float pitch)
        {
            absYaw = yaw;
            absPitch = pitch;
        }

        // 액션은 공용 에셋 객체라 아바타 5개가 같은 인스턴스를 공유한다(-306).
        // OnEnable/OnDisable로 켜고 끄면 남의 아바타가 디스폰될 때 내 입력까지 꺼진다.
        // 켜고 끄는 시점은 소유자(PlayerMovementController)가 입력 권한을 확인한 뒤 지정한다.
        private bool actionsEnabled;

        public void EnableActions()
        {
            if (actionsEnabled) return;
            actionsEnabled = true; // 먼저 세운다 — 중간에 예외가 나도 DisableActions가 켠 것을 끌 수 있게 (-306, J3 09-15 리뷰 §2)
            active = this;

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

           
        }
        public void DisableActions()
        {
            // 내가 켜지 않았으면 남의 액션이다 — 끄지 않는다. 이 가드가 -306의 핵심
            if (!actionsEnabled) return;
            actionsEnabled = false;
            if (active == this) active = null;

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
            // 남의 아바타 어댑터는 쌓지 않는다. 액션은 공용 에셋이라 남의 어댑터도 내 마우스를 읽는다.
            if (!actionsEnabled) return;

            // 눌림 감지해서 큐에 세우기 — 순간 입력인 Jump 전용.
            // 한 번 true 가 되면 OnInput 이 소비할 때까지 유지된다.
            // (지속 입력들은 CollectInput 에서 IsPressed 로 직접 읽는다)
            if (jumpAction.action.WasPressedThisFrame())
            {
                jumpQueued = true;
            }

            //마우스 델타를 매 프레임 누적
            //         lookAccumulated += lookAction.action.ReadValue<Vector2>();
            Vector2 lookDelta = lookAction.action.ReadValue<Vector2>();
            // 프레임에서 한 번 적용한다. 틱 사이 감도 변경도 절대 각도와 같은 값으로 누적한다.
            Vector2 scaledLookDelta = lookDelta * settings.Sensitivity;
            lookAccumulated += scaledLookDelta;
            // 절대 각도도 같은 감도·같은 부호 규칙으로 누적한다(PlayerLookCalculator.Apply 와 동일: yaw += x, pitch -= y).
            // UI focus (safe keypad, panels, modal) frees the cursor and masks look: do not accumulate absolute look while focused,
            // otherwise the view spins under the free cursor and jumps when focus is released.
            if (!InputFocus.TryGetKind(gameObject.scene.handle, out _))
            {
                absYaw += scaledLookDelta.x;
                absPitch = Mathf.Clamp(absPitch - scaledLookDelta.y, settings.MinPitch, settings.MaxPitch);
            }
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
            // Update에서 감도가 적용된 값이다. 여기서 다시 곱하지 않는다.
            data.LookDelta = lookAccumulated;
            data.LookYaw = absYaw;
            data.LookPitch = absPitch;
            data.AbsoluteLook = true;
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

            // UI 포커스 등급별 마스킹 (-407). 등급 표는 InputFocusKind 주석.
            // 로컬 InputAction은 살려둔다 — UI 휠은 로컬 액션으로 도니 비트만 0이면 된다(J3 09-15 정정)
            if (InputFocus.TryGetKind(gameObject.scene.handle, out var focusKind))
                data = InputFocusMask.Apply(data, focusKind);

            input.Set(data);
        }
    }
}
