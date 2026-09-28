using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 준비 구역 담벼락 접촉 표시 — PrepZone_OuterBoundary(항시 활성 콜라이더)의
    // 트리거 자식에 붙는다. 평소엔 꺼져 있다가, 실제로 닿아 있는 동안만 노란색.
    // 국면은 보지 않는다 — OuterBoundary 콜라이더 자체가 경기 내내 항상 켜져 있어서
    // 접촉 판정도 경기 내내 그대로 살아있어야 한다.
    public sealed class PrepZoneBarrierView : MonoBehaviour
    {
        [SerializeField] private Renderer[] _wallRenderers;
        [SerializeField] private Color _contactBaseColor = new Color(1f, 0.82f, 0.15f, 0.85f);
        [SerializeField] private Color _contactRimColor = new Color(1f, 0.95f, 0.6f, 1f);

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int RimColorId = Shader.PropertyToID("_RimColor");

        // 여러 명이 동시에 닿아 있어도 마지막 한 명이 떨어질 때까지는 계속 보여야 한다.
        private int _contactCount;
        private MaterialPropertyBlock _propertyBlock;

        private void Awake()
        {
            _propertyBlock = new MaterialPropertyBlock();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsPlayer(other))
            {
                return;
            }
            _contactCount++;
            Apply(true);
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
                Apply(false);
            }
        }

        private void OnDisable()
        {
            _contactCount = 0;
            Apply(false);
        }

        private static bool IsPlayer(Collider other)
        {
            // CC 아바타는 루트의 CharacterController, KCC 아바타(feat/kcc-trial)는 자식 KCCCollider 로 닿는다.
            return other.GetComponent<CharacterController>() != null
                   || other.GetComponentInParent<Fusion.Addons.KCC.KCC>() != null;
        }

        private void Apply(bool visible)
        {
            if (_wallRenderers == null)
            {
                return;
            }

            for (int i = 0; i < _wallRenderers.Length; i++)
            {
                Renderer renderer = _wallRenderers[i];
                if (renderer == null)
                {
                    continue;
                }
                renderer.enabled = visible;
                if (visible)
                {
                    renderer.GetPropertyBlock(_propertyBlock);
                    _propertyBlock.SetColor(BaseColorId, _contactBaseColor);
                    _propertyBlock.SetColor(RimColorId, _contactRimColor);
                    renderer.SetPropertyBlock(_propertyBlock);
                }
            }
        }
    }
}
