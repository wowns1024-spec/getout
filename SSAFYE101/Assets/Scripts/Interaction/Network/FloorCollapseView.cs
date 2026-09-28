using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 바닥 붕괴 표시 — 발동하면 딛고 있던 타일을 끈다.
    //
    // 판정은 NetworkPlacedTrapAuthority가 하고 여기는 읽기만 한다(PunchMachineView와 같은 문법).
    // 발동은 복제된 IsRevealed의 상승 에지로 안다 — 그 값이 "한 번이라도 터졌다"의 한 방향
    // 래치라 복제할 것을 늘리지 않는다.
    //
    // <b>어느 타일인지는 호스트가 정하고 경계 상자로 복제한다</b>(2026-09-20). 타일을 식별자로
    // 실어 보내지는 않는다 — 맵 오브젝트마다 안정된 id가 필요한데 그것은 맵 층에 새 계약을 만드는
    // 일이다. 씬 지오메트리는 모든 피어에서 같으므로 <b>같은 상자는 같은 타일 묶음을 고른다.</b>
    //
    // 예전에는 각 피어가 스스로 찾았다. 구멍이 하나뿐일 때는 맞았지만, 붕괴가 타일 콜라이더를 끄면서
    // 물리 씬을 바꾸는 탓에 구멍이 인접하면 적용 순서가 결과를 갈랐다 — 자세한 것은 HoleCenterState.
    //
    // 끄는 것은 콜라이더와 렌더러 둘뿐이다. 오브젝트 자체를 끄면 그 타일에 붙은 다른 것
    // (TrapSurface·다른 함정의 부모)까지 같이 죽는다.
    //
    // 타일 바로 아래 겹쳐 깔린 <b>조각</b>(타일 크기로 쪼갠 지하 천장 슬래브)은 타일과 한 몸으로 본다 —
    // 설치 낙차 검사가 그 조각을 건너뛰고 허락했으므로 여기서도 같이 꺼야 실제로 떨어진다(CollapseCompanion).
    [RequireComponent(typeof(NetworkPlacedTrapAuthority))]
    public sealed class FloorCollapseView : NetworkBehaviour
    {
        // 잔해 — 꺼진 타일 자리에 남는 부서진 널빤지. 비워두면 표시 없이 구멍만 남는다.
        [SerializeField] private GameObject _debris;

        // 아래로 재는 사거리·시작 여유. 함정이 타일 위에 놓이므로 짧게 잡아도 잡힌다.
        [SerializeField] private float _probeRange = 1.5f;
        [SerializeField] private float _probeClearance = 0.05f;

        // 한 변이 이보다 큰 것은 타일이 아니라 방바닥이다 — 꺼 버리면 구멍이 아니라 층이
        // 사라진다. 실측(2026-09-13) 맵의 진짜 바닥 타일은 1.96~4.05m 인데, 바닥으로 분류된
        // 것 중에 12.47×18.53m 짜리(B1_Bath)가 하나 섞여 있다. 그 사이에 선을 긋는다.
        [SerializeField] private float _maxTileSpan = 6f;

        private NetworkPlacedTrapAuthority _trap;
        private bool _applied;

        // <b>밟은 타일(앵커)과 발자국이 덮는 타일 전부.</b> 예전에는 앵커 하나만 껐다 —
        // 그러면 구멍 크기가 맵의 타일 크기를 그대로 따라가, 층마다 두 배씩 달랐다.
        // 이제 앵커는 "어느 높이의 바닥인가"만 정하고, 꺼지는 범위는 발자국이 정한다.
        private Collider _tileCollider;
        private Collider[] _tileColliders = System.Array.Empty<Collider>();
        private Renderer[] _tileRenderers;

        // 타일과 함께 꺼지는 조각(타일 크기로 쪼갠 지하 천장 슬래브)과 그 렌더러. 없으면 빈 배열.
        private Collider[] _companionColliders = System.Array.Empty<Collider>();
        private Renderer[] _companionRenderers = System.Array.Empty<Renderer>();

        // 꺼 버리기 <b>전에</b> 재 둔 타일 한 변. 꺼진 콜라이더의 bounds 는 (0,0,0) 이라
        // 끈 뒤에 읽으면 테두리 배율이 하한으로 떨어진다(실측 2026-09-13: 3.96m 타일에서
        // 1.98 대신 0.50 이 들어가 테두리가 구멍의 4분의 1만 덮었다).
        private Vector3 _tileSize;

        // 꺼진 묶음의 중심(월드) — 테두리 아트를 여기로 옮긴다.
        private Vector3 _holeCenter;

        // <b>무엇이 꺼질지는 호스트만 정하고, 그 결론을 복제한다.</b>
        //
        // 파일 머리의 「어느 타일인지는 각 피어가 스스로 찾는다」가 <b>구멍 하나일 때만</b> 맞았다.
        // 붕괴는 타일 콜라이더를 끄면서 물리 씬을 바꾸므로, 구멍이 인접하면 먼저 적용된 쪽이 공유
        // 타일을 가져간다. 호스트는 틱에서(FixedUpdateNetwork 로 IsRevealed 가 서는 순간) 적용하고
        // 클라이언트는 Render 에서 적용해 그 순서가 다를 수 있다 — 그러면 같은 함정이 피어마다 다른
        // 묶음을 차지한다. 꺼지는 타일의 <b>합집합</b>은 같아도 <b>누가 어느 것을 차지했는지</b>가
        // 달라져, 묶음 경계로 크기와 자리를 정하는 잔해 아트가 화면마다 달라진다(2026-09-20 두 창
        // 실측: 같은 틱 00:54 에 널빤지 배치가 서로 달랐다).
        //
        // 타일 식별자를 실어 보내는 것은 여전히 안 한다(맵 오브젝트마다 안정된 id 가 필요하다).
        // 대신 <b>경계 상자</b>를 보낸다 — 씬 지오메트리는 모든 피어에서 같으므로 같은 상자는 같은
        // 타일 묶음을 고른다. 값 여섯 개면 된다.
        [Networked] private Vector3 HoleCenterState { get; set; }
        [Networked] private Vector3 HoleSizeState { get; set; }

        // <b>「고를 것이 없었다」도 결론이다.</b> 이 래치가 없으면 호스트가 타일을 못 찾은 자리에서
        // 클라이언트가 크기 0 을 「아직 안 왔다」로 읽고 영영 기다린다.
        [Networked] private NetworkBool HoleResolvedState { get; set; }

        public override void Spawned()
        {
            _trap = GetComponent<NetworkPlacedTrapAuthority>();
            if (_debris != null)
            {
                _debris.SetActive(false);
            }
            FitLidToHole();
            FitTriggerToHole();
            // 스폰 시점에 이미 발동한 상태로 들어올 수 있다(늦게 합류한 피어) — 그 경우
            // 에지를 기다리지 않고 지금 적용한다.
            if (_trap.IsRevealed)
            {
                Collapse();
            }
        }

        // <b>호스트는 틱에서 정한다.</b> 여기서 [Networked] 구멍 경계를 쓰기 때문이다 — 시뮬레이션
        // 밖(Render)에서 쓰면 그 값이 스냅샷에 실리는 시점이 보장되지 않는다.
        public override void FixedUpdateNetwork()
        {
            if (_applied || !HasStateAuthority || _trap == null || !_trap.IsRevealed)
            {
                return;
            }
            Collapse();
        }

        public override void Render()
        {
            if (_applied || _trap == null || !_trap.IsRevealed || HasStateAuthority)
            {
                return;   // 호스트는 틱에서 이미 했다
            }
            Collapse();
        }

        private void Collapse()
        {
            if (!TryResolveHole(out Bounds hole))
            {
                return;   // 클라이언트가 호스트의 결론을 기다리는 중 — _applied 를 세우지 않는다
            }
            _applied = true;
            if (_tileColliders.Length == 0)
            {
                ShowDebris();
                return;
            }
            // 테두리 아트는 <b>실제로 꺼진 묶음의 경계</b>에 맞춘다.
            //
            // 명목 발자국(4m)을 그대로 쓰면 안 된다 — 타일 크기가 자리마다 달라 실제 묶음이 3.7m 일
            // 수도 4.2m 일 수도 있다. 그러면 테두리가 구멍 안쪽에 뜨거나 밖으로 비어져 나온다
            // (사용자 지적 2026-09-18 "4x4 테두리에 붙어야 하는 거 아니야").
            //
            // 그 경계를 <b>호스트가 정한 값 하나</b>로 통일한다 — 피어마다 다시 재면 잔해 아트가
            // 화면마다 달라진다(HoleCenterState 주석).
            _tileSize = hole.size;
            _holeCenter = hole.center;

            var companions = new System.Collections.Generic.List<Collider>();
            var tileRenderers = new System.Collections.Generic.List<Renderer>();
            for (int i = 0; i < _tileColliders.Length; i++)
            {
                Collider tile = _tileColliders[i];
                if (tile == null)
                {
                    continue;
                }
                Bounds b = tile.bounds;
                // 동반 조각·렌더러는 <b>끄기 전에</b> 모은다 — 꺼진 콜라이더의 bounds 는 (0,0,0) 이다.
                Collider[] mine = FindCompanions(tile, b);
                for (int k = 0; k < mine.Length; k++)
                {
                    if (!companions.Contains(mine[k]))
                    {
                        companions.Add(mine[k]);
                    }
                }
                tileRenderers.AddRange(FloorTileVisual.CollectRenderers(tile, b));
                tile.enabled = false;
                // 이 칸에 바운스 잔해·널빤지 턱이 서 있으면 걷는다 — 바운스 함정이 이미 사라졌어도(사용 한도)
                // 널빤지 실물만 남아 「구멍 위에 서 있는데 안 떨어지는 자리」가 되는 것을 막는다(BounceCeilingView 장부).
                BounceCeilingView.DropRubbleOn(tile);
            }
            _companionColliders = companions.ToArray();
            _companionRenderers = CollectCompanionRenderers(_companionColliders);
            for (int i = 0; i < _companionColliders.Length; i++)
            {
                _companionColliders[i].enabled = false;
            }
            // 바닥이 사라졌다고 알린다 — 스폰 때 한 번 재고 마는 값들이 다시 재야 한다
            // (밀가루 감지 기둥이 옛 바닥 높이에서 끝난 채 남는다, FloorGeometryRevision).
            FloorGeometryRevision.Bump(gameObject.scene.handle);
            _tileRenderers = tileRenderers.ToArray();
            SetVisible(_tileRenderers, false);
            SetVisible(_companionRenderers, false);
            ShowDebris();
        }

        // <b>이 붕괴가 먹을 타일 묶음을 정한다.</b> 호스트는 고르고, 나머지 피어는 그 결론을 받는다.
        //
        // 거짓을 돌려주면 「아직 결론이 안 왔다」는 뜻이다 — 호출자가 _applied 를 세우지 않고 다음
        // 프레임에 다시 묻는다. 참인데 _tileColliders 가 비어 있으면 「꺼질 것이 없다」이고, 그것도
        // 결론이라 잔해만 세우고 끝낸다.
        private bool TryResolveHole(out Bounds hole)
        {
            hole = default;
            PhysicsScene physics = Runner.GetPhysicsScene();
            if (HasStateAuthority)
            {
                if (!TryFindTile(out _tileCollider))
                {
                    _tileColliders = System.Array.Empty<Collider>();
                    HoleSizeState = Vector3.zero;
                    HoleResolvedState = true;
                    return true;
                }
                // 발자국이 덮는 타일 전부 — 앵커 하나가 아니다(CollapseFootprint).
                _tileColliders = CollapseFootprint.Collect(
                    physics, _tileCollider, transform.position, FootprintMeters(), _maxTileSpan);
                hole = _tileCollider.bounds;
                for (int i = 0; i < _tileColliders.Length; i++)
                {
                    if (_tileColliders[i] != null)
                    {
                        hole.Encapsulate(_tileColliders[i].bounds);
                    }
                }
                HoleCenterState = hole.center;
                HoleSizeState = hole.size;
                HoleResolvedState = true;
                return true;
            }

            if (!HoleResolvedState)
            {
                return false;
            }
            if (HoleSizeState.sqrMagnitude < 0.0001f)
            {
                _tileColliders = System.Array.Empty<Collider>();
                return true;   // 호스트도 못 찾았다
            }
            hole = new Bounds(HoleCenterState, HoleSizeState);
            _tileColliders = CollapseFootprint.CollectInBounds(physics, hole, _maxTileSpan);
            // 앵커는 이제 「묶음의 한 장」일 뿐이다 — 어느 것이든 높이가 같다.
            _tileCollider = _tileColliders.Length > 0 ? _tileColliders[0] : null;
            return true;
        }

        // 타일 바로 아래 겹쳐 깔린 조각 — 설치 낙차 검사(TrapSiteProbe)가 건너뛴 그 조각이다. 같은 술어로
        // 찾아야 "설치는 됐는데 안 떨어진다"가 안 생긴다. 타일의 발자국 그대로, 높이는 타일 윗면부터
        // 아랫면 아래 허용 틈까지 상자로 훑는다.
        private Collider[] FindCompanions(Collider tile, Bounds tileBounds)
        {
            float bottom = tileBounds.min.y - CollapseCompanion.MaxGapMeters;
            Vector3 center = new Vector3(tileBounds.center.x, (tileBounds.max.y + bottom) * 0.5f, tileBounds.center.z);
            Vector3 halfExtents = new Vector3(tileBounds.extents.x, (tileBounds.max.y - bottom) * 0.5f, tileBounds.extents.z);
            int count = PhysicsBufferWatch.Check(Runner.GetPhysicsScene().OverlapBox(center, halfExtents, CompanionHits, Quaternion.identity, ~0,
                QueryTriggerInteraction.Ignore), CompanionHits.Length, "바닥 동반 조각 수집");
            var kept = new System.Collections.Generic.List<Collider>();
            for (int i = 0; i < count; i++)
            {
                if (CollapseCompanion.IsCompanion(CompanionHits[i], tile, _maxTileSpan))
                {
                    kept.Add(CompanionHits[i]);
                }
            }
            return kept.ToArray();
        }

        // 256 — 타일·슬래브·이웃·바운스 널빤지 실체(칸당 20개 남짓)·아바타까지 들어온다. 16 은 잘려서 슬래브가 피어마다
        // 다르게 남았다(감사 2026-09-28). CollapseFootprint 와 같은 크기.
        private static readonly Collider[] CompanionHits = new Collider[256];

        // 조각의 렌더러 — 조각은 슬래브를 쪼갠 단순 큐브라 자기 자신과 자식이면 충분하다.
        private static Renderer[] CollectCompanionRenderers(Collider[] companions)
        {
            if (companions.Length == 0)
            {
                return System.Array.Empty<Renderer>();
            }
            var kept = new System.Collections.Generic.List<Renderer>();
            for (int i = 0; i < companions.Length; i++)
            {
                kept.AddRange(companions[i].GetComponentsInChildren<Renderer>(includeInactive: false));
            }
            return kept.ToArray();
        }

        private void ShowDebris()
        {
            if (_debris == null)
            {
                return;
            }
            TrapRubbleRim.HideFallenPieces(_debris.transform);
            TrapRubbleRim.FillEdgeMidpoints(_debris.transform);
            FitRimToTile();
            _debris.SetActive(true);
            HideLid();
            // <b>뚜껑을 내린 뒤에</b> 두른다. HideLid 는 함정 자식 중 렌더러가 있는 것을 전부 내리는데
            // (_debris 만 예외), 복제본을 그 앞에 만들면 태어나자마자 같이 꺼진다.
            RingRim();
        }

        // <b>네 변을 다 두른다.</b> 잔해 아트 한 장은 앞뒤 두 변만 덮는다(TrapRubbleRim 주석) — 좌우
        // 두 변에는 널빤지가 아예 없었다. 고스트가 실제 꺼질 묶음과 맞게 된 뒤로 그 어긋남이 그대로
        // 드러났다(사용자 지적 2026-09-20 "설치했을 때 판자가 안 맞아, 고스트는 맞는데").
        //
        // 같은 장을 90°씩 돌려 세 장 더 깐다 — 바운스 천장 구멍이 쓰는 것과 같은 수법이다. 회전은
        // <b>월드 축 기준</b>이고(꺼지는 타일은 언제나 축 정렬이다, FitRimToTile 과 같은 이유),
        // 90°·270° 는 아트의 가로세로가 뒤바뀌므로 배율도 바꿔 넣는다.
        //
        // 함정의 자식으로 둔다 — 함정이 사라지면 같이 사라지므로 따로 지울 것이 없다.
        private void RingRim()
        {
            Vector3 scale = _debris.transform.localScale;
            for (int q = 1; q < 4; q++)
            {
                GameObject copy = Instantiate(_debris, _debris.transform.parent);
                copy.name = "CollapseRim_" + q.ToString();
                copy.transform.SetPositionAndRotation(_debris.transform.position, Quaternion.Euler(0f, q * 90f, 0f));
                copy.transform.localScale = (q & 1) == 1 ? new Vector3(scale.z, scale.y, scale.x) : scale;
                copy.SetActive(true);
            }
        }

        // <b>함정 자신의 널빤지 뚜껑을 내린다.</b> 붕괴 전 타일 위에 덮여 있던 가짜 바닥
        // (View 의 널빤지 다섯 장, 아트 기준 1.96m 각)은 타일과 함께 떨어진 것이다. 그대로
        // 두면 뚫린 구멍 위에 멀쩡한 바닥이 떠 있고 테두리 잔해와 겹친다 — 2026-09-13
        // 플레이에서 "붕괴 에셋이 겹쳐져있고"가 이것이다.
        //
        // <b>렌더러를 끄는 방법으로는 한 프레임도 못 버틴다.</b> 은닉 뷰
        // (PlacedTrapConcealmentView)가 매 프레임 자식 렌더러 전체의 enabled 를 자기 판단으로
        // 되돌린다 — 발동한 함정은 전원에게 보이는 것이 그쪽의 규칙이다. 그래서 오브젝트
        // 자체를 내린다. 잔해(_debris)는 뚜껑의 형제라 같이 죽지 않는다.
        // <b>설치해 둔 널빤지도 꺼질 범위만큼 깔린다.</b> 뚜껑 아트(View, 다섯 장)는 1.99×1.96m 고정인데
        // 실제로 꺼지는 것은 발자국(4m)이 덮는 묶음이라, 깔아 두면 <b>고스트의 절반짜리 판자</b>가 놓여
        // 있었다(사용자 지적 2026-09-20 "고스트만큼 바닥붕괴 판자도 그대로 설치돼야 하는 거 아니냐").
        //
        // 미리보기(TrapSiteProbe.FootprintBoundsOf)·실제 붕괴(TryResolveHole)와 <b>같은 함수</b>로 묶음을
        // 구한다 — 셋이 같은 숫자를 봐야 어긋나지 않는다. 자리와 각도도 테두리와 같은 규칙이다: 묶음
        // 중심으로 옮기고 축은 월드에 맞춘다(함정 yaw 를 따라가면 마름모로 보인다).
        //
        // 감지 트리거는 루트의 SphereCollider 라 자식 배율에 딸려가지 않는다 — 판정은 그대로다.
        private void FitLidToHole()
        {
            if (!TryMeasureHoleBounds(out Bounds hole))
            {
                return;   // 못 찾으면 아트 기본 크기 그대로 — 설치 자체가 거부될 자리다
            }
            float scaleX = Mathf.Clamp(hole.size.x / ArtTileMeters, 0.5f, 3f);
            float scaleZ = Mathf.Clamp(hole.size.z / ArtTileMeters, 0.5f, 3f);
            foreach (Transform child in transform)
            {
                if (_debris != null && (child == _debris.transform || _debris.transform.IsChildOf(child)))
                {
                    continue;   // 잔해는 터진 뒤에 FitRimToTile 이 맞춘다
                }
                if (child.GetComponentInChildren<Renderer>(includeInactive: true) == null)
                {
                    continue;   // 감지 콜라이더 같은 비표시 자식 — HideLid 와 같은 눈
                }
                child.localScale = new Vector3(scaleX, 1f, scaleZ);
                child.rotation = Quaternion.identity;
                child.position = new Vector3(hole.center.x, child.position.y, hole.center.z);
            }
        }

        // <b>구멍 전체를 밟으면 터지게 한다.</b>
        //
        // 프리팹의 감지 구는 반경 0.6 이고 사람 캡슐 0.5 가 더해져 실효 1.1m — 4m 구멍의 <b>한가운데
        // 2.2m</b> 밖에 못 잡는다. 가장자리를 밟으면 안 터졌다(사용자 지적 2026-09-20 "부서지는 건
        // 4x4 인데 감지는 중간 2x2 라 중앙이 아니면 안 터진다").
        //
        // <b>구를 키우는 것으로는 못 고친다.</b> 그 반경은 설치 간격·관통 검사·미리보기 원반이 전부
        // 함께 읽는 값이라(사용자 결정 2026-09-07: 프리팹값이 진실), 키우면 설치가 방 한가운데서만
        // 된다. 그래서 밀가루 낙하 기둥과 같은 수법으로 <b>자식 박스 트리거를 따로 단다</b> —
        // 감지만 넓어지고 설치 판정은 한 톨도 안 바뀐다.
        //
        // 자리·크기는 뚜껑과 같은 묶음 경계에서 가져온다. 구멍이 어느 쪽으로 치우쳐 있든 정확히 겹친다.
        private void FitTriggerToHole()
        {
            if (!TryMeasureHoleBounds(out Bounds hole))
            {
                return;
            }
            float ratio = _context != null ? _context.CollapseTriggerFillRatio : 0.75f;
            var go = new GameObject("FootprintTrigger");
            go.transform.SetParent(transform, false);
            // 축은 월드에 맞춘다 — 꺼지는 타일이 축 정렬이라 함정 yaw 를 따라가면 상자가 마름모가 된다.
            go.transform.SetPositionAndRotation(
                new Vector3(hole.center.x, hole.max.y, hole.center.z), Quaternion.identity);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            // 높이는 사람이 딛는 높이만. 구멍 아래까지 내리면 아래층을 지나가는 사람도 잡는다.
            box.size = new Vector3(hole.size.x * ratio, TriggerHeightMeters, hole.size.z * ratio);
            box.center = new Vector3(0f, TriggerHeightMeters * 0.5f, 0f);
            go.AddComponent<TrapTriggerRelay>();
            // 뿌리 구를 재우면 조준이 맞을 콜라이더가 없어진다 — 이 상자가 <b>집는 자리</b>도 겸한다.
            go.AddComponent<TrapPickupVolume>();
            NarrowRootSphere();
        }

        // 감지 박스의 높이(m). 발만 걸리면 된다 — 서 있는 사람의 캡슐 아랫부분이 이 안에 든다.
        private const float TriggerHeightMeters = 0.6f;

        // <b>루트의 감지 구를 재운다.</b>
        //
        // 상자를 2m 로 줄여 놓고도 테두리가 계속 터졌다(사용자 지적 2026-09-20). 범인은 프리팹 루트의
        // SphereCollider(반경 0.6, 사람 캡슐 0.5 를 더하면 실효 <b>1.1m</b>)였다. 그 구는 <b>함정 자리</b>
        // 에 있는데 함정은 밟은 타일 중심에 서고 구멍은 거기서 한쪽으로 치우쳐 있어서, <b>구멍의 함정 쪽
        // 테두리는 함정에서 1m</b> 밖에 안 된다 — 상자 밖인데 구 안이라 그대로 걸렸다.
        //
        // 이제 무엇이 걸리는지는 발자국 상자 하나가 정한다. 구는 토큰 크기만 남긴다 — 콜라이더 자체를
        // 없애지 않는 이유는 <b>다른 함정이 이 함정을 찾는 눈</b>(TrapSiteProbe 의 간격 검사)이 루트
        // 콜라이더도 함께 보기 때문이고, 상자가 그 몫을 대신하지만 구가 사라지면 프리팹 계약이 깨진다.
        //
        // <b>설치 판정은 안 바뀐다.</b> 미리보기 원반·설치 간격·관통 검사가 읽는 반경은 <b>프리팹</b>
        // 값이고(사용자 결정 2026-09-07), 여기서 줄이는 것은 이미 깔린 실물의 트리거뿐이다.
        private void NarrowRootSphere()
        {
            SphereCollider root = GetComponent<SphereCollider>();
            if (root != null && root.radius > DormantSphereRadius)
            {
                root.radius = DormantSphereRadius;
            }
        }

        // 재운 구의 반경(m). 사람 캡슐 0.5 를 더해도 함정 바로 위 0.55m 라 상자 안에 완전히 묻힌다.
        private const float DormantSphereRadius = 0.05f;

        // <b>설치 시점에 꺼질 묶음을 재기만 한다</b> — 끄지도, 복제하지도 않는다. 뚜껑과 감지 박스가
        // 실제 붕괴(TryResolveHole)와 같은 함수·같은 값을 보게 하려고 한 곳에 둔다.
        private bool TryMeasureHoleBounds(out Bounds hole)
        {
            hole = default;
            if (Runner == null || !TryFindTile(out Collider tile))
            {
                return false;
            }
            hole = tile.bounds;
            Collider[] tiles = CollapseFootprint.Collect(
                Runner.GetPhysicsScene(), tile, transform.position, FootprintMeters(), _maxTileSpan);
            for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i] != null)
                {
                    hole.Encapsulate(tiles[i].bounds);
                }
            }
            return true;
        }

        private void HideLid()
        {
            foreach (Transform child in transform)
            {
                if (_debris != null && (child == _debris.transform || _debris.transform.IsChildOf(child)))
                {
                    continue;
                }
                if (child.GetComponentInChildren<Renderer>(includeInactive: true) == null)
                {
                    continue;   // 감지 콜라이더 같은 비표시 자식은 건드리지 않는다
                }
                child.gameObject.SetActive(false);
            }
        }

        // 테두리 아트를 <b>실제로 꺼진 타일 크기</b>에 맞춘다.
        //
        // 아트는 2m 각 타일을 가정해 경첩을 ±1m 에 박아 두었다. 맵의 바닥 타일은 3.45~4.05m
        // 라(실측 2026-09-11) 그대로 두면 구멍이 아트보다 커서 테두리가 안쪽에 동동 뜬다 —
        // "에셋 크기보다 떨어지는 범위가 더 크다"가 이것이다. 타일의 가로·세로에 맞춰 늘린다.
        private void FitRimToTile()
        {
            if (_tileSize.x <= 0.01f || _tileSize.z <= 0.01f)
            {
                return;   // 타일을 못 찾은 경우 — 아트 기본 크기 그대로 둔다
            }
            float scaleX = Mathf.Clamp(_tileSize.x / ArtTileMeters, 0.5f, 3f);
            float scaleZ = Mathf.Clamp(_tileSize.z / ArtTileMeters, 0.5f, 3f);
            _debris.transform.localScale = new Vector3(scaleX, 1f, scaleZ);
            // <b>테두리를 묶음 중심으로 옮기고 축을 월드에 맞춘다.</b>
            //
            // 두 가지가 어긋나 있었다. 함정은 묶음 한가운데가 아니라 밟은 타일 위에 있어서 아트를
            // 함정 자리에 두면 구멍 한쪽으로 쏠렸고, 함정의 yaw 가 <b>설치자가 보던 방향</b>이라
            // (실측 214°) 아트가 그만큼 돌아가 <b>마름모</b>로 보였다(사용자 지적 2026-09-18).
            // 꺼지는 타일은 언제나 월드 축 정렬이므로 테두리도 축에 맞춰야 한다 — 미리보기 고스트를
            // 타일 축에 맞춘 것과 같은 이유다.
            _debris.transform.rotation = Quaternion.identity;
            if (_holeCenter != Vector3.zero)
            {
                _debris.transform.position = new Vector3(_holeCenter.x, _debris.transform.position.y, _holeCenter.z);
            }
        }

        // 아트가 가정한 타일 한 변(m).
        private const float ArtTileMeters = 2f;

        // 함정 바로 아래의 타일. 자기 트리거는 세지 않는다(Ignore).
        //
        // <b>가장 먼저 맞은 것을 그냥 쓰면 안 된다.</b> 설치는 "바닥으로 분류된 타일"을 보고
        // 허락했는데 여기서는 아무것이나 집었다 — 실측(2026-09-13) 1층 타일 299곳 중 5곳은
        // 바닥판보다 5cm 위에 지하 천장 슬래브(Basement_Ceiling_Slabs, 최대 25.9×50m)가 걸쳐
        // 있어 그쪽이 먼저 맞는다. 그걸 끄면 <b>구멍이 아니라 한 층이 통째로 사라진다.</b>
        //
        // 그래서 설치가 본 것과 같은 눈으로 고른다 — 법선으로 좁힌 분류가 바닥인 것만.
        // 분류가 없는 것(슬래브·지형)은 설치 자체가 거부되는 표면이라 여기서도 거부다
        // ("표시가 없으면 조용한 거부", TrapSurface). 안 맞으면 <b>더 아래를 본다</b> —
        // 슬래브 밑 5cm 에 진짜 타일이 있는 자리가 그 경우다.
        private bool TryFindTile(out Collider tile)
        {
            Vector3 origin = transform.position + Vector3.up * _probeClearance;
            // 러너의 물리 씬 — 전역 Physics 는 러너가 여럿인 구성에서 다른 씬을 본다(FlourFallColumn 과 같은 자리).
            int count = PhysicsBufferWatch.Check(Runner.GetPhysicsScene().Raycast(origin, Vector3.down, TileHits, _probeRange, ~0,
                QueryTriggerInteraction.Ignore), 32, "밟은 타일 찾기");
            tile = null;
            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider candidate = TileHits[i].collider;
                if (candidate == null || TileHits[i].distance >= nearest)
                {
                    continue;
                }
                TrapSurfaceKind surface = TrapSurfaceOrientation.Refine(TrapSurface.Resolve(candidate), TileHits[i].normal);
                if (surface != TrapSurfaceKind.Floor && surface != TrapSurfaceKind.FurnitureTop)
                {
                    continue;
                }
                Vector3 span = candidate.bounds.size;
                if (span.x > _maxTileSpan || span.z > _maxTileSpan)
                {
                    Debug.LogWarning($"[FloorCollapseView] {candidate.name} 은 {span.x:F1}×{span.z:F1}m — 이만한 바닥을 끄면 구멍이 아니라 방이 사라진다. 맵에서 타일로 쪼개야 한다");
                    continue;
                }
                nearest = TileHits[i].distance;
                tile = candidate;
            }
            if (tile == null)
            {
                Debug.LogWarning($"[FloorCollapseView] {transform.position:F1} 아래 {_probeRange}m 안에 바닥으로 분류된 타일이 없다 — 구멍이 뚫리지 않는다");
            }
            return tile != null;
        }

        // 잘리면 밟은 타일을 놓친다 — 위와 같은 이유로 넉넉히 둔다(정렬되지 않은 채 잘린다).
        private static readonly RaycastHit[] TileHits = new RaycastHit[32];

        // 함정이 회수되거나 판이 끝나 실물이 사라지면 타일을 되돌린다 — 구멍은 함정이
        // 있는 동안의 상태다. 되돌리지 않으면 다음 판에 바닥이 없는 집이 남는다
        // (같은 세션에서 경기를 여러 번 돌린다).
        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (!_applied)
            {
                return;
            }
            for (int i = 0; i < _tileColliders.Length; i++)
            {
                if (_tileColliders[i] != null)
                {
                    _tileColliders[i].enabled = true;
                }
            }
            for (int i = 0; i < _companionColliders.Length; i++)
            {
                if (_companionColliders[i] != null)
                {
                    _companionColliders[i].enabled = true;
                }
            }
            SetVisible(_tileRenderers, true);
            SetVisible(_companionRenderers, true);
            // 바닥이 돌아왔다 — 끌 때와 같은 이유로 알린다(다시 재야 할 것들이 있다).
            FloorGeometryRevision.Bump(gameObject.scene.handle);
        }

        // 꺼야 할 바닥 렌더러 전부.
        //
        // <b>콜라이더가 붙은 오브젝트만 보면 안 된다.</b> 맵의 바닥 한 장은 형제 여럿으로
        // 되어 있고 콜라이더는 그중 하나에만 붙는다 — 실측(2026-09-13) floor_006_Cube 는
        // [Visual(두께 0.2m 큐브, 콜라이더는 여기) + FloorPattern_Top + FloorPattern_Bottom]
        // 셋이다. 그래서 구멍은 뚫려 떨어지는데 무늬 판 두 장이 남아 <b>바닥이 멀쩡해 보였다</b>.
        //
        // 형제를 가르는 기준은 구조가 아니라 <b>부피</b>다. 같은 묶음 아래 놓인 탁자·소품까지
        // 지우면 안 되므로, 꺼진 타일의 경계 안에 들어오는 것만 고른다. 맵이 바닥을 몇 장으로
        // 쪼개 두든 그 규칙은 그대로 성립한다.
        // 규칙은 FloorTileVisual 에 있다 — 바운스 패드의 천장 자국(BounceCeilingView)과 같은 눈으로 고른다.
        // 이제 타일이 여럿이라 Collapse() 가 타일마다 직접 부른다.

        // <b>발자국 한 변은 장부 컨텍스트가 정한다</b>(인스펙터 값, InteractionSystems 프리팹).
        // 맵의 타일 크기가 아니라 이 값이 구멍 크기다 — 층마다 구멍이 달랐던 것이 그 반대였다.
        // 컨텍스트를 못 찾으면 0 을 돌려 앵커 타일 하나만 끄는 예전 동작으로 후퇴한다.
        private float FootprintMeters()
        {
            if (_context == null)
            {
                _context = InteractionLedgerContext.FindInScene(gameObject.scene);
            }
            return _context != null ? _context.CollapseFootprintMeters : 0f;
        }

        private InteractionLedgerContext _context;

        // 타일을 보이게/안 보이게 — RunnerVisibilityLink 처리까지 FloorTileVisual 이 맡는다.
        private static void SetVisible(Renderer[] renderers, bool visible) =>
            FloorTileVisual.SetVisible(renderers, visible);
    }
}
