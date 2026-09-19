using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 함정 은닉 뷰 — 준비 상태(1초)에는 전원에게 보이고, 활성화되면 도둑에게만 사라진다.
    // 한 번 발동하면 다시 전원에게 보인다(발동해도 남는 함정 — 은닉만 풀린다)
    // (집주인에게는 계속 보임 — 설치 순간을 목격한 도둑에게 1초의 정보 기회를 주는 규칙).
    //
    // 판정·장부는 건드리지 않는 표시 전용 층이다. IsArmed는 어댑터가 이미 복제 중이라
    // 여기서는 읽기만 한다. 렌더러만 끄는 방식이라 데이터 자체는 전 클라이언트에
    // 복제된다(메모리 조작 수준의 은닉은 범위 밖). 발동 이펙트는 별개 경로다 —
    // 밟은 도둑이 봐야 하므로 전원 표시(통보 경로 착륙 후 후속).
    [RequireComponent(typeof(NetworkPlacedTrapAuthority))]
    public sealed class PlacedTrapConcealmentView : NetworkBehaviour
    {
        // 비워두면 스폰 시 자식 렌더러 전체를 쓴다 — 아트 교체 시 재배선 불필요.
        [SerializeField] private Renderer[] _renderers;

        private NetworkPlacedTrapAuthority _trap;
        private InteractionLedgerContext _context;

        public override void Spawned()
        {
            _trap = GetComponent<NetworkPlacedTrapAuthority>();
            if (_renderers == null || _renderers.Length == 0)
            {
                _renderers = GetComponentsInChildren<Renderer>(includeInactive: true);
            }
            // 표시 판단은 모든 피어가 한다 — Host 전용인 어댑터 쪽과 달리 여기서는
            // 클라이언트도 자기 씬의 컨텍스트가 필요하다(로컬 역할 조회).
            _context = InteractionLedgerContext.FindInScene(gameObject.scene);
        }

        public override void Render()
        {
            // 발동한 함정은 은닉이 풀려 도둑에게도 보인다(팀 결정 2026-09-04 — 함정은 소모되지 않는다).
            SetVisible(!(_trap.IsArmed && !_trap.IsRevealed && LocalActorIsThief()));
        }

        private bool LocalActorIsThief()
        {
            if (_context == null || Runner == null || Runner.LocalPlayer == PlayerRef.None)
            {
                // 판단 재료가 없으면 숨기지 않는다 — 안 보여야 할 것이 보이는 쪽이
                // 보여야 할 것이 사라지는 쪽보다 검증 씬에서 진단하기 쉽다.
                return false;
            }
            // 역할 공급자 미배선 폴백은 도둑 통과값(컨텍스트와 같은 기준) — 미배선 씬에서는
            // 활성 함정이 전원에게 숨고, 공급자가 채워지는 순간 실측으로 바뀐다.
            return _context.TryGetRole(ActorIds.From(Runner.LocalPlayer), out PlayerRole role)
                && role == PlayerRole.Thief;
        }

        private void SetVisible(bool visible)
        {
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null && _renderers[i].enabled != visible)
                {
                    _renderers[i].enabled = visible;
                }
            }
        }
    }
}
