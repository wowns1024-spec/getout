#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

namespace GetOut.Player.TestScene
{
    /// 테스트 씬 전용 — 바운스 패드(-428)가 Interaction에 붙기 전까지 ApplyLaunch를 손으로 때려보는 도구.
    /// 실제 맵에서는 J3의 패드가 IDamageable.ApplyLaunch를 부른다.
    public class LaunchSmokeTest : MonoBehaviour
    {
        [SerializeField] private float upwardSpeed = 12f;   // JumpImpulse 4.5f 대비 약 2.7배

        private void Update()
        {
            if (!Input.GetKeyDown(KeyCode.U)) return;

            var movement = FindLocalMovement();
            if (movement == null)
            {
                Debug.LogWarning("[LaunchSmoke] 입력 권한 아바타를 못 찾음 — 세션 시작 후 눌러주세요");
                return;
            }
            movement.ApplyLaunch(upwardSpeed);
            Debug.Log($"[LaunchSmoke] ApplyLaunch({upwardSpeed})");
        }

        // Multi-Peer: 씬이 여러 개라 FindObjectsOfType이 남의 피어 아바타까지 긁는다.
        // HasInputAuthority로 이 피어의 것만 고른다.
        private static PlayerMovementController FindLocalMovement()
        {
            foreach (var m in FindObjectsByType<PlayerMovementController>(FindObjectsSortMode.None))
                if (m.Object != null && m.Object.HasInputAuthority) return m;
            return null;
        }
    }
}
#endif