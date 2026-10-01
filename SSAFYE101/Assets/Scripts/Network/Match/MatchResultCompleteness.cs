using System.Collections.Generic;
using System.Text;
using GetOut.Core;

namespace GetOut.Network
{
    /// <summary>
    /// 올라온 결과가 <b>확정으로 받아들일 만한가</b>를 판정한다. 순수 함수다.
    ///
    /// <para>
    /// <b>왜 따로 뺐나.</b> 이 판정이 「결과 화면에 무엇이 뜨는가」를 통째로 정한다.
    /// 게시 경로 안에 두면 세션·제공 상태가 있어야만 시험할 수 있는데,
    /// 여기 있으면 <b>스냅샷 하나로 표를 그려 테스트할 수 있다.</b>
    /// </para>
    ///
    /// <para>
    /// <b>거절은 예외가 아니다.</b> 사유를 문장으로 같이 내고, 게시 경로가 그것을
    /// 로그로 남긴다 — 조립기는 <c>MatchResultRejected.Incomplete</c> 만 보지만
    /// <b>「무엇이 모자랐나」는 로그에 있어야 고칠 수 있다.</b>
    /// </para>
    /// </summary>
    public static class MatchResultCompleteness
    {
        /// <summary>
        /// 계약 7절의 조건들을 본다. <b>여덟 중 일곱이다</b> —
        /// 「명부와 결과가 같은 경기에서 나왔다」는 여기서 볼 수 없다.
        ///
        /// <code>
        /// ① 명부가 비어 있지 않다
        /// ② 명부에 IsSelf 가 정확히 하나, IsHost 가 정확히 하나
        /// ③ 그 경기의 모든 도둑에게 결과가 정확히 하나씩 있다 — 누락도 중복도 없다
        /// ④ 결과 항목에 집주인이 없고, 명부 밖 ID 도 없다
        /// ⑤ 미확정 결과가 없다 — PersonalOutcome.Undetermined 는 거절한다
        /// ⑦ EndReason 이 None 이 아니다
        /// ⑧ 역할이 확정되지 않은 사람이 없다 — FinalRole.Unassigned 는 거절한다
        /// </code>
        ///
        /// <para>
        /// <b>⑥은 게시 경로가 본다.</b> 「같은 경기에서 나왔다」는 조립 순서의 성질이라
        /// 스냅샷 안에는 증거가 없다 — 번호 대조가 그 답이고, 그것은 현재 경기 번호를
        /// 아는 쪽에서만 할 수 있다.
        /// </para>
        ///
        /// <para>
        /// <b>⑧은 구현 중에 찾아 계약에 더한 조건이다</b>(2026-09-14, 7절 일곱 → 여덟).
        /// ③이 「모든 도둑」을 세는데, 역할이 확정되지 않은 사람은 <b>도둑인지 아닌지를
        /// 셀 수가 없다.</b> 그 사람을 도둑이 아닌 쪽으로 밀면 결과가 빠진 채로 통과하고,
        /// 도둑 쪽으로 밀면 없는 결과를 요구한다. <b>둘 다 틀리므로 판정을 미룬다.</b>
        /// 카운트다운이 끝나면 전원 확정되므로 정상 흐름에는 없는 경우다.
        /// </para>
        /// </summary>
        /// <param name="failureDetail">
        /// 거절 사유. 통과하면 빈 문자열이다. <b>로그 전용</b>이고 조회 표면에 안 실린다.
        /// </param>
        public static bool IsComplete(in MatchResultSnapshot snapshot, out string failureDetail)
        {
            var participants = snapshot.Participants;
            var outcomes = snapshot.ThiefOutcomes;

            // ⑦ 먼저 본다. 가장 싸고, 이게 틀리면 나머지를 볼 이유가 없다.
            if (snapshot.EndReason == MatchEndReason.None)
            {
                failureDetail = "종료 사유가 None 이다 — 아직 끝나지 않은 경기다";
                return false;
            }

            // ①
            if (participants == null || participants.Count == 0)
            {
                failureDetail = "명부가 비어 있다";
                return false;
            }

            // ② · 역할 미상 검사도 같은 순회에서 한다.
            var selfCount = 0;
            var hostCount = 0;
            var unassignedCount = 0;

            for (var i = 0; i < participants.Count; i++)
            {
                if (participants[i].IsSelf) { selfCount++; }
                if (participants[i].IsHost) { hostCount++; }
                if (participants[i].Role == FinalRole.Unassigned) { unassignedCount++; }
            }

            if (selfCount != 1)
            {
                failureDetail = $"명부의 IsSelf 가 {selfCount} 개다 — 정확히 하나여야 한다";
                return false;
            }

            if (hostCount != 1)
            {
                failureDetail = $"명부의 IsHost 가 {hostCount} 개다 — 정확히 하나여야 한다";
                return false;
            }

            if (unassignedCount > 0)
            {
                failureDetail =
                    $"역할이 확정되지 않은 사람이 {unassignedCount} 명 있다 — 도둑 수를 셀 수 없다";
                return false;
            }

            // ③④ 를 한 번에 본다. 명부의 도둑 집합과 결과의 ID 집합이 정확히 같아야 한다.
            //
            // 집합으로 비교하는 이유는 누락·중복·명부 밖·집주인 넷이 전부 「집합이 다르다」
            // 한 가지로 드러나기 때문이다. 따로 검사하면 네 번 순회하고, 그중 하나를
            // 빠뜨려도 나머지가 통과시킨다.
            var thieves = new HashSet<PlayerId>();

            for (var i = 0; i < participants.Count; i++)
            {
                if (participants[i].Role == FinalRole.Thief)
                {
                    thieves.Add(participants[i].Id);
                }
            }

            if (outcomes == null)
            {
                failureDetail = "도둑 결과 목록이 없다";
                return false;
            }

            var seen = new HashSet<PlayerId>();

            for (var i = 0; i < outcomes.Count; i++)
            {
                var outcome = outcomes[i];

                // ④ 명부 밖 · 집주인
                if (thieves.Contains(outcome.Id) == false)
                {
                    failureDetail = $"결과에 도둑이 아닌 항목이 있다 — {outcome.Id}";
                    return false;
                }

                // ③ 중복
                if (seen.Add(outcome.Id) == false)
                {
                    failureDetail = $"결과가 중복된 사람이 있다 — {outcome.Id}";
                    return false;
                }

                // ⑤ 미확정
                if (outcome.Outcome == PersonalOutcome.Undetermined)
                {
                    failureDetail = $"미확정 결과가 있다 — {outcome.Id}";
                    return false;
                }
            }

            // ③ 누락
            if (seen.Count != thieves.Count)
            {
                failureDetail = Missing(thieves, seen);
                return false;
            }

            // 선택 통계가 들어왔다면 같은 도둑 명부 전체의 기록이어야 한다.
            // 미제공(null)은 기존 공급과 호환하지만 부분 기록을 0회로 확정하지 않는다.
            var statistics = snapshot.RestraintStatistics;
            if (statistics != null)
            {
                if (!ValidCount(statistics.HomeownerRestrainCount))
                {
                    failureDetail = "집주인 속박 통계가 복제 범위를 벗어났다";
                    return false;
                }
                seen.Clear();
                foreach (var entry in statistics.Thieves)
                {
                    if (!thieves.Contains(entry.Id) || !seen.Add(entry.Id)
                        || !ValidCount(entry.RestrainedCount) || !ValidCount(entry.RescueCount))
                    {
                        failureDetail = "속박 통계의 대상·중복·횟수가 유효하지 않다";
                        return false;
                    }
                }
                if (seen.Count != thieves.Count)
                {
                    failureDetail = "속박 통계에 도둑 기록이 누락되었다";
                    return false;
                }
            }

            failureDetail = string.Empty;

            return true;
        }

        // 현재 복제 값은 byte 포화 카운터다.
        private static bool ValidCount(int count) => count >= 0 && count <= MatchRestraintStatistics.SaturatedCount;

        /// <summary>
        /// 누가 빠졌는지를 적는다. <b>개수만 적으면 고칠 수가 없다</b> —
        /// 「도둑 4명 중 3명」은 누구를 찾아야 하는지 말해주지 않는다.
        /// </summary>
        private static string Missing(HashSet<PlayerId> thieves, HashSet<PlayerId> seen)
        {
            var builder = new StringBuilder("결과가 없는 도둑이 있다 —");

            foreach (var thief in thieves)
            {
                if (seen.Contains(thief) == false)
                {
                    builder.Append(' ').Append(thief);
                }
            }

            return builder.ToString();
        }
    }
}
