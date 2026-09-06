using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 조준 히트 하나 — 물리 히트에서 규칙이 쓰는 것만 남긴 사본.
    public readonly struct AimHit
    {
        public readonly Collider Collider;
        public readonly Vector3 Point;
        public readonly Vector3 Normal;
        public readonly float Distance;

        public AimHit(Collider collider, Vector3 point, Vector3 normal, float distance)
        {
            Collider = collider;
            Point = point;
            Normal = normal;
            Distance = distance;
        }
    }

    // 조준층 — 아바타에 붙어 "눈에서 시선 방향으로" 던지는 광선 한 프리미티브(사용자 확정 2026-09-06 밤).
    // 원거리 명중·근접 명중·E 후보·함정 설치 지점·(후속) 십자선 상태가 전부 이 하나를 쓴다.
    // 용도별 차이는 두께(반경)·사거리·레이어·트리거 취급뿐이고, 히트를 무엇으로 볼지는 코어의
    // 분류표(AimClassification)와 선택 규칙(AimSelection)이 정한다.
    //
    // Host·클라이언트 공용: Host는 판정에, 입력 권한자 클라이언트는 미리보기(설치 고스트·십자선)에 같은
    // 측정을 쓴다 — "미리보기와 Host의 최종 검증은 동일한 판정 로직을 사용한다". 눈은 아바타의 카메라다.
    // Player의 Pitch·Yaw가 [Networked]라 Host도 다른 피어의 카메라 자세를 안다(비활성 오브젝트여도
    // 트랜스폼은 갱신된다 — 릴레이 원뿔 조준 시절부터 실측된 사실).
    //
    // 정식 부착은 아바타 프리팹(J2 몫)이지만 없으면 쓰는 쪽이 붙인다(GetOrAttach) — 눈 찾기 외에
    // 인스펙터 값이 없어 자동 부착이 안전하다.
    [DisallowMultipleComponent]
    public sealed class AimProbe : MonoBehaviour
    {
        // 비워두면 자식 카메라(비활성 포함), 그마저 없으면 자기 트랜스폼.
        [SerializeField] private Transform _eye;

        private static readonly RaycastHit[] RawHits = new RaycastHit[32];
        private NetworkObject _networkObject;

        public Transform Eye
        {
            get
            {
                if (_eye == null)
                {
                    Camera cam = GetComponentInChildren<Camera>(true);
                    _eye = cam != null ? cam.transform : transform;
                }
                return _eye;
            }
        }

        public Vector3 Origin => Eye.position;
        public Vector3 Direction => Eye.forward;

        public static AimProbe GetOrAttach(GameObject avatar)
        {
            AimProbe probe = avatar.GetComponent<AimProbe>();
            return probe != null ? probe : avatar.AddComponent<AimProbe>();
        }

        // 눈→시선 광선(반경 0) 또는 구 캐스트(반경 > 0)의 히트를 거리순으로 results에 채운다.
        // 자기 아바타의 콜라이더는 뺀다(발사자·요청자 자신은 어느 용도에서도 대상이 아니다).
        // 러너의 물리 씬으로 쏜다 — 멀티피어 모드는 러너마다 물리 씬이 따로라 전역 Physics는 빗나간다.
        // 반환값은 채운 개수. 러너·물리 씬이 없으면 0.
        public int CastAll(float radius, float range, int layerMask, QueryTriggerInteraction triggers, AimHit[] results)
        {
            if (results == null || results.Length == 0 || range <= 0f || !TryGetPhysicsScene(out PhysicsScene physics))
            {
                return 0;
            }
            Vector3 origin = Origin;
            Vector3 direction = Direction;
            int raw = radius > 0f
                ? physics.SphereCast(origin, radius, direction, RawHits, range, layerMask, triggers)
                : physics.Raycast(origin, direction, RawHits, range, layerMask, triggers);
            int count = 0;
            for (int i = 0; i < raw; i++)
            {
                RaycastHit hit = RawHits[i];
                if (hit.collider == null || hit.transform.IsChildOf(transform))
                {
                    continue;
                }
                if (count == results.Length)
                {
                    // 버퍼가 차면 가장 먼 것을 밀어낸다 — 가까운 쪽이 판정에 중요하다.
                    if (hit.distance >= results[count - 1].Distance)
                    {
                        continue;
                    }
                    count--;
                }
                // 삽입 정렬 — 물리 버퍼는 순서가 없고 개수는 작다.
                int slot = count;
                while (slot > 0 && results[slot - 1].Distance > hit.distance)
                {
                    results[slot] = results[slot - 1];
                    slot--;
                }
                results[slot] = new AimHit(hit.collider, hit.point, hit.normal, hit.distance);
                count++;
            }
            return count;
        }

        // 조회 시점마다 러너를 찾는다 — 씬 핸들을 붙잡아 두면 멀티피어에서 죽는다(2026-09-06 실측).
        public bool TryGetPhysicsScene(out PhysicsScene physics)
        {
            if (_networkObject == null)
            {
                _networkObject = GetComponent<NetworkObject>();
            }
            NetworkRunner runner = _networkObject != null ? _networkObject.Runner : null;
            if (runner == null)
            {
                runner = NetworkRunner.GetRunnerForGameObject(gameObject);
            }
            if (runner != null)
            {
                physics = runner.GetPhysicsScene();
                return physics.IsValid();
            }
            // 세션 없는 단독 검증 씬 — 오브젝트가 속한 씬의 물리로 물러난다.
            physics = gameObject.scene.GetPhysicsScene();
            return physics.IsValid();
        }
    }
}
