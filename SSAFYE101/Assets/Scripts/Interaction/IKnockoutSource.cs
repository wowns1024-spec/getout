namespace GetOut.Interaction
{
    // "이 배우가 지금 체력 소진 기절 상태인가"의 공급 계약.
    //
    // 기절은 전투(Player) 층의 상태라 규칙이 직접 알 수 없다 — 거리·시야처럼 값을
    // 받아 판정만 한다. 실측 구현은 Player 어댑터 몫이고 테스트는 스텁으로 공급한다.
    // 기절 잔여 시간은 계약에 넣지 않았다 — "기절 종료 시각 이내에 완료해야 한다"는
    // 매 틱 기절 여부 재검증으로 이미 성립하므로, 판정에 쓰이지 않는 값은 받지 않는다.
    public interface IKnockoutSource
    {
        bool IsKnockedOut(int actorId);
    }
}
