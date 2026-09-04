using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.Interaction.Network
{
    // 스폰 후보 하나 — 자리와 자세. 실물이 설 자세까지 필요하므로 좌표만이 아니다
    // (하수구는 바닥에 눕고 자동차는 방향이 있다).
    public readonly struct SpawnCandidate
    {
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;

        public SpawnCandidate(Vector3 position, Quaternion rotation)
        {
            Position = position;
            Rotation = rotation;
        }
    }

    // 스폰 자리 표시 — 맵 층이 "여기가 금고/하수구/자동차/장비의 자리다"를 데이터로 적는다.
    //
    // 금고·하수구·자동차·맵 장비는 씬에 미리 놓는 물건이 아니다. 금고와 하수구는 후보
    // 여럿 중 한 곳이 무작위로 뽑히고, 자동차는 5분이 되어야 고정 구역에 나타나며,
    // 맵 장비는 지점마다 후보 목록 중 하나가 무작위로 등장한다. 그래서 맵이 놓는 것은
    // 실물이 아니라 자리 표시이고, 실물은 스폰 배선이 세운다.
    //
    // TrapSurface와 같은 문법이다 — 맵은 사실만 밝히고 판정·선택은 이쪽이 한다.
    //
    // **자식이 있으면 자식 하나하나가 후보이고, 없으면 자기 자신이 후보다.**
    // 후보는 두 모양이다.
    //   점   — 빈 오브젝트. 그 자리 그대로 후보 하나.
    //   영역 — 트리거 BoxCollider가 붙은 오브젝트. 상자 안에서 무작위 점을 뽑아 바닥에
    //          내려 붙인 것이 후보가 된다(상자당 _areaSampleCount개). 방 하나에 상자 하나면
    //          "집 안 어딘가 무작위"가 성립하고, 점을 수십 개 찍을 필요가 없다.
    // 바닥이 없는 표본(창밖·계단 허공)은 버린다. 겹침 검사는 스포너가 따로 한다.
    [DisallowMultipleComponent]
    public sealed class InteractionSpawnPoint : MonoBehaviour
    {
        [SerializeField] private InteractionSpawnKind _kind = InteractionSpawnKind.None;

        [Tooltip("영역 상자 하나에서 뽑는 후보 수. 장비는 이 수가 곧 그 상자에 깔리는 개수의 상한이다.")]
        [SerializeField] private int _areaSampleCount = 8;

        public InteractionSpawnKind Kind => _kind;

        private static readonly RaycastHit[] FloorHits = new RaycastHit[8];

        public void CollectPoints(List<SpawnCandidate> into, PhysicsScene physics, System.Random rng)
        {
            if (into == null)
            {
                return;
            }
            if (transform.childCount == 0)
            {
                Collect(transform, into, physics, rng);
                return;
            }
            foreach (Transform child in transform)
            {
                Collect(child, into, physics, rng);
            }
        }

        private void Collect(Transform node, List<SpawnCandidate> into, PhysicsScene physics, System.Random rng)
        {
            BoxCollider box = node.GetComponent<BoxCollider>();
            if (box == null)
            {
                into.Add(new SpawnCandidate(node.position, node.rotation));
                return;
            }
            if (!box.isTrigger)
            {
                // 실체 상자는 스포너의 겹침 검사에 스스로 걸려 모든 표본이 탈락한다.
                Debug.LogWarning("[InteractionSpawnPoint] 영역 상자 '" + node.name + "'가 트리거가 아니다 — 트리거로 바꿔야 후보가 살아남는다", node);
            }
            Bounds world = box.bounds;
            float castLength = world.size.y + 3f;
            Quaternion yaw = Quaternion.Euler(0f, node.eulerAngles.y, 0f);
            for (int i = 0; i < _areaSampleCount; i++)
            {
                Vector3 local = box.center + new Vector3(
                    ((float)rng.NextDouble() - 0.5f) * box.size.x,
                    0f,
                    ((float)rng.NextDouble() - 0.5f) * box.size.z);
                Vector3 top = node.TransformPoint(local);
                top.y = world.max.y + 0.1f;
                if (TryFindFloor(physics, top, castLength, AllowsTerrain(_kind), out Vector3 floor) && floor.y >= world.min.y - 0.5f)
                {
                    into.Add(new SpawnCandidate(floor, yaw));
                }
            }
        }

        // 실내 종류(금고·바닥 장비)는 집 바닥(Environment)만 바닥이다 — 지형까지 받으면 상자가 마당을
        // 조금만 덮어도 케이블타이가 잔디 위에 깔린다(실측 2026-09-04). 하수구·자동차는 마당이 자리라 지형도 받는다.
        private static bool AllowsTerrain(InteractionSpawnKind kind)
        {
            return kind == InteractionSpawnKind.Sewer || kind == InteractionSpawnKind.EscapeCar;
        }

        // 바닥 = Environment 레이어(맵 층이 바닥·벽에 표시), 허용 종류면 Terrain도. 가구 상판(Default)은 바닥이 아니다.
        private static bool TryFindFloor(PhysicsScene physics, Vector3 from, float length, bool allowTerrain, out Vector3 floor)
        {
            int count = physics.Raycast(from, Vector3.down, FloorHits, length, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            floor = default;
            int environment = LayerMask.NameToLayer(InteractionLayers.EnvironmentLayerName);
            for (int i = 0; i < count; i++)
            {
                Collider hit = FloorHits[i].collider;
                bool isFloor = hit.gameObject.layer == environment || (allowTerrain && hit is TerrainCollider);
                if (isFloor && FloorHits[i].distance < best)
                {
                    best = FloorHits[i].distance;
                    floor = FloorHits[i].point;
                }
            }
            return best < float.MaxValue;
        }

        // 씬의 종류별 후보를 모은다. 멀티 피어 에디터 검증에서 다른 피어 씬 것을 집지
        // 않도록 자기 씬만 훑는다 — InteractionLedgerContext.FindInScene과 같은 이유다.
        //
        // 결과가 비어 있으면 호출자는 "유효 후보가 하나도 없으면 오류를 표시하고
        // 경기를 시작하지 않는다"로 처리한다. 조용히 스폰을 건너뛰면 금고 없는 판이
        // 시작되므로, 비어 있음은 반드시 바깥으로 알려야 하는 사실이다.
        public static List<SpawnCandidate> CollectInScene(Scene scene, InteractionSpawnKind kind, PhysicsScene physics, System.Random rng)
        {
            List<SpawnCandidate> points = new List<SpawnCandidate>();
            if (kind == InteractionSpawnKind.None)
            {
                return points;
            }
            foreach (InteractionSpawnPoint marker in FindObjectsByType<InteractionSpawnPoint>(FindObjectsSortMode.None))
            {
                if (marker._kind == kind && marker.gameObject.scene == scene)
                {
                    marker.CollectPoints(points, physics, rng);
                }
            }
            return points;
        }
    }
}
