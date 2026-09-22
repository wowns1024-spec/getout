using System.Collections.Generic;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 울타리 안 마당 — 분류 표시가 없는 <b>지형(Terrain) 콜라이더</b>가 어디까지 설치 표면인지를 적는 자리.
    //
    // 지형에는 TrapSurface 를 붙이지 않는다. 지형 한 장이 1km 이고 아홉 장이 이어져 있어, 붙이는 순간
    // 울타리 밖·도둑 준비 구역·도로 너머까지 전부 설치 표면이 된다. "딱 울타리 안만"(사용자 확정
    // 2026-09-22)은 지형이 아니라 <b>영역</b>이 답해야 한다. 그래서 씬에 이 사각형을 하나 두고,
    // TrapSurface.Resolve(hit, point) 가 표시 없는 지형을 맞혔을 때만 여기에 그 점을 묻는다.
    //
    // 콜라이더를 쓰지 않는다. 트리거 상자를 두면 조준 캐스트(전 레이어, 트리거 무시)는 피하지만
    // 설치 간격·관통 검사(OverlapSphere, 트리거 포함)에 걸려 매 자리가 겹침으로 보인다. 숫자 넷이면 된다.
    //
    // 여러 개를 둘 수 있다(마당이 두 덩어리로 갈리면). 어느 하나라도 품으면 그 분류다.
    [DisallowMultipleComponent]
    public sealed class TrapGroundArea : MonoBehaviour
    {
        // 월드 좌표. 울타리 4변(PrepBoundary_FenceLine_*)의 안쪽 면으로 잰다 — 판 두께 2m 라 중심에서 1m 안.
        [SerializeField] private Vector3 _center = Vector3.zero;
        [SerializeField] private Vector3 _size = new Vector3(10f, 40f, 10f);
        [SerializeField] private TrapSurfaceKind _kind = TrapSurfaceKind.Ground;
        // <b>지면에 붙은 포장면도 지면이다</b>(사용자 지적 2026-09-22 "정문으로 들어오는 길 여긴 왜 안 깔려").
        //
        // 진입로·차도는 Terrain 이 아니라 그 위에 얹힌 메시라 분류가 없다. 분류 없는 표면 전부를 열면
        // 화분·의자 같은 소품 윗면까지 지면이 되므로, <b>지형에서 이 높이 안에 있는 면</b>만 지면으로
        // 본다 — 도로 메시는 지형 위 0.1m 안팎(실측 2026-09-22), 소품 윗면은 0.5m 를 넘는다.
        [SerializeField, Min(0f)] private float _pavementHeightBand = 0.35f;

        private static readonly List<TrapGroundArea> Active = new List<TrapGroundArea>(2);

        public Vector3 Center => _center;
        public Vector3 Size => _size;
        public TrapSurfaceKind Kind => _kind;
        public float PavementHeightBand => _pavementHeightBand;

        private void OnEnable()
        {
            if (!Active.Contains(this))
            {
                Active.Add(this);
            }
        }

        private void OnDisable()
        {
            Active.Remove(this);
        }

        public bool Contains(Vector3 point)
        {
            Vector3 d = point - _center;
            return Mathf.Abs(d.x) <= _size.x * 0.5f
                && Mathf.Abs(d.y) <= _size.y * 0.5f
                && Mathf.Abs(d.z) <= _size.z * 0.5f;
        }

        // 그 점을 품는 영역의 분류. 없으면 None — "분류를 밝히지 않으면 설치 불가"가 지형에서도 그대로다.
        public static TrapSurfaceKind ResolveAt(Vector3 point)
        {
            for (int i = 0; i < Active.Count; i++)
            {
                TrapGroundArea area = Active[i];
                if (area != null && area.Contains(point))
                {
                    return area._kind;
                }
            }
            return TrapSurfaceKind.None;
        }

        // 그 점을 품는 영역을 돌려준다(없으면 null). 포장면 판정이 영역의 높이 허용치를 읽는 데 쓴다.
        public static TrapGroundArea FindContaining(Vector3 point)
        {
            for (int i = 0; i < Active.Count; i++)
            {
                TrapGroundArea area = Active[i];
                if (area != null && area.Contains(point))
                {
                    return area;
                }
            }
            return null;
        }

        // 테스트·에디터 도구용 — 씬 로드 순서와 무관하게 직접 등록한다. OnEnable 과 같은 목록이다.
        public static void Register(TrapGroundArea area)
        {
            if (area != null && !Active.Contains(area))
            {
                Active.Add(area);
            }
        }

        public static void Unregister(TrapGroundArea area)
        {
            Active.Remove(area);
        }

        public void Configure(Vector3 center, Vector3 size, TrapSurfaceKind kind)
        {
            _center = center;
            _size = size;
            _kind = kind;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.9f, 0.3f, 0.25f);
            Gizmos.DrawCube(_center, _size);
            Gizmos.color = new Color(0.2f, 0.9f, 0.3f, 1f);
            Gizmos.DrawWireCube(_center, _size);
        }
    }
}
