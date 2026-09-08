using System.Collections.Generic;

namespace GetOut.Network
{
    /// <summary>
    /// 로비 명부를 본게임 명부로 옮기는 규칙. 상태를 들고 있지 않은 순수 함수다.
    ///
    /// <para>
    /// <b>씬 없이 검증하려고 뺐다.</b> 이 판정이 <c>NetworkServices</c> 안에 있으면
    /// EditMode 가 한 줄도 안 덮는다 — 티켓-184 에서 그 구멍에 버그가 있었다.
    /// 순서·포함 여부처럼 조용히 틀리는 것을 여기서 잡는다
    /// (<see cref="MatchPhaseRules"/> 를 뺀 것과 같은 이유다).
    /// </para>
    /// </summary>
    public static class MatchRosterRules
    {
        /// <summary>
        /// 로비 참가자 목록을 본게임 명부로 베낀다.
        ///
        /// <para>
        /// <b><see cref="LobbyPlayerInfo.StableOrder"/> 로 정렬한다.</b> Host 와
        /// Client 가 <b>같은 순서</b>를 봐야 한다 — UI 가 목록 순서대로 슬롯을 만드는데
        /// 피어마다 순서가 다르면 같은 화면이 서로 다르게 그려진다. 로비 목록이 이미
        /// 정렬돼 있더라도 그 사실에 기대지 않는다.
        /// </para>
        ///
        /// <para>
        /// <b><c>Unassigned</c> 를 빼지 않는다.</b> 빼면 그 사람이 UI 명부에서 사라진다.
        /// 카운트다운이 끝나면 전원 역할이 확정되므로 정상 흐름에서는 나오지 않지만,
        /// 나왔을 때 <b>사라지는 것보다 역할 없이 보이는 편이 낫다.</b>
        /// </para>
        ///
        /// <para>
        /// <b>빈 목록도 정상이다.</b> 로비를 안 지나고 씬을 직접 연 단독 검증에서는
        /// 원천이 없다.
        /// </para>
        ///
        /// <para>
        /// <b>그래서 예외를 던지지 않는다.</b> 이 함수를 부르는 자리는
        /// <c>NetworkServices.HandleSceneLoadDone</c> 이고 <b>try 로 감싸여 있지 않다.</b>
        /// 던지면 그 뒤의 두 줄이 안 돈다 — <c>BeginLookingForMatchBackend()</c> 와
        /// <c>NetworkSceneLoaded</c> 알림이다. 그 피어는 <b>국면을 영원히 못 보고</b>
        /// UI 로딩 화면이 걷힐 시점도 오지 않는다.
        /// </para>
        ///
        /// <para>
        /// (스폰은 이 함수보다 앞에서 끝나므로 영향이 없다. 처음에 「스폰이 죽는다」로
        /// 적었는데 순서를 잘못 본 것이다 — 실제 피해는 그보다 크다.)
        /// </para>
        /// </summary>
        /// <param name="lobbyPlayers">로비 코디네이터의 참가자 목록. <c>null</c> 이어도 된다.</param>
        /// <returns>읽기 전용 목록. 원소를 갈아끼울 수 없다.</returns>
        public static IReadOnlyList<MatchParticipant> Build(IReadOnlyList<LobbyPlayerInfo> lobbyPlayers)
        {
            if (lobbyPlayers == null || lobbyPlayers.Count == 0)
            {
                return System.Array.Empty<MatchParticipant>();
            }

            // 원본을 건드리지 않는다. 로비 코디네이터가 계속 쓰는 목록이다.
            var ordered = new List<LobbyPlayerInfo>(lobbyPlayers);

            ordered.Sort(CompareByStableOrder);

            var participants = new MatchParticipant[ordered.Count];

            for (var i = 0; i < ordered.Count; i++)
            {
                var info = ordered[i];

                // 인자 이름을 붙여 넘긴다. 옮기는 것이 전부인 자리에서 bool 두 개가
                // 서로 바뀌면 컴파일이 통과하고, 그 뒤로는 전원이 남을 자기로 본다.
                participants[i] = new MatchParticipant(
                    info.Id,
                    info.DisplayName,
                    isHost: info.IsHost,
                    isSelf: info.IsSelf,
                    info.FinalRole);
            }

            // 배열을 그대로 내주면 받는 쪽이 캐스트로 원소를 갈아끼울 수 있고,
            // 그 변경이 스냅샷을 공유하는 전 소비자에게 보인다 — 티켓-184 리뷰 지적과 같다.
            return System.Array.AsReadOnly(participants);
        }

        /// <summary>
        /// <see cref="LobbyPlayerInfo.StableOrder"/> 오름차순.
        ///
        /// <para>
        /// <b>같은 값이면 <see cref="PlayerId"/> 로 가른다.</b> 같은 순번이 둘 나오면
        /// <c>List.Sort</c> 는 불안정 정렬이라 피어마다 순서가 갈릴 수 있다 —
        /// 그러면 이 함수가 막으려던 것이 그대로 일어난다.
        /// </para>
        /// </summary>
        private static int CompareByStableOrder(LobbyPlayerInfo left, LobbyPlayerInfo right)
        {
            var byOrder = left.StableOrder.CompareTo(right.StableOrder);

            return byOrder != 0 ? byOrder : left.Id.Value.CompareTo(right.Id.Value);
        }
    }
}
