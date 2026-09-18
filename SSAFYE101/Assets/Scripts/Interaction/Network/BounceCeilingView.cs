using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 바운스 패드의 <b>천장 박치기 자국</b> — 발사된 도둑의 머리가 천장(위층 바닥 타일)에 닿으면 그 자리
    // 천장 아랫면에 "구멍 그림 + 갈라진 금" 데칼을 붙인다. <b>타일은 그대로다</b>(콜라이더·렌더러 모두) —
    // 위층 바닥은 멀쩡하고 아래서만 자국이 보인다. 타일을 실제로 가리면 위층에서 붕괴 구멍과 구분이 안 돼
    // "안 떨어지는 구멍"이 버그로 읽힌다(사용자 확정 2026-09-17).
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
            if (_markPrefab == null
                || !TryFindCeilingTile(Runner.GetPhysicsScene(), headPoint, _probeUp, _maxTileSpan, out _, out Vector3 point))
            {
                return;   // 천장이 그새 사라졌다(붕괴) — 자국 없음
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
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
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
