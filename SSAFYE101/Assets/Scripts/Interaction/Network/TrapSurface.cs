using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 표면 분류 표시 — 맵 층이 "이 오브젝트는 바닥/벽/계단"을 데이터로 적는 자리.
    //
    // "함정별 허용 표면을 오브젝트 이름이나 개별 조건문으로 하드코딩하지 않는다" —
    // 이름 규칙·태그가 아니라 컴포넌트로 두는 이유가 그 문장이다. 판정은 코어
    // (TrapDefinition.Allows)가 하고, 여기는 사실만 밝힌다.
    //
    // 오브젝트마다 붙일 필요는 없다. 조회가 부모를 훑으므로 방 바닥 묶음·벽 묶음처럼
    // 덩어리마다 하나면 그 아래 전부가 같은 분류를 물려받는다 — 맵에 수백 개를 붙이는
    // 대신 묶음 몇 개로 끝내라는 뜻이다. 더 안쪽에 붙이면 그쪽이 이긴다(가장 가까운
    // 부모가 답한다).
    [DisallowMultipleComponent]
    public sealed class TrapSurface : MonoBehaviour
    {
        [SerializeField] private TrapSurfaceKind _kind = TrapSurfaceKind.None;

        public TrapSurfaceKind Kind => _kind;

        // 조준 실측(레이캐스트)이 맞은 것에서 분류를 읽는 유일한 입구.
        //
        // 표시가 없으면 None을 돌려준다 — "맵 오브젝트가 자기 분류를 밝히지 않으면
        // 자동으로 설치 불가"가 그대로 성립한다(Allows가 None을 항상 거짓으로 답한다).
        // 즉 분류 누락은 조용한 허용이 아니라 조용한 거부로 떨어진다.
        public static TrapSurfaceKind Resolve(Component hit)
        {
            if (hit == null)
            {
                return TrapSurfaceKind.None;
            }
            TrapSurface surface = hit.GetComponentInParent<TrapSurface>();
            return surface != null ? surface.Kind : TrapSurfaceKind.None;
        }

        // 조준점까지 아는 자리(설치 측정)가 쓰는 입구. 표시가 있으면 그것이 답이고, 표시 없는
        // <b>지형 콜라이더</b>일 때만 TrapGroundArea(울타리 안 사각형)에 그 점을 물어 Ground 를 받는다.
        //
        // 지형만 받는 이유: 마당의 소품·도로 메시도 분류가 없지만 그것들까지 열면 "손에 들 수 있는
        // 작은 물체에는 설치할 수 없다"가 마당에서 무너진다. 도로에 깔고 싶으면 도로에 TrapSurface 를
        // 붙이는 것이 맞다(Level).
        public static TrapSurfaceKind Resolve(Component hit, Vector3 point)
        {
            TrapSurfaceKind marked = Resolve(hit);
            if (marked != TrapSurfaceKind.None || !(hit is TerrainCollider))
            {
                return marked;
            }
            return TrapGroundArea.ResolveAt(point);
        }
    }
}
