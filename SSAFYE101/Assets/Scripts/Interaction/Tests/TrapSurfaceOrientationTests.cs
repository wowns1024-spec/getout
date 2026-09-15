using GetOut.Interaction;
using NUnit.Framework;
using UnityEngine;

namespace GetOut.Interaction.Tests
{
    // 「같은 오브젝트라도 맞은 면에 따라 분류가 갈린다」를 고정한다.
    public sealed class TrapSurfaceOrientationTests
    {
        private static readonly Vector3 Up = Vector3.up;
        private static readonly Vector3 Down = Vector3.down;
        private static readonly Vector3 Side = Vector3.forward;

        [Test]
        public void 바닥표시_윗면은_바닥이다()
        {
            Assert.AreEqual(TrapSurfaceKind.Floor, TrapSurfaceOrientation.Refine(TrapSurfaceKind.Floor, Up));
        }

        [Test]
        public void 바닥표시_아랫면은_천장이다()
        {
            // 실측에서 새던 자리 — 방 안에서 위로 쏘면 윗층 바닥의 아랫면을 맞는다.
            Assert.AreEqual(TrapSurfaceKind.Ceiling, TrapSurfaceOrientation.Refine(TrapSurfaceKind.Floor, Down));
        }

        [Test]
        public void 바닥표시_옆면은_벽이다()
        {
            Assert.AreEqual(TrapSurfaceKind.Wall, TrapSurfaceOrientation.Refine(TrapSurfaceKind.Floor, Side));
        }

        [Test]
        public void 벽표시_윗면은_바닥이다()
        {
            Assert.AreEqual(TrapSurfaceKind.Floor, TrapSurfaceOrientation.Refine(TrapSurfaceKind.Wall, Up));
        }

        [Test]
        public void 천장표시_아랫면은_천장이다()
        {
            Assert.AreEqual(TrapSurfaceKind.Ceiling, TrapSurfaceOrientation.Refine(TrapSurfaceKind.Ceiling, Down));
        }

        [Test]
        public void 경계는_45도다()
        {
            // 수평에서 46도 / 44도 — 단위 벡터를 각도로 직접 만든다(성분을 더한 뒤 정규화하면 각이 달라진다).
            Vector3 justAboveFloor = new Vector3(0f, Mathf.Sin(46f * Mathf.Deg2Rad), Mathf.Cos(46f * Mathf.Deg2Rad));
            Vector3 justBelowFloor = new Vector3(0f, Mathf.Sin(44f * Mathf.Deg2Rad), Mathf.Cos(44f * Mathf.Deg2Rad));

            Assert.AreEqual(TrapSurfaceKind.Floor, TrapSurfaceOrientation.Refine(TrapSurfaceKind.Floor, justAboveFloor));
            Assert.AreEqual(TrapSurfaceKind.Wall, TrapSurfaceOrientation.Refine(TrapSurfaceKind.Floor, justBelowFloor));
        }

        [Test]
        public void 가구는_윗면과_측면만_가른다()
        {
            Assert.AreEqual(TrapSurfaceKind.FurnitureTop, TrapSurfaceOrientation.Refine(TrapSurfaceKind.FurnitureSide, Up));
            Assert.AreEqual(TrapSurfaceKind.FurnitureSide, TrapSurfaceOrientation.Refine(TrapSurfaceKind.FurnitureTop, Side));
            Assert.AreEqual(TrapSurfaceKind.FurnitureSide, TrapSurfaceOrientation.Refine(TrapSurfaceKind.FurnitureTop, Down));
        }

        [Test]
        public void 계단_문_대형오브젝트_None은_그대로다()
        {
            // 계단은 설치 제외라 갈라야 할 이유가 없고, 문·대형 오브젝트는 면이 아니라 정체가 분류를 정한다.
            Assert.AreEqual(TrapSurfaceKind.Stairs, TrapSurfaceOrientation.Refine(TrapSurfaceKind.Stairs, Up));
            Assert.AreEqual(TrapSurfaceKind.Door, TrapSurfaceOrientation.Refine(TrapSurfaceKind.Door, Side));
            Assert.AreEqual(TrapSurfaceKind.LargeMovableObject,
                TrapSurfaceOrientation.Refine(TrapSurfaceKind.LargeMovableObject, Up));
            Assert.AreEqual(TrapSurfaceKind.None, TrapSurfaceOrientation.Refine(TrapSurfaceKind.None, Up));
        }

        [Test]
        public void 조합값은_손대지_않는다()
        {
            // 맵이 한 오브젝트에 여러 분류를 적었다면 그것은 우리가 해석할 대상이 아니다.
            const TrapSurfaceKind combo = TrapSurfaceKind.Floor | TrapSurfaceKind.Stairs;
            Assert.AreEqual(combo, TrapSurfaceOrientation.Refine(combo, Up));
        }

        [Test]
        public void 법선이_없으면_표시를_그대로_돌려준다()
        {
            Assert.AreEqual(TrapSurfaceKind.Floor, TrapSurfaceOrientation.Refine(TrapSurfaceKind.Floor, Vector3.zero));
        }

        [Test]
        public void 바나나가_천장에_붙지_않는다()
        {
            // 이 수정이 실제로 막는 것 — 바나나·슬라임의 허용 표면은 Floor 하나다.
            TrapSurfaceKind ceiling = TrapSurfaceOrientation.Refine(TrapSurfaceKind.Floor, Down);

            Assert.IsFalse((TrapSurfaceKind.Floor & ceiling) != 0, "천장이 Floor로 통과하면 안 된다.");
        }
    }
}
