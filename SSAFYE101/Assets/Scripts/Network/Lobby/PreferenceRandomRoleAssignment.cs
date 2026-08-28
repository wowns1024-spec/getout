using System;
using System.Collections.Generic;

namespace GetOut.Network
{
    /// <summary>
    /// 현재 배분 규칙. GAME_RULES 53~55행을 그대로 옮긴 것이다.
    ///
    ///   - 집주인 희망자가 여러 명이면 그 중 무작위로 한 명을 정하고 나머지는 도둑
    ///   - 집주인 희망자가 한 명도 없으면 전체 중 무작위로 한 명을 정하고 나머지는 도둑
    ///   - Host 여부와 집주인 역할은 독립이다. Host 도 같은 규칙을 적용받는다
    ///
    /// 마지막 항목이 구현할 때 놓치기 쉽다. Host 가 방을 만든 사람이라 우대하고 싶어지지만
    /// 규칙은 명시적으로 금지한다.
    ///
    /// 희망자가 정확히 한 명이면 그대로 확정되며 무작위 표시가 붙지 않는다.
    /// </summary>
    public sealed class PreferenceRandomRoleAssignment : IRoleAssignmentPolicy
    {
        private readonly Func<int, int> _nextIndex;

        /// <param name="nextIndex">
        /// 0 이상 인자 미만의 정수를 돌려주는 난수원.
        /// 주입받는 이유는 테스트에서 결과를 고정하기 위한 것이다.
        /// Host 만 호출하므로 클라이언트마다 값이 갈릴 걱정은 없다.
        /// </param>
        public PreferenceRandomRoleAssignment(Func<int, int> nextIndex)
        {
            _nextIndex = nextIndex ?? throw new ArgumentNullException(nameof(nextIndex));
        }

        public IReadOnlyList<RoleAssignment> Assign(IReadOnlyList<LobbyPlayerState> players)
        {
            if (players == null || players.Count == 0) { return Array.Empty<RoleAssignment>(); }

            var candidates = CollectHomeownerCandidates(players);

            // 희망자가 없으면 전체가 후보가 된다 (GAME_RULES 54행).
            var pickedFromPreference = candidates.Count > 0;

            if (pickedFromPreference == false)
            {
                for (var i = 0; i < players.Count; i++) { candidates.Add(i); }
            }

            var homeownerIndex = candidates.Count == 1
                ? candidates[0]
                : candidates[_nextIndex(candidates.Count)];

            // 희망자가 정확히 한 명일 때만 희망대로 받은 것이다.
            // 희망자가 없어 전체에서 뽑힌 경우도 무작위다.
            var wasRandom = pickedFromPreference == false || candidates.Count > 1;

            var result = new RoleAssignment[players.Count];

            for (var i = 0; i < players.Count; i++)
            {
                var isHomeowner = i == homeownerIndex;

                result[i] = new RoleAssignment(
                    players[i].Id,
                    isHomeowner ? FinalRole.Homeowner : FinalRole.Thief,
                    // 무작위 표시는 그 선택에 걸린 사람에게만 의미가 있다.
                    // 도둑을 희망해 도둑이 된 사람에게는 붙이지 않는다.
                    wasRandom && WasAffectedByRandomPick(players[i], isHomeowner));
            }

            return result;
        }

        private static List<int> CollectHomeownerCandidates(IReadOnlyList<LobbyPlayerState> players)
        {
            var candidates = new List<int>();

            for (var i = 0; i < players.Count; i++)
            {
                if (players[i].PreferredRole == RolePreference.Homeowner) { candidates.Add(i); }
            }

            return candidates;
        }

        /// <summary>
        /// 무작위 선택의 영향을 받은 사람인지.
        ///
        /// 집주인이 된 사람은 항상 해당한다. 도둑이 된 사람은 집주인을 희망했다가
        /// 밀린 경우에만 해당한다. 애초에 도둑을 희망한 사람은 원하는 대로 받았으므로
        /// 무작위 안내를 볼 이유가 없다.
        /// </summary>
        private static bool WasAffectedByRandomPick(LobbyPlayerState player, bool isHomeowner)
            => isHomeowner || player.PreferredRole == RolePreference.Homeowner;
    }
}
