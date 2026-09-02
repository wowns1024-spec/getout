using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GetOut.Interaction.Network
{
    // 스폰 자리 표시 — 맵 층이 "여기가 금고/하수구/자동차/장비의 자리다"를 데이터로 적는다.
    //
    // 금고·하수구·자동차·맵 장비는 씬에 미리 놓는 물건이 아니다. 금고와 하수구는 후보
    // 여럿 중 한 곳이 무작위로 뽑히고, 자동차는 5분이 되어야 고정 구역에 나타나며,
    // 맵 장비는 지점마다 후보 목록 중 하나가 무작위로 등장한다. 그래서 맵이 놓는 것은
    // 실물이 아니라 자리 표시이고, 실물은 스폰 배선이 세운다.
    //
    // TrapSurface와 같은 문법이다 — 맵은 사실만 밝히고 판정·선택은 이쪽이 한다.
    // 다만 표면 분류와 달리 부모를 훑지 않는다: 자리는 물려받는 성질이 아니라
    // 좌표를 가리키는 점이다.
    //
    // **자식이 있으면 자식 하나하나가 지점이고, 없으면 자기 자신이 지점이다.**
    // 장비 생성 지점처럼 수십 곳이 필요한 종류에 컴포넌트를 수십 개 붙이게 하지 않기
    // 위한 구조다 — 맵 층은 묶음 하나에 컴포넌트를 붙이고 그 아래 빈 오브젝트를
    // 복제해 흩뿌리면 된다. 금고·자동차처럼 자리가 한둘인 종류는 자식 없이 그냥 붙인다.
    [DisallowMultipleComponent]
    public sealed class InteractionSpawnPoint : MonoBehaviour
    {
        [SerializeField] private InteractionSpawnKind _kind = InteractionSpawnKind.None;

        public InteractionSpawnKind Kind => _kind;

        // 이 표시가 가리키는 자리들. 실물이 설 자세까지 필요하므로 좌표가 아니라
        // Transform을 준다 — 하수구는 바닥에 눕고 자동차는 방향이 있다.
        public void CollectPoints(List<Transform> into)
        {
            if (into == null)
            {
                return;
            }
            if (transform.childCount == 0)
            {
                into.Add(transform);
                return;
            }
            foreach (Transform child in transform)
            {
                into.Add(child);
            }
        }

        // 씬의 종류별 자리를 모은다. 멀티 피어 에디터 검증에서 다른 피어 씬 것을 집지
        // 않도록 자기 씬만 훑는다 — InteractionLedgerContext.FindInScene과 같은 이유다.
        //
        // 결과가 비어 있으면 호출자는 "유효 후보가 하나도 없으면 오류를 표시하고
        // 경기를 시작하지 않는다"로 처리한다. 조용히 스폰을 건너뛰면 금고 없는 판이
        // 시작되므로, 비어 있음은 반드시 바깥으로 알려야 하는 사실이다.
        public static List<Transform> CollectInScene(Scene scene, InteractionSpawnKind kind)
        {
            List<Transform> points = new List<Transform>();
            if (kind == InteractionSpawnKind.None)
            {
                return points;
            }
            foreach (InteractionSpawnPoint marker in FindObjectsByType<InteractionSpawnPoint>(FindObjectsSortMode.None))
            {
                if (marker._kind == kind && marker.gameObject.scene == scene)
                {
                    marker.CollectPoints(points);
                }
            }
            return points;
        }
    }
}
