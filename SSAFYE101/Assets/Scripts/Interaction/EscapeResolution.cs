using GetOut.Core;

namespace GetOut.Interaction
{
    // 탈출 하나를 처리한 결과. 자동차는 탑승자 전원이 같은 결과를 받으므로
    // 개인별 목록이 아니라 공통 결과 하나로 답한다 — "자동차에 돈보따리가 실려 있으면
    // 함께 탑승해 출발한 모든 도둑이 승리한다".
    public readonly struct EscapeResolution
    {
        // 이 호출로 확정된 결과. 여러 명이면 전원이 같은 값을 받으므로 대표값이고,
        // 이미 결과가 있던 배우는 그 값이 유지된다 — 개인별 정본은 언제나
        // MatchResolution.GetOutcome(actorId)다.
        // Undetermined이면 아무도 확정되지 않았다는 뜻이다(Settled 참고).
        public readonly PersonalOutcome Outcome;
        public readonly bool MoneyBagExtracted;    // 이 탈출로 반출이 확정됐는가
        public readonly MatchEndReason EndReason;  // None이면 경기 계속

        // 이 호출이 실제로 누군가의 결과를 확정했는가. 거짓이면 탈출로도 소진되지 않았다 —
        // 이미 결과가 확정된 배우(이탈 등)의 완료 통보가 뒤늦게 들어온 경우다.
        public bool Settled => Outcome != PersonalOutcome.Undetermined;

        public bool MatchEnded => EndReason != MatchEndReason.None;

        public EscapeResolution(PersonalOutcome outcome, bool moneyBagExtracted, MatchEndReason endReason)
        {
            Outcome = outcome;
            MoneyBagExtracted = moneyBagExtracted;
            EndReason = endReason;
        }
    }
}
