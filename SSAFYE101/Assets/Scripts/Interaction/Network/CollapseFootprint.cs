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
        private static readonly Collider[] Hits = new Collider[64];

        // 타일로 인정하는 분류 — 설치가 본 것과 같다(TrapSiteProbe.IsTileKind 와 같은 문법).
        private static bool IsTileKind(TrapSurfaceKind kind) =>
            kind == TrapSurfaceKind.Floor || kind == TrapSurfaceKind.FurnitureTop;

        /// <summary>
        /// 발자국 안의 타일들. <paramref name="anchor"/> 는 항상 포함된다 — 밟은 타일이 빠지는 일은 없어야 한다.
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
            float span = footprintMeters;
            float minX = centerXZ.x >= anchorBounds.center.x ? anchorBounds.min.x : anchorBounds.max.x - span;
            float minZ = centerXZ.z >= anchorBounds.center.z ? anchorBounds.min.z : anchorBounds.max.z - span;
            Vector3 center = new Vector3(minX + span * 0.5f, anchorBounds.center.y, minZ + span * 0.5f);
            float half = span * 0.5f;
            // 높이는 타일 두께에 여유만 둔다 — 위층·아래층 타일까지 빨아들이면 층이 사라진다.
            float halfY = Mathf.Max(anchorBounds.extents.y, 0.05f) + 0.05f;
            // 경계에 걸린 중심이 빠지지 않게 아주 조금 키워 훑는다(판정은 아래에서 다시 한다).
            int count = physics.OverlapBox(center, new Vector3(half + 0.01f, halfY, half + 0.01f), Hits,
                Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);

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
    }
}
