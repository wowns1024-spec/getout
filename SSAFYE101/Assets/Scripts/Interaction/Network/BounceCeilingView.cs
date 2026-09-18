using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 바운스 패드의 <b>천장 박치기 자국</b> — 발사된 도둑의 머리가 천장(위층 바닥 타일)에 닿으면 그 타일의
    // 겉모습을 <b>부서진 널빤지</b>로 갈아끼운다. 바닥 붕괴가 쓰는 것과 같은 잔해 아트다.
    //
    // <b>콜라이더는 살려 둔다 — 통과할 수 있는 구멍은 바닥 붕괴 하나뿐이다</b>(사용자 결정 2026-09-18:
    // "각 함정 기능 최대한 안 겹치게"). 바운스는 발사·기절·피해로 이미 제 몫이 있고, 여기까지 뚫으면
    // 붕괴와 하는 일이 같아진다.
    //
    // 크기는 맵의 타일 크기가 아니라 장부 컨텍스트의 인스펙터 값이다
    // (InteractionLedgerContext.BounceCeilingHoleMeters, 바닥 붕괴 4m 와 짝을 이루는 2m).
    //
    // 왜 「진짜 구멍」이 아닌가. 캡슐 지름이 1.000m 라(실측 2026-09-18) 통과를 막으려면 구멍이 1m 보다
    // 뚜렷하게 작아야 하는데, 타일을 1m 로 쪼개면 계열마다 0.91~1.04m 로 흩어져 <b>자리마다 통과 여부가
    // 갈린다</b>. 그 애매함이 제일 나쁘다.
    //
    // 접촉 판정은 Host(NetworkPlacedTrapAuthority)가 하고 여기는 <b>지점만</b> 복제한다. 천장 면은 각 피어가
    // 그 지점에서 위로 재어 스스로 찾는다 — 씬 지오메트리는 모든 피어에서 같다(FloorCollapseView 와 같은 이유).
    //
    // 재무장으로 여러 번 터질 수 있어 자국이 여럿이다. 함정이 사라지면(회수·판 종료) 전부 지운다.
    [RequireComponent(typeof(NetworkPlacedTrapAuthority))]
    public sealed class BounceCeilingView : NetworkBehaviour
    {
        public const int MaxHoles = 8;

        // 천장 접촉 지점(머리 위치, 월드) — <b>돌려 쓰는 칸</b> 8개. HoleSerial 은 지금까지 기록한 총수이고 칸은
        // serial % MaxHoles. 칸이 차면 가장 오래된 것을 덮어쓴다 — 예전엔 8개가 차면 새 접촉이 아예 기록되지 않아
        // "박았는데 자국이 안 난다"가 됐다(2026-09-17 실기).
        [Networked, Capacity(MaxHoles)] private NetworkArray<Vector3> HolePoints { get; }
        [Networked] public int HoleSerial { get; private set; }

        // 지금까지 기록된 접촉 수(늦게 합류한 피어가 볼 수 있는 건 마지막 8개).
        public int HoleCount => HoleSerial;

        // 자국 데칼(쿼드 하나, BounceCeilingMark.prefab). 비어 있으면 자국 없이 기절만 건다.
        [SerializeField] private GameObject _markPrefab;
        // 자국 한 변(m). 사람 머리보다 크게 — 박은 자리가 한눈에 보이게.
        [SerializeField] private float _markSize = 1.2f;
        // 한 변이 이보다 큰 것은 타일이 아니라 방바닥(FloorCollapseView 와 같은 값). 지형·큰 슬래브에는 자국을 안 낸다.
        [SerializeField] private float _maxTileSpan = 6f;
        // 접촉 지점에서 위로 재는 사거리 — 머리와 천장 사이 여유.
        [SerializeField] private float _probeUp = 0.6f;

        // 쿼드 메시의 보이는 면 법선은 -Z 다. 아래서 보이려면 그 면이 아래를 향해야 한다.
        private static readonly Vector3 QuadFacing = new Vector3(0f, 0f, -1f);
        private const float MarkOffsetMeters = 0.01f;   // 천장 면에서 살짝 띄운다 — 면과 겹쳐 깜빡이지 않게

        private int _applied;
        private readonly List<GameObject> _marks = new List<GameObject>();

        // 부서뜨린 천장 — 함정이 사라지면 되돌린다(자국은 함정이 있는 동안의 상태다, FloorCollapseView 와 같은 규칙).
        private readonly List<Collider> _brokenTiles = new List<Collider>();
        private readonly List<Renderer> _hiddenRenderers = new List<Renderer>();
        private readonly List<GameObject> _rubble = new List<GameObject>();

        // 부서진 널빤지 아트 — 바닥 붕괴가 쓰는 Debris 와 같은 것을 꽂는다(PlacedTrap_Collapse/Debris).
        // 비워 두면 렌더러만 끄고 잔해는 안 세운다.
        [SerializeField] private GameObject _rubblePrefab;
        // 잔해 아트가 가정한 타일 한 변(m) — FloorCollapseView.ArtTileMeters 와 같은 값.
        private const float RubbleArtTileMeters = 2f;
        private InteractionLedgerContext _context;

        private static readonly Collider[] CompanionHits = new Collider[16];

        // Host — 접촉 지점을 기록한다. 칸이 차면 가장 오래된 것을 덮어쓴다.
        public void HostRecordHole(Vector3 headPoint)
        {
            if (!HasStateAuthority)
            {
                return;
            }
            HolePoints.Set(HoleSerial % MaxHoles, headPoint);
            HoleSerial++;
        }

        public override void Spawned()
        {
            ApplyPending();   // 늦게 합류한 피어 — 이미 난 자국을 지금 적용한다
        }

        public override void Render()
        {
            ApplyPending();
        }

        private void ApplyPending()
        {
            if (Runner == null)
            {
                return;
            }
            if (HoleSerial - _applied > MaxHoles)
            {
                _applied = HoleSerial - MaxHoles;   // 너무 뒤처졌다(늦은 합류) — 덮어써 사라진 것은 건너뛴다
            }
            while (_applied < HoleSerial)
            {
                OpenHole(HolePoints.Get(_applied % MaxHoles));
                _applied++;
            }
        }

        // 이 거리 안에 이미 자국이 있으면 새로 만들지 않고 그 자국을 이번 접촉점으로 옮긴다 — 재무장마다 같은
        // 자리에 박으면 자국이 여덟 장 겹쳐 검은 덩어리가 됐다(2026-09-17 실기). 한 자리 한 자국이면 충분하다.
        private const float MarkMergeMeters = 1.0f;

        private void OpenHole(Vector3 headPoint)
        {
            if (!TryFindCeilingTile(Runner.GetPhysicsScene(), headPoint, _probeUp, _maxTileSpan,
                    out Collider ceilingTile, out Vector3 point))
            {
                return;   // 천장이 그새 사라졌다(붕괴·앞선 박치기) — 뚫을 것이 없다
            }
            BreakCeiling(ceilingTile, point);

            // <b>자국 데칼은 더 이상 그리지 않는다</b>(사용자 결정 2026-09-18). 예전에는 타일을 두고
            // "구멍 그림"만 아랫면에 붙였는데, 이제 진짜로 뚫으므로 그 그림이 구멍 위에 한 겹 더
            // 얹히는 꼴이다. _markPrefab 배선은 남겨 두되 쓰지 않는다 — 구멍을 못 뚫는 자리에서
            // 흔적만 남기고 싶어지면 여기만 되살리면 된다.
            return;
#pragma warning disable 162
            if (_markPrefab == null)
            {
                return;
            }
            // 보이는 면(-Z)이 아래를 향하게 눕히고, 자국마다 다르게 보이도록 제자리에서 돌린다.
            Quaternion facing = Quaternion.AngleAxis(Mathf.Repeat(point.x * 37f + point.z * 91f, 360f), Vector3.up)
                * Quaternion.FromToRotation(QuadFacing, Vector3.down);
            for (int i = 0; i < _marks.Count; i++)
            {
                if (_marks[i] != null && (_marks[i].transform.position - point).sqrMagnitude < MarkMergeMeters * MarkMergeMeters)
                {
                    // 가까운 자국은 새로 만들지 않고 <b>이번 접촉점으로 옮긴다</b> — 옛 자리에 두면 머리 바로 위가 아니라
                    // 옆에 보인다(2026-09-17 실기: 0.8m 옆의 옛 자국만 남아 "정확하지 않다").
                    _marks[i].transform.SetPositionAndRotation(point + Vector3.down * MarkOffsetMeters, facing);
                    return;
                }
            }
            // 자국이 상한에 닿았으면 제일 오래된 것부터 지운다(사용자 확정 2026-09-17).
            while (_marks.Count >= MaxHoles)
            {
                if (_marks[0] != null)
                {
                    Destroy(_marks[0]);
                }
                _marks.RemoveAt(0);
            }
            GameObject mark = Instantiate(_markPrefab, point + Vector3.down * MarkOffsetMeters, facing);
            mark.transform.localScale = Vector3.one * _markSize;
            mark.name = "BounceCeilingMark";
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(mark, gameObject.scene);   // 멀티피어: 자기 러너 씬에
            _marks.Add(mark);
#pragma warning restore 162
        }

        // <b>천장을 실제로 뚫는다.</b> 발자국 안의 위층 바닥 타일과, 그 타일에 붙어 있는 동반 조각
        // (타일 크기로 쪼갠 지하 천장 슬래브)을 함께 끈다. 슬래브를 남기면 아래서 볼 때 구멍이
        // 안 보이고 위에서도 안 떨어진다 — 타일과 슬래브는 한 몸이다(CollapseCompanion).
        //
        // 오브젝트를 끄지 않고 콜라이더·렌더러만 끈다(FloorCollapseView 와 같은 이유 — 그 타일에
        // 붙은 TrapSurface·다른 함정의 부모까지 죽는다).
        private void BreakCeiling(Collider anchor, Vector3 point)
        {
            if (_context == null)
            {
                _context = InteractionLedgerContext.FindInScene(gameObject.scene);
            }
            float footprint = _context != null ? _context.BounceCeilingHoleMeters : 0f;
            PhysicsScene physics = Runner.GetPhysicsScene();
            Collider[] tiles = CollapseFootprint.Collect(physics, anchor, point, footprint, _maxTileSpan);

            for (int i = 0; i < tiles.Length; i++)
            {
                Collider tile = tiles[i];
                if (tile == null || !tile.enabled || _brokenTiles.Contains(tile))
                {
                    continue;
                }
                Bounds b = tile.bounds;
                // <b>콜라이더는 그대로 둔다.</b> 겉모습만 바꾼다 — 렌더러를 끄고 그 자리에 잔해를 세운다.
                _hiddenRenderers.AddRange(FloorTileVisual.CollectRenderers(tile, b));
                CollectCompanions(physics, tile, b);
                _brokenTiles.Add(tile);
                SpawnRubble(b);
            }
            FloorTileVisual.SetVisible(_hiddenRenderers.ToArray(), false);
        }

        // <b>부서진 널빤지를 그 자리에 세운다.</b> 잔해 아트는 바닥용이라 테두리 경첩이 윗면에 붙어 있다 —
        // 천장에서는 뒤집어 달아야 아래서 볼 때 부러진 단면이 보인다. 떨어진 조각(FallenBoard·Litter)은
        // 바닥 붕괴에서도 숨기는 것이라(아래층에 물건이 생기지 않게) 여기서도 숨긴다.
        private void SpawnRubble(Bounds tileBounds)
        {
            if (_rubblePrefab == null)
            {
                return;
            }
            Vector3 at = new Vector3(tileBounds.center.x, tileBounds.min.y, tileBounds.center.z);
            float sx = Mathf.Clamp(tileBounds.size.x / RubbleArtTileMeters, 0.5f, 3f);
            float sz = Mathf.Clamp(tileBounds.size.z / RubbleArtTileMeters, 0.5f, 3f);

            // <b>네 방향으로 세운다</b>(사용자 요청 2026-09-18 "정말 머리만 뚫린 것처럼").
            //
            // 잔해 아트는 바닥 붕괴용이라 <b>한쪽 방향으로만</b> 부러진 단면이 나 있다. 한 장만 뒤집어
            // 달면 반대쪽이 비어 "한쪽만 깨진 바닥"으로 보인다. 90°씩 돌려 넷을 겹치면 사방이 부러진
            // 모양이 되어, 아래서 머리로 뚫고 올라온 자국처럼 읽힌다.
            //
            // 회전은 <b>월드 축 기준</b>이다 — 함정의 yaw(설치자가 보던 방향)를 따라가면 타일 격자와
            // 어긋나 마름모가 된다(바닥 붕괴 테두리와 같은 이유).
            for (int q = 0; q < 4; q++)
            {
                GameObject art = Instantiate(_rubblePrefab, at, Quaternion.Euler(180f, q * 90f, 0f));
                art.name = "BounceCeilingRubble_" + q.ToString();
                art.transform.localScale = new Vector3(sx, 1f, sz);
                foreach (Transform piece in art.transform)
                {
                    if (piece.localPosition.y < -1f)
                    {
                        piece.gameObject.SetActive(false);   // 떨어진 조각은 안 쓴다
                    }
                }
                art.SetActive(true);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(art, gameObject.scene);
                _rubble.Add(art);
            }
        }

        // 타일 아래 겹쳐 깔린 조각 — 발자국이 아니라 타일마다 본다(설치 낙차 검사와 같은 술어).
        private void CollectCompanions(PhysicsScene physics, Collider tile, Bounds tileBounds)
        {
            float bottom = tileBounds.min.y - CollapseCompanion.MaxGapMeters;
            Vector3 center = new Vector3(tileBounds.center.x, (tileBounds.max.y + bottom) * 0.5f, tileBounds.center.z);
            Vector3 half = new Vector3(tileBounds.extents.x, (tileBounds.max.y - bottom) * 0.5f, tileBounds.extents.z);
            int count = physics.OverlapBox(center, half, CompanionHits, Quaternion.identity, ~0,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider piece = CompanionHits[i];
                if (piece == null || _brokenTiles.Contains(piece)
                    || !CollapseCompanion.IsCompanion(piece, tile, _maxTileSpan))
                {
                    continue;
                }
                // 조각도 겉모습만 감춘다 — 콜라이더는 살려 둔다(통과 금지).
                _hiddenRenderers.AddRange(piece.GetComponentsInChildren<Renderer>(includeInactive: false));
                _brokenTiles.Add(piece);
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            // 부서뜨린 천장을 되돌린다 — 되돌리지 않으면 다음 판에 깨진 천장이 남는다.
            FloorTileVisual.SetVisible(_hiddenRenderers.ToArray(), true);
            for (int i = 0; i < _rubble.Count; i++)
            {
                if (_rubble[i] != null)
                {
                    Destroy(_rubble[i]);
                }
            }
            _rubble.Clear();
            _brokenTiles.Clear();
            _hiddenRenderers.Clear();

            for (int i = 0; i < _marks.Count; i++)
            {
                if (_marks[i] != null)
                {
                    Destroy(_marks[i]);
                }
            }
            _marks.Clear();
        }

        // 머리 위 천장 타일 — 바닥으로 분류된 콜라이더의 <b>아랫면</b>이고 한 변이 타일 크기인 것. point 는 그 면 위의 접촉점.
        // Host 의 접촉 판정과 각 피어의 자국 적용이 같은 함수를 쓴다 — 두 눈이 다르면 자국이 엉뚱한 곳에 난다.
        public static bool TryFindCeilingTile(PhysicsScene physics, Vector3 from, float range, float maxTileSpan,
            out Collider tile, out Vector3 point)
        {
            int count = physics.Raycast(from, Vector3.up, CeilingHits, range, ~0, QueryTriggerInteraction.Ignore);
            tile = null;
            point = from;
            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = CeilingHits[i];
                if (hit.collider == null || hit.distance >= nearest || hit.normal.y > -TrapSurfaceOrientation.UpDot)
                {
                    continue;   // 아랫면이 아니면 천장이 아니다
                }
                if (TrapSurface.Resolve(hit.collider) != TrapSurfaceKind.Floor)
                {
                    continue;   // 위층 바닥 타일만 — 슬래브·지형·가구는 자국을 내지 않는다
                }
                Vector3 span = hit.collider.bounds.size;
                if (span.x > maxTileSpan || span.z > maxTileSpan)
                {
                    continue;
                }
                nearest = hit.distance;
                tile = hit.collider;
                point = hit.point;
            }
            return tile != null;
        }

        private static readonly RaycastHit[] CeilingHits = new RaycastHit[8];
    }
}
