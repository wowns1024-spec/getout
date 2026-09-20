using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 바닥 타일 한 장을 <b>보이게/안 보이게</b> 하는 공용 조각 — 붕괴(FloorCollapseView)와 바운스 패드의 천장
    // 구멍(BounceCeilingView)이 같은 규칙으로 타일을 가린다. 두 곳이 다르면 한쪽은 무늬 판이 남고 한쪽은
    // 되살아나는 식으로 어긋난다.
    public static class FloorTileVisual
    {
        // 무늬 판은 타일 윗면·아랫면에 딱 붙어 있어 경계를 조금이라도 넘으면 걸러진다.
        private const float TileRendererMargin = 0.1f;

        // 꺼야 할 바닥 렌더러 전부.
        //
        // <b>콜라이더가 붙은 오브젝트만 보면 안 된다.</b> 맵의 바닥 한 장은 형제 여럿으로 되어 있고 콜라이더는
        // 그중 하나에만 붙는다 — 실측(2026-09-13) floor_006_Cube 는 [Visual(두께 0.2m 큐브, 콜라이더는 여기) +
        // FloorPattern_Top + FloorPattern_Bottom] 셋이다. 그래서 구멍은 뚫려 떨어지는데 무늬 판 두 장이 남아
        // <b>바닥이 멀쩡해 보였다</b>.
        //
        // 형제를 가르는 기준은 구조가 아니라 <b>부피</b>다. 같은 묶음 아래 놓인 탁자·소품까지 지우면 안 되므로,
        // 꺼진 타일의 경계 안에 들어오는 것만 고른다. 맵이 바닥을 몇 장으로 쪼개 두든 그 규칙은 그대로 성립한다.
        //
        // tileBounds 는 <b>끄기 전에</b> 잰 값이어야 한다 — 꺼진 콜라이더의 bounds 는 (0,0,0) 이다.
        public static Renderer[] CollectRenderers(Collider tile, Bounds tileBounds)
        {
            if (tile == null)
            {
                return System.Array.Empty<Renderer>();
            }
            Transform group = tile.transform.parent != null ? tile.transform.parent : tile.transform;
            Bounds room = tileBounds;
            room.Expand(TileRendererMargin);
            var kept = new List<Renderer>();
            foreach (Renderer renderer in group.GetComponentsInChildren<Renderer>(includeInactive: false))
            {
                if (renderer.transform.IsChildOf(tile.transform)
                    || room.Contains(renderer.bounds.min) && room.Contains(renderer.bounds.max))
                {
                    kept.Add(renderer);
                }
            }
            return kept.ToArray();
        }

        // 타일을 보이게/안 보이게.
        //
        // <b>Renderer.enabled 를 쓰면 혼자서는 못 이긴다.</b> 멀티피어에서는 씬의 렌더러마다 Fusion 이
        // RunnerVisibilityLink 를 붙여 "이 러너에게 보일 것인가"를 자기가 관리하는데, 가시성이 다시 평가될
        // 때마다(오브젝트 스폰·러너 추가 등) 링크가 자기 DefaultState 를 렌더러에 도로 써 넣는다. 그래서 구멍을
        // 뚫어 놓고 다른 함정 하나만 더 깔아도 바닥이 되살아났다 — 2026-09-13 플레이의 "씬에 있는 바닥은 안
        // 사라지네"가 이것이다. 링크가 있으면 링크에게 말한다(DefaultState 까지 바꿔야 재평가를 견딘다).
        public static void SetVisible(Renderer[] renderers, bool visible)
        {
            if (renderers == null)
            {
                return;
            }
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null)
                {
                    continue;
                }
                RunnerVisibilityLink link = renderer.GetComponent<RunnerVisibilityLink>();
                if (link != null)
                {
                    link.DefaultState = visible;
                    link.SetEnabled(visible);
                    continue;
                }
                renderer.enabled = visible;
            }
        }
    }
}
