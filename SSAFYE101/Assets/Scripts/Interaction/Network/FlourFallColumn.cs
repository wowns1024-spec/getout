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
    public sealed class FlourFallColumn : NetworkBehaviour, ITrapImpactDelay
    {
        // 기둥. 비워두면 스폰 시 만들어 붙인다.
        [SerializeField] private CapsuleCollider _column;
        // 구름·헤일로를 묶은 자리. 층고에 맞춰 같이 내린다 — 천장에 매달린 구름은
        // 높은 천장에서 사람 머리 위에 떠 아무것도 가리지 못한다.
        [SerializeField] private Transform _cloudRoot;

        // 기둥의 굵기. 루트 구와 같게 두어 "미리보기에 보이는 굵기"와 실제가 맞는다.
        // <b>보이는 자루와 같은 크기로 맞춘 값.</b> 걸리는 것은 이 반경이 아니라 여기에 사람
        // 캡슐 반지름(0.500m 실측)이 더해진 <b>1.145m</b> 다 — 물리는 두 형상의 표면이 닿는
        // 순간을 겹침으로 치기 때문이다. 자루 반지름도 1.145m 라 둘이 같다.
        //
        // <b>자루 치수는 Renderer.bounds 로 재면 안 된다.</b> 자루 메시는 기울어 있어
        // (로컬 회전 17.2, 357.8, 129.8) 유니티가 로컬 경계 상자를 회전시킨 AABB 를 돌려주는데,
        // 실측(2026-09-14) 그 값이 높이 2.40m 라고 한 자리에서 <b>실제 버텍스는 0.861m</b> 였다.
        // 그 차이만큼 자루가 천장에서 떨어져 공중에 떠 있었다. 버텍스를 직접 훑어 잰다.
        //
        // 자루 크기를 정한 것은 천장고다(팀 결정 2026-09-14). 실측 4.40m 에서 자루 아랫면이
        // 사람 키 2.00m 위에서 끝나려면 매달 길이가 2.40m 뿐이다.
        //
        // <b>밧줄은 자루 몸통을 감는 띠다.</b> 늘어진 줄로 보고 천장 → 밧줄 → 자루로 세로로
        // 쌓았더니 자루가 공중에 뜬 것처럼 보였다(2026-09-14). 메시를 층으로 잘라 재면 밧줄은
        // 위아래 반지름이 0.207~0.259 로 고른 <b>띠</b>이고 천장으로 올라가는 가닥이 없다.
        // 아트 원본에서 밧줄은 자루 폭의 0.659배다 — <b>자루보다 가늘다.</b> 원본 크기에서는
        // 자루가 기울어 목 쪽이 좁아 그 띠가 밖으로 보이지만, 3배로 키우면 자루 배가 반경
        // 1.145m 로 부풀어 띠(0.794m)가 통째로 묻힌다(실측 2026-09-14: 높이 3.8~4.3 전 구간
        // 묻힘). 상대 배치를 그대로 배율하면 안 되고, <b>띠는 자루가 가장 굵은 높이에서 그보다
        // 굵어야</b> 감싸는 그림이 나온다. 지금은 자루 최대 반경 + 0.07m 로 두고 그 높이에
        // 중심을 맞춘다 — 띠가 덮는 12칸 전부가 자루 밖으로 나온다.
        //
        // <b>매다는 것은 천장 속에 박아서 한다.</b> 이 자루에는 천장에 거는 부품이 없고, 아트
        // 원본도 자루 높이의 38%를 천장 위로 올려 두는 짜임이었다. 그런데 우리 천장 슬래브는
        // 0.2m 라 38%(0.91m)를 그대로 쓰면 윗층 바닥을 뚫고 나온다 — 슬래브 안에서만, 0.15m 만
        // 박는다. 기울어진 메시라 꼭대기를 천장에 딱 맞추면 모서리 한 점만 닿아 떠 보인다.
        //
        // 0.9 였을 때는 실효가 1.4m 라 자루 반지름(0.44m)의 세 배였다 — 도둑이 보기에 한참
        // 비껴 지나갔는데 터졌다("밀가루 테두리에 닿이니까 발동함"). 실측으로 맞춘 경계
        // (2026-09-13): 축에서 1.05m 는 안 터지고 0.70m 는 터진다.
        [SerializeField] private float _columnRadius = 0.645f;
        // 아래 바닥을 찾는 사거리. 실측 최고 층고가 5m라 넉넉히 잡는다.
        [SerializeField] private float _floorProbeRange = 14f;
        // 바닥에서 이만큼 띄운 곳에서 기둥을 끝낸다 — 바닥 콜라이더와 겹쳐 놓으면
        // 바닥 자체를 계속 겹침으로 보고할 이유가 없는데도 접점이 생긴다.
        [SerializeField] private float _floorClearance = 0.15f;
        // 바닥을 못 찾았을 때(허공에 설치) 쓰는 길이.
        [SerializeField] private float _fallbackLength = 3f;
        // 구름 중심을 아래 바닥에서 이만큼 띄운다. 사람 가슴 높이.
        [SerializeField] private float _cloudHeightAboveFloor = 1.3f;
        // 떨어진 자루가 터지는 높이. <b>사람 머리</b>다. 층고와 무관하다 — 머리는 천장이
        // 높든 낮든 같은 높이에 있다.
        //
        // 한 번 바닥(0.15m)으로 내렸다가 되돌렸다. 내린 이유는 "떨어지는 동안 도둑이 3~4m를
        // 가 아무도 없는 허공에서 터진다"였는데, 걸린 순간 1초 행동 불가가 걸리게 되면서
        // 그 전제가 사라졌다 — 낙하가 가장 긴 자리(층고 5.04m)도 0.83초라 <b>도둑은 자루가
        // 닿을 때까지 반드시 그 자리에 있다.</b> 그러면 머리에 얹히는 그림이 맞다.
        //
        // 시야를 가리는 것은 여전히 구름이고 그 중심은 가슴 높이다 — 터지는 자리와 서는
        // 자리가 다른 것이 맞다.
        [SerializeField] private float _impactHeightAboveFloor = 1.7f;
        // 낙하 가속도. 시간을 고정하지 않고 거리에서 뽑는다 — 고정하면 층고가 높을수록
        // 빨라져 5m 천장에서 22m/s로 꽂힌다. 천장이 높을수록 느리게 떨어지는 것이
        // 이 함정 군의 축("공간의 치수가 곧 위력")이다.
        [SerializeField] private float _fallGravity = 9.81f;
        // 아무리 높아도 이보다 오래 끌지 않는다. 허공에 설치된 경우의 안전망이다.
        [SerializeField] private float _maxFallSeconds = 1.2f;

        // 자루가 터지는 지점(월드). 낙하 연출이 도착점으로 읽는다.
        public Vector3 ImpactPoint { get; private set; }

        // 발동에서 명중까지 — 자루가 떨어지는 데 걸리는 시간. 연출과 판정이 같은 값을 써야
        // 자루가 닿는 순간에 피해가 들어간다.
        public float FallSeconds { get; private set; }

        public float ImpactDelaySeconds => FallSeconds;

        public override void Spawned()
        {
            float drop = MeasureDrop();
            EnsureColumn();
            ApplyColumn(drop);
            LowerCloud(drop);
            ImpactPoint = PointAbove(drop, _impactHeightAboveFloor);
            FallSeconds = MeasureFall();
        }

        // d = ½gt² 를 뒤집는다. 낙하 연출의 가속 곡선(k²)이 그대로 이 식이다.
        private float MeasureFall()
        {
            float distance = Vector3.Distance(transform.position, ImpactPoint);
            if (distance <= 0.01f || _fallGravity <= 0f)
            {
                return 0f;
            }
            return Mathf.Min(_maxFallSeconds, Mathf.Sqrt(2f * distance / _fallGravity));
        }

        // 바닥에서 이만큼 띄운 자리. 층고가 그보다 낮으면(기어다니는 공간) 천장 바로 아래다.
        private Vector3 PointAbove(float drop, float height)
        {
            float h = Mathf.Min(height, Mathf.Max(0.1f, drop - 0.1f));
            return transform.position + Vector3.down * (drop - h);
        }

        // 함정 자리에서 아래로 재 <b>바닥</b>까지의 거리. 천장 함정이라 로컬 up이 아래를 보지만
        // 기둥은 월드 아래로 내려가야 하므로 월드 축으로 잰다 — 기울어진 천장에서도
        // 사람이 서는 바닥은 수평이다.
        //
        // <b>사람과 실물은 세지 않는다.</b> 천장에 설치한 직후 설치자는 반드시 그 아래에 서
        // 있으므로, 걸러내지 않으면 층고가 아니라 "설치자 머리까지의 거리"가 잡힌다 — 실측
        // (2026-09-13) 층고 3.56m 자리에서 낙하가 0.14초로 나왔고 자루가 천장 바로 아래
        // (바닥 위 3.46m)에서 터졌다. 걸러낸 뒤 같은 자리에서 0.616초 · 바닥 위 1.70m.
        // 값이 설치 순간에 정해지므로 화면에서는 "높은 천장인데 안 떨어진다"로만 보인다.
        // 바닥은 고정 지형이고 사람·함정·장비는 전부 NetworkObject 아래에 있다.
        // --- 미리보기가 같은 답을 내야 해서 공개하는 것들(422) ---
        //
        // 기둥 길이는 설치 순간의 층고로 정해진다. 끌 때 보여 주는 감지 범위도 같은 값이어야 하는데,
        // 계산을 두 곳에 베끼면 그림과 실물이 조용히 어기거다 — 한 자리에 둔다.
        public float ColumnRadius => _columnRadius;
        public float FloorClearance => _floorClearance;
        public float FloorProbeRange => _floorProbeRange;
        public float FallbackLength => _fallbackLength;

        public static float ColumnLengthOf(float drop, float clearance) => Mathf.Max(0.2f, drop - clearance);

        // 기둥은 월드 아래로 선다 — 자리에서 길이의 반만큼 내려온 지점이 중심이다.
        public static Vector3 ColumnCenterOf(Vector3 position, float length) => position + Vector3.down * (length * 0.5f);

        // 유니티 CapsuleCollider 규약 — 높이가 지름보다 짧을 수는 없다.
        public static float ColumnHeightOf(float length, float radius) => Mathf.Max(length, radius * 2f);

        public static float MeasureDropFrom(PhysicsScene physics, Vector3 position, float probeRange, float fallbackLength)
        {
            Vector3 origin = position + Vector3.down * 0.05f;
            int count = physics.Raycast(origin, Vector3.down, FloorHits, probeRange, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider hit = FloorHits[i].collider;
                if (hit == null || hit.GetComponentInParent<NetworkObject>() != null)
                {
                    continue;
                }
                if (FloorHits[i].distance < nearest)
                {
                    nearest = FloorHits[i].distance;
                }
            }
            return nearest < float.MaxValue ? Mathf.Max(0.2f, nearest + 0.05f) : fallbackLength;
        }

        private float MeasureDrop()
        {
            Vector3 origin = transform.position + Vector3.down * 0.05f;
            // 러너의 물리 씬으로 잰다 — 전역 Physics 는 러너가 여럿인 구성에서 다른 씬을 본다. 전역으로
            // 재면 바닥을 아예 못 찾아 후퇴값(3m)이 들어가고, 층고와 무관한 낙하·착탄 높이가 나온다.
            // 씬을 맞추는 것은 TrapSiteProbe·NetworkMatchSpawner 가 이미 쓰는 문법이다.
            int count = Runner.GetPhysicsScene().Raycast(origin, Vector3.down, FloorHits, _floorProbeRange, ~0,
                QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider hit = FloorHits[i].collider;
                if (hit == null || hit.GetComponentInParent<NetworkObject>() != null)
                {
                    continue;
                }
                if (FloorHits[i].distance < nearest)
                {
                    nearest = FloorHits[i].distance;
                }
            }
            return nearest < float.MaxValue ? Mathf.Max(0.2f, nearest + 0.05f) : _fallbackLength;
        }

        // 한 자리에서 한 번만 쓰는 버퍼 — 층고는 스폰 때 한 번 잰다.
        private static readonly RaycastHit[] FloorHits = new RaycastHit[16];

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
            float length = ColumnLengthOf(drop, _floorClearance);
            // 기둥은 월드 아래로 선다. 부모가 표면 법선으로 정렬돼 있으므로(천장이면
            // 로컬 up이 아래) 로컬로 두면 기울어진 면에서 기둥이 비스듬해진다.
            _column.transform.rotation = Quaternion.identity;
            _column.transform.position = ColumnCenterOf(transform.position, length);
            _column.direction = 1;              // 로컬 Y — 회전을 항등으로 뒀으므로 월드 Y다
            _column.radius = _columnRadius;
            _column.height = ColumnHeightOf(length, _columnRadius);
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
