using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 떨어지는 함정의 감지 기둥 — 천장에서 아래 바닥까지 내려온다.
    //
    // 천장에 붙은 구 하나로는 층고가 높은 자리에서 도둑 머리에 닿지 않는다. 실측
    // (Game Main, 2026-09-12) 천장 아래 사람이 지나갈 수 있는 488곳의 층고가 최저
    // 1.12m, 최고 5.04m, 평균 3.79m였고, 그 중 197곳에서 구가 닿지 않았다. 놓을 수는
    // 있는데 절대 안 터지는 자리가 40%였다.
    //
    // 포대는 <b>떨어지는</b> 물건이라 닿아야 할 이유가 없다 — 아래를 지나면 떨어진다
    // (사용자 확정 2026-09-12). 그래서 감지를 자리에 고정된 구가 아니라 바닥까지
    // 이어지는 기둥으로 둔다.
    //
    // <b>루트의 구는 그대로 둔다.</b> 설치 미리보기 원반·함정 간 간격·관통 검사가
    // 프리팹의 SphereCollider 반경을 읽는 계약이라(사용자 결정 2026-09-07) 그것을
    // 바꾸면 설치 판정이 같이 흔들린다. 기둥은 자식으로 더한다 — 루트에 Rigidbody가
    // 있으므로 자식 트리거의 겹침도 루트의 OnTriggerStay로 올라온다(합성 콜라이더).
    //
    // 길이는 각 피어가 스스로 잰다. 씬 지오메트리가 모든 피어에서 같으므로 같은 답이
    // 나오고, 복제할 것이 늘지 않는다(FloorCollapseView가 타일을 찾는 것과 같은 문법).
    [RequireComponent(typeof(NetworkPlacedTrapAuthority))]
    public sealed class FlourFallColumn : NetworkBehaviour
    {
        // 기둥. 비워두면 스폰 시 만들어 붙인다.
        [SerializeField] private CapsuleCollider _column;
        // 구름·헤일로를 묶은 자리. 층고에 맞춰 같이 내린다 — 천장에 매달린 구름은
        // 높은 천장에서 사람 머리 위에 떠 아무것도 가리지 못한다.
        [SerializeField] private Transform _cloudRoot;

        // 기둥의 굵기. 루트 구와 같게 두어 "미리보기에 보이는 굵기"와 실제가 맞는다.
        [SerializeField] private float _columnRadius = 0.9f;
        // 아래 바닥을 찾는 사거리. 실측 최고 층고가 5m라 넉넉히 잡는다.
        [SerializeField] private float _floorProbeRange = 14f;
        // 바닥에서 이만큼 띄운 곳에서 기둥을 끝낸다 — 바닥 콜라이더와 겹쳐 놓으면
        // 바닥 자체를 계속 겹침으로 보고할 이유가 없는데도 접점이 생긴다.
        [SerializeField] private float _floorClearance = 0.15f;
        // 바닥을 못 찾았을 때(허공에 설치) 쓰는 길이.
        [SerializeField] private float _fallbackLength = 3f;
        // 구름 중심을 아래 바닥에서 이만큼 띄운다. 사람 가슴 높이.
        [SerializeField] private float _cloudHeightAboveFloor = 1.3f;
        // 떨어진 자루가 터지는 높이. 사람 머리 — 위에서 떨어진 물건이 사람에게 닿는 곳이다.
        // 구름 중심(가슴)과 다른 값인 것이 맞다. 구름은 선 자리이고 이것은 부딪히는 자리다.
        [SerializeField] private float _impactHeightAboveFloor = 1.7f;

        // 자루가 터지는 지점(월드). 낙하 연출이 도착점으로 읽는다.
        public Vector3 ImpactPoint { get; private set; }

        public override void Spawned()
        {
            float drop = MeasureDrop();
            EnsureColumn();
            ApplyColumn(drop);
            LowerCloud(drop);
            ImpactPoint = PointAbove(drop, _impactHeightAboveFloor);
        }

        // 바닥에서 이만큼 띄운 자리. 층고가 그보다 낮으면(기어다니는 공간) 천장 바로 아래다.
        private Vector3 PointAbove(float drop, float height)
        {
            float h = Mathf.Min(height, Mathf.Max(0.1f, drop - 0.1f));
            return transform.position + Vector3.down * (drop - h);
        }

        // 함정 자리에서 아래로 재 바닥까지의 거리. 천장 함정이라 로컬 up이 아래를 보지만
        // 기둥은 월드 아래로 내려가야 하므로 월드 축으로 잰다 — 기울어진 천장에서도
        // 사람이 서는 바닥은 수평이다.
        private float MeasureDrop()
        {
            Vector3 origin = transform.position + Vector3.down * 0.05f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, _floorProbeRange, ~0,
                    QueryTriggerInteraction.Ignore))
            {
                return Mathf.Max(0.2f, hit.distance + 0.05f);
            }
            return _fallbackLength;
        }

        private void EnsureColumn()
        {
            if (_column != null)
            {
                return;
            }
            var go = new GameObject("FallColumn");
            go.transform.SetParent(transform, false);
            _column = go.AddComponent<CapsuleCollider>();
            _column.isTrigger = true;
        }

        private void ApplyColumn(float drop)
        {
            if (_column == null)
            {
                return;
            }
            float length = Mathf.Max(0.2f, drop - _floorClearance);
            // 기둥은 월드 아래로 선다. 부모가 표면 법선으로 정렬돼 있으므로(천장이면
            // 로컬 up이 아래) 로컬로 두면 기울어진 면에서 기둥이 비스듬해진다.
            _column.transform.rotation = Quaternion.identity;
            _column.transform.position = transform.position + Vector3.down * (length * 0.5f);
            _column.direction = 1;              // 로컬 Y — 회전을 항등으로 뒀으므로 월드 Y다
            _column.radius = _columnRadius;
            _column.height = Mathf.Max(length, _columnRadius * 2f);
            _column.center = Vector3.zero;
        }

        private void LowerCloud(float drop)
        {
            if (_cloudRoot == null)
            {
                return;
            }
            _cloudRoot.position = PointAbove(drop, _cloudHeightAboveFloor);
            _cloudRoot.rotation = Quaternion.identity;
        }
    }
}
