using NUnit.Framework;
using UnityEngine;
using GetOut.Interaction.Network;

namespace GetOut.Interaction.Tests
{
    // 울타리 안 마당 지면 — 영역이 답하고, 지형 밖·표시 있는 표면은 영역을 묻지 않는다.
    public class TrapGroundAreaTests
    {
        private GameObject _areaObject;
        private TrapGroundArea _area;

        [SetUp]
        public void SetUp()
        {
            _areaObject = new GameObject("TrapGroundArea(test)");
            _area = _areaObject.AddComponent<TrapGroundArea>();
            _area.Configure(new Vector3(-113.9f, 5f, -54.045f), new Vector3(114.8f, 40f, 98.77f), TrapSurfaceKind.Ground);
            TrapGroundArea.Register(_area);
        }

        [TearDown]
        public void TearDown()
        {
            TrapGroundArea.Unregister(_area);
            Object.DestroyImmediate(_areaObject);
        }

        [Test]
        public void 울타리_안은_Ground_밖은_None()
        {
            Assert.AreEqual(TrapSurfaceKind.Ground, TrapGroundArea.ResolveAt(new Vector3(-113.9f, 0.1f, -54f)));
            Assert.AreEqual(TrapSurfaceKind.Ground, TrapGroundArea.ResolveAt(new Vector3(-57f, 0.1f, -5f)));   // 안쪽 모서리
            Assert.AreEqual(TrapSurfaceKind.None, TrapGroundArea.ResolveAt(new Vector3(-55f, 0.1f, -54f)));   // 동쪽 판 너머
            Assert.AreEqual(TrapSurfaceKind.None, TrapGroundArea.ResolveAt(new Vector3(-113.9f, 0.1f, -3f))); // 북쪽 판 너머
            Assert.AreEqual(TrapSurfaceKind.None, TrapGroundArea.ResolveAt(new Vector3(0f, 0.1f, 0f)));
        }

        [Test]
        public void 표시_없는_지형이_아닌_콜라이더는_영역을_묻지_않는다()
        {
            GameObject box = new GameObject("crate(test)");
            try
            {
                BoxCollider collider = box.AddComponent<BoxCollider>();
                // 울타리 안 한가운데지만 지형이 아니다 — 소품은 마당에서도 설치 불가여야 한다.
                Assert.AreEqual(TrapSurfaceKind.None, TrapSurface.Resolve(collider, new Vector3(-113.9f, 0.1f, -54f)));
            }
            finally
            {
                Object.DestroyImmediate(box);
            }
        }

        [Test]
        public void 표시가_있으면_영역보다_표시가_이긴다()
        {
            GameObject floor = new GameObject("floor(test)");
            try
            {
                floor.AddComponent<TrapSurface>();
                BoxCollider collider = floor.AddComponent<BoxCollider>();
                // TrapSurface 기본 분류는 None — 표시가 붙어 있으면 None 이라도 영역을 묻지 않는다(지형이 아니므로).
                Assert.AreEqual(TrapSurfaceKind.None, TrapSurface.Resolve(collider, new Vector3(-113.9f, 0.1f, -54f)));
            }
            finally
            {
                Object.DestroyImmediate(floor);
            }
        }

        [Test]
        public void 바닥형_넷만_Ground를_받는다()
        {
            TrapSurfaceKind ground = TrapSurfaceKind.Ground;
            TrapEffect effect = TrapPlacementRuleTests.LegoDefinition().OnTrigger;
            Assert.IsTrue(new TrapDefinition(TrapKind.Lego, 0.5f, TrapSurfaceKind.Floor | ground, 1f, effect).Allows(ground));
            Assert.IsFalse(new TrapDefinition(TrapKind.Flour, 1f, TrapSurfaceKind.Ceiling, 1f, effect).Allows(ground));
            // Ground 는 Floor 가 아니다 — 실내 바닥만 받는 종류(붕괴)는 마당에서 거부된다.
            Assert.IsFalse(new TrapDefinition(TrapKind.Collapse, 0.6f, TrapSurfaceKind.Floor, 1f, effect).Allows(ground));
        }

        [Test]
        public void 지형에_붙은_포장면은_지면이고_높은_소품은_아니다()
        {
            // TerrainCollider 는 TerrainData 가 필요하다 — 편집 모드에서 임시로 만든다.
            var data = new TerrainData();
            data.heightmapResolution = 33;
            data.size = new Vector3(200f, 1f, 200f);
            GameObject terrain = Terrain.CreateTerrainGameObject(data);
            terrain.transform.position = new Vector3(-213.9f, 0f, -154.045f);   // 영역 중심 (-113.9, -54.045) 을 덮게
            GameObject pavement = new GameObject("pavement(test)");
            GameObject crate = new GameObject("crate(test)");
            try
            {
                BoxCollider road = pavement.AddComponent<BoxCollider>();
                pavement.transform.position = new Vector3(-113.9f, 0.05f, -54f);
                road.size = new Vector3(4f, 0.1f, 4f);                          // 윗면 y=0.10 — 지형에서 0.1
                BoxCollider top = crate.AddComponent<BoxCollider>();
                crate.transform.position = new Vector3(-100f, 0.5f, -54f);
                top.size = new Vector3(1f, 1f, 1f);                             // 윗면 y=1.0 — 지형에서 1.0
                Physics.SyncTransforms();
                Assert.AreEqual(TrapSurfaceKind.Ground, TrapSurface.Resolve(road, new Vector3(-113.9f, 0.10f, -54f)));
                Assert.AreEqual(TrapSurfaceKind.None, TrapSurface.Resolve(top, new Vector3(-100f, 1.0f, -54f)));
            }
            finally
            {
                Object.DestroyImmediate(crate);
                Object.DestroyImmediate(pavement);
                Object.DestroyImmediate(terrain);
                Object.DestroyImmediate(data);
            }
        }
    }
}
