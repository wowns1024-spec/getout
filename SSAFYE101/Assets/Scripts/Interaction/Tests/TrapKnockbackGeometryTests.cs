using NUnit.Framework;
using UnityEngine;

namespace GetOut.Interaction.Tests
{
    // 넉백 원점 계산. 원점이 곧 방향이므로 Player 가 내는 방향(피해자 - 원점, 수평)을
    // 여기서 그대로 재현해 확인한다. Vector3 를 쓰므로 Unity EditMode 에서 돈다.
    public sealed class TrapKnockbackGeometryTests
    {
        // Player 의 계산과 같은 문장(PlayerMovementController.ApplyKnockback).
        private static Vector3 PushDirection(Vector3 victim, Vector3 origin)
        {
            Vector3 dir = victim - origin;
            dir.y = 0f;
            return dir.normalized;
        }

        private static void AssertNear(Vector3 expected, Vector3 actual, string what)
        {
            Assert.Less((expected - actual).magnitude, 1e-4f, $"{what}: 기대 {expected} 실제 {actual}");
        }

        private static Vector3 WallPushDirection(Vector3 victim, Vector3 wallNormal)
        {
            Vector3 origin = TrapKnockbackGeometry.ResolveOrigin(
                TrapKnockbackOrigin.SurfaceNormal,
                victim,
                Vector3.zero,
                Vector3.forward,
                trapPosition: Vector3.zero,
                surfaceNormal: wallNormal);
            return PushDirection(victim, origin);
        }

        // 벽 앞 어디에 서 있든 미는 방향이 같다 — 집주인이 고른 것은 벽이지
        // 피해자가 선 자리가 아니다(사용자 확정 2026-09-17).
        [Test]
        public void SurfaceNormal_PushesAlongWallNormalWhereverVictimStands()
        {
            Vector3 normal = Vector3.forward;   // 벽이 +z 로 열려 있다

            AssertNear(normal, WallPushDirection(new Vector3(0f, 0f, 0.4f), normal), "정면");
            AssertNear(normal, WallPushDirection(new Vector3(1.1f, 0f, 0.3f), normal), "비스듬히");
            AssertNear(normal, WallPushDirection(new Vector3(-1.2f, 0.9f, 0.05f), normal), "반경 가장자리");
        }

        // 함정 자리를 원점으로 쓰던 예전 방식은 비스듬한 자리에서 옆으로 갈렸다 —
        // 이 차이가 이 값이 존재하는 이유다.
        [Test]
        public void SurfaceNormal_DiffersFromTrapPositionForAngledVictim()
        {
            Vector3 normal = Vector3.forward;
            Vector3 angled = new Vector3(1.1f, 0f, 0.3f);
            Vector3 radial = PushDirection(angled, Vector3.zero);   // 함정이 원점에 있다
            Assert.Greater((radial - WallPushDirection(angled, normal)).magnitude, 0.5f);
        }

        // 옆벽에 깔면 옆으로 — 방향을 고르는 것은 설치한 벽이다.
        [Test]
        public void SurfaceNormal_FollowsTheWallTheTrapSitsOn()
        {
            Vector3 victim = new Vector3(0.5f, 0f, 0.5f);
            AssertNear(Vector3.right, WallPushDirection(victim, Vector3.right), "옆벽");
            AssertNear(Vector3.back, WallPushDirection(victim, Vector3.back), "반대쪽 벽");
        }

        // 수평 성분이 없는 설치면(바닥·천장)에서는 법선으로 방향이 안 나온다 —
        // 함정 자리에서 방사로 민다. 벽 전용 종류라 실제로는 오지 않는 갈래다.
        [Test]
        public void SurfaceNormal_FallsBackToTrapPositionOnFlatSurface()
        {
            Vector3 victim = new Vector3(2f, 0f, 0f);
            Vector3 trap = new Vector3(0.5f, 0f, 0f);
            Vector3 origin = TrapKnockbackGeometry.ResolveOrigin(
                TrapKnockbackOrigin.SurfaceNormal, victim, Vector3.zero, Vector3.forward,
                trapPosition: trap, surfaceNormal: Vector3.up);
            AssertNear(trap, origin, "후퇴 원점");
            AssertNear(Vector3.right, PushDirection(victim, origin), "방사 방향");
        }

        // 바나나는 그대로다 — 가던 방향으로 더 보낸다(제동 상실).
        [Test]
        public void VictimMotion_KeepsPushingTheWayTheVictimWasGoing()
        {
            Vector3 victim = new Vector3(3f, 0f, 1f);
            Vector3 velocity = new Vector3(0f, -2f, 4f);   // 수직 성분은 버린다
            Vector3 origin = TrapKnockbackGeometry.ResolveOrigin(
                TrapKnockbackOrigin.VictimMotion, victim, velocity, Vector3.right,
                trapPosition: Vector3.zero, surfaceNormal: Vector3.forward);
            AssertNear(Vector3.forward, PushDirection(victim, origin), "진행 방향");
        }

        // 서 있으면 속도가 없다 — 그때는 바라보는 방향을 쓴다.
        [Test]
        public void VictimMotion_UsesFacingWhenStandingStill()
        {
            Vector3 victim = new Vector3(-1f, 0f, 2f);
            Vector3 origin = TrapKnockbackGeometry.ResolveOrigin(
                TrapKnockbackOrigin.VictimMotion, victim, Vector3.zero, Vector3.right,
                trapPosition: Vector3.zero, surfaceNormal: Vector3.forward);
            AssertNear(Vector3.right, PushDirection(victim, origin), "바라보는 방향");
        }
    }
}
