using UnityEngine;

public enum LakeShape { Circle, Rectangle }

// 도로 사이 빈 공간처럼 특정 지점을 호수 모양으로 지형을 파내고,
// 거기에 Simple Water 평면을 채워 넣는 마커.
//
// 쓰는 법: Hierarchy에서 빈 오브젝트 하나 만들어서 원하는 호수 중심 위치로 옮기고,
// 이 컴포넌트를 붙인 다음 Inspector에서 모양/크기/깊이 조절 후 "Carve Lake Here" 버튼.
// 마음에 안 들면 "Remove Lake" 버튼으로 원래 지형으로 되돌릴 수 있음.
public class LakeCarver : MonoBehaviour
{
    public LakeShape shape = LakeShape.Circle;

    [Tooltip("Circle 모드에서 쓰는 반지름")]
    public float radius = 20f;

    [Tooltip("Rectangle 모드에서 쓰는 가로(X) 크기")]
    public float sizeX = 40f;

    [Tooltip("Rectangle 모드에서 쓰는 세로(Z) 크기")]
    public float sizeZ = 40f;

    public float depth = 4f;

    [Tooltip("가장자리를 얼마나 부드럽게 깎을지 (0=수직 벽, 1=아주 완만)")]
    [Range(0f, 1f)]
    public float edgeSoftness = 0.5f;
}
