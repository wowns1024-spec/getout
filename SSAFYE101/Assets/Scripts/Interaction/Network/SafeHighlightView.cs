using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 금고 가장자리 하이라이트 — 준비 60초 동안 집주인에게만 보인다("집주인은 준비
    // 시간 동안 무작위로 배치된 금고의 실제 위치를 직접 확인할 수 있다"). 벽을 뚫고
    // 보여야 하므로 렌더러 쪽은 깊이 테스트를 끈 별도 셰이더(SafeHighlightXray)를 쓰고,
    // 이 클래스는 "누구에게 보일지"만 매 프레임 판단한다. 판정·장부는 건드리지 않는다.
    [RequireComponent(typeof(NetworkSafeAuthority))]
    public sealed class SafeHighlightView : NetworkBehaviour
    {
        // 비워두면 자식에서 이름으로 찾는다 — 아트 교체 시 재배선 불필요.
        [SerializeField] private Renderer _highlightRenderer;

        private const string HighlightRendererName = "HighlightBox";

        private InteractionLedgerContext _context;

        public override void Spawned()
        {
            if (_highlightRenderer == null)
            {
                _highlightRenderer = FindHighlightRenderer(transform);
            }
            _context = InteractionLedgerContext.FindInScene(gameObject.scene);
        }

        public override void Render()
        {
            if (_highlightRenderer == null)
            {
                return;
            }
            _highlightRenderer.enabled = ShouldShow();
        }

        private bool ShouldShow()
        {
            if (_context == null || Runner == null || Runner.LocalPlayer == PlayerRef.None)
            {
                // 판단 재료가 없으면 숨긴다 — 벽을 뚫는 표시라 잘못 보이는 쪽이
                // 안 보이는 쪽보다 위험하다(도둑에게 새는 정보).
                return false;
            }
            bool isPreparation = _context.MatchPhaseBridge != null
                && _context.MatchPhaseBridge.CurrentStage == MatchStage.Preparation;
            if (!isPreparation)
            {
                return false;
            }
            return _context.TryGetRole(ActorIds.From(Runner.LocalPlayer), out PlayerRole role)
                && role == PlayerRole.Homeowner;
        }

        private static Renderer FindHighlightRenderer(Transform root)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(includeInactive: true))
            {
                if (child.name == HighlightRendererName)
                {
                    return child.GetComponent<Renderer>();
                }
            }
            return null;
        }
    }
}
