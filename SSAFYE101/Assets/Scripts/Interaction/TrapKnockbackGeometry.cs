using UnityEngine;

namespace GetOut.Interaction
{
    // 넉백 원점의 계산 — TrapKnockbackOrigin 이 고른 방법을 좌표로 옮기는 한 곳.
    //
    // 어댑터가 아니라 여기 둔다. 미는 방향은 규칙이 정하는 값이고 어댑터가 하는 일은
    // 트랜스폼에서 실측값(피해자 자리·속도·설치면 법선)을 읽어 넘기는 것뿐이라, 이 계산은
    // 유니티 실물 없이 검증할 수 있어야 한다.
    //
    // Player 는 (피해자 - 원점)을 수평으로 눕혀 방향을 낸다(PlayerMovementController.ApplyKnockback) —
    // 그래서 "원점을 어디 두느냐"가 곧 미는 방향이다.
    public static class TrapKnockbackGeometry
    {
        // 이보다 느리면 서 있는 것으로 본다 — 그때는 바라보는 쪽을 진행 방향으로 쓴다.
        private const float StillSqrSpeed = 0.01f;

        // 법선의 수평 성분이 이보다 짧으면 방향을 못 낸다(바닥·천장에 붙은 경우).
        private const float FlatNormalSqrEpsilon = 0.0001f;

        public static Vector3 ResolveOrigin(
            TrapKnockbackOrigin origin,
            Vector3 victimPosition,
            Vector3 victimVelocity,
            Vector3 victimForward,
            Vector3 trapPosition,
            Vector3 surfaceNormal)
        {
            if (origin == TrapKnockbackOrigin.SurfaceNormal)
            {
                // 피해자 자리에서 법선만큼 물러선 점. 차(피해자 - 원점)가 정확히 법선이라
                // 피해자가 벽 앞 어디에 섰든 같은 방향으로 밀린다.
                Vector3 normal = surfaceNormal;
                normal.y = 0f;
                if (normal.sqrMagnitude > FlatNormalSqrEpsilon)
                {
                    return victimPosition - normal.normalized;
                }
                // 수평 성분이 없는 설치면 — 법선으로는 방향이 안 나온다. 함정 자리에서
                // 방사로 미는 쪽으로 물러선다(벽 전용 종류라 실제로는 오지 않는 갈래다).
                return trapPosition;
            }
            // 피해자의 이동 방향 반대편 1m 지점. 서 있으면 바라보는 방향의 반대편.
            Vector3 move = victimVelocity;
            move.y = 0f;
            if (move.sqrMagnitude < StillSqrSpeed)
            {
                move = victimForward;
                move.y = 0f;
            }
            return victimPosition - move.normalized;
        }
    }
}
