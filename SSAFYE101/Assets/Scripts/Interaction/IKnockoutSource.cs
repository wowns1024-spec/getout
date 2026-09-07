namespace GetOut.Interaction
{
    // "이 배우가 지금 체력 소진 기절 상태인가, 그렇다면 종료까지 몇 초 남았는가"의 공급 계약.
    //
    // 기절은 전투(Player) 층의 상태라 규칙이 직접 알 수 없다 — 거리·시야처럼 값을
    // 받아 판정만 한다. 실측 구현은 Player 어댑터 몫이고 테스트는 스텁으로 공급한다.
    //
    // 잔여 시간이 계약에 있는 이유: "대상의 체력 소진 기절 시간이 3초 미만 남았다면
    // 케이블타이 적용을 시작할 수 없다" — 시작 금지가 잔여 시간 기준이다.
    // (진행 중 취소는 매 틱 기절 여부 재검증으로 성립하지만, 시작 판정은 미래를 봐야 한다.)
    // 마취총 수면·테이저건 행동 불가는 여기 해당하지 않는다 — 체력 소진 기절만 참을 답한다.
    public interface IKnockoutSource
    {
        // 기절 중이면 true와 함께 종료까지 남은 시간(초)을 돌려준다. 아니면 false.
        bool TryGetKnockoutRemaining(int actorId, out float remainingSeconds);
    }
}
