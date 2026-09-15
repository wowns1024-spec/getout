using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 자식 트리거의 겹침을 루트의 함정 판정으로 넘긴다.
    //
    // 함정 실물은 루트에 Rigidbody와 판정(NetworkPlacedTrapAuthority)을 두고, 감지
    // 콜라이더를 자식으로 더할 수 있다(밀가루의 낙하 기둥). 합성 콜라이더의 트리거
    // 메시지가 Rigidbody 쪽으로 올라오기는 하지만, 거기에 기대면 <b>조용히 안 터지는</b>
    // 실패가 된다 — 함정은 안 터져도 화면에 아무 표시가 없어 진단이 가장 어려운 축이다.
    //
    // 그래서 자식 쪽에서 명시적으로 넘긴다. 양쪽에서 들어와도 해가 없다 — 판정이
    // 체류 집합과 재무장으로 중복을 거른다.
    [RequireComponent(typeof(Collider))]
    public sealed class TrapTriggerRelay : MonoBehaviour
    {
        [SerializeField] private NetworkPlacedTrapAuthority _authority;

        private void Awake()
        {
            if (_authority == null)
            {
                _authority = GetComponentInParent<NetworkPlacedTrapAuthority>();
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (_authority != null)
            {
                _authority.HostHandleTriggerOverlap(other);
            }
        }
    }
}
