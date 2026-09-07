using Fusion;
using GetOut.Core;
using GetOut.Network;
using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GetOut.Player
{
    // MonoBehaviour → NetworkBehaviour
    // NetworkBehaviour는 MonoBehaviour를 상속하므로
    // 기존 SerializeField와 Awake 등은 그대로 쓸 수 있다.
    public class PlayerLookController : NetworkBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private PlayerLookSettings settings;
        // lookAction 필드 삭제 — 입력은 PlayerInputAdapter로 이동

        //[Networked] 프로퍼티 두 개
        //         형태: [Networked] private float Pitch { get; set; }
        //         필드가 아니라 프로퍼티, { get; set; } 형태여야 한다
        [Networked] private float Pitch { get; set; }
        [Networked] private float Yaw { get; set; }
        // 기존 private LookState lookState; 는 삭제
        // Start() 도 삭제 — 커서 잠금은 Spawned()로 이동
        private PlayerHealthController health;

        public override void Spawned()
        {

            health = GetComponent<PlayerHealthController>();// 가드 밖 — 모든 아바타에서
            // 내 아바타인지 판정
            //         Object.HasInputAuthority 를 bool 변수에 담는다
            //         (Object 는 NetworkBehaviour가 제공하는 NetworkObject 참조)
            bool isMyAvatar = Object.HasInputAuthority;
            // 카메라를 내 것일 때만 켠다
            //         cameraTransform.gameObject.SetActive(...)
            cameraTransform.gameObject.SetActive(isMyAvatar);
            // 내 것일 때만 커서 잠금
            //         Cursor.lockState, Cursor.visible
            if (isMyAvatar)
            {
                foreach (var r in GetComponentsInChildren<Renderer>())
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void Update()
        {
            if (Object == null || !Object.HasInputAuthority) return;

            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

        }
        public override void FixedUpdateNetwork()
        {
            // 입력이 있을 때만 계산
            //         if (GetInput(out PlayerInputData data))
            //         {
            //             LookIntent 조립 — data.LookDelta 의 x, y 사용
            //             현재 상태 조립 — new LookState(Pitch, Yaw)
            //             PlayerLookCalculator.Apply() 호출
            //             결과를 Pitch, Yaw 에 대입
            //         }
            if (GetInput(out PlayerInputData data)) 
            {
                //수면 중 시점도 고정 (GAME_RULES: 테이저는 회전 허용) — 조회 계약 자가 소비
                bool lookBlocked = health != null && health.TryGetIncapacitation(out IncapacitationKind kind) && HealthRules.BlocksLook(kind);

                LookIntent intent = new LookIntent(data.LookDelta.x, data.LookDelta.y);
                LookState state = new LookState(Pitch, Yaw);
                LookState next = PlayerLookCalculator.Apply(state, intent, 1f, settings.MinPitch, settings.MaxPitch,lookBlocked);
                
                Pitch = next.Pitch;
                Yaw = next.Yaw;

            }
            // if 블록 밖에서 트랜스폼 적용
            //         transform.localRotation      ← Yaw
            //         cameraTransform.localRotation ← Pitch
            //         어제 쓴 Quaternion.Euler 형태 그대로
            transform.localRotation = Quaternion.Euler(0f,Yaw, 0f);
            cameraTransform.localRotation = Quaternion.Euler(Pitch, 0f, 0f);
        }
    }

}
