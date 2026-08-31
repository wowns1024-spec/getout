using Fusion;
using UnityEngine;

namespace GetOut.Interaction.Network
{
    // 하수구 탈출 홀드 어댑터 (수직 관통 1호). 생명주기는 NetworkHoldAuthorityBase가 맡고,
    // 여기는 하수구 규칙 생성과 완료 커밋만 답한다.
    //
    // 클래스 이름을 하수구 전용으로 바꾸지 않는 이유: 기존 씬·프리팹 참조와 검증 절차가
    // 이 이름을 가리킨다 — 이름 정리는 전 기믹 횡전개가 끝난 뒤 한 번에.
    public sealed class NetworkHoldAuthority : NetworkHoldAuthorityBase
    {
        // [테스트전용] 실값 미정. GAME_RULES: "정확히 2초" / 유효 거리.
        // 규칙 코드가 아니라 설정 공급 지점이므로 인스펙터 기본값으로 둔다.
        [SerializeField] private float _holdSeconds = 2f;
        [SerializeField] private float _maxInteractDistance = 3f;
        // GAME_RULES: 본게임 5분(300초) 개방 · 6분(360초) 경찰 도착.
        [SerializeField] private float _escapeOpensAtSeconds = 300f;
        [SerializeField] private float _escapeClosesAtSeconds = 360f;

        [Networked] public NetworkBool IsUsed { get; private set; }

        public float RequiredSeconds => _holdSeconds;

        private SewerEscapeRule _sewerRule;

        protected override IHoldInteractionRule CreateRule()
        {
            _sewerRule = new SewerEscapeRule(
                new SewerEscapeSettings(_holdSeconds, _maxInteractDistance),
                new EscapeTimeWindow(_escapeOpensAtSeconds, _escapeClosesAtSeconds));
            return _sewerRule;
        }

        protected override void OnHoldCompleted(in ActorSnapshot snapshot)
        {
            // "예약자의 상호작용이 취소되면 하수구를 소모하지 않고" — 소모 확정은 완료 경로뿐.
            // 종료 판정 어댑터가 붙으면 이 지점이 EscapeResolution 경로(개인 결과 확정 →
            // Settled일 때만 MarkUsed → 종료 판정)로 재배선된다 — 지금은 기존 동작 유지.
            _sewerRule.MarkUsed();
            IsUsed = true;
        }
    }
}
