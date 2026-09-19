using GetOut.Interaction;
using NUnit.Framework;
using UnityEngine;

namespace GetOut.Interaction.Tests
{
    // 「부착면 반대편의 몸은 안 센다」를 고정한다. 수치는 9/10 실측값이다.
    public sealed class TrapSurfaceSideTests
    {
        // 실측한 지하 GYM 자리: 천장면 y = -0.16, 윗층 바닥 윗면 y = +0.04(두께 0.20m).
        private const float CeilingY = -0.16f;
        private const float UpperFloorTopY = 0.04f;

        private static readonly Vector3 CeilingPoint = new Vector3(-98.14f, CeilingY, -47.16f);
        private static readonly Vector3 CeilingNormal = Vector3.down;   // 천장 = 법선이 아래(방 쪽)

        // 도둑 몸 대략치 — 키 1.8m, 폭 0.6m
        private static Bounds Body(Vector3 feet)
        {
            return new Bounds(feet + new Vector3(0f, 0.9f, 0f), new Vector3(0.6f, 1.8f, 0.6f));
        }

        [Test]
        public void 천장함정_윗층에_선_도둑은_안_센다()
        {
            Bounds upstairs = Body(new Vector3(-98.14f, UpperFloorTopY, -47.16f));

            Assert.IsFalse(TrapSurfaceSide.IsInFront(CeilingPoint, CeilingNormal, upstairs),
                "1층 천장 함정이 2층에서 밟히면 안 된다.");
        }

        [Test]
        public void 천장함정_같은_방_도둑은_센다()
        {
            Bounds sameRoom = Body(new Vector3(-98.14f, -2.62f, -47.16f));

            Assert.IsTrue(TrapSurfaceSide.IsInFront(CeilingPoint, CeilingNormal, sameRoom));
        }

        [Test]
        public void 바닥함정_위에_선_도둑은_센다()
        {
            Vector3 floorPoint = new Vector3(0f, 0f, 0f);
            Bounds standing = Body(Vector3.zero);

            Assert.IsTrue(TrapSurfaceSide.IsInFront(floorPoint, Vector3.up, standing));
        }

        [Test]
        public void 바닥함정_아래층_도둑은_안_센다()
        {
            // 슬라임(반경 1.38)이 표면을 1.08m 뚫어 아래층 천장으로 내려가던 자리.
            Vector3 floorPoint = Vector3.zero;
            Bounds below = Body(new Vector3(0f, -2.6f, 0f));

            Assert.IsFalse(TrapSurfaceSide.IsInFront(floorPoint, Vector3.up, below));
        }

        [Test]
        public void 벽함정_벽_반대편_도둑은_안_센다()
        {
            Vector3 wallPoint = Vector3.zero;
            Vector3 wallNormal = Vector3.forward;   // 함정이 붙은 면이 +z 를 본다
            Bounds behind = Body(new Vector3(0f, 0f, -0.5f));

            Assert.IsFalse(TrapSurfaceSide.IsInFront(wallPoint, wallNormal, behind));
        }

        [Test]
        public void 벽함정_같은_쪽_도둑은_센다()
        {
            Bounds front = Body(new Vector3(0f, 0f, 0.5f));

            Assert.IsTrue(TrapSurfaceSide.IsInFront(Vector3.zero, Vector3.forward, front));
        }

        [Test]
        public void 몸의_일부만_이쪽에_있어도_센다()
        {
            // 중심으로 재면 빠지지만 앞선 꼭짓점으로 재면 잡힌다 — 문턱에 걸친 몸.
            Vector3 floorPoint = Vector3.zero;
            Bounds straddling = new Bounds(new Vector3(0f, -0.5f, 0f), new Vector3(0.6f, 1.8f, 0.6f));

            Assert.IsTrue(TrapSurfaceSide.IsInFront(floorPoint, Vector3.up, straddling));
        }

        [Test]
        public void 발이_바닥에_살짝_파묻혀도_센다()
        {
            Bounds sunken = Body(new Vector3(0f, -0.01f, 0f));

            Assert.IsTrue(TrapSurfaceSide.IsInFront(Vector3.zero, Vector3.up, sunken));
        }

        [Test]
        public void 법선이_없으면_예전대로_센다()
        {
            Bounds anywhere = Body(new Vector3(0f, 50f, 0f));

            Assert.IsTrue(TrapSurfaceSide.IsInFront(Vector3.zero, Vector3.zero, anywhere));
        }
    }
}
