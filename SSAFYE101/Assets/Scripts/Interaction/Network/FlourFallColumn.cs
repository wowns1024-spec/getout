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

        // 실제로 걸리는 굵기 = _columnRadius × 이 값. 0.5 면 <b>자루 한가운데</b>다(사용자 확정
        // 2026-09-20 "자루 중심부면 좋을듯"). 여기에 사람 캡슐 반지름 0.5 가 더해져 실효 약 0.82m —
        // 자루 밑을 스쳐 지나가면 안 터지고 밑에 들어서야 터진다.
        [SerializeField, Range(0.1f, 1f)] private float _columnSenseRatio = 0.5f;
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

        // <b>층고는 호스트가 재고 복제한다.</b>
        //
        // 머리 주석의 「길이는 각 피어가 스스로 잰다 — 씬 지오메트리가 모든 피어에서 같으므로 같은 답이
        // 나온다」가 <b>지형이 변하지 않을 때만</b> 맞았다. 바닥 붕괴가 타일 콜라이더를 끄는데, 그 적용
        // 시점이 호스트는 틱(FixedUpdateNetwork)이고 클라이언트는 Render 라 서로 다르다. 그래서 같은
        // 순간에 재도 한쪽은 이미 뚫린 바닥을, 다른 쪽은 아직 멀쩡한 바닥을 본다 —
        // <b>집주인 화면은 지하에, 도둑 화면은 2층에 구름이 생겼다</b>(2026-09-20 두 창 실측).
        //
        // 붕괴가 꺼질 타일을 호스트만 정해 상자로 복제하는 것과 같은 처방이다(FloorCollapseView
        // .HoleCenterState). 값 하나면 자루·구름·착탄이 전부 같은 자리에 선다.
        [Networked] private float DropState { get; set; }

        // 마지막으로 적용한 값 — 복제본이 바뀌었는지 보는 기준. [Networked] 가 아니라 롤백되지 않는다.
        private float _appliedDrop;

        public override void Spawned()
        {
            EnsureColumn();
            _geometryRevision = FloorGeometryRevision.Of(gameObject.scene.handle);
            if (HasStateAuthority)
            {
                DropState = MeasureDrop();
            }
            // 클라이언트는 첫 스냅샷이 오기 전이면 스스로 잰 값으로 시작한다 — 기둥 없이 한 틱도
            // 두지 않기 위해서다. 값이 도착하면 아래 FUN 이 그것으로 갈아 끼운다.
            ApplyDrop(DropState > 0f ? DropState : MeasureDrop());
        }

        // <b>지형이 바뀌면 다시 잰다.</b> 머리 주석의 「길이는 각 피어가 스스로 잰다」는 <b>한 번만</b>
        // 재도 된다는 뜻이 아니었는데 그렇게 써 있었다 — 바닥 붕괴가 아래 바닥을 걷어 가면 기둥은 옛
        // 바닥 높이에서 끝난 채 남고, 밑에층으로 내려간 도둑은 기둥 바깥이라 <b>영영 안 걸린다</b>
        // (2026-09-20 사용자 실기: 붕괴 뒤 15초를 기다려도 안 터졌다).
        //
        // 번호만 본다(FloorGeometryRevision) — 무엇이 어떻게 바뀌었는지는 알 필요가 없고, 다시 재면
        // 지금 지오메트리가 답한다. 리심 틱에서 중복으로 돌 걱정도 없다: 번호는 [Networked] 가 아니라
        // 롤백되지 않으므로, 한 번 따라잡으면 같은 변화로 다시 들어오지 않는다.
        public override void FixedUpdateNetwork()
        {
            // 재는 것은 호스트뿐이다 — 피어마다 재면 지형이 변하는 순간에 답이 갈린다(DropState 주석).
            if (HasStateAuthority)
            {
                int revision = FloorGeometryRevision.Of(gameObject.scene.handle);
                if (revision != _geometryRevision)
                {
                    _geometryRevision = revision;
                    DropState = MeasureDrop();
                }
            }
        }

        // <b>복제된 값을 따르는 일은 Render 에서 한다.</b>
        //
        // FixedUpdateNetwork 에 두었더니 <b>클라이언트가 갱신을 한 번도 안 받았다</b> — 로그 실측
        // (2026-09-20): 호스트는 tick 4836 에 drop=4.400, 붕괴 뒤 tick 6512 에 drop=8.160 으로 두 번
        // 적용했는데 클라이언트는 4.400 한 줄뿐이었다. 그래서 집주인 화면은 지하, 도둑 화면은 1층에
        // 구름이 생겼다.
        //
        // Render 는 모든 피어에서 매 프레임 돈다 — 붕괴 뷰가 클라이언트 쪽 적용을 Render 에 둔 것과
        // 같은 이유다. _appliedDrop 비교가 중복 적용을 막으므로 매 프레임 불러도 싸다.
        public override void Render()
        {
            if (DropState > 0f && !Mathf.Approximately(DropState, _appliedDrop))
            {
                ApplyDrop(DropState);
            }
        }

        private int _geometryRevision;

        private void ApplyDrop(float drop)
        {
            _appliedDrop = drop;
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
            int count = PhysicsBufferWatch.Check(physics.Raycast(origin, Vector3.down, FloorHits, probeRange, ~0, QueryTriggerInteraction.Ignore), 16, "밀가루 기둥 바닥 찾기");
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
            int count = PhysicsBufferWatch.Check(Runner.GetPhysicsScene().Raycast(origin, Vector3.down, FloorHits, _floorProbeRange, ~0,
                QueryTriggerInteraction.Ignore), 16, "밀가루 기둥 바닥 찾기");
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
            // <b>기둥 굵기와 감지 굵기를 가른다.</b> 자루 밑을 <b>스쳐</b> 지나도 터지던 것을, 붕괴와 같이
            // 「중심부에 닿아야 터진다」로 맞춘다(사용자 요청 2026-09-20). _columnRadius 는 자루와 같은
            // 크기라 미리보기·설치 판정이 읽는 값이고, 실제로 걸리는 굵기만 이 비율로 줄인다.
            float sensed = _columnRadius * _columnSenseRatio;
            _column.radius = sensed;
            _column.height = ColumnHeightOf(length, sensed);
            NarrowRootSphere(sensed);
            _column.center = Vector3.zero;
        }

        // <b>루트의 감지 구도 같이 좁힌다.</b>
        //
        // 기둥만 좁혀 놓고 보니 넓은 쪽이 그대로 남아 있었다 — 실측(2026-09-20) 루트 SphereCollider 는
        // 반경 <b>1.145m</b> 에 중심이 천장에서 1.10m 아래라, 사람 캡슐 0.5 를 더하면 <b>1.645m</b> 밖에서도
        // 걸린다. 좁힌 기둥(0.32 → 실효 0.82m)의 두 배다. 게다가 구는 천장 쪽에만 있어서 <b>층고가 낮은
        // 방에서만</b> 사람 키에 닿는다 — 자리마다 걸리는 넓이가 달라지는 것이 "테두리에만 닿여도 바로
        // 걸리는 느낌"의 정체다.
        //
        // <b>설치 판정은 안 바뀐다.</b> 미리보기 원반·설치 간격·관통 검사가 읽는 반경은 <b>프리팹</b>
        // 값이고(사용자 결정 2026-09-07), 여기서 줄이는 것은 이미 깔린 실물의 트리거뿐이다. 다른 함정을
        // 이 옆에 놓을 때의 간격만 그만큼 너그러워진다 — 밀가루는 천장에 붙고 발밑을 막지 않으므로
        // 그쪽이 문제될 자리가 아니다.
        private void NarrowRootSphere(float sensed)
        {
            SphereCollider root = GetComponent<SphereCollider>();
            if (root == null || root.radius <= sensed)
            {
                return;
            }
            root.radius = sensed;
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
