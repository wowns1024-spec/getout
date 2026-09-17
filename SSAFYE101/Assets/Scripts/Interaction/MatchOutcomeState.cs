using GetOut.Core;

namespace GetOut.Interaction
{
    // 경기 중 <b>내 배우의</b> 개인 결과 한 장 — UI 가 관전 진입·종료 연출을 가르는 데 필요한 값만 담는다.
    //
    // 순수 어셈블리에 두는 이유는 SafeMinigameState 와 같다. 개인 결과의 정본은 Host 장부(MatchResolution.GetOutcome)이고
    // 복제 사본은 종료 판정 어댑터(NetworkMatchAuthority.TryGetOutcome)인데, 둘 다 UI 가 닿을 수 없다 — 앞은 Host 에만
    // 있고 뒤는 Fusion 층이다(계약 v1 불변조건 3). 그래서 어댑터가 매 프레임 이 값을 접어 낸다.
    //
    // 결과가 처음 확정되는 순간(Undetermined → Victory·Escaped·Arrested·Disconnected)이 곧 "관전자가 된 순간"이다.
    // 종료 결과 화면은 이 값이 아니라 Network 의 결과 스냅샷(MatchResultSnapshot)이 정본이다 — 여기는 경기 중 표시용.
    public readonly struct MatchOutcomeState
    {
        // 명부가 도착했는가. 거짓이면 아래 값은 전부 기본값이다 — 로비이거나 아직 경기 시작 전이다.
        public readonly bool IsRosterReady;

        // 내 배우가 도둑 명부에 있는가. 명부가 왔는데 거짓이면 집주인이다 — 집주인에게 개인 결과는 없다.
        public readonly bool IsThief;

        // 내 개인 결과. IsThief 가 거짓이면 Undetermined 로 둔다.
        public readonly PersonalOutcome Outcome;

        // 경기가 끝났는가와 그 이유. None 이면 진행 중.
        public readonly MatchEndReason EndReason;

        // 집주인이 이겼는가 — 경기가 끝난 뒤에만 뜻이 있다.
        public readonly bool HomeownerWon;

        public bool IsEnded => EndReason != MatchEndReason.None;

        // 결과가 확정돼 맵에 남지 않은 도둑인가 — 관전 진입의 조건.
        public bool IsSettled => IsThief && Outcome != PersonalOutcome.Undetermined;

        public MatchOutcomeState(bool isRosterReady, bool isThief, PersonalOutcome outcome,
            MatchEndReason endReason, bool homeownerWon)
        {
            IsRosterReady = isRosterReady;
            IsThief = isThief;
            Outcome = outcome;
            EndReason = endReason;
            HomeownerWon = homeownerWon;
        }

        public static MatchOutcomeState Hidden => default;
    }
}
