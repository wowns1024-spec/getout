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

        // <b>금고도 모양 그대로 비친다</b>(사용자 요청 2026-09-21 "하는 김에 금고도"). 예전에는
        // 프리팹에 넣어 둔 상자 하나(HighlightBox)를 켰다 — 벽 뒤에서 보이는 것이 네모라 금고인지
        // 무엇인지 알 수 없었다. 이제 금고 메시를 그대로 복제해 비춘다(함정 표시와 같은 공용 수법,
        // XrayMirror). 상자는 <b>재질을 빌려 오는 자리</b>로만 남긴다 — 프리팹 재배선이 필요 없고,
        // 복제를 못 세우는 상황에서는 예전처럼 상자를 켜는 길로 물러선다.
        public override void Spawned()
        {
            if (_highlightRenderer == null)
            {
                _highlightRenderer = FindHighlightRenderer(transform);
            }
            _context = InteractionLedgerContext.FindInScene(gameObject.scene);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (_mirror != null)
            {
                _mirror.Clear();
                _mirror = null;
            }
        }

        public override void Render()
        {
            if (_highlightRenderer == null)
            {
                return;
            }
            bool show = ShouldShow();
            // 복제는 <b>금고 자신의 메시</b>다. 상자(HighlightBox)는 복제 대상에서 빠져야 하므로
            // 세우기 전에 꺼 둔다 — 켜진 채로 복제하면 네모가 하나 더 붙는다.
            if (_highlightRenderer.enabled)
            {
                _highlightRenderer.enabled = false;
            }
            if (_mirror == null || !_mirror.IsAlive())
            {
                if (_mirror != null)
                {
                    _mirror.Clear();
                }
                _mirror = XrayMirror.Build(transform, _highlightRenderer.sharedMaterial, gameObject.scene);
            }
            if (_mirror.Count == 0)
            {
                _highlightRenderer.enabled = show;   // 복제할 메시가 없다 — 예전 상자로 물러선다
                return;
            }
            _mirror.Follow();
            _mirror.SetVisible(show);
        }

        private XrayMirror _mirror;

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
