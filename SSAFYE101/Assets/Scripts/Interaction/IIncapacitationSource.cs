using GetOut.Core;

namespace GetOut.Interaction
{
    // "이 배우가 지금 어떤 행동 불가 상태인가"의 공급 계약 — 종류까지 구분해 답한다.
    //
    // IKnockoutSource가 체력 소진 기절 하나의 잔여 시간(케이블타이 시작 판정)을 맡는다면,
    // 이 계약은 스냅샷의 상태이상 칸을 채운다. 홀드 취소는 셋을 똑같이 취급하지만
    // 자동차 조수석 승계는 종류를 가른다 — 그래서 bool이 아니라 종류다.
    //
    // 상태는 전투(Player) 층의 것이라 규칙이 직접 알 수 없다 — 거리·시야처럼 값을
    // 받아 판정만 한다. 실측 구현은 Player 계약(IIncapacitationQuery)을 배우 단위로
    // 잇는 어댑터 몫이다.
    public interface IIncapacitationSource
    {
        // 행동 불가 상태면 true와 함께 종류를 돌려준다. 아니면 false(kind = None).
        // 거짓 = "상태 없음"이지 "모름"이 아니다 — 아바타를 못 찾은 경우도 상태 없음으로
        // 답한다(홀드 취소 사유가 생기지 않는 쪽이 미배선의 기본값과 같은 방향이다).
        bool TryGetIncapacitation(int actorId, out IncapacitationKind kind);
    }
}
