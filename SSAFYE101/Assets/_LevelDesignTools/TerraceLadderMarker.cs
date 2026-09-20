using UnityEngine;

// 사다리 등반 스크립트가 아직 없어서, CharacterController의 SlopeLimit(기본 45도) 안에서
// 걸어 올라갈 수 있는 완만한 경사 콜라이더로 등반을 대신한다. 사다리 모델은 그 경사에
// 맞춰 눕혀서 배치해 시각적으로 자연스럽게 보이게 한다.
//
// 쓰는 법: 빈 GameObject를 사다리 밑동(바닥) 위치에 놓고 이 컴포넌트를 붙인다.
// 오브젝트의 파란 화살표(forward)가 "올라가는 방향"(벽/테라스 쪽)을 향하게 회전시킨다.
// climbHeight를 목표 높이(바닥 기준 테라스 바닥까지의 높이)로 맞추고 버튼을 누른다.
public class TerraceLadderMarker : MonoBehaviour
{
    [Tooltip("바닥에서 목표 지점(테라스 바닥)까지의 수직 높이")]
    public float climbHeight = 4.64f;

    [Tooltip("경사 각도. CharacterController의 SlopeLimit(기본 45도)보다 작아야 걸어 올라갈 수 있다.")]
    [Range(10f, 44f)]
    public float slopeAngleDegrees = 40f;

    [Tooltip("경사면 콜라이더의 폭 (플레이어 캡슐 지름보다 여유 있게)")]
    public float rampWidth = 1.6f;

    [Tooltip("사다리 모델(ladder_1) 스케일")]
    public float ladderScale = 3f;
}
