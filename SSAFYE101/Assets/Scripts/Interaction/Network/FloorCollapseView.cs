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
    // <b>어느 타일인지는 각 피어가 스스로 찾는다.</b> 함정 자리에서 아래로 재면 딛고 있는
    // 타일이 잡히고, 씬 지오메트리는 모든 피어에서 같으므로 같은 타일이 나온다. 타일을
    // 식별자로 실어 보내려면 맵 오브젝트마다 안정된 id가 필요한데, 그것은 맵 층에 새 계약을
    // 만드는 일이고 여기서 얻을 것이 없다.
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

        public override void Spawned()
        {
            _trap = GetComponent<NetworkPlacedTrapAuthority>();
            if (_debris != null)
            {
                _debris.SetActive(false);
            }
            // 스폰 시점에 이미 발동한 상태로 들어올 수 있다(늦게 합류한 피어) — 그 경우
            // 에지를 기다리지 않고 지금 적용한다.
            if (_trap.IsRevealed)
            {
                Collapse();
            }
        }

        public override void Render()
        {
            if (_applied || _trap == null || !_trap.IsRevealed)
            {
                return;
            }
            Collapse();
        }

        private void Collapse()
        {
            _applied = true;
            if (!TryFindTile(out _tileCollider))
            {
                ShowDebris();
                return;
            }
            // 발자국이 덮는 타일 전부 — 앵커 하나가 아니다(CollapseFootprint).
            float footprint = FootprintMeters();
            _tileColliders = CollapseFootprint.Collect(
                Runner.GetPhysicsScene(), _tileCollider, transform.position, footprint, _maxTileSpan);

            // 테두리 아트는 <b>실제로 꺼진 묶음의 경계</b>에 맞춘다.
            //
            // 명목 발자국(4m)을 그대로 쓰면 안 된다 — 타일 크기가 자리마다 달라 실제 묶음이 3.7m 일
            // 수도 4.2m 일 수도 있다. 그러면 테두리가 구멍 안쪽에 뜨거나 밖으로 비어져 나온다
            // (사용자 지적 2026-09-18 "4x4 테두리에 붙어야 하는 거 아니야").
            Bounds union = _tileCollider.bounds;
            for (int i = 0; i < _tileColliders.Length; i++)
            {
                if (_tileColliders[i] != null)
                {
                    union.Encapsulate(_tileColliders[i].bounds);
                }
            }
            _tileSize = union.size;
            _holeCenter = union.center;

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
            }
            _companionColliders = companions.ToArray();
            _companionRenderers = CollectCompanionRenderers(_companionColliders);
            for (int i = 0; i < _companionColliders.Length; i++)
            {
                _companionColliders[i].enabled = false;
            }
            _tileRenderers = tileRenderers.ToArray();
            SetVisible(_tileRenderers, false);
            SetVisible(_companionRenderers, false);
            ShowDebris();
        }

        // 타일 바로 아래 겹쳐 깔린 조각 — 설치 낙차 검사(TrapSiteProbe)가 건너뛴 그 조각이다. 같은 술어로
        // 찾아야 "설치는 됐는데 안 떨어진다"가 안 생긴다. 타일의 발자국 그대로, 높이는 타일 윗면부터
        // 아랫면 아래 허용 틈까지 상자로 훑는다.
        private Collider[] FindCompanions(Collider tile, Bounds tileBounds)
        {
            float bottom = tileBounds.min.y - CollapseCompanion.MaxGapMeters;
            Vector3 center = new Vector3(tileBounds.center.x, (tileBounds.max.y + bottom) * 0.5f, tileBounds.center.z);
            Vector3 halfExtents = new Vector3(tileBounds.extents.x, (tileBounds.max.y - bottom) * 0.5f, tileBounds.extents.z);
            int count = Runner.GetPhysicsScene().OverlapBox(center, halfExtents, CompanionHits, Quaternion.identity, ~0,
                QueryTriggerInteraction.Ignore);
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

        private static readonly Collider[] CompanionHits = new Collider[16];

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
            HideFallenPieces();
            FitRimToTile();
            _debris.SetActive(true);
            HideLid();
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

        // <b>아래층에 쌓이는 잔해는 쓰지 않는다(팀 결정 2026-09-13).</b> 아트는 낙차 3m를
        // 가정해 떨어진 판자·잔해를 로컬 y = -3 에 두었는데, 층고는 자리마다 다르고(실측
        // 0.1~4.6m) 아래층에 물건이 생기는 것 자체를 원하지 않는다. 구멍 테두리에 남는
        // 부러진 판자(경첩, y=0)만 보여 준다.
        private void HideFallenPieces()
        {
            foreach (Transform piece in _debris.transform)
            {
                if (piece.localPosition.y < -1f)
                {
                    piece.gameObject.SetActive(false);
                }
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
            int count = Runner.GetPhysicsScene().Raycast(origin, Vector3.down, TileHits, _probeRange, ~0,
                QueryTriggerInteraction.Ignore);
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

        private static readonly RaycastHit[] TileHits = new RaycastHit[16];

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
