using System.Collections.Generic;
using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 역할 배분 규칙 테스트. GAME_RULES 53~55행.
    /// 난수원을 고정해 결과를 결정적으로 만든다.
    /// </summary>
    public class RoleAssignmentTests
    {
        /// <summary>항상 같은 자리를 고르는 난수원.</summary>
        private static PreferenceRandomRoleAssignment PolicyPicking(int index)
            => new PreferenceRandomRoleAssignment(_ => index);

        private static List<LobbyPlayerState> MakePlayers(params RolePreference[] preferences)
        {
            var players = new List<LobbyPlayerState>();

            for (var i = 0; i < preferences.Length; i++)
            {
                players.Add(LobbyPlayerState.Joined(new PlayerId(i + 1), $"P{i + 1}", i)
                    .WithPreferredRole(preferences[i]));
            }

            return players;
        }

        private static RoleAssignment Of(IReadOnlyList<RoleAssignment> assignments, int playerId)
        {
            for (var i = 0; i < assignments.Count; i++)
            {
                if (assignments[i].PlayerId.Value == playerId) { return assignments[i]; }
            }

            Assert.Fail($"플레이어 {playerId} 의 배분 결과가 없다");
            return default;
        }

        [Test]
        public void 희망자가_한_명이면_그대로_확정되고_무작위가_아니다()
        {
            var players = MakePlayers(
                RolePreference.Thief,
                RolePreference.Homeowner,
                RolePreference.Thief);

            var result = PolicyPicking(0).Assign(players);

            Assert.AreEqual(FinalRole.Homeowner, Of(result, 2).Role);
            Assert.IsFalse(Of(result, 2).WasRandomlyAssigned, "희망대로 받았으므로 무작위가 아니다");
            Assert.AreEqual(FinalRole.Thief, Of(result, 1).Role);
            Assert.AreEqual(FinalRole.Thief, Of(result, 3).Role);
        }

        [Test]
        public void 희망자가_여럿이면_그_중에서만_뽑는다()
        {
            // 1·3번이 집주인 희망. 난수가 후보 목록의 1번째(=플레이어 3)를 고른다.
            var players = MakePlayers(
                RolePreference.Homeowner,
                RolePreference.Thief,
                RolePreference.Homeowner);

            var result = PolicyPicking(1).Assign(players);

            Assert.AreEqual(FinalRole.Homeowner, Of(result, 3).Role);
            Assert.AreEqual(FinalRole.Thief, Of(result, 1).Role);
            Assert.AreEqual(FinalRole.Thief, Of(result, 2).Role);
        }

        [Test]
        public void 희망자가_여럿이면_뽑힌_사람과_밀린_사람만_무작위_표시를_받는다()
        {
            var players = MakePlayers(
                RolePreference.Homeowner,
                RolePreference.Thief,
                RolePreference.Homeowner);

            var result = PolicyPicking(0).Assign(players);

            Assert.IsTrue(Of(result, 1).WasRandomlyAssigned, "뽑힌 사람");
            Assert.IsTrue(Of(result, 3).WasRandomlyAssigned, "밀린 희망자");
            Assert.IsFalse(Of(result, 2).WasRandomlyAssigned, "도둑을 원해 도둑이 된 사람");
        }

        [Test]
        public void 희망자가_없으면_전체에서_뽑는다()
        {
            var players = MakePlayers(
                RolePreference.Thief,
                RolePreference.Thief,
                RolePreference.Thief);

            var result = PolicyPicking(2).Assign(players);

            Assert.AreEqual(FinalRole.Homeowner, Of(result, 3).Role);
            Assert.IsTrue(Of(result, 3).WasRandomlyAssigned);
            Assert.AreEqual(FinalRole.Thief, Of(result, 1).Role);
            Assert.AreEqual(FinalRole.Thief, Of(result, 2).Role);
        }

        [Test]
        public void 희망자가_없을_때_도둑이_된_사람은_무작위_표시를_받지_않는다()
        {
            // 원하는 대로 도둑이 됐으므로 "무작위로 배정되었습니다" 안내를 볼 이유가 없다.
            var players = MakePlayers(
                RolePreference.Thief,
                RolePreference.Thief,
                RolePreference.Thief);

            var result = PolicyPicking(0).Assign(players);

            Assert.IsFalse(Of(result, 2).WasRandomlyAssigned);
            Assert.IsFalse(Of(result, 3).WasRandomlyAssigned);
        }

        [Test]
        public void Host_는_집주인_배분에서_우대받지_않는다()
        {
            // GAME_RULES 55행. 구현할 때 놓치기 쉬운 규칙이라 못 박아 둔다.
            // 1번이 방장이지만 도둑을 희망했고, 집주인 희망자는 3번뿐이다.
            var players = MakePlayers(
                RolePreference.Thief,
                RolePreference.Thief,
                RolePreference.Homeowner,
                RolePreference.Thief,
                RolePreference.Thief);

            var result = PolicyPicking(0).Assign(players);

            Assert.AreEqual(FinalRole.Homeowner, Of(result, 3).Role);
            Assert.AreEqual(FinalRole.Thief, Of(result, 1).Role, "방장이라고 집주인이 되지 않는다");
        }

        [Test]
        public void 다섯_명_중_집주인은_정확히_한_명이다()
        {
            var players = MakePlayers(
                RolePreference.Homeowner,
                RolePreference.Homeowner,
                RolePreference.Homeowner,
                RolePreference.Homeowner,
                RolePreference.Homeowner);

            var result = PolicyPicking(3).Assign(players);

            var homeowners = 0;
            var thieves = 0;

            for (var i = 0; i < result.Count; i++)
            {
                if (result[i].Role == FinalRole.Homeowner) { homeowners++; }
                if (result[i].Role == FinalRole.Thief) { thieves++; }
            }

            Assert.AreEqual(1, homeowners);
            Assert.AreEqual(4, thieves);
        }

        [Test]
        public void 반환_순서는_입력_순서와_같다()
        {
            var players = MakePlayers(
                RolePreference.Thief,
                RolePreference.Homeowner,
                RolePreference.Thief);

            var result = PolicyPicking(0).Assign(players);

            Assert.AreEqual(3, result.Count);
            Assert.AreEqual(1, result[0].PlayerId.Value);
            Assert.AreEqual(2, result[1].PlayerId.Value);
            Assert.AreEqual(3, result[2].PlayerId.Value);
        }

        [Test]
        public void 아무도_없으면_빈_결과를_돌려준다()
        {
            var result = PolicyPicking(0).Assign(new List<LobbyPlayerState>());

            Assert.AreEqual(0, result.Count);
        }

        [Test]
        public void 난수원이_null_이면_예외를_던진다()
        {
            Assert.Throws<System.ArgumentNullException>(() => new PreferenceRandomRoleAssignment(null));
        }

        [Test]
        public void 입력_목록을_바꾸지_않는다()
        {
            var players = MakePlayers(
                RolePreference.Homeowner,
                RolePreference.Thief);

            PolicyPicking(0).Assign(players);

            Assert.AreEqual(FinalRole.Unassigned, players[0].FinalRole, "결과는 반환값으로만 전달된다");
            Assert.AreEqual(FinalRole.Unassigned, players[1].FinalRole);
        }
    }
}
