using System.Collections.Generic;
using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 로비 파생값과 권한 판정 테스트.
    /// Fusion 없이 규칙만 검증한다.
    /// </summary>
    public class LobbyRulesTests
    {
        private static readonly PlayerId Host = new PlayerId(1);
        private static readonly PlayerId Other = new PlayerId(2);

        /// <summary>ID 1번이 방장인 플레이어 목록을 만든다.</summary>
        private static List<LobbyPlayerState> MakePlayers(int count, ReadyState ready = ReadyState.Ready)
        {
            var players = new List<LobbyPlayerState>();

            for (var i = 1; i <= count; i++)
            {
                players.Add(LobbyPlayerState.Joined(new PlayerId(i), $"P{i}", i).WithReady(ready));
            }

            return players;
        }

        // ─── 시작 판정 우선순위 ────────────────────────────────────

        [Test]
        public void 인원이_부족하면_방장이_아니어도_인원_부족을_받는다()
        {
            // 계약이 요구하는 핵심 규칙이다. 순서를 뒤집으면 비방장에게는
            // 영영 "당신은 방장이 아닙니다"만 뜨고 인원 안내를 볼 수 없다.
            //
            // ★ 인원을 3 에서 1 로 내렸다 (S15P21E101-459). 최소가 2 가 되어
            // 3명은 더 이상 「부족」이 아니다 — 판정하는 규칙은 그대로고 경계만 옮겼다.
            var players = MakePlayers(1);

            var reason = LobbyRules.EvaluateStartBlockedReason(
                players, LobbyPhase.Waiting, Host, Other);

            Assert.AreEqual(StartBlockedReason.NotEnoughPlayers, reason);
        }

        [Test]
        public void 준비가_안_끝나면_방장이_아니어도_준비_미완을_받는다()
        {
            var players = MakePlayers(5);
            players[2] = players[2].WithReady(ReadyState.Waiting);

            var reason = LobbyRules.EvaluateStartBlockedReason(
                players, LobbyPhase.Waiting, Host, Other);

            Assert.AreEqual(StartBlockedReason.PlayersNotReady, reason);
        }

        [Test]
        public void 조건을_모두_채운_뒤에야_방장_아님이_나타난다()
        {
            var players = MakePlayers(5);

            var reason = LobbyRules.EvaluateStartBlockedReason(
                players, LobbyPhase.Waiting, Host, Other);

            Assert.AreEqual(StartBlockedReason.NotHost, reason);
        }

        [Test]
        public void 방장이_모든_조건을_채우면_막히지_않는다()
        {
            var players = MakePlayers(5);

            var reason = LobbyRules.EvaluateStartBlockedReason(
                players, LobbyPhase.Waiting, Host, Host);

            Assert.AreEqual(StartBlockedReason.None, reason);
        }

        [Test]
        public void 대기_단계가_아니면_다른_사유보다_먼저_단계를_알린다()
        {
            // 인원도 준비도 방장도 모두 어긋난 상태지만 단계가 먼저다.
            var players = MakePlayers(2, ReadyState.Waiting);

            var reason = LobbyRules.EvaluateStartBlockedReason(
                players, LobbyPhase.Countdown, Host, Other);

            Assert.AreEqual(StartBlockedReason.PhaseNotAllowed, reason);
        }

        [Test]
        public void 아무도_없으면_인원_부족이다()
        {
            var reason = LobbyRules.EvaluateStartBlockedReason(
                new List<LobbyPlayerState>(), LobbyPhase.Waiting, Host, Host);

            Assert.AreEqual(StartBlockedReason.NotEnoughPlayers, reason);
        }

        // ─── 권한 ────────────────────────────────────────────────

        [Test]
        public void 방장만_시작할_수_있다()
        {
            var players = MakePlayers(5);

            var hostView = LobbyRules.BuildPermissions(players, LobbyPhase.Waiting, Host, Host);
            var otherView = LobbyRules.BuildPermissions(players, LobbyPhase.Waiting, Host, Other);

            Assert.IsTrue(hostView.CanStartGame);
            Assert.IsFalse(otherView.CanStartGame);
        }

        [Test]
        public void 준비를_마치면_역할을_바꿀_수_없다()
        {
            var players = MakePlayers(5, ReadyState.Waiting);
            players[1] = players[1].WithReady(ReadyState.Ready);

            var waiting = LobbyRules.BuildPermissions(players, LobbyPhase.Waiting, Host, Host);
            var ready = LobbyRules.BuildPermissions(players, LobbyPhase.Waiting, Host, Other);

            Assert.IsTrue(waiting.CanChangePreferredRole, "준비 전에는 바꿀 수 있어야 한다");
            Assert.IsFalse(ready.CanChangePreferredRole, "준비 후에는 막혀야 한다");
        }

        [Test]
        public void 준비와_해제는_현재_상태에_따라_하나만_열린다()
        {
            var players = MakePlayers(2, ReadyState.Waiting);
            players[1] = players[1].WithReady(ReadyState.Ready);

            var waiting = LobbyRules.BuildPermissions(players, LobbyPhase.Waiting, Host, Host);
            var ready = LobbyRules.BuildPermissions(players, LobbyPhase.Waiting, Host, Other);

            Assert.IsTrue(waiting.CanSetReady);
            Assert.IsFalse(waiting.CanUnsetReady);
            Assert.IsFalse(ready.CanSetReady);
            Assert.IsTrue(ready.CanUnsetReady);
        }

        [Test]
        public void 카운트다운_중에는_모든_조작이_잠긴다()
        {
            var players = MakePlayers(5);

            var permissions = LobbyRules.BuildPermissions(players, LobbyPhase.Countdown, Host, Host);

            Assert.IsTrue(permissions.IsInputLocked);
            Assert.IsFalse(permissions.CanChangePreferredRole);
            Assert.IsFalse(permissions.CanSetReady);
            Assert.IsFalse(permissions.CanUnsetReady);
            Assert.IsFalse(permissions.CanStartGame);
            Assert.IsFalse(permissions.CanMove);
            Assert.IsFalse(permissions.CanShoot);
            Assert.IsFalse(permissions.CanPlaceTrap);
        }

        [Test]
        public void 대기_중에는_입력이_잠기지_않는다()
        {
            var players = MakePlayers(3, ReadyState.Waiting);

            var permissions = LobbyRules.BuildPermissions(players, LobbyPhase.Waiting, Host, Host);

            Assert.IsFalse(permissions.IsInputLocked);
            Assert.IsTrue(permissions.CanMove);
        }

        // ─── 파생값 ──────────────────────────────────────────────

        [Test]
        public void 아무도_없으면_전원_준비가_아니다()
        {
            Assert.IsFalse(LobbyRules.AllPlayersReady(new List<LobbyPlayerState>()));
        }

        [Test]
        public void 한_명이라도_준비하지_않으면_전원_준비가_아니다()
        {
            var players = MakePlayers(5);
            players[4] = players[4].WithReady(ReadyState.Waiting);

            Assert.IsFalse(LobbyRules.AllPlayersReady(players));
        }

        [Test]
        public void 집주인_희망자가_둘_이상이면_중복으로_본다()
        {
            var players = MakePlayers(3, ReadyState.Waiting);
            players[0] = players[0].WithPreferredRole(RolePreference.Homeowner);

            Assert.IsFalse(LobbyRules.HasDuplicatedHomeownerPreference(players));

            players[1] = players[1].WithPreferredRole(RolePreference.Homeowner);

            Assert.IsTrue(LobbyRules.HasDuplicatedHomeownerPreference(players));
        }

        [Test]
        public void 방_정보는_인원과_파생값을_함께_담는다()
        {
            var players = MakePlayers(5);
            players[0] = players[0].WithPreferredRole(RolePreference.Homeowner);
            players[1] = players[1].WithPreferredRole(RolePreference.Homeowner);

            var info = LobbyRules.BuildRoomInfo(players, "K7XM29", "테스트 방", Host, LobbyPhase.Waiting);

            Assert.AreEqual("K7XM29", info.RoomCode);
            Assert.AreEqual(5, info.CurrentPlayerCount);
            Assert.AreEqual(LobbyRules.SessionCapacity, info.MaxPlayerCount);
            Assert.IsTrue(info.AllPlayersReady);
            Assert.IsTrue(info.HasDuplicatedHomeownerPreference);
        }

        // ─── 표시 변환과 정렬 ────────────────────────────────────

        [Test]
        public void 표시_정보는_보는_사람에_따라_방장과_본인을_채운다()
        {
            var state = LobbyPlayerState.Joined(Host, "방장", 0);

            var seenByHost = LobbyRules.ToPlayerInfo(state, Host, Host);
            var seenByOther = LobbyRules.ToPlayerInfo(state, Host, Other);

            Assert.IsTrue(seenByHost.IsHost);
            Assert.IsTrue(seenByHost.IsSelf);
            Assert.IsTrue(seenByOther.IsHost);
            Assert.IsFalse(seenByOther.IsSelf, "남이 보면 본인이 아니다");
        }

        [Test]
        public void 목록은_StableOrder_순서로_정렬된다()
        {
            var players = new List<LobbyPlayerState>
            {
                LobbyPlayerState.Joined(new PlayerId(3), "C", 30),
                LobbyPlayerState.Joined(new PlayerId(1), "A", 10),
                LobbyPlayerState.Joined(new PlayerId(2), "B", 20)
            };

            LobbyRules.SortByStableOrder(players);

            Assert.AreEqual(10, players[0].StableOrder);
            Assert.AreEqual(20, players[1].StableOrder);
            Assert.AreEqual(30, players[2].StableOrder);
        }

        [Test]
        public void StableOrder가_같으면_ID로_순서를_확정한다()
        {
            // 부여하는 쪽에서 동점이 생겨도 클라이언트끼리 순서가 갈리면 안 된다.
            // List.Sort 는 불안정 정렬이라 동점 처리를 여기서 하지 않으면 보장이 깨진다.
            var ascending = new List<LobbyPlayerState>
            {
                LobbyPlayerState.Joined(new PlayerId(7), "A", 2),
                LobbyPlayerState.Joined(new PlayerId(3), "B", 2)
            };
            var descending = new List<LobbyPlayerState>
            {
                LobbyPlayerState.Joined(new PlayerId(3), "B", 2),
                LobbyPlayerState.Joined(new PlayerId(7), "A", 2)
            };

            LobbyRules.SortByStableOrder(ascending);
            LobbyRules.SortByStableOrder(descending);

            Assert.AreEqual(3, ascending[0].Id.Value, "입력 순서와 무관하게 같은 결과여야 한다");
            Assert.AreEqual(3, descending[0].Id.Value);
            Assert.AreEqual(7, ascending[1].Id.Value);
            Assert.AreEqual(7, descending[1].Id.Value);
        }

        // ─── 잘못된 입력 방어 ────────────────────────────────────

        [Test]
        public void 목록에_없는_사람은_아무것도_할_수_없다()
        {
            // 목록이 아직 복제되지 않은 클라이언트에서 실제로 일어난다.
            // 없을 때 "준비 안 함"으로 간주하면 버튼이 활성으로 보이고, 눌러도 거절만 돌아온다.
            var players = MakePlayers(3, ReadyState.Waiting);
            var stranger = new PlayerId(99);

            var permissions = LobbyRules.BuildPermissions(players, LobbyPhase.Waiting, Host, stranger);

            Assert.IsFalse(permissions.CanSetReady);
            Assert.IsFalse(permissions.CanUnsetReady);
            Assert.IsFalse(permissions.CanChangePreferredRole);
            Assert.IsFalse(permissions.CanMove);
        }

        [Test]
        public void 방장_ID가_없으면_시작할_수_없다()
        {
            // 시청자 ID 도 None 이면 단순 비교로는 "같다"가 되어 시작 권한이 열린다.
            var players = MakePlayers(5);

            var reason = LobbyRules.EvaluateStartBlockedReason(
                players, LobbyPhase.Waiting, PlayerId.None, PlayerId.None);

            Assert.AreEqual(StartBlockedReason.NotHost, reason);
        }

        [Test]
        public void 요구_인원을_낮추면_그_이상에서_시작할_수_있다()
        {
            // 개발 빌드의 인원 제한 해제(GAME_RULES 58행)를 위한 경로다.
            // 같음으로 비교하면 요구치를 넘긴 순간 오히려 막힌다.
            var players = MakePlayers(3);

            var reason = LobbyRules.EvaluateStartBlockedReason(
                players, LobbyPhase.Waiting, Host, Host, requiredPlayerCount: 2);

            Assert.AreEqual(StartBlockedReason.None, reason);
        }

        [Test]
        public void 요구_인원에_모자라면_여전히_막힌다()
        {
            var players = MakePlayers(1);

            var reason = LobbyRules.EvaluateStartBlockedReason(
                players, LobbyPhase.Waiting, Host, Host, requiredPlayerCount: 2);

            Assert.AreEqual(StartBlockedReason.NotEnoughPlayers, reason);
        }

        [Test]
        public void 입장_직후_희망_역할은_도둑이다()
        {
            // 기본값이 집주인이면 아무도 고르지 않았을 때 전원이 희망자가 되어
            // "희망자 없음" 규칙(GAME_RULES 54행)이 영영 발동하지 않는다.
            var state = LobbyPlayerState.Joined(Host, "P", 0);

            Assert.AreEqual(RolePreference.Thief, state.PreferredRole);
            Assert.AreEqual(ReadyState.Waiting, state.Ready);
            Assert.AreEqual(FinalRole.Unassigned, state.FinalRole);
        }

        // ── 로비가 이동을 막나 (S15P21E101-255) ──────────────────────────────
        //
        // 표 네 줄이 이 티켓의 계약이다. 소비자(Player)가 이 값 하나만 보고
        // 이동을 판정하므로, 「아니다」 세 가지가 정말 같은 값인지가 회귀 지점이다.

        private static LobbyPermissions PermissionsWithCanMove(bool canMove)
            => new LobbyPermissions(
                canChangePreferredRole: false,
                canSetReady: false,
                canUnsetReady: false,
                canStartGame: false,
                startBlockedReason: StartBlockedReason.None,
                canMove: canMove,
                canShoot: false,
                canPlaceTrap: false,
                isInputLocked: false);

        [Test]
        public void 로비가_관할이_아니면_막지_않는다()
        {
            // 본게임 중이 이 경우다. 낡은 권한이 「못 움직인다」고 답해도 무시해야 한다.
            Assert.IsFalse(LobbyRules.BlocksMovement(false, PermissionsWithCanMove(false)));
        }

        [Test]
        public void 관할이_아니고_권한도_없으면_막지_않는다()
        {
            // 방을 열기 전·나간 뒤가 이 경우다.
            Assert.IsFalse(LobbyRules.BlocksMovement(false, null));
        }

        [Test]
        public void 관할인데_권한을_아직_못_받았으면_막지_않는다()
        {
            // 백엔드를 찾는 중이다. 막을 아바타가 아직 없다.
            Assert.IsFalse(LobbyRules.BlocksMovement(true, null));
        }

        [Test]
        public void 관할이고_움직일_수_있으면_막지_않는다()
        {
            Assert.IsFalse(LobbyRules.BlocksMovement(true, PermissionsWithCanMove(true)));
        }

        [Test]
        public void 관할이고_움직일_수_없으면_막는다()
        {
            // 카운트다운이 이 경우다. 여기 하나만 true 여야 한다.
            Assert.IsTrue(LobbyRules.BlocksMovement(true, PermissionsWithCanMove(false)));
        }

        [Test]
        public void 카운트다운_권한을_그대로_넣어도_막는다()
        {
            // 위 넷은 값을 손으로 넣었다. 이건 실제 판정 함수가 낸 권한을 그대로 넘긴다 —
            // 두 함수의 접합이 어긋나면 여기서 걸린다.
            var players = MakePlayers(LobbyRules.SessionCapacity);

            var waiting = LobbyRules.BuildPermissions(players, LobbyPhase.Waiting, Host, Host);
            var countdown = LobbyRules.BuildPermissions(players, LobbyPhase.Countdown, Host, Host);

            Assert.IsFalse(LobbyRules.BlocksMovement(true, waiting), "대기 국면은 막지 않는다");
            Assert.IsTrue(LobbyRules.BlocksMovement(true, countdown), "카운트다운은 막는다");
        }

        // ─── 시작 최소 인원 (S15P21E101-459) ──────────────────────────
        //
        // 「정확히 5명」에서 「2~5명」으로 바뀌었다. 코드와 GAME_RULES 가 모두 그렇다.
        //
        // ★ 표로 두는 이유. 경계가 둘(아래쪽 2, 위쪽 정원)이고 그 사이가 전부
        //   열려 있어야 한다. 한 점만 확인하면 「3명은 되는데 4명은 막힌다」 같은
        //   가운데 구멍이 안 보인다.
        //
        // ★ 상한은 여기서 안 막는다. 세션 정원이 6번째의 접속 자체를 거절하므로
        //   이 판정에 6명이 올 수 없다. 그 사실은 실측으로 확인한다 (완료 기준 2).

        [TestCase(1, StartBlockedReason.NotEnoughPlayers)]
        [TestCase(2, StartBlockedReason.None)]
        [TestCase(3, StartBlockedReason.None)]
        [TestCase(4, StartBlockedReason.None)]
        [TestCase(5, StartBlockedReason.None)]
        public void 시작_최소_인원은_둘이다(int count, StartBlockedReason expected)
        {
            var players = MakePlayers(count);

            var reason = LobbyRules.EvaluateStartBlockedReason(
                players, LobbyPhase.Waiting, Host, Host);

            Assert.AreEqual(expected, reason, $"인원 {count}");
        }

        // ─── 카운트다운 계속 조건 (S15P21E101-459) ────────────────────
        //
        // ★ 인원이 아니라 역할을 센다. 최소 인원을 내리자 「집주인이 남아 있나」가
        //   인원 조건에서 떨어져 나왔다 — 전에는 누가 나가도 무조건 접혀서 덮여 있었다.
        //
        // 표로 두는 이유. 경계가 둘이고(집주인 정확히 1 · 도둑 1 이상) 둘 다
        //   틀리는 방향이 서로 다르다.  집주인 0 은 「집주인 없는 경기」,
        //   집주인 2 는 「배정이 깨진 경기」다.

        private static List<LobbyPlayerState> MakeAssigned(int homeowners, int thieves)
        {
            var players = new List<LobbyPlayerState>();
            var id = 1;

            for (var i = 0; i < homeowners; i++, id++)
            {
                players.Add(LobbyPlayerState.Joined(new PlayerId(id), $"H{id}", id)
                    .WithFinalRole(FinalRole.Homeowner, wasRandomlyAssigned: false));
            }

            for (var i = 0; i < thieves; i++, id++)
            {
                players.Add(LobbyPlayerState.Joined(new PlayerId(id), $"T{id}", id)
                    .WithFinalRole(FinalRole.Thief, wasRandomlyAssigned: false));
            }

            return players;
        }

        [TestCase(1, 4, true,  "5인 정식 구성")]
        [TestCase(1, 3, true,  "도둑 하나가 나가도 계속한다")]
        [TestCase(1, 1, true,  "2인 최소 구성")]
        [TestCase(0, 4, false, "★ 집주인이 나갔다 — 집주인 없는 경기가 된다")]
        [TestCase(1, 0, false, "★ 도둑이 다 나갔다 — 상대가 없다")]
        [TestCase(2, 2, false, "★ 집주인이 둘 — 배정이 깨진 상태다")]
        [TestCase(0, 0, false, "아무도 없다")]
        public void 카운트다운은_집주인_하나와_도둑_하나_이상일_때만_계속한다(
            int homeowners, int thieves, bool expected, string why)
        {
            var players = MakeAssigned(homeowners, thieves);

            Assert.AreEqual(expected, LobbyRules.CanContinueCountdown(players), why);
        }

        [Test]
        public void 배정_전_목록으로는_카운트다운을_계속하지_않는다()
        {
            // 대기 국면의 목록에는 확정 역할이 없다. 이 함수만 보고 판정하면
            // 「구성이 깨졌다」로 읽히므로, 부르는 쪽이 국면을 먼저 봐야 한다 —
            // 그 전제를 여기서 못 박는다.
            Assert.IsFalse(LobbyRules.CanContinueCountdown(MakePlayers(5)));
        }

        // 상수를 가르는 것이 이 티켓의 핵심이다. 둘이 같은 값으로 되돌아가면
        // 복제 배열 정원이 최소 인원까지 줄어 5명이 못 들어온다 — 그 회귀를 여기서 막는다.
        [Test]
        public void 시작_최소_인원과_세션_정원은_다른_값이다()
        {
            Assert.Less(
                LobbyRules.MinPlayersToStart,
                LobbyRules.SessionCapacity,
                "최소 인원이 정원과 같아지면 「정확히 N명」으로 돌아간 것이다. " +
                "정원은 복제 배열의 Capacity 라 줄이면 그만큼만 들어온다.");
        }
    }
}
