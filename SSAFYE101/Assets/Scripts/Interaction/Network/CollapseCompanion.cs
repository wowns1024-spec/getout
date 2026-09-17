using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 타일과 <b>함께 꺼지는 조각</b> — 바닥 타일 바로 아래 겹쳐 깔린 얇은 무분류 콜라이더. 지하 천장 슬래브가
    // 타일 크기로 쪼개진 조각이 이것이다.
    //
    // 왜 필요한가. 지하 천장 슬래브가 1층 타일 0.3m 아래에 깔려 있어, 설치 낙차 검사(TrapSiteProbe.HasSpaceBelow)는
    // 그 슬래브를 "떨어질 곳"으로 보고 2m 미만이라 거부하고, 붕괴 표시(FloorCollapseView)는 타일만 끄니 슬래브가
    // 남아 떨어지지 않는다. 지하 위 1층에는 붕괴 자리가 하나도 없다. 슬래브를 타일 크기로 쪼개 두면(맵 작업)
    // 그 조각을 타일과 한 몸으로 보아 낙차는 그 밑까지 재고, 꺼질 때는 같이 끈다.
    //
    // <b>두 곳이 같은 술어를 쓴다.</b> 설치가 보는 눈과 붕괴가 보는 눈이 다르면 "설치는 됐는데 안 떨어진다" 또는
    // "떨어질 수 있는데 설치가 거부된다"가 생긴다 — 09-14 의 10cm 낙하가 그 종류였다.
    //
    // 조각의 조건: 분류(TrapSurface)가 없고, 한 변이 타일 상한(6m) 이하이고, 윗면이 타일 윗면보다 아래이며
    // 타일 아랫면에서 MaxGapMeters 안에 있고, 중심이 타일의 발자국(XZ) 안이다. 큰 슬래브 한 장(25.9×50m)은
    // 한 변 조건에서 걸러져 지금과 같이 "떨어질 곳"으로 남는다 — 맵이 쪼개기 전까지 아무것도 바뀌지 않는다.
    public static class CollapseCompanion
    {
        // 타일 한 변 상한 — FloorCollapseView._maxTileSpan 의 기본값과 같다(실측 타일 1.96~4.05m, 방바닥 12m 이상).
        public const float DefaultMaxSpanMeters = 6f;

        // 타일 아랫면에서 조각 윗면까지 허용하는 틈. 실측 0.075m(타일 -0.2, 조각 윗면 -0.275)에 여유를 둔 값이고,
        // 한 층(3.5m) 아래 바닥과는 멀리 떨어져 있다.
        public const float MaxGapMeters = 0.5f;

        // 조각 윗면이 타일 윗면과 같거나 위면 조각이 아니라 이웃 바닥이다.
        private const float TopTolerance = 0.02f;

        public static bool IsCompanion(Collider candidate, Collider tile, float maxSpanMeters)
        {
            if (candidate == null || tile == null || candidate == tile || candidate.isTrigger)
            {
                return false;
            }
            if (TrapSurface.Resolve(candidate) != TrapSurfaceKind.None)
            {
                return false;   // 분류가 있으면 그것은 다른 바닥·가구다 — 함께 꺼지지 않는다
            }
            Bounds piece = candidate.bounds;
            Bounds floor = tile.bounds;
            if (piece.size.x > maxSpanMeters || piece.size.z > maxSpanMeters)
            {
                return false;   // 방 하나를 덮는 슬래브 — 끄면 층이 사라진다
            }
            if (piece.max.y > floor.max.y - TopTolerance)
            {
                return false;   // 타일 윗면보다 높다 — 위에 놓인 것이다
            }
            if (piece.max.y < floor.min.y - MaxGapMeters)
            {
                return false;   // 너무 아래 — 아래층이다
            }
            return piece.center.x >= floor.min.x && piece.center.x <= floor.max.x
                && piece.center.z >= floor.min.z && piece.center.z <= floor.max.z;
        }
    }
}
