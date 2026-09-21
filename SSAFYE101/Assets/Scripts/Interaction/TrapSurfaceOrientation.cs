using UnityEngine;

namespace GetOut.Interaction
{
    // 맞은 면의 방향으로 표면 분류를 좁힌다.
    //
    // 맵 층은 "이 오브젝트가 무엇인가"를 적는다(TrapSurface). 그런데 오브젝트 하나는 면을 여럿 가진다 —
    // 바닥 큐브는 윗면이 바닥이고, 옆면은 벽이고, 아랫면은 아래층에서 보면 천장이다. 표시 하나로는
    // 그 셋이 안 갈린다.
    //
    // 실측(2026-09-10, Game Main): 방 안에서 위로 쏘면 열에 둘은 윗층 바닥 큐브의 아랫면을 맞고,
    // 그 표시가 Floor라 천장이 바닥으로 통과했다. 바나나·슬라임은 허용 표면이 Floor 하나인데
    // 그 경로로 천장에 붙었다.
    //
    // 그래서 맵의 표시는 그대로 두고 여기서 법선으로 면을 가른다 — 맵 층에 면마다 컴포넌트를
    // 붙이게 하지 않는다("묶음마다 하나면 된다"를 깨지 않는다).
    public static class TrapSurfaceOrientation
    {
        // 45도. 수평에서 45도보다 위를 보면 바닥, 아래를 보면 천장, 그 사이는 벽.
        // 셋으로 가르는 값이라 경계를 한가운데 둔다.
        public const float UpDot = 0.7071068f;

        // 표시가 구조 표면(바닥·벽·천장)이나 가구면일 때만 좁힌다.
        // 계단·문·대형 이동 오브젝트·조합값·None은 그대로 둔다 — 그쪽은 면이 아니라
        // 물건의 정체가 분류를 정하고, 계단은 애초에 설치 제외라 갈라야 할 이유가 없다.
        public static TrapSurfaceKind Refine(TrapSurfaceKind marked, Vector3 normal)
        {
            if (normal.sqrMagnitude < 1e-6f)
            {
                return marked;
            }

            float up = normal.y;

            if (marked == TrapSurfaceKind.Floor
                || marked == TrapSurfaceKind.Wall
                || marked == TrapSurfaceKind.Ceiling)
            {
                // <b>천장이라고 표시된 것의 윗면은 바닥이 아니다.</b> 맵이 「이것은 천장」이라고
                // 밝혔으면 쓸모 있는 면은 아랫면이고, 윗면은 층과 층 사이의 죽은 공간이라 아무도
                // 딛지 못한다.
                //
                // 이 갈래가 없으면 지하 천장 슬래브(Ceiling 표시, 2026-09-20)가 위에서 볼 때 Floor 로
                // 읽혀 <b>붕괴의 타일 후보가 된다</b> — 1층 바닥판보다 5cm 위에 걸친 자리에서는
                // 슬래브가 먼저 잡혀 엉뚱한 것이 꺼진다(FloorCollapseView.TryFindTile 주석의 5곳).
                // 예전에는 슬래브가 무분류라 조용히 걸러졌던 자리다.
                if (up >= UpDot) { return marked == TrapSurfaceKind.Ceiling ? TrapSurfaceKind.Ceiling : TrapSurfaceKind.Floor; }
                if (up <= -UpDot) { return TrapSurfaceKind.Ceiling; }
                return TrapSurfaceKind.Wall;
            }

            if (marked == TrapSurfaceKind.FurnitureTop || marked == TrapSurfaceKind.FurnitureSide)
            {
                return up >= UpDot ? TrapSurfaceKind.FurnitureTop : TrapSurfaceKind.FurnitureSide;
            }

            return marked;
        }
    }
}
