namespace GetOut.Interaction
{
    // 탈출 하나를 처리한 결과. 자동차는 탑승자 전원이 같은 결과를 받으므로
    // 개인별 목록이 아니라 공통 결과 하나로 답한다 — "자동차에 돈보따리가 실려 있으면
    // 함께 탑승해 출발한 모든 도둑이 승리한다".
    public readonly struct EscapeResolution
    {
        public readonly PersonalOutcome Outcome;   // 탈출한 도둑(들)에게 확정된 결과
        public readonly bool MoneyBagExtracted;    // 이 탈출로 반출이 확정됐는가
        public readonly MatchEndReason EndReason;  // None이면 경기 계속

        public bool MatchEnded => EndReason != MatchEndReason.None;

        public EscapeResolution(PersonalOutcome outcome, bool moneyBagExtracted, MatchEndReason endReason)
        {
            Outcome = outcome;
            MoneyBagExtracted = moneyBagExtracted;
            EndReason = endReason;
        }
    }
}
