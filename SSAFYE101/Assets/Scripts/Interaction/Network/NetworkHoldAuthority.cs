using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 하수구 탈출 홀드 어댑터 (수직 관통 1호). 생명주기는 NetworkHoldAuthorityBase가 맡고,
    // 여기는 하수구 규칙 생성과 완료 커밋만 답한다.
    //
    // 클래스 이름을 하수구 전용으로 바꾸지 않는 이유: 기존 씬·프리팹 참조와 검증 절차가
    // 이 이름을 가리킨다 — 이름 정리는 전 기믹 횡전개가 끝난 뒤 한 번에.
    public sealed class NetworkHoldAuthority : NetworkHoldAuthorityBase, ITrapExclusionZone
    {
        // "하수구의 사용 위치에는 함정을 직접 겹쳐 설치할 수 없는 최소 설치 금지 영역을 둔다" —
        // 하수구 콜라이더 표면에서 이 여유 안쪽이 금지 영역이다.
        [SerializeField] private float _trapExclusionMargin = 0.5f;

        public float TrapExclusionMargin => _trapExclusionMargin;

        // [테스트전용] 실값 미정. GAME_RULES: "정확히 2초" / 유효 거리.
        // 규칙 코드가 아니라 설정 공급 지점이므로 인스펙터 기본값으로 둔다.
        [SerializeField] private float _holdSeconds = 2f;
        [SerializeField] private float _maxInteractDistance = 3f;
        // GAME_RULES: 본게임 5분(300초) 개방 · 6분(360초) 경찰 도착.
        [SerializeField] private float _escapeOpensAtSeconds = 240f;
        [SerializeField] private float _escapeClosesAtSeconds = 300f;

        [Networked] public NetworkBool IsUsed { get; private set; }

        public float RequiredSeconds => _holdSeconds;

        private SewerEscapeRule _sewerRule;

        public override InteractableKind Interactable => InteractableKind.Sewer;
        // 하수구는 도둑의 탈출로다 — 집주인에게는 후보가 아니다(역할 분리 2026-09-06).
        public override bool IsCandidateFor(PlayerRef requester, PlayerRole requesterRole) => requesterRole == PlayerRole.Thief;

        protected override IHoldInteractionRule CreateRule()
        {
            _sewerRule = new SewerEscapeRule(
                new SewerEscapeSettings(_holdSeconds, _maxInteractDistance),
                new EscapeTimeWindow(_escapeOpensAtSeconds, _escapeClosesAtSeconds));
            return _sewerRule;
        }

        protected override void OnHoldCompleted(in ActorSnapshot snapshot)
        {
            // 탈출 확정 경로 — 개인 결과 확정 → 소진 마킹 → 종료 판정의 원자 순서는
            // 코어(ResolveSewerEscape) 한 호출 안에 있다. Settled가 거짓이면 이미 확정된
            // 도둑의 완료 통보라 건너뛰고 하수구도 소모하지 않는다(다른 도둑이 쓸 수 있다).
            NetworkMatchAuthority match = Context != null ? Context.MatchAuthority : null;
            if (match != null && match.IsMatchReady)
            {
                EscapeResolution resolution = match.HostResolveSewerEscape(snapshot.ActorId);
                if (!resolution.Settled)
                {
                    return;
                }
            }
            // "예약자의 상호작용이 취소되면 하수구를 소모하지 않고" — 소모 확정은 완료 경로뿐.
            // 종료 판정 미배선(단독 검증 씬)에서는 기존 동작 그대로다.
            _sewerRule.MarkUsed();
            IsUsed = true;
            // "사용 후에는 충돌과 상호작용 판정을 제거해 이동을 방해하지 않는다"(GAME_RULES 185행).
            // 등록을 풀어 릴레이 후보에서 빠진다. 콜라이더는 전 피어 공통이라 뷰(SewerLidView)가 IsUsed를 보고 끈다.
            Context?.UnregisterInteractable(this);
        }
    }
}
