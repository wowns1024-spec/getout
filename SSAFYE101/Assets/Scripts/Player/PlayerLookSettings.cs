
using UnityEngine;

namespace GetOut.Player
{
    // CreateAssetMenu: 유니티에서 우클릭 → Create 메뉴에 항목을 추가한다.
    // 이게 없으면 에셋 파일을 만들 방법이 없다.
    [CreateAssetMenu(
        fileName = "PlayerLookSettings",
        menuName = "GetOut/Player/Look Settings")]
    public class PlayerLookSettings : ScriptableObject
    {
        // [SerializeField] + private = 인스펙터에는 보이되 외부 코드는 못 건드림
        // [Range] = 인스펙터에서 슬라이더로 표시. 실수로 이상한 값 넣는 걸 막는다.

        [SerializeField][Range(0.01f,1f)] private float sensitivity=0.1f;//마우스 감도
        //       [Range(0.01f, 1f)] 정도. 기본값 0.1f 근처가 무난하다.

        [SerializeField] private float minPitch = -89f;//pitch 하한 (아래로 얼마나 볼 수 있나)
        //       -90f 근처. 아까 얘기한 대로 -89f 로 여유를 둬도 좋다.

        [SerializeField] private float maxPitch = 89f;//pitch 상한

        //위 세 개를 읽기 전용으로 노출하는 public 프로퍼티
        //       형태: public float Sensitivity => sensitivity;
        //       => 는 "이 프로퍼티를 읽으면 저 필드를 돌려준다"는 축약 문법
        public float Sensitivity => GetOut.Core.LocalLookSensitivity.Resolve(sensitivity);
        public float MinPitch => minPitch;
        public float MaxPitch => maxPitch;
    }
}
