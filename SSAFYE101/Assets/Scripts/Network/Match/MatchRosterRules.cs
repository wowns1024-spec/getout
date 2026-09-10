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

        /// <summary>
        /// 방장으로 표시된 사람 수. <b>명부가 비어 있지 않으면 정확히 하나여야 한다.</b>
        ///
        /// <para>
        /// <b>부르는 쪽이 그것을 확인할 수 있게 세어 주는 것이 전부다.</b> 여기서 고치지
        /// 않는다 — 아무나 방장으로 세우면 「방장이 없다」와 「첫 번째가 방장이다」가
        /// 구분되지 않고, 그러면 나가기 경고가 엉뚱한 사람에게 뜬다.
        /// </para>
        ///
        /// <para>
        /// <b>왜 셀 필요가 있나.</b> 경기 명부는 씬 로드 완료에서 <b>한 번만</b> 만들어지고
        /// 경기 내내 그 값으로 남는다. 만드는 순간 그 피어의 방장 id 가 무효였으면
        /// (복제가 아직 안 왔을 때) 전원이 거짓으로 굳고, 되살릴 경로가 없다.
        /// 로비는 값이 바뀔 때마다 다시 내보내서 저절로 고쳐지는데 <b>여기는 안 그렇다.</b>
        /// </para>
        /// </summary>
        public static int CountHosts(IReadOnlyList<MatchParticipant> roster)
        {
            if (roster == null) { return 0; }

            var count = 0;

            for (var i = 0; i < roster.Count; i++)
            {
                if (roster[i].IsHost) { count++; }
            }

            return count;
        }

        /// <summary>
        /// 본인으로 표시된 사람 수. <b>이 명부를 읽는 피어 기준이다.</b>
        ///
        /// <para>
        /// 명부가 비어 있지 않으면 정확히 하나여야 한다 — 그 피어가 로비를 지나
        /// 들어왔기 때문이다. 0 이면 <b>복제된 목록에 자기가 아직 없을 때 명부를 찍은
        /// 것</b>이고, 위와 같은 이유로 경기 내내 그대로 남는다.
        /// </para>
        ///
        /// <para>
        /// <see cref="CountHosts"/> 와 따로 두는 이유는 <b>둘이 다른 원인을 가리키기</b>
        /// 때문이다. 방장이 0 이면 방장 id 가 안 왔다는 뜻이고, 본인이 0 이면 명부에
        /// 자기가 없다는 뜻이다. 하나로 합치면 어느 쪽인지 다시 도출해야 한다.
        /// </para>
        /// </summary>
        public static int CountSelves(IReadOnlyList<MatchParticipant> roster)
        {
            if (roster == null) { return 0; }

            var count = 0;

            for (var i = 0; i < roster.Count; i++)
            {
                if (roster[i].IsSelf) { count++; }
            }

            return count;
        }

        /// <summary>
        /// 본인으로 표시된 사람의 식별자. 없으면 <see cref="PlayerId.None"/> 이다.
        ///
        /// <para>
        /// <b><see cref="CountSelves"/> 로는 부족해서 있다.</b> 개수만 보면
        /// 「하나 있다」와 「맞는 사람이 하나 있다」가 구분되지 않는다.
        /// 명부가 복제 상태로 바뀌면 Host 가 만든 표가 전 피어로 가는데,
        /// 그 표에도 본인은 정확히 하나다 — <b>Host 자기 자신이다.</b>
        /// 그래서 개수 검사는 통과하고 지목 대상만 틀린다.
        /// </para>
        ///
        /// <para>
        /// 부르는 쪽이 이 값을 <b>그 피어의 실제 식별자와 비교</b>한다.
        /// 여기서 비교하지 않는 이유는 이 계층이 러너를 모르기 때문이다 —
        /// 계약에 Fusion 타입을 담지 않는다(계약 v1 불변조건 3).
        /// </para>
        ///
        /// <para>
        /// 둘 이상이면 첫 번째를 돌려준다. 그 경우는 <see cref="CountSelves"/> 가
        /// 이미 걸러 내므로 여기서 또 판정하지 않는다.
        /// </para>
        /// </summary>
        public static PlayerId FindSelfId(IReadOnlyList<MatchParticipant> roster)
        {
            if (roster == null) { return PlayerId.None; }

            for (var i = 0; i < roster.Count; i++)
            {
                if (roster[i].IsSelf) { return roster[i].Id; }
            }

            return PlayerId.None;
        }
    }
}
