using UnityEngine;

// 도로를 따라 마을(집/상점)을 배치하는 마커.
//
// 쓰는 법:
// 1. 빈 GameObject 하나 만들고 이 컴포넌트를 붙임 (예: "Village_Path").
// 2. 그 아래에 빈 자식 오브젝트들을 만들어서, 도로를 따라가는 순서대로
//    Scene 뷰에서 하나씩 도로 옆으로 옮겨서 경로점을 찍음 (Lake_point 마커처럼).
//    최소 2개 이상 필요, 도로가 휘어지는 지점마다 하나씩 찍으면 자연스럽게 따라감.
// 3. Inspector에서 간격/도로에서 떨어진 거리 등 조절 후 "Place Village" 버튼.
// 4. 마음에 안 들면 "Clear Village" 버튼으로 배치된 건물만 지우고 다시 시도.
public class VillagePlacer : MonoBehaviour
{
    [Tooltip("건물 사이의 대략적인 간격 (도로 진행 방향 기준)")]
    public float spacing = 18f;

    [Tooltip("경로(도로) 중심선에서 건물까지 수직으로 떨어진 거리")]
    public float roadOffset = 12f;

    [Tooltip("도로 양쪽에 다 세울지, 경로점 기준 한쪽에만 세울지")]
    public bool bothSides = true;

    [Tooltip("건물 방향에 주는 약간의 랜덤 각도(도)")]
    [Range(0f, 30f)]
    public float rotationJitterDegrees = 8f;

    public float scaleMin = 0.9f;
    public float scaleMax = 1.15f;

    [Tooltip("각 자리에 건물을 안 놓고 빈 공터로 남길 확률")]
    [Range(0f, 1f)]
    public float skipChance = 0.1f;

    public int seed = 12345;
}
