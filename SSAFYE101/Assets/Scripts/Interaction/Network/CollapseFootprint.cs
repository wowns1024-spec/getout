using System.Collections.Generic;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // <b>구멍 하나가 덮는 타일들.</b> 발자국(정사각 상자) 안에 <b>중심</b>이 든 바닥 타일을 모은다.
    //
    // 왜 필요한가. 예전에는 밟은 타일 하나를 그대로 껐다. 그러면 구멍 크기가 맵이 어떻게 깔렸는지에
    // 달린다 — 실측(2026-09-18) 지하는 타일이 2m 라 2m 구멍, 1·2층은 4m 라 4m 구멍이 났다. 같은
    // 함정인데 층마다 두 배 차이였다. 맵을 2m 격자로 쪼갠 뒤로는 타일 크기가 구멍을 정하지 않고
    // 발자국 값이 정한다(InteractionLedgerContext.CollapseFootprintMeters).
    //
    // <b>겹침이 아니라 중심으로 가른다.</b> 경계에 걸친 이웃까지 넣으면 구멍이 발자국보다 커지고,
    // 타일 크기가 조금씩 다른 맵에서는 그 초과분이 자리마다 달라진다.
    //
    // <b>상자는 밟은 타일의 모서리에 붙인다</b> — 함정 자리에 중심을 두면 이웃 타일의 중심이 상자
    // 경계에 정확히 걸려(2m 타일·발자국 4m 이면 ±2.0) 묶음이 한 장이 되기도 아홉 장이 되기도 했다.
    // 밟은 쪽으로 붙이면 언제나 축마다 두 장씩 잡히고, 밟은 타일은 항상 그 안에 든다.
    public static class CollapseFootprint
    {
        // <b>넉넉히 둔다.</b> 4×4 구멍이면 상자가 8m 를 덮어 가구·벽·잔해까지 전부 걸린다 —
        // 포화되면 타일 몇 장이 조용히 빠져 구멍이 반쪽만 꺼진다. 설치 간격 검사에서 64 가
        // 포화돼 겹설치가 새던 것과 같은 자리다(2026-09-20).
        private static readonly Collider[] Hits = new Collider[256];

        // 타일로 인정하는 분류 — 설치가 본 것과 같다(TrapSiteProbe.IsTileKind 와 같은 문법).
        private static bool IsTileKind(TrapSurfaceKind kind) =>
            kind == TrapSurfaceKind.Floor || kind == TrapSurfaceKind.FurnitureTop;

        /// <summary>
        /// <b>호스트가 정한 구멍 경계 안의 타일들.</b> 앵커도 발자국도 다시 고르지 않는다 —
        /// 상자를 그대로 받아 그 안에 중심이 든 타일만 모은다.
        ///
        /// <para>
        /// <b>왜 따로 두는가.</b> <see cref="Collect"/> 는 밟은 타일과 밟은 자리로 상자를 만드는데,
        /// 그 계산이 피어마다 달라질 수 있다 — 붕괴는 타일 콜라이더를 끄면서 물리 씬을 바꾸므로,
        /// 구멍이 인접하면 <b>먼저 적용된 쪽이 공유 타일을 가져간다.</b> 호스트는 틱에서, 클라이언트는
        /// Render 에서 적용하므로 그 순서가 같다는 보장이 없고, 그러면 같은 함정이 피어마다 다른
        /// 묶음을 차지해 <b>잔해 아트의 크기와 자리가 갈린다</b>(2026-09-20 두 창 실측: 같은 틱
        /// 00:54 에 널빤지 배치가 서로 달랐다).
        /// </para>
        ///
        /// <para>
        /// 그래서 무엇이 꺼질지는 호스트만 정하고, 나머지 피어는 그 결론(상자)을 받아 여기로 들어온다.
        /// </para>
        /// </summary>
        public static Collider[] CollectInBounds(PhysicsScene physics, Bounds hole, float maxTileSpan)
        {
            var kept = new List<Collider>();
            int count = PhysicsBufferWatch.Check(physics.OverlapBox(hole.center, hole.extents + new Vector3(0.01f, 0.01f, 0.01f), Hits,
                Quaternion.identity, ~0, QueryTriggerInteraction.Ignore), 256, "붕괴 발자국 타일 수집");
            for (int i = 0; i < count; i++)
            {
                Collider candidate = Hits[i];
                if (candidate == null || candidate.isTrigger)
                {
                    continue;
                }
                if (!IsTileKind(TrapSurfaceOrientation.Refine(TrapSurface.Resolve(candidate), Vector3.up)))
                {
                    continue;
                }
                Bounds b = candidate.bounds;
                if (b.size.x > maxTileSpan || b.size.z > maxTileSpan)
                {
                    continue;
                }
                // 구멍은 타일 윗면끼리 같은 높이의 묶음이다 — 위층·아래층이 상자에 걸쳐도 넣지 않는다.
                if (Mathf.Abs(b.max.y - hole.max.y) > 0.2f)
                {
                    continue;
                }
                if (Mathf.Abs(b.center.x - hole.center.x) > hole.extents.x + 0.01f
                    || Mathf.Abs(b.center.z - hole.center.z) > hole.extents.z + 0.01f)
                {
                    continue;
                }
                kept.Add(candidate);
            }
            return kept.ToArray();
        }

        /// <summary>
        /// 발자국 안의 타일들. <paramref name="anchor"/> 는 항상 포함된다 — 밟은 타일이 빠지는 일은 없어야 한다.
        ///
        /// <para><b>호스트만 부른다.</b> 나머지 피어는 <see cref="CollectInBounds"/> 로 결론을 받는다.</para>
        /// </summary>
        /// <param name="centerXZ">발자국 중심(월드). y 는 무시하고 anchor 높이를 쓴다.</param>
        /// <param name="footprintMeters">발자국 한 변. 0 이하면 anchor 하나만 돌려준다.</param>
        public static Collider[] Collect(
            PhysicsScene physics, Collider anchor, Vector3 centerXZ, float footprintMeters, float maxTileSpan)
        {
            var kept = new List<Collider>();
            if (anchor != null)
            {
                kept.Add(anchor);
            }
            if (anchor == null || footprintMeters <= 0f)
            {
                return kept.ToArray();
            }

            Bounds anchorBounds = anchor.bounds;

            // <b>상자를 밟은 타일의 모서리에 맞춘다.</b>
            //
            // 함정 자리에 그대로 중심을 두면 이웃 타일의 중심이 상자 경계에 정확히 걸린다 — 2m 타일에
            // 발자국 4m 면 이웃 중심이 ±2.0 이라, 부동소수점에 따라 들어오기도 하고 빠지기도 해서
            // 꺼지는 묶음이 타일 한 장이 되기도 아홉 장이 되기도 했다. 크기가 들쭉날쭉하니 테두리
            // 아트가 맞을 수가 없었다(사용자 지적 2026-09-18).
            //
            // 그래서 <b>밟은 타일의 어느 쪽에 서 있었는지</b>로 상자를 한쪽에 붙인다. 발자국 4m 에
            // 2m 타일이면 축마다 정확히 두 장씩, 언제나 2×2 = 네 장이 잡힌다.
            //
            // <b>구멍이 밟은 자리에서 반 타일 치우치는 것은 이 정렬의 대가다.</b> 고스트도 같은 묶음
            // 경계를 받아 그 자리에 그리므로(TrapPlacementPreview.TileCenter) 보이는 것과 꺼지는 것은
            // 어긋나지 않는다 — 가운데 정렬로 되돌리려면 이웃 중심이 경계에 걸리지 않는 발자국
            // (2m 격자에서 6m = 3×3)이라야 한다.
            float span = footprintMeters;
            float half = span * 0.5f;
            // <b>벽을 가로지르는 쪽은 피한다</b>(사용자 실기 2026-09-28 "바닥붕괴가 안 깔리는 곳이 있다"). 호출자가 타일 중심을
            // 넘기면 위 규칙은 언제나 +x·+z 쪽으로 붙는데, 그쪽 이웃이 벽 너머 방이면 구멍이 벽 밑을 지나 설치가 거부됐다
            // (TrapWouldUndermineWall). 네 방향 조합을 <b>정해진 순서</b>로 보고 벽이 없는 첫 조합을 쓴다 — 미리보기·확정·
            // 실제 붕괴가 같은 앵커·같은 벽으로 같은 답을 내므로 어긋나지 않는다. 전부 벽에 걸리면 원래 쪽으로 간다.
            bool preferMaxX = centerXZ.x >= anchorBounds.center.x;
            bool preferMaxZ = centerXZ.z >= anchorBounds.center.z;
            float minX = 0f, minZ = 0f;
            bool chosen = false;
            for (int attempt = 0; attempt < 4 && !chosen; attempt++)
            {
                bool towardMaxX = (attempt & 1) == 0 ? preferMaxX : !preferMaxX;
                bool towardMaxZ = (attempt & 2) == 0 ? preferMaxZ : !preferMaxZ;
                float tryMinX = towardMaxX ? anchorBounds.min.x : anchorBounds.max.x - span;
                float tryMinZ = towardMaxZ ? anchorBounds.min.z : anchorBounds.max.z - span;
                if (attempt == 0) { minX = tryMinX; minZ = tryMinZ; }
                Vector3 tryCenter = new Vector3(tryMinX + half, anchorBounds.max.y, tryMinZ + half);
                if (!BoxCarriesWall(physics, tryCenter, half, anchorBounds.max.y))
                {
                    minX = tryMinX; minZ = tryMinZ; chosen = true;
                }
            }
            if (!chosen && (float.IsNaN(_lastNoSideLogAt.x) || Vector3.Distance(_lastNoSideLogAt, anchorBounds.center) > 1f))
            {
                _lastNoSideLogAt = anchorBounds.center;
                Debug.Log(string.Format("[TrapSite] footprint: no wall-free side at anchor {0} size {1} span={2:F1}", anchorBounds.center.ToString("F2"),
                    anchorBounds.size.ToString("F2"), span));
            }
            Vector3 center = new Vector3(minX + half, anchorBounds.center.y, minZ + half);
            // 높이는 타일 두께에 여유만 둔다 — 위층·아래층 타일까지 빨아들이면 층이 사라진다.
            float halfY = Mathf.Max(anchorBounds.extents.y, 0.05f) + 0.05f;
            // 경계에 걸린 중심이 빠지지 않게 아주 조금 키워 훑는다(판정은 아래에서 다시 한다).
            int count = PhysicsBufferWatch.Check(physics.OverlapBox(center, new Vector3(half + 0.01f, halfY, half + 0.01f), Hits,
                Quaternion.identity, ~0, QueryTriggerInteraction.Ignore), 256, "붕괴 발자국 타일 수집");

            for (int i = 0; i < count; i++)
            {
                Collider candidate = Hits[i];
                if (candidate == null || candidate == anchor || candidate.isTrigger)
                {
                    continue;
                }
                if (!IsTileKind(TrapSurfaceOrientation.Refine(TrapSurface.Resolve(candidate), Vector3.up)))
                {
                    continue;   // 분류가 없는 것(슬래브·지형)은 동반 조각 쪽이 따로 본다
                }
                Bounds b = candidate.bounds;
                if (b.size.x > maxTileSpan || b.size.z > maxTileSpan)
                {
                    continue;   // 방 하나를 덮는 바닥 — 끄면 구멍이 아니라 층이 사라진다
                }
                // 밟은 타일과 같은 높이의 것만. 계단·아래층 타일이 상자에 걸쳐 들어오는 것을 막는다.
                if (Mathf.Abs(b.max.y - anchorBounds.max.y) > 0.2f)
                {
                    continue;
                }
                // 중심이 발자국 안인가(XZ). 모서리에 붙여 두었으므로 경계에 걸리는 중심은 없지만,
                // 타일 크기가 조금씩 다른 맵이라 아주 작은 여유를 둔다.
                if (Mathf.Abs(b.center.x - center.x) > half + 0.01f || Mathf.Abs(b.center.z - center.z) > half + 0.01f)
                {
                    continue;
                }
                kept.Add(candidate);
            }
            return kept.ToArray();
        }

        // 발자국 상자 위 0.5m 에 벽(Wall 비트)이 서 있는가. 가장자리 WallEdgeMarginMeters 안쪽만 훑는다 — 타일 경계 위의 벽은
        // 두께 절반이 옆 타일에 걸치는데 그것은 "위에 서 있는" 벽이 아니다(TrapSiteProbe.HoleCarriesWall 과 같은 기준).
        private const float WallEdgeMarginMeters = 0.3f;
        private const float WallProbeHeight = 0.5f;
        private static readonly Collider[] WallHits = new Collider[256];
        private static Vector3 _lastNoSideLogAt = new Vector3(float.NaN, 0f, 0f);

        private static bool BoxCarriesWall(PhysicsScene physics, Vector3 centerOnTop, float half, float tileTop)
        {
            float inner = half - WallEdgeMarginMeters;
            if (inner <= 0f)
            {
                return false;
            }
            Vector3 center = new Vector3(centerOnTop.x, tileTop + WallProbeHeight * 0.5f, centerOnTop.z);
            int count = PhysicsBufferWatch.Check(physics.OverlapBox(center, new Vector3(inner, WallProbeHeight * 0.5f, inner), WallHits,
                Quaternion.identity, ~0, QueryTriggerInteraction.Ignore), WallHits.Length, "발자국 위 벽 검사");
            for (int i = 0; i < count; i++)
            {
                Collider other = WallHits[i];
                if (other == null || (TrapSurface.Resolve(other) & TrapSurfaceKind.Wall) == 0 || other.bounds.max.y <= tileTop + 0.02f)
                {
                    continue;
                }
                return true;
            }
            return false;
        }
    }
}
