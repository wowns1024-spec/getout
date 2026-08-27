using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 케이블타이 속박 장부 — 누가 지금 묶여 있는가.
    //
    // 가위 구조(읽고 해제)와 케이블타이 적용(쓰기)이 같은 사실을 공유하므로
    // 자동차의 CarSeats처럼 상태를 규칙에서 분리했다. 규칙은 장부를 읽어 판정만 하고,
    // 확정(묶기·풀기)은 Host 판정 완료 경로에서만 이 장부를 고친다.
    //
    // "케이블타이에 묶인 도둑은 게임 종료까지 속박이 유지된다. 자유로운 다른 도둑이
    //  가위 아이템을 사용해 케이블타이를 자를 때만 조기에 구조할 수 있다."
    public sealed class RestraintLedger
    {
        private readonly HashSet<int> _restrainedActors = new HashSet<int>();

        public int RestrainedCount => _restrainedActors.Count;

        public bool IsRestrained(int actorId) => _restrainedActors.Contains(actorId);

        // 케이블타이 적용 완료 시 호출 (케이블타이 규칙 몫 — 후속 티켓).
        // 이미 묶인 대상의 재속박은 무시한다 (멱등).
        public bool Restrain(int actorId) => _restrainedActors.Add(actorId);

        // 가위 구조 완료 시 호출. 묶여 있지 않은 대상의 해제는 무시한다 (멱등).
        // "구조 상호작용을 완료하면 케이블타이가 풀리고 묶였던 도둑이 다시 행동할 수 있다."
        // (기절 중 풀린 도둑의 체력 50% 복귀는 Player 층의 일 — 장부는 속박 여부만 안다.)
        public bool Release(int actorId) => _restrainedActors.Remove(actorId);
    }
}
