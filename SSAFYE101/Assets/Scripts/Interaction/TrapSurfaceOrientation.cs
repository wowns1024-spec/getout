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

            // <b>면의 방향이 분류다.</b> 표시는 「이것은 구조 표면이다」까지만 말하고, 바닥·벽·천장
            // 중 무엇인지는 맞은 면의 법선이 정한다 — 바닥 큐브의 아랫면은 아래층에서 보면 천장이다.
            //
            // <b>조합 표시도 이 갈래를 타야 한다.</b> 같은 판이 위에서는 바닥, 아래에서는 천장인
            // 경우가 맵의 절반이라(실측 2026-09-21: 머리 위로 634번 쏴서 214곳이 위층 바닥의
            // 아랫면) 그런 판에는 Floor 와 Ceiling 을 함께 적는다. 예전 <c>==</c> 비교로는 그
            // 조합이 손대지 않은 채 나가서, 비트 AND 인 Allows 에서 윗면·아랫면 구분이 사라졌다 —
            // 바닥붕괴를 천장에 놓을 수 있었다(S15P21E101-494).
            //
            // ⚠️ <b>표시된 플래그로 결과를 제한하지 않는다</b>(2026-09-21 자기 정정). 494 를 고치며
            // "천장이라 적힌 것의 윗면은 천장으로 남긴다"를 넣었는데, 그러면 <b>Floor 로만 적힌
            // 판의 아랫면이 다시 Floor</b> 가 되어 이 파일이 애초에 막던 구멍(바나나·슬라임이
            // 천장에 붙는다)이 되살아난다. 테스트 여섯이 그것을 잡았다.
            //
            // 구조 플래그만으로 이뤄진 표시에만 적용한다. Floor|Stairs 처럼 성격이 다른 분류가
            // 섞인 조합은 면이 아니라 물건의 정체가 분류를 정하므로 그대로 둔다.
            const TrapSurfaceKind structural =
                TrapSurfaceKind.Floor | TrapSurfaceKind.Wall | TrapSurfaceKind.Ceiling;
            if (marked != TrapSurfaceKind.None && (marked & ~structural) == 0)
            {
                if (up >= UpDot)
                {
                    return TrapSurfaceKind.Floor;
                }
                if (up <= -UpDot)
                {
                    return TrapSurfaceKind.Ceiling;
                }
                return TrapSurfaceKind.Wall;
            }

            if ((marked & (TrapSurfaceKind.FurnitureTop | TrapSurfaceKind.FurnitureSide)) != 0)
            {
                return up >= UpDot ? TrapSurfaceKind.FurnitureTop : TrapSurfaceKind.FurnitureSide;
            }

            return marked;
        }
    }
}
