using UnityEngine;

namespace GetOut.Interaction.Network
{
    // PrepBoundary_FenceLine 준비단계 전용 표시 — 준비 60초 동안만 파란색으로 켜져
    // 있다가, 준비단계가 끝나면 콜라이더 자체가 사라진다(비활성화). 콜라이더와 시각
    // 효과가 한 생애주기로 묶여 있다 — 이 벽은 준비단계 동안에만 "존재"한다는 뜻이라
    // 판정과 무관한 표시 전용 층이라도 NetworkBehaviour가 아니다(스폰될 실물이 아니라
    // 씬에 고정된 환경 오브젝트). 모든 피어가 같은 복제 국면을 읽어 같은 프레임에
    // 같은 값으로 켜고 끄므로 각자 로컬에서 토글해도 어긋나지 않는다.
    public sealed class PrepZoneFenceLineActivator : MonoBehaviour
    {
        [SerializeField] private Collider[] _fenceLineColliders;
        [SerializeField] private Renderer[] _fenceLineRenderers;
        [SerializeField] private Color _baseColor = new Color(0.35f, 0.55f, 0.95f, 0.15f);
        [SerializeField] private Color _rimColor = new Color(0.75f, 0.9f, 1f, 0.2f);

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int RimColorId = Shader.PropertyToID("_RimColor");

        private InteractionLedgerContext _context;
        private MaterialPropertyBlock _propertyBlock;

        private void Awake()
        {
            _propertyBlock = new MaterialPropertyBlock();
            if (_fenceLineColliders == null || _fenceLineColliders.Length == 0)
            {
                _fenceLineColliders = GetComponentsInChildren<Collider>(includeInactive: true);
            }
            if (_fenceLineRenderers == null || _fenceLineRenderers.Length == 0)
            {
                _fenceLineRenderers = GetComponentsInChildren<Renderer>(includeInactive: true);
            }
        }

        private void Update()
        {
            if (_context == null)
            {
                _context = InteractionLedgerContext.FindInScene(gameObject.scene);
                if (_context == null)
                {
                    return;
                }
            }
            bool active = _context.MatchPhaseBridge != null
                && _context.MatchPhaseBridge.CurrentStage == MatchStage.Preparation;
            SetActive(active);
        }

        private void SetActive(bool active)
        {
            for (int i = 0; i < _fenceLineColliders.Length; i++)
            {
                if (_fenceLineColliders[i] != null && _fenceLineColliders[i].enabled != active)
                {
                    _fenceLineColliders[i].enabled = active;
                }
            }

            for (int i = 0; i < _fenceLineRenderers.Length; i++)
            {
                Renderer renderer = _fenceLineRenderers[i];
                if (renderer == null || renderer.enabled == active)
                {
                    continue;
                }
                renderer.enabled = active;
                if (active)
                {
                    renderer.GetPropertyBlock(_propertyBlock);
                    _propertyBlock.SetColor(BaseColorId, _baseColor);
                    _propertyBlock.SetColor(RimColorId, _rimColor);
                    renderer.SetPropertyBlock(_propertyBlock);
                }
            }
        }
    }
}
