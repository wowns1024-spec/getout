using Fusion;
using GetOut.Network;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 입력 해석 어댑터 — Fusion 입력(PlayerInputData)의 상호작용 버튼을 심판 호출로 옮긴다.
    // 플레이어 아바타 프리팹에 붙는다(입력 권한 오브젝트가 GetInput의 주소다).
    //
    // 경계: 입력 수집(E키 → PlayerInputData, 클라이언트)은 Player 담당의
    // CollectInput(NetworkInput)이 맡기로 합의됐고(2026-08-28), 이 클래스는 Host에서
    // 도착한 입력을 "어느 심판에게 무슨 요청인가"로 해석하는 쪽만 맡는다.
    // 판정·상태 확정은 각 심판(NetworkHoldAuthority 계열)이 한다 — 여기는 배달만.
    //
    // 대상 식별은 후보 탐색까지만 한다: 컨텍스트 레지스트리에서 가장 가까운 상호작용
    // 대상(IHostInteractable — 홀드형·즉시형 공통 창구)을 고르되, 유효 거리·시야 판정은
    // 각 심판의 규칙 객체가 스냅샷으로 다시 검증한다(클라이언트 조준을 믿지 않는
    // Host 재검증 문법). 시선 조준 방식은 시선 각도 동기화(Player 몫)가 착륙하면 재론.
    public sealed class InteractionInputRelay : NetworkBehaviour
    {
        // 후보 탐색 반경 — 판정 기준이 아니라 탐색 컷이다. 심판 유효 거리보다 넉넉하게
        // 잡아야 "거리 밖" 거부 사유가 심판에서 나온다(여기서 잘리면 무응답이 된다).
        [SerializeField] private float _candidateRadius = 6f;
        [SerializeField] private InteractionLedgerContext _context;

        private IHostInteractable _target;
        private bool _prevInteractPressed;
        private bool _contextWarned;

        public override void Spawned()
        {
            if (!HasStateAuthority)
            {
                return;
            }
            if (_context == null)
            {
                _context = InteractionLedgerContext.FindInScene(gameObject.scene);
            }
        }

        public override void FixedUpdateNetwork()
        {
            // 입력 권한자의 입력만 도착한다. 프록시(다른 플레이어의 복제본)는 여기서 끝.
            if (!GetInput(out PlayerInputData input))
            {
                return;
            }
            // 판정 진입은 Host에서만 — 클라이언트 예측 틱에서 심판을 부르면 판정이
            // 두 곳에서 돈다.
            if (!HasStateAuthority)
            {
                return;
            }

            // IsSet의 인자는 비트마스크가 아니라 자리 번호다 (PlayerInputButton 주석 참조).
            bool pressed = input.Buttons.IsSet((int)PlayerInputButton.Interact);
            if (pressed && !_prevInteractPressed)
            {
                BeginInteract();
            }
            else if (!pressed && _prevInteractPressed)
            {
                ReleaseInteract();
            }
            _prevInteractPressed = pressed;
        }

        private void BeginInteract()
        {
            _target = FindNearestInteractable();
            if (_target != null)
            {
                _target.HostInteractPressed(Object.InputAuthority);
            }
        }

        private void ReleaseInteract()
        {
            if (_target == null)
            {
                return;
            }
            // 완료 후의 해제, 시작 거부 후의 해제는 심판이 무시한다(멱등). 즉시형은 뗌이 사건이 아니다.
            _target.HostInteractReleased(Object.InputAuthority);
            _target = null;
        }

        // 시작 시점에 가장 가까운 상호작용 대상 하나 — 컨텍스트 레지스트리에서 고른다
        // (어댑터들이 Spawned에서 스스로 등록, 매 눌림 씬 검색 없음). 배우당 동시 홀드
        // 하나 원칙(소모형 장비 이중 소모 방지)이 눌림 1회=대상 1개 구조로 자연 성립한다.
        private IHostInteractable FindNearestInteractable()
        {
            if (_context == null)
            {
                if (!_contextWarned)
                {
                    _contextWarned = true;
                    Debug.LogWarning("[InteractionInputRelay] 장부 컨텍스트가 씬에 없다 — 상호작용 입력이 배달되지 않는다(배선 필요)");
                }
                return null;
            }

            IHostInteractable nearest = null;
            float nearestSqr = _candidateRadius * _candidateRadius;
            var candidates = _context.Interactables;
            for (int i = 0; i < candidates.Count; i++)
            {
                IHostInteractable candidate = candidates[i];
                // 멀티 피어 에디터 검증에서는 다른 피어의 등록이 섞일 수 있다 — 내 러너 것만.
                if (candidate.Runner != Runner)
                {
                    continue;
                }
                // 요청자 자신에게 붙은 대상(자기 아바타의 속박 어댑터)은 제외 — 거리 0이라
                // 항상 최근접이 되어 다른 모든 대상을 가려버린다. 씬 오브젝트는 None이라 통과.
                if (candidate.InputAuthority == Object.InputAuthority)
                {
                    continue;
                }
                float sqr = (candidate.transform.position - transform.position).sqrMagnitude;
                if (sqr < nearestSqr)
                {
                    nearestSqr = sqr;
                    nearest = candidate;
                }
            }
            return nearest;
        }
    }
}
