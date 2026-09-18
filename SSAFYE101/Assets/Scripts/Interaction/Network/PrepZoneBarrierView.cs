using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 준비 구역 결계 표시 — 평소에는 꺼져 있다가, 누군가 이 트리거(PrepBoundary_FenceLine)에
    // 닿아 있는 동안만 대응하는 담벼락 시각효과를 켠다. FenceLine 콜라이더 자체는
    // PrepZoneFenceLineActivator가 준비 60초 동안만 활성화하므로, 그 바깥 국면에는
    // 트리거가 꺼져 있어 이 클래스도 자동으로 아무 반응을 하지 않는다.
    //
    // 콜라이더가 실제로 놓인 자리(FenceLine)에 붙어야 OnTrigger 콜백을 받을 수 있어서,
    // 표시할 벽(PrepZoneBarrierVisual_*)과는 다른 오브젝트에 산다 — _wallRenderers로
    // 그 벽의 렌더러를 참조한다.
    public sealed class PrepZoneBarrierView : MonoBehaviour
    {
        [SerializeField] private Renderer[] _wallRenderers;

        // 여러 명이 동시에 닿아 있어도 마지막 한 명이 떨어질 때까지는 계속 보여야 한다.
        private int _contactCount;

        private void OnTriggerEnter(Collider other)
        {
            if (!IsPlayer(other))
            {
                return;
            }
            _contactCount++;
            SetVisible(true);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!IsPlayer(other))
            {
                return;
            }
            _contactCount = Mathf.Max(0, _contactCount - 1);
            if (_contactCount == 0)
            {
                SetVisible(false);
            }
        }

        // 콜라이더가 비활성화(준비 단계 밖)되면 물리가 OnTriggerExit 없이 접촉을 끊을 수
        // 있다 — 다음 활성화 때 낡은 카운트로 시작하지 않도록 비활성화 시 초기화한다.
        private void OnDisable()
        {
            _contactCount = 0;
            SetVisible(false);
        }

        private static bool IsPlayer(Collider other)
        {
            return other.GetComponent<CharacterController>() != null;
        }

        private void SetVisible(bool visible)
        {
            if (_wallRenderers == null)
            {
                return;
            }
            for (int i = 0; i < _wallRenderers.Length; i++)
            {
                if (_wallRenderers[i] != null && _wallRenderers[i].enabled != visible)
                {
                    _wallRenderers[i].enabled = visible;
                }
            }
        }
    }
}
