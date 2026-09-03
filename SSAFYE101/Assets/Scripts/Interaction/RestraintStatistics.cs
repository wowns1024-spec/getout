using System.Collections.Generic;

namespace GetOut.Interaction
{
    // 속박 통계 — 결과 화면이 요구한 네 가지를 장부의 실제 전환에서만 센다.
    //
    // 집계 규칙: Host가 확정한 실제 상태 전환만 집계한다. 이미 속박된 대상에 대한 중복 적용과
    // 실패·취소는 세지 않는다. 구조 완료는 속박→자유 전환 시 1회다. 경기 종료 시 속박→체포됨
    // 변환은 추가 적용으로 세지 않는다. 종료 시 속박 여부는 변환 직전 상태를 보존한다.
    //
    // 쓰기는 RestraintLedger만 한다 — 전환이 실제로 일어났는지는 장부만 알기 때문에 규칙이나
    // 어댑터가 직접 더하는 길을 두지 않는다(그 길이 있으면 실패한 완료도 셀 수 있다).
    // 구조 성공 횟수는 가위를 쓴 구조자에게 귀속된다.
    public sealed class RestraintStatistics
    {
        private readonly Dictionary<int, int> _restrainsBy = new Dictionary<int, int>();       // 적용자(집주인)별 속박 성공 횟수
        private readonly Dictionary<int, int> _restrainedCount = new Dictionary<int, int>();  // 도둑별 속박당한 횟수
        private readonly Dictionary<int, int> _rescuesBy = new Dictionary<int, int>();        // 구조자(도둑)별 구조 성공 횟수
        private HashSet<int> _restrainedAtEnd;                                                // null = 아직 종료 전

        // 집주인이 속박을 확정한 횟수.
        public int GetRestrainCount(int byActorId) => Get(_restrainsBy, byActorId);

        // 귀속된 속박 확정의 총합. 케이블타이는 집주인만 쓰므로 이 값이 곧 집주인의 속박 성공
        // 횟수다 — 복제 층이 집주인의 배우 id를 몰라도 결과 화면 값을 옮길 수 있게 둔다.
        public int TotalRestrainCount { get; private set; }

        // 이 도둑이 속박당한 횟수. 구조된 뒤 다시 묶이면 다시 센다.
        public int GetRestrainedCount(int actorId) => Get(_restrainedCount, actorId);

        // 이 도둑이 동료를 구조한 횟수.
        public int GetRescueCount(int rescuerActorId) => Get(_rescuesBy, rescuerActorId);

        // 종료 순간의 속박 여부가 찍혔는가. 종료 전에는 아래 조회가 전부 거짓이다.
        public bool IsEndCaptured => _restrainedAtEnd != null;

        // 경기 종료 순간에 묶여 있었는가 — 종료 뒤 장부가 바뀌어도 이 값은 그대로다.
        public bool WasRestrainedAtEnd(int actorId) => _restrainedAtEnd != null && _restrainedAtEnd.Contains(actorId);

        internal void RecordRestrained(int actorId) => Increment(_restrainedCount, actorId);

        internal void RecordRestrainedBy(int byActorId)
        {
            Increment(_restrainsBy, byActorId);
            TotalRestrainCount++;
        }

        internal void RecordRescuedBy(int byActorId) => Increment(_rescuesBy, byActorId);

        // 첫 호출만 유효하다 — 종료는 한 번이고, 두 번째 호출은 이미 끝난 판의 재판정이다.
        internal void CaptureEnd(IEnumerable<int> restrainedNow)
        {
            if (_restrainedAtEnd != null)
            {
                return;
            }
            _restrainedAtEnd = new HashSet<int>(restrainedNow);
        }

        private static int Get(Dictionary<int, int> counts, int actorId) =>
            counts.TryGetValue(actorId, out int count) ? count : 0;

        private static void Increment(Dictionary<int, int> counts, int actorId) =>
            counts[actorId] = Get(counts, actorId) + 1;
    }
}
