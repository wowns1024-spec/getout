using GetOut.Interaction;
using NUnit.Framework;
using UnityEngine;

namespace GetOut.Interaction.Tests
{
    // 설치 미리보기의 감지 형상과 임시 원반 억제 플래그. Vector3·Quaternion 을 쓰므로 Unity EditMode 에서 돈다.
    public sealed class TrapPreviewGeometryTests
    {
        private const int PeerA = -401;
        private const int PeerB = -402;
        private static readonly Vector3 LegoTriggerCenter = new Vector3(0f, 0.3f, 0f);

        [SetUp]
        public void SetUp() => TrapPreviewFeed.ClearAll();

        [TearDown]
        public void TearDown() => TrapPreviewFeed.ClearAll();

        private static void AssertNear(Vector3 expected, Vector3 actual, string what)
        {
            Assert.Less((expected - actual).magnitude, 1e-4f, $"{what}: 기대 {expected} 실제 {actual}");
        }

        [Test]
        public void 바닥_자리의_감지_중심은_법선_방향으로_오프셋만큼_뜬다()
        {
            Vector3 position = new Vector3(3f, 0f, -2f);
            Quaternion rotation = Quaternion.identity;   // 법선 = up

            Vector3 center = TrapPlacementPreview.DetectionCenterOf(position, rotation, LegoTriggerCenter);

            AssertNear(position + Vector3.up * 0.3f, center, "바닥");
        }

        [Test]
        public void 천장_자리는_아래로_벽_자리는_옆으로_뜬다()
        {
            Vector3 position = new Vector3(0f, 3f, 0f);
            Quaternion ceiling = Quaternion.LookRotation(Vector3.forward, Vector3.down); // 법선 = down
            Quaternion wall = Quaternion.LookRotation(Vector3.up, Vector3.left);          // 법선 = left

            AssertNear(position + Vector3.down * 0.3f, TrapPlacementPreview.DetectionCenterOf(position, ceiling, LegoTriggerCenter), "천장");
            AssertNear(position + Vector3.left * 0.3f, TrapPlacementPreview.DetectionCenterOf(position, wall, LegoTriggerCenter), "벽");
        }

        [Test]
        public void 미리보기의_법선은_회전의_up이다()
        {
            Quaternion ceiling = Quaternion.LookRotation(Vector3.forward, Vector3.down);
            var preview = new TrapPlacementPreview(true, true, false, HoldDenyReason.None, TrapKind.Lego,
                Vector3.zero, ceiling, 0.54f, Vector3.down * 0.3f, true);

            AssertNear(Vector3.down, preview.SurfaceNormal, "법선");
            Assert.IsTrue(preview.DetectionFrontOnly);
            Assert.AreEqual(0.02f, TrapSurfaceSide.Tolerance, 1e-6f, "앞면 여유는 판정과 같은 상수다");
        }

        [Test]
        public void 옛_생성자는_중심을_자리로_두고_앞면_제한을_켠다()
        {
            var preview = new TrapPlacementPreview(true, true, false, HoldDenyReason.None, TrapKind.Lego,
                new Vector3(1f, 2f, 3f), Quaternion.identity, 0.5f);

            AssertNear(new Vector3(1f, 2f, 3f), preview.DetectionCenter, "중심");
            Assert.IsTrue(preview.DetectionFrontOnly);
            Assert.IsFalse(preview.HasTile, "타일 스냅을 모르는 호출부는 타일이 없다");
        }

        [Test]
        public void 붕괴_미리보기는_꺼질_타일의_발자국을_싣는다()
        {
            // 자리는 타일 윗면 중심이고, UI 는 이 사각형을 타일 위에 그린다 — 설치 자리와 뚫리는 자리가 같아 보이게.
            Vector3 tileTop = new Vector3(4f, 0f, -6f);
            Vector3 tileSize = new Vector3(3.96f, 0.2f, 3.96f);
            var preview = new TrapPlacementPreview(true, true, false, HoldDenyReason.None, TrapKind.Collapse,
                tileTop, Quaternion.identity, 0.6f, tileTop + Vector3.up * 0.3f, true, null,
                hasTile: true, tileCenter: tileTop, tileSize: tileSize);

            Assert.IsTrue(preview.HasTile);
            AssertNear(tileTop, preview.TileCenter, "타일 중심");
            AssertNear(tileSize, preview.TileSize, "타일 크기");
            AssertNear(preview.Position, preview.TileCenter, "자리 = 타일 윗면 중심");
        }

        [Test]
        public void 임시_원반_억제는_씬_핸들별이다()
        {
            Assert.IsFalse(TrapPreviewFeed.IsPlaceholderSuppressed(PeerA));

            TrapPreviewFeed.SuppressPlaceholder(PeerA, true);

            Assert.IsTrue(TrapPreviewFeed.IsPlaceholderSuppressed(PeerA));
            Assert.IsFalse(TrapPreviewFeed.IsPlaceholderSuppressed(PeerB), "다른 피어의 원반은 그대로 그린다");

            TrapPreviewFeed.SuppressPlaceholder(PeerA, false);

            Assert.IsFalse(TrapPreviewFeed.IsPlaceholderSuppressed(PeerA));
        }

        [Test]
        public void 억제는_발행값에_영향이_없다()
        {
            TrapPreviewFeed.Publish(PeerA, new TrapPlacementPreview(true, true, false, HoldDenyReason.None, TrapKind.Lego,
                Vector3.zero, Quaternion.identity, 0.54f));
            TrapPreviewFeed.SuppressPlaceholder(PeerA, true);

            Assert.IsTrue(TrapPreviewFeed.Get(PeerA).IsShown, "UI 가 그리는 동안에도 값은 계속 온다");
        }

        [Test]
        public void ClearAll은_억제도_지운다()
        {
            TrapPreviewFeed.SuppressPlaceholder(PeerA, true);

            TrapPreviewFeed.ClearAll();

            Assert.IsFalse(TrapPreviewFeed.IsPlaceholderSuppressed(PeerA));
        }
    }
}
