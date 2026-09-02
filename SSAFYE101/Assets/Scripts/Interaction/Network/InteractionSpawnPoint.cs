using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.Interaction.Network
{
    // 스폰 자리 표시 — 맵 층이 "여기가 금고/하수구/자동차의 자리다"를 데이터로 적는다.
    //
    // 금고·하수구·자동차는 씬에 미리 놓는 물건이 아니다. 금고와 하수구는 후보 여럿 중
    // 한 곳이 무작위로 뽑히고, 자동차는 5분이 되어야 고정 구역에 나타난다. 그래서 맵이
    // 놓는 것은 실물이 아니라 자리 표시이고, 실물은 스폰 배선이 세운다.
    //
    // TrapSurface와 같은 문법이다 — 맵은 사실만 밝히고 판정·선택은 이쪽이 한다.
    // 다만 표면 분류와 달리 부모를 훑지 않는다: 자리는 물려받는 성질이 아니라
    // 좌표 하나를 가리키는 점이라, 붙인 오브젝트의 위치가 곧 답이다.
    [DisallowMultipleComponent]
    public sealed class InteractionSpawnPoint : MonoBehaviour
    {
        [SerializeField] private InteractionSpawnKind _kind = InteractionSpawnKind.None;

        public InteractionSpawnKind Kind => _kind;

        // 실물이 설 자세. 하수구는 바닥에 눕고 자동차는 방향이 있으므로 회전까지 쓴다.
        public Vector3 SpawnPosition => transform.position;
        public Quaternion SpawnRotation => transform.rotation;

        // 씬의 후보를 모은다. 멀티 피어 에디터 검증에서 다른 피어의 씬 것을 집지 않도록
        // 자기 씬만 훑는다 — InteractionLedgerContext.FindInScene과 같은 이유다.
        //
        // 결과가 비어 있으면 호출자는 "유효 후보가 하나도 없으면 오류를 표시하고
        // 경기를 시작하지 않는다"로 처리한다. 조용히 스폰을 건너뛰면 금고 없는 판이
        // 시작되므로, 비어 있음은 반드시 바깥으로 알려야 하는 사실이다.
        public static List<InteractionSpawnPoint> CollectInScene(Scene scene, InteractionSpawnKind kind)
        {
            List<InteractionSpawnPoint> found = new List<InteractionSpawnPoint>();
            if (kind == InteractionSpawnKind.None)
            {
                return found;
            }
            foreach (InteractionSpawnPoint candidate in FindObjectsByType<InteractionSpawnPoint>(FindObjectsSortMode.None))
            {
                if (candidate._kind == kind && candidate.gameObject.scene == scene)
                {
                    found.Add(candidate);
                }
            }
            return found;
        }
    }
}
