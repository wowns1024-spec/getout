using UnityEngine;

namespace GetOut.Interaction.Network
{
    // PrepBoundary_FenceLine 근접감지 트리거 활성화 — 준비 60초 동안만 켠다.
    // 콜라이더 자체는 판정과 무관한 감지 전용(IsTrigger)이라 NetworkBehaviour가 아니다
    // (스폰될 실물이 아니라 씬에 고정된 환경 오브젝트). 모든 피어가 같은 복제 국면을
    // 읽어 같은 프레임에 같은 값으로 켜고 끄므로 각자 로컬에서 토글해도 어긋나지 않는다.
    public sealed class PrepZoneFenceLineActivator : MonoBehaviour
    {
        // 비워두면 시작 시 자식 콜라이더 전체를 쓴다.
        [SerializeField] private Collider[] _fenceLineColliders;

        private InteractionLedgerContext _context;

        private void Awake()
        {
            if (_fenceLineColliders == null || _fenceLineColliders.Length == 0)
            {
                _fenceLineColliders = GetComponentsInChildren<Collider>(includeInactive: true);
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
        }
    }
}
