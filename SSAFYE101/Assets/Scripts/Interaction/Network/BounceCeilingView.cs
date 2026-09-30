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
        // 돌려 쓰는 칸 수. 8 이면 주먹 기계에 밀려 길게 연쇄될 때(-466) 앞쪽 구멍이 덮어써져
        // 지나온 자리가 다시 메워졌다(실측 2026-09-20: 밀기 네 번에 구멍 8칸을 다 썼다). 24 로 늘린다.
        public const int MaxHoles = 24;

        // 천장 접촉 지점(머리 위치, 월드) — <b>돌려 쓰는 칸</b> 8개. HoleSerial 은 지금까지 기록한 총수이고 칸은
        // serial % MaxHoles. 칸이 차면 가장 오래된 것을 덮어쓴다 — 예전엔 8개가 차면 새 접촉이 아예 기록되지 않아
        // "박았는데 자국이 안 난다"가 됐다(2026-09-17 실기).
        [Networked, Capacity(MaxHoles)] private NetworkArray<Vector3> HolePoints { get; }
        [Networked] public int HoleSerial { get; private set; }

        // <b>어느 천장이 부서지는지도 호스트가 정해 복제한다.</b>
        //
        // 접촉 지점만 복제하고 「천장 면은 각 피어가 그 지점에서 위로 재어 스스로 찾는다 — 씬
        // 지오메트리는 모든 피어에서 같다」고 두었는데, 그 전제가 <b>바닥 붕괴 앞에서 깨진다.</b>
        // 붕괴는 타일 콜라이더를 끄고 그 적용 시점이 호스트(틱)와 클라이언트(Render)에서 달라서,
        // 같은 접촉점에서 위로 재도 한쪽은 이미 사라진 타일을 못 보고 다른 쪽은 본다. 그러면
        // 부서지는 타일 묶음도 잔해 아트의 자리·크기도 화면마다 갈린다 — 바닥 붕괴(2026-09-20
        // 두 창 실측)와 밀가루 구름 높이(집주인 지하·도둑 2층)에서 이미 확인된 병이다.
        //
        // 그래서 같은 처방을 쓴다: 호스트가 접촉을 기록하는 그 자리에서 묶음 경계까지 정해 함께
        // 싣고, 나머지 피어는 그 상자를 받아 쓴다.
        [Networked, Capacity(MaxHoles)] private NetworkArray<Vector3> HoleCenters { get; }
        [Networked, Capacity(MaxHoles)] private NetworkArray<Vector3> HoleSizes { get; }

        // <b>구멍마다 어느 벽이 뚫렸나</b>(-466). 비트: 1=+Z(N), 2=+X(E), 4=-Z(S), 8=-X(W).
        //
        // 주먹 기계에 밀려 옆 칸으로 넘어갈 때, 지나온 칸은 <b>밀린 방향</b>의 벽이 뚫리고 도착 칸은
        // <b>반대쪽</b> 벽이 뚫린 채 시작한다 — "왼쪽에서 오른쪽으로 밀렸으면 지나온 좌우는 뚫려 있고
        // 도착 칸의 오른쪽은 막혀 있다"(사용자 설계 2026-09-18). 뚫린 벽에는 잔해를 세우지 않는다.
        [Networked, Capacity(MaxHoles)] private NetworkArray<byte> HoleWalls { get; }

        public const byte WallNorth = 1;   // +Z
        public const byte WallEast = 2;    // +X
        public const byte WallSouth = 4;   // -Z
        public const byte WallWest = 8;    // -X

        // 수평 방향을 벽 비트로. 밀린 방향(정규화 전 값도 무방)에서 가장 큰 축을 고른다.
        public static byte WallBitOf(Vector3 flatDirection)
        {
            flatDirection.y = 0f;
            // <b>방향이 없으면 어느 벽도 아니다.</b> 0 벡터가 +X(동)로 떨어져, 제자리에서 「나간 쪽」을
            // 물었을 때 엉뚱한 변이 뚫렸다(사용자 지적 2026-09-21).
            if (flatDirection.sqrMagnitude < 0.000001f)
            {
                return 0;
            }
            if (Mathf.Abs(flatDirection.x) >= Mathf.Abs(flatDirection.z))
            {
                return flatDirection.x >= 0f ? WallEast : WallWest;
            }
            return flatDirection.z >= 0f ? WallNorth : WallSouth;
        }

        public static byte OppositeWall(byte wall)
        {
            if (wall == WallNorth) return WallSouth;
            if (wall == WallSouth) return WallNorth;
            if (wall == WallEast) return WallWest;
            if (wall == WallWest) return WallEast;
            return 0;
        }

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
            HostRecordHole(headPoint, 0);
        }

        // walls = 이 구멍에서 뚫린 벽 비트(0 이면 사방이 잔해로 둘러싸인 첫 구멍).
        public void HostRecordHole(Vector3 headPoint, byte walls)
        {
            if (!HasStateAuthority)
            {
                return;
            }
            // 묶음까지 <b>여기서</b> 정한다 — 기록과 같은 순간의 지오메트리를 봐야 한다.
            Bounds hole = default;
            if (TryFindCeilingTile(Runner.GetPhysicsScene(), headPoint, _probeUp, _maxTileSpan,
                    out Collider tile, out Vector3 point))
            {
                if (_context == null)
                {
                    _context = InteractionLedgerContext.FindInScene(gameObject.scene);
                }
                // <b>구멍은 밟은 자리 위의 한 칸이다.</b> 타일이 2m 격자라 한 칸이 곧 2×2m 구멍이고
                // (463 에서 정한 규칙), 발자국으로 이웃까지 묶으면 경계 근처에서 두 칸이 열려 천장에
                // 긴 자국이 남았다 — 「바닥붕괴처럼 깔쌈하게」가 안 되는 이유였다(사용자 지적 2026-09-21).
                hole = tile.bounds;
            }
            int slot = HoleSerial % MaxHoles;
            HolePoints.Set(slot, headPoint);
            HoleCenters.Set(slot, hole.center);
            HoleSizes.Set(slot, hole.size);   // 크기 0 = 뚫을 천장이 없었다
            HoleWalls.Set(slot, walls);
            HoleSerial++;
        }

        public override void Spawned()
        {
            ApplyPending();   // 늦게 합류한 피어 — 이미 난 자국을 지금 적용한다
        }

        public override void Render()
        {
            ApplyPending();
            DropRubbleOnCollapsedTiles();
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
                int slot = _applied % MaxHoles;
                OpenHole(HolePoints.Get(slot), new Bounds(HoleCenters.Get(slot), HoleSizes.Get(slot)), HoleWalls.Get(slot));
                _applied++;
            }
        }

        // 이 거리 안에 이미 자국이 있으면 새로 만들지 않고 그 자국을 이번 접촉점으로 옮긴다 — 재무장마다 같은
        // 자리에 박으면 자국이 여덟 장 겹쳐 검은 덩어리가 됐다(2026-09-17 실기). 한 자리 한 자국이면 충분하다.
        private const float MarkMergeMeters = 1.0f;

        private void OpenHole(Vector3 headPoint, Bounds hole, byte walls)
        {
            if (hole.size.sqrMagnitude < 0.0001f)
            {
                return;   // 호스트가 기록할 때 뚫을 천장이 없었다 — 각 피어가 다시 찾지 않는다
            }
            BreakCeiling(hole, walls);

            // <b>자국 데칼은 더 이상 그리지 않는다</b>(사용자 결정 2026-09-18). 예전에는 타일을 두고
            // "구멍 그림"만 아랫면에 붙였는데, 이제 진짜로 뚫으므로 그 그림이 구멍 위에 한 겹 더
            // 얹히는 꼴이다. _markPrefab 배선은 남겨 두되 쓰지 않는다 — 구멍을 못 뚫는 자리에서
            // 흔적만 남기고 싶어지면 여기만 되살리면 된다.
            //
            // 되살릴 때 <b>자국 자리는 천장 면 위의 점</b>이어야 한다. 예전에는 TryFindCeilingTile 이
            // 돌려주던 접촉점을 썼는데, 이제 천장 찾기는 호스트가 기록할 때 한 번만 한다 — 머리 지점
            // (headPoint)에서 위로 다시 재든, 복제된 상자의 아랫면을 쓰든 그때 정하면 된다.
            return;
#pragma warning disable 162
            if (_markPrefab == null)
            {
                return;
            }
            Vector3 point = new Vector3(headPoint.x, hole.min.y, headPoint.z);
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
        // <b>칸마다 테두리 네 조각을 들고 있는다.</b> 나중에 그 칸의 한 벽이 뚫리면(주먹에 밀려
        // 지나갈 때) 그 방향 조각만 걷어내야 한다 — 「지나온 좌우는 뚫려 있고 도착 칸의 나갈 쪽은
        // 막혀 있다」(-466 설계). 들고 있지 않으면 지나간 칸마다 사방 테두리가 남아 구멍이 아니라
        // 칸마다 액자가 걸린 그림이 된다(사용자 지적 2026-09-21).
        // <b>테두리 한 조각과 그것이 맡은 변.</b>
        //
        // 변은 <b>세워 놓고 재서</b> 정한다. 예전에는 「몇 번째로 돌려 세웠나」(q)로 변을 알아냈는데,
        // 그것은 잔해 아트가 앞쪽 변을 로컬 +Z 에 두고 있다는 <b>아트의 약속</b>에 얹힌 계산이다 —
        // 아트가 바뀌면(경첩이 다른 축에 서거나 한 겹 더 감싸이면) 표가 말없이 틀어져 엉뚱한 변이
        // 걷힌다(사용자 지적 2026-09-21 "잔해 에셋 바뀌면 그것마저 바뀌는 것이냐"). 세운 조각이
        // 실제로 어디에 붙었는지를 칸 중심과 견주면 아트가 무엇이든 맞는 변이 나온다.
        //
        // 널빤지 <b>실물</b>(SpawnPlankColliders 의 보이지 않는 상자)도 조각마다 함께 들고 있는다.
        // 아트만 지우면 뚫린 변에 턱이 남아 밀려 나가다 걸린다.
        private sealed class CellPiece
        {
            public GameObject Art;
            public readonly List<GameObject> Solids = new List<GameObject>();
            public byte Wall;
        }

        private sealed class CellRim
        {
            public readonly List<CellPiece> Pieces = new List<CellPiece>();
            public byte OpenWalls;
        }

        private readonly Dictionary<Collider, CellRim> _rims = new Dictionary<Collider, CellRim>();

        // 이미 부순 칸의 벽을 뒤늦게 뚫는다 — 그 변을 맡은 조각을 지운다.
        private void OpenWalls(Collider tile, byte walls)
        {
            if (tile == null || walls == 0 || !_rims.TryGetValue(tile, out CellRim rim))
            {
                return;
            }
            rim.OpenWalls |= walls;
            for (int i = rim.Pieces.Count - 1; i >= 0; i--)
            {
                CellPiece piece = rim.Pieces[i];
                if (piece.Wall == 0 || (walls & piece.Wall) == 0)
                {
                    continue;
                }
                DestroyPiece(piece);
                rim.Pieces.RemoveAt(i);
            }
        }

        private static void DestroyPiece(CellPiece piece)
        {
            if (piece.Art != null)
            {
                Destroy(piece.Art);
                piece.Art = null;
            }
            for (int i = 0; i < piece.Solids.Count; i++)
            {
                if (piece.Solids[i] != null)
                {
                    Destroy(piece.Solids[i]);
                }
            }
            piece.Solids.Clear();
        }

        // 세워 놓은 조각이 <b>어느 변에 붙었나</b> — 보이는 부분의 상자를 칸 중심과 견준다.
        // 한가운데 놓인 것(칸 반지름의 1/4 도 못 벗어난 것)은 어느 변도 아니라 두고, 걷어내지 않는다.
        private static byte WallOfPiece(Transform art, Bounds tileBounds)
        {
            Renderer[] parts = art.GetComponentsInChildren<Renderer>(includeInactive: false);
            if (parts.Length == 0)
            {
                return 0;
            }
            Bounds box = parts[0].bounds;
            for (int i = 1; i < parts.Length; i++)
            {
                box.Encapsulate(parts[i].bounds);
            }
            Vector3 offset = box.center - tileBounds.center;
            offset.y = 0f;
            float slack = Mathf.Max(tileBounds.extents.x, tileBounds.extents.z) * 0.25f;
            return offset.magnitude < slack ? (byte)0 : WallBitOf(offset);
        }

        // <b>남이 그 칸을 진짜로 뚫었으면 내 잔해도 걷는다</b>(사용자 요청 2026-09-21
        // "바닥붕괴가 나중에 적용되어서 바운스 파괴 에셋마저 없애는 건 어때").
        //
        // 바운스 구멍은 <b>보이기만</b> 뚫는다 — 타일 콜라이더는 남긴다. 그 자리에 세운 테두리
        // 널빤지는 실물(밟는 턱)이 있다. 그런데 나중에 같은 칸에 <b>바닥붕괴</b>가 걸리면 붕괴는
        // 타일 콜라이더를 <b>끈다</b>: 바닥은 사라졌는데 내 널빤지 턱만 남아 「구멍 위에 서 있는데
        // 안 떨어지는 자리」가 된다(사용자 실기 2026-09-21). 붕괴의 테두리 아트와 두 겹으로
        // 겹치기도 한다.
        //
        // 그래서 <b>칸이 꺼진 것을 보면 그 칸의 잔해를 지운다.</b> 누가 껐는지는 묻지 않는다 —
        // 「내 잔해는 바닥이 있는 칸에만 선다」는 규칙 하나로 족하다. 각 피어가 자기 화면의
        // 실물을 지우는 것이라 호스트와 클라이언트가 어긋나지 않는다(콜라이더 끄기는 붕괴가
        // 복제된 사실로 이미 맞춰 둔 것이다).
        private readonly List<Collider> _collapsedTiles = new List<Collider>();

        // <b>타일별 잔해 장부(정적).</b> 함정이 사라져도(사용 한도 2회·회수) 잔해와 널빤지 턱은 남는다 — 그 뒤에
        // 같은 칸에 바닥붕괴가 걸리면 걷을 주체가 없어 「구멍 위에 서 있는데 안 떨어지는 자리」가 되돌아온다.
        // 이 뷰가 살아 있을 때는 아래 DropRubbleOnCollapsedTiles 가 걷고, 죽은 뒤에는 붕괴 쪽(FloorCollapseView)이
        // 타일 콜라이더를 끄면서 DropRubbleOn 을 불러 걷는다. 열쇠는 타일 콜라이더라 러너마다 다른 실물이고
        // (멀티피어), 맵이 내려가면 열쇠가 죽어 다음 등록 때 정리된다. 각 피어가 제 화면의 실물을 지운다.
        private static readonly Dictionary<Collider, List<GameObject>> RubbleByTile = new Dictionary<Collider, List<GameObject>>();
        private static readonly List<Collider> DeadTiles = new List<Collider>();

        private static void RememberRubble(Collider tile, GameObject piece)
        {
            if (tile == null || piece == null)
            {
                return;
            }
            if (!RubbleByTile.TryGetValue(tile, out List<GameObject> list))
            {
                PruneDeadTiles();
                list = new List<GameObject>();
                RubbleByTile[tile] = list;
            }
            list.Add(piece);
        }

        private static void PruneDeadTiles()
        {
            DeadTiles.Clear();
            foreach (KeyValuePair<Collider, List<GameObject>> entry in RubbleByTile)
            {
                if (entry.Key == null)
                {
                    DeadTiles.Add(entry.Key);
                }
            }
            for (int i = 0; i < DeadTiles.Count; i++)
            {
                RubbleByTile.Remove(DeadTiles[i]);
            }
        }

        // 바닥붕괴가 이 타일을 껐다 — 그 칸에 선 바운스 잔해·널빤지를 걷는다. 뷰가 이미 사라졌어도 된다.
        public static void DropRubbleOn(Collider tile)
        {
            if (tile == null || !RubbleByTile.TryGetValue(tile, out List<GameObject> list))
            {
                return;
            }
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null)
                {
                    Destroy(list[i]);
                }
            }
            RubbleByTile.Remove(tile);
        }

        private void DropRubbleOnCollapsedTiles()
        {
            if (_rims.Count == 0)
            {
                return;
            }
            _collapsedTiles.Clear();
            foreach (KeyValuePair<Collider, CellRim> entry in _rims)
            {
                if (entry.Key == null || !entry.Key.enabled)
                {
                    _collapsedTiles.Add(entry.Key);
                }
            }
            for (int i = 0; i < _collapsedTiles.Count; i++)
            {
                if (!_rims.TryGetValue(_collapsedTiles[i], out CellRim rim))
                {
                    continue;
                }
                for (int q = 0; q < rim.Pieces.Count; q++)
                {
                    DestroyPiece(rim.Pieces[q]);
                }
                rim.Pieces.Clear();
                _rims.Remove(_collapsedTiles[i]);
            }
        }

        private void BreakCeiling(Bounds hole, byte walls)
        {
            PhysicsScene physics = Runner.GetPhysicsScene();
            // 상자는 호스트가 정한 것이다 — 여기서 앵커를 다시 찾지 않는다(HoleCenters 주석).
            Collider[] tiles = CollapseFootprint.CollectInBounds(physics, hole, _maxTileSpan);

            for (int i = 0; i < tiles.Length; i++)
            {
                Collider tile = tiles[i];
                if (tile == null || !tile.enabled)
                {
                    continue;
                }
                if (_brokenTiles.Contains(tile))
                {
                    OpenWalls(tile, walls);   // 이미 부순 칸 — 이번에 뚫린 벽만 걷어낸다
                    continue;
                }
                Bounds b = tile.bounds;
                // <b>콜라이더는 그대로 둔다.</b> 겉모습만 바꾼다 — 렌더러를 끄고 그 자리에 잔해를 세운다.
                _hiddenRenderers.AddRange(FloorTileVisual.CollectRenderers(tile, b));
                CollectCompanions(physics, tile, b);
                _brokenTiles.Add(tile);
                SpawnRubble(tile, b, walls);
            }
            FloorTileVisual.SetVisible(_hiddenRenderers.ToArray(), false);
        }

        // <b>부서진 널빤지를 그 자리에 세운다.</b> 잔해 아트는 바닥용이라 테두리 경첩이 윗면에 붙어 있다 —
        // 천장에서는 뒤집어 달아야 아래서 볼 때 부러진 단면이 보인다. 떨어진 조각(FallenBoard·Litter)은
        // 바닥 붕괴에서도 숨기는 것이라(아래층에 물건이 생기지 않게) 여기서도 숨긴다.
        private void SpawnRubble(Collider tile, Bounds tileBounds, byte walls)
        {
            if (_rubblePrefab == null)
            {
                return;
            }
            if (!_rims.TryGetValue(tile, out CellRim rim))
            {
                rim = new CellRim();
                _rims[tile] = rim;
            }
            rim.OpenWalls = walls;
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
                // <b>90°·270° 는 가로세로를 바꿔 넣는다.</b> 돌리면 아트의 x·z 가 뒤바뀌므로 배율을 그대로
                // 주면 두 장이 타일을 넘어 삐죽 늘어난다 — 「구멍이 이상하게 생긴다」가 그것이었다
                // (사용자 지적 2026-09-21). 바닥붕괴 테두리(FloorCollapseView.RingRim)가 쓰는 규칙과 같게 맞춘다.
                art.transform.localScale = (q & 1) == 1 ? new Vector3(sz, 1f, sx) : new Vector3(sx, 1f, sz);
                TrapRubbleRim.HideFallenPieces(art.transform);   // 떨어진 조각·부스러기는 안 쓴다(붕괴와 같은 헬퍼)
                TrapRubbleRim.FillEdgeMidpoints(art.transform);
                // <b>한 장이 한 변만 칠한다.</b> 잔해 아트 한 장은 앞뒤 두 변을 덮는데(TrapRubbleRim 주석)
                // 네 장을 90°씩 돌려 겹치면 변마다 <b>두 겹</b>이 되어, 뚫린 자리에 판자가 그대로 깔린
                // 것처럼 보였다(사용자 지적 2026-09-21 "모든 4방향에 부서진 나무판자 그대로"). 뒤쪽 변을
                // 끄면 네 장이 각각 한 변을 맡아 한 겹이 되고, 벽 장부로 그 변만 걷어낼 수도 있게 된다.
                KeepFrontEdgeOnly(art.transform);
                art.SetActive(true);
                // <b>잔해는 타일의 루트 밑에 붙인다</b> — 함정 밑도, 씬만 옮기는 것도 아니다. 함정이 먼저 사라지면
                // (사용 한도·회수) 잔해 목록은 비워지므로 그 뒤로는 맵과 운명을 같이해야 하는데, 이 프로젝트는 빌드도
                // 멀티피어 모드라 경기 씬이 러너 씬으로 <b>병합</b>되고, 리겜 때 맵을 내리는 것은 씬 언로드가 아니라
                // 병합 루트([Game Main]) 파괴다(NetworkSceneManagerDefault.UnloadSceneCoroutine). 씬만 타일 것으로
                // 맞춘 잔해는 그 루트 밖의 뿌리 오브젝트라 살아남아 새 맵 위에 겹쳐 보였다(사용자 보고 2026-09-22
                // "리겜하고 나면 바운스패드 잔해가 남아 기존 맵과 겹침" — 빌드 g 로 재확인). 타일의 루트 밑이면 병합
                // 루트가 파괴될 때 함께 사라지고, 단일 피어의 additive 언로드에서도 같은 뜻이다. 루트는 병합 루트 아니면
                // 맵의 뿌리 오브젝트라 배율 1 이고, 월드 자세를 유지해 붙이므로 잔해 배율은 그대로다.
                art.transform.SetParent(tile.transform.root, true);
                // <b>뚫린 변에는 잔해를 세우지 않는다</b>(-466). 밀려 지나온 쪽은 열려 있어야 그
                // 방향으로 넘어간 것이 보이고, 막힌 쪽은 잔해가 남아 "여기서 멈췄다"가 읽힌다.
                // 어느 변을 맡았는지는 <b>세워 놓고 재서</b> 안다 — 회전 번호로 따지지 않는다.
                byte wall = WallOfPiece(art.transform, tileBounds);
                if (wall != 0 && (walls & wall) != 0)
                {
                    Destroy(art);
                    continue;
                }
                var piece = new CellPiece { Art = art, Wall = wall };
                _rubble.Add(art);
                RememberRubble(tile, art);
                rim.Pieces.Add(piece);
                SpawnPlankColliders(art, tile, tileBounds.max.y, piece);
            }
        }

        // 널빤지 실물이 바닥 면 위로 <b>세워지는</b> 높이(m).
        //
        // 처음에는 아트 높이를 이 값으로 <b>자르게</b> 두었는데 아무 느낌이 없었다(사용자 2026-09-20
        // "티가 안 남"). 잔해는 천장 타일 <b>아랫면</b>에 매달려 있어서 위층 바닥 면 위로는 많아야 7cm
        // 나오고, 대부분은 아예 바닥 밑에 묻힌다 — 자르나 마나 밟을 것이 없었다. 그래서 자르는 대신
        // <b>이 높이까지 올려 세운다.</b>
        //
        // 접지 중 CharacterController.stepOffset 은 0.3 이라 그보다 낮게 둔다 — 널빤지를 딛는 턱은
        // 분명히 느껴지되 점프 없이 그냥 걸어도 스윽 넘어간다.
        private const float PlankStepLipMeters = 0.2f;

        // <b>널빤지에 실물을 준다.</b> 잔해 아트에는 콜라이더가 하나도 없어서 지금은 테두리를 그대로
        // 통과한다. 아트 메시를 그대로 쓰면 조각마다 볼록 메시를 구워야 하고, 부러진 단면이 뾰족해
        // 발이 걸린다. 그래서 조각 하나당 <b>보이지 않는 축 정렬 상자 하나</b>를 세운다.
        //
        // 상자의 바닥과 가로세로는 아트를 따르고, <b>윗면만 바닥 면 + PlankStepLipMeters 로 올린다.</b>
        // 아트를 그대로 따르면 널빤지가 천장 아랫면에 매달려 있어 바닥 위로 거의 안 나온다 — 밟을
        // 것이 없다. 넘는 높이를 아트가 아니라 이 값이 정하므로, 타일 두께가 어떻든 같은 턱이 난다.
        //
        // 상자는 씬 루트에 둔다. 아트 밑에 달면 회전(180°)과 비균등 배율(sx·sz)을 물려받아 상자가
        // 기울고 늘어난다. _rubble 에 함께 넣으므로 함정이 사라질 때 같이 지워진다.
        private void SpawnPlankColliders(GameObject art, Collider tile, float floorTop, CellPiece rimPiece)
        {
            foreach (Transform piece in art.transform)
            {
                if (!piece.gameObject.activeSelf)
                {
                    continue;
                }
                Renderer[] parts = piece.GetComponentsInChildren<Renderer>(includeInactive: false);
                if (parts.Length == 0)
                {
                    continue;
                }
                Bounds box = parts[0].bounds;
                for (int i = 1; i < parts.Length; i++)
                {
                    box.Encapsulate(parts[i].bounds);
                }
                float top = floorTop + PlankStepLipMeters;
                float bottom = Mathf.Min(box.min.y, top - PlankStepLipMeters);
                var solid = new GameObject(piece.name + "_Solid");
                solid.layer = tile.gameObject.layer;
                solid.transform.position = new Vector3(box.center.x, (top + bottom) * 0.5f, box.center.z);
                solid.AddComponent<BoxCollider>().size = new Vector3(box.size.x, top - bottom, box.size.z);
                solid.transform.SetParent(tile.transform.root, true);   // 잔해와 같은 이유(SpawnRubble 주석) — 맵과 함께 내려간다
                _rubble.Add(solid);
                RememberRubble(tile, solid);
                rimPiece.Solids.Add(solid);
            }
        }

        // 잔해 한 장에서 <b>앞쪽 변</b>만 남긴다. 조각의 로컬 z 부호가 변을 가른다
        // (TrapRubbleRim.FillEdgeMidpoints 가 쓰는 것과 같은 기준이다).
        private static void KeepFrontEdgeOnly(Transform art)
        {
            if (art == null)
            {
                return;
            }
            foreach (Transform piece in art)
            {
                if (!piece.gameObject.activeSelf)
                {
                    continue;
                }
                if (piece.localPosition.z < 0f)
                {
                    piece.gameObject.SetActive(false);
                }
            }
        }

        // 타일 아래 겹쳐 깔린 조각 — 발자국이 아니라 타일마다 본다(설치 낙차 검사와 같은 술어).
        private void CollectCompanions(PhysicsScene physics, Collider tile, Bounds tileBounds)
        {
            float bottom = tileBounds.min.y - CollapseCompanion.MaxGapMeters;
            Vector3 center = new Vector3(tileBounds.center.x, (tileBounds.max.y + bottom) * 0.5f, tileBounds.center.z);
            Vector3 half = new Vector3(tileBounds.extents.x, (tileBounds.max.y - bottom) * 0.5f, tileBounds.extents.z);
            int count = PhysicsBufferWatch.Check(physics.OverlapBox(center, half, CompanionHits, Quaternion.identity, ~0,
                QueryTriggerInteraction.Ignore), 16, "천장 동반 조각 수집");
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
            // <b>함정을 걷어도 뚫린 천장은 남는다</b>(사용자 지적 2026-09-21 "철거하니 부순 바닥까지 없앤다").
            //
            // 부순 것은 함정이 아니라 집이다. 회수는 판자를 주워 가는 것이지 천장을 고치는 것이 아니다.
            // 되돌리는 것은 <b>세션이 끝날 때뿐</b>이다 — 그때는 hasState 가 거짓으로 온다. 씬 지오메트리는
            // 판을 넘어 살아 있어서, 그 자리에서는 원래대로 돌려놓아야 다음 판에 깨진 천장이 안 남는다.
            if (hasState)
            {
                _rubble.Clear();
                _brokenTiles.Clear();
                _hiddenRenderers.Clear();
                _rims.Clear();
                _marks.Clear();
                return;
            }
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
            _rims.Clear();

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
        //
        // <b>천장 표시(Ceiling)만 붙은 물건은 구멍이 나는 타일이 아니다.</b> 예전에는 「위에서 보면 바닥」
        // (Refine(…, up) == Floor)으로 골랐는데, 그 식은 Ceiling 표시도 Floor 로 돌려줘 천장에 매달린 램프·
        // 샹들리에(높이 1.4m)와 욕실 천장 판이 <b>타일</b>로 뽑혔다. 그러면 램프만 가리고 그 자리에 잔해가 서며
        // 진짜 위층 바닥 타일은 그대로 남는다(사용자 지적 2026-09-22 "잔해는 있는데 기존 바닥 타일은 안
        // 사라지는 경우"; 실측: 1층 천장 램프 15개 전부 위에 바닥 타일이 있다).
        //
        // 그래서 뽑는 것은 <b>바닥 표시가 있는 판</b>과 <b>얇은 천장 판</b>(욕실 천장 판 70장·2층 천장 판 —
        // 위에 아무것도 없어 그것이 곧 천장이다)이다. 얇은 판 바로 위에 바닥 타일이 있으면 그 바닥을 타일로
        // 돌려준다 — 판은 그 타일의 동반 조각(CollapseCompanion)이라 함께 가려진다.
        //
        // <b>두꺼운 물건(램프·샹들리에)은 타일이 아니다.</b> 기본 답은 "천장 없음"이라 접근 단계에서 통과
        // 설정이 걸리지 않고(매달림 없음) 구멍 기록도 크기 0 으로 남는다. 다만 <b>접촉 판정</b>만은
        // acceptCeilingProps 로 물건도 받는다 — 머리가 램프에 부딪히면 기절·피해는 그대로 주고, 그것으로
        // 끝이다(사용자 확정 2026-09-22 "램프에 박치기하고 끝"). 그때 point 는 물건에 닿은 점이다.
        public static bool TryFindCeilingTile(PhysicsScene physics, Vector3 from, float range, float maxTileSpan,
            out Collider tile, out Vector3 point, bool acceptCeilingProps = false)
        {
            if (!TryFindCeilingContact(physics, from, range, maxTileSpan, out Collider contact, out point, out bool contactIsFloorTile))
            {
                tile = null;
                return false;
            }
            if (contactIsFloorTile)
            {
                tile = contact;
                return true;
            }
            Bounds contactBounds = contact.bounds;
            if (contactBounds.size.y > CeilingSlabMaxThickness)
            {
                // 두꺼운 천장 물건 — 박치기 상대로만 인정한다.
                tile = acceptCeilingProps ? contact : null;
                return acceptCeilingProps;
            }
            // 얇은 천장 판 — 바로 위에 바닥 타일이 있으면 그것이 진짜 타일이다(판은 동반 조각으로 가려진다).
            float reach = (contactBounds.max.y - point.y) + CollapseCompanion.MaxGapMeters;
            if (TryFindCeilingContact(physics, point, reach, maxTileSpan, out Collider above, out _, out bool aboveIsFloorTile, floorTilesOnly: true)
                && aboveIsFloorTile)
            {
                tile = above;
                return true;
            }
            tile = contact;
            return true;
        }

        // 천장 표시뿐인 물건을 "판"으로 봐 주는 두께 상한(m). 욕실 천장 판 0.26, 2층 천장 판 0.63 은 판이고
        // 램프 1.4 는 물건이다.
        public const float CeilingSlabMaxThickness = 0.7f;

        // 천장 표시뿐인 <b>두꺼운 물건</b>(램프·샹들리에)인가 — 타일도 판도 아닌, 머리를 찧고 끝나는 상대.
        public static bool IsCeilingProp(Collider collider)
        {
            return collider != null && !collider.isTrigger
                && TrapSurface.Resolve(collider) == TrapSurfaceKind.Ceiling
                && collider.bounds.size.y > CeilingSlabMaxThickness;
        }

        // 머리 위로 가장 가까운 아랫면 — 바닥 타일이거나 천장 표시뿐인 물건. floorTilesOnly 면 후자는 건너뛴다.
        private static bool TryFindCeilingContact(PhysicsScene physics, Vector3 from, float range, float maxTileSpan,
            out Collider contact, out Vector3 point, out bool isFloorTile, bool floorTilesOnly = false)
        {
            int count = PhysicsBufferWatch.Check(physics.Raycast(from, Vector3.up, CeilingHits, range, ~0, QueryTriggerInteraction.Ignore), 32, "머리 위 천장 찾기");
            contact = null;
            point = from;
            isFloorTile = false;
            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = CeilingHits[i];
                if (hit.collider == null || hit.distance >= nearest || hit.normal.y > -TrapSurfaceOrientation.UpDot)
                {
                    continue;   // 아랫면이 아니면 천장이 아니다
                }
                // 원시 표시로 가른다. Floor|Ceiling(9) 조합(바닥판 2,550곳의 표시)은 바닥이고, Ceiling 만 붙은 것은
                // 천장 물건이다. Refine 을 거치면 둘이 같은 Floor 가 되어 구분이 사라진다(위 주석).
                TrapSurfaceKind marked = TrapSurface.Resolve(hit.collider);
                bool floorTile = (marked & TrapSurfaceKind.Floor) != TrapSurfaceKind.None;
                bool ceilingThing = !floorTile && marked == TrapSurfaceKind.Ceiling;
                if (!floorTile && (floorTilesOnly || !ceilingThing))
                {
                    continue;   // 슬래브·지형·가구는 자국을 내지 않는다
                }
                Vector3 span = hit.collider.bounds.size;
                if (span.x > maxTileSpan || span.z > maxTileSpan)
                {
                    continue;
                }
                nearest = hit.distance;
                contact = hit.collider;
                point = hit.point;
                isFloorTile = floorTile;
            }
            return contact != null;
        }

        // RaycastNonAlloc 은 <b>가까운 순으로 채우지 않는다</b> — 잘리면 어느 것이 빠질지 정해지지
        // 않아 피어마다 다른 천장을 고를 수 있다. 널빤지가 선 뒤에는 머리 위로 쉽게 여덟을 넘는다.
        private static readonly RaycastHit[] CeilingHits = new RaycastHit[32];
    }
}
