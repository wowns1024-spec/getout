using System.Collections.Generic;

namespace GetOut.Network
{
    /// <summary>
    /// 로비의 파생값과 권한을 계산한다. 상태를 들고 있지 않은 순수 함수 모음이다.
    ///
    /// Host 가 이 계산의 유일한 주인이다. 클라이언트는 결과를 받아 표시만 하고,
    /// 우회해서 요청하면 Host 가 같은 규칙으로 거절한다.
    ///
    /// 규칙 출처는 docs/GAME_RULES.md 52~56행과 계약의 LobbyPermissions 주석이다.
    /// </summary>
    public static class LobbyRules
    {
        /// <summary>정식 경기 인원. GAME_RULES 52행.</summary>
        public const int RequiredPlayerCount = 5;

        /// <summary>
        /// <b>로비 규칙이 지금 이동을 막고 있나.</b> 로비가 이 화면의 관할이 아니면 막지 않는다.
        ///
        /// <code>
        /// 관할 아님                 false   막을 아바타가 아직/이미 없다
        /// 권한을 아직 못 받음        false   같은 이유. 지금은 도달하지 않는다 (아래 참고)
        /// 대기 국면 · 명부에 있음     false
        /// 카운트다운                true
        /// </code>
        ///
        /// <para>
        /// <b>왜 이 값이 따로 있나 — 틀릴 여지를 없애기 위해서다.</b> 로비 서비스만 있어도
        /// 정확한 코드는 쓸 수 있다(<c>lobby != null &amp;&amp; lobby.Permissions.CanMove == false</c>).
        /// 다만 그렇게 쓰면 소비자가 <c>null</c> 에 규칙을 하나 골라야 하고,
        /// <b>「차단」을 고르면 본게임에서 경기가 얼어붙는다</b> — 그때는 아바타가 있고
        /// 움직여야 한다. 조용히 얼어붙어서 예외도 로그도 나지 않는다.
        /// 이 값에는 해석할 <c>null</c> 이 없다.
        /// </para>
        ///
        /// <para>
        /// <b>이동 가능 여부 전체가 아니다.</b> 기절·속박은 Player 소유 상태이고 이 모듈은
        /// 모른다. 로비 몫까지만 답하고 나머지는 소비자가 자기 차단 조건과 OR 한다 (S15P21E101-255).
        /// </para>
        /// </summary>
        public static bool BlocksMovement(bool lobbyIsCurrentContext, LobbyPermissions? permissions)
        {
            if (lobbyIsCurrentContext == false) { return false; }

            // 관할인데 권한이 없는 경우 — 백엔드를 찾는 중이다.
            // 막을 대상이 아직 없으므로 「로비가 막는다」가 아니다.
            //
            // 위 줄과 값이 같지만 합치지 않는다. 상황이 다르고, 답이 갈릴 수 있는 쪽은
            // 이 줄이다 — 소비자가 「권한 받기 전에는 막아 달라」로 정하면 이 줄만
            // true 로 바꾼다. 합쳐 두면 어느 절반을 의도했는지 다시 도출해야 한다.
            //
            // 「지금은 도달하지 않는다.」 부르는 쪽에서 관할 표시와 코디네이터를
            // 같은 블록에서 세우고 같이 내리므로, 관할이 참이면 권한도 있다.
            // 방어로 남겨 둔다 — 그 두 값이 갈라지는 날 여기서 걸린다.
            if (permissions.HasValue == false) { return false; }

            return permissions.Value.CanMove == false;
        }

        /// <summary>전원이 준비를 마쳤는지. 아무도 없으면 false 다.</summary>
        public static bool AllPlayersReady(IReadOnlyList<LobbyPlayerState> players)
        {
            if (players == null || players.Count == 0) { return false; }

            for (var i = 0; i < players.Count; i++)
            {
                if (players[i].Ready != ReadyState.Ready) { return false; }
            }

            return true;
        }

        /// <summary>집주인 희망자가 2명 이상인지. 로비의 중복 경고 표시에 쓴다.</summary>
        public static bool HasDuplicatedHomeownerPreference(IReadOnlyList<LobbyPlayerState> players)
            => CountHomeownerPreference(players) >= 2;

        public static int CountHomeownerPreference(IReadOnlyList<LobbyPlayerState> players)
        {
            if (players == null) { return 0; }

            var count = 0;

            for (var i = 0; i < players.Count; i++)
            {
                if (players[i].PreferredRole == RolePreference.Homeowner) { count++; }
            }

            return count;
        }

        /// <summary>
        /// 게임 시작을 막는 사유. 없으면 None 이다.
        ///
        /// 우선순위가 규칙이다 (계약 주석).
        ///   PhaseNotAllowed > NotEnoughPlayers > PlayersNotReady > NotHost > None
        ///
        /// 방 전체에 걸린 사유를 방장 여부보다 먼저 본다. 그래야 인원이 부족한 동안
        /// 방장이 아닌 사람도 NotHost 가 아니라 NotEnoughPlayers 를 받아
        /// "5명이 모여야 시작할 수 있습니다" 안내를 같이 볼 수 있다.
        /// 순서를 뒤집으면 비방장에게는 영영 "당신은 방장이 아닙니다"만 뜬다.
        /// </summary>
        public static StartBlockedReason EvaluateStartBlockedReason(
            IReadOnlyList<LobbyPlayerState> players,
            LobbyPhase phase,
            PlayerId hostPlayerId,
            PlayerId viewerPlayerId,
            int requiredPlayerCount = RequiredPlayerCount)
        {
            if (phase != LobbyPhase.Waiting) { return StartBlockedReason.PhaseNotAllowed; }

            var count = players?.Count ?? 0;

            // requiredPlayerCount 명 이상이어야 한다 (GAME_RULES 52행).
            // 같음이 아니라 이상으로 비교하는 이유는 개발 빌드의 인원 제한 해제 때문이다.
            // 요구 인원을 2로 낮춘 상태에서 3명이 모이면 같음 비교는 "인원 부족"으로 막아버린다.
            // 세션 정원이 5로 고정돼 정식 경기에서 초과는 발생하지 않는다.
            if (count < requiredPlayerCount) { return StartBlockedReason.NotEnoughPlayers; }

            if (AllPlayersReady(players) == false) { return StartBlockedReason.PlayersNotReady; }

            // 두 ID 를 그냥 비교하면 둘 다 None 일 때 같다고 판정되어 시작 권한이 열린다.
            // 상태가 아직 복제되지 않은 클라이언트에서 실제로 일어날 수 있다.
            // 계약상 CanStartGame 은 방장에게만 true 가 될 수 있으므로 유효성부터 본다.
            if (hostPlayerId.IsValid == false) { return StartBlockedReason.NotHost; }

            if (viewerPlayerId != hostPlayerId) { return StartBlockedReason.NotHost; }

            return StartBlockedReason.None;
        }

        /// <summary>
        /// 지금 이 클라이언트가 할 수 있는 행동을 묶어 만든다.
        /// UI 가 LobbyPhase 를 보고 권한을 추론하지 않도록 판정을 여기서 끝낸다.
        /// </summary>
        public static LobbyPermissions BuildPermissions(
            IReadOnlyList<LobbyPlayerState> players,
            LobbyPhase phase,
            PlayerId hostPlayerId,
            PlayerId viewerPlayerId,
            int requiredPlayerCount = RequiredPlayerCount)
        {
            var isWaiting = phase == LobbyPhase.Waiting;
            var viewer = Find(players, viewerPlayerId);

            // 목록에 없는 사람은 아무것도 할 수 없다.
            // 없을 때 "준비 안 함"으로 간주하면 준비·역할 변경 권한이 열려서,
            // 목록이 아직 복제되지 않은 클라이언트에 버튼이 활성으로 보인다.
            // 눌러도 Host 가 거절하므로 결과는 실패 알림뿐이다.
            var isMember = viewer.HasValue;
            var isReady = isMember && viewer.Value.Ready == ReadyState.Ready;

            // 카운트다운이 시작되면 되돌릴 수 없으므로 조작을 모두 잠근다.
            var isInputLocked = isWaiting == false;

            var canAct = isWaiting && isMember;

            var blockedReason = EvaluateStartBlockedReason(
                players, phase, hostPlayerId, viewerPlayerId, requiredPlayerCount);

            return new LobbyPermissions(
                // 준비를 마친 사람은 역할을 바꿀 수 없다. 바꾸려면 준비를 먼저 해제한다.
                canChangePreferredRole: canAct && isReady == false,
                canSetReady: canAct && isReady == false,
                canUnsetReady: canAct && isReady,
                canStartGame: blockedReason == StartBlockedReason.None,
                startBlockedReason: blockedReason,
                // 로비 연습 장비의 실제 동작은 Story 41 범위 밖이다.
                // 여기서는 "허용된 상태인가"만 판정하고 실제 처리는 각 모듈이 맡는다.
                canMove: canAct,
                canShoot: canAct,
                canPlaceTrap: canAct,
                isInputLocked: isInputLocked);
        }

        /// <summary>
        /// 모든 클라이언트가 같은 값을 보는 방 정보를 만든다.
        /// 시작 가능 여부는 사람마다 다르므로 여기 두지 않고 LobbyPermissions 에만 둔다.
        /// </summary>
        public static LobbyRoomInfo BuildRoomInfo(
            IReadOnlyList<LobbyPlayerState> players,
            string roomCode,
            string roomName,
            PlayerId hostPlayerId,
            LobbyPhase phase,
            int maxPlayerCount = RequiredPlayerCount)
            => new LobbyRoomInfo(
                roomCode,
                roomName,
                hostPlayerId,
                players?.Count ?? 0,
                maxPlayerCount,
                phase,
                AllPlayersReady(players),
                HasDuplicatedHomeownerPreference(players));

        /// <summary>
        /// 화면에 넘길 형태로 바꾼다. 보는 사람에 따라 달라지는 IsHost·IsSelf 를 여기서 채운다.
        /// </summary>
        public static LobbyPlayerInfo ToPlayerInfo(
            LobbyPlayerState state,
            PlayerId hostPlayerId,
            PlayerId viewerPlayerId)
            => new LobbyPlayerInfo(
                state.Id,
                state.DisplayName,
                state.Id == hostPlayerId,
                state.Id == viewerPlayerId,
                state.PreferredRole,
                state.Ready,
                state.FinalRole,
                state.WasRandomlyAssigned,
                state.StableOrder);

        /// <summary>
        /// StableOrder 오름차순으로 정렬한다. 계약상 UI 는 다시 정렬하지 않으므로
        /// 모든 클라이언트가 같은 순서를 보게 만드는 책임이 여기에 있다.
        ///
        /// StableOrder 가 같으면 PlayerId 로 한 번 더 가른다.
        /// List.Sort 는 불안정 정렬이라 동점이 있으면 실행마다 순서가 달라질 수 있고,
        /// 그러면 클라이언트끼리 목록 순서가 어긋난다. StableOrder 부여 방식에 따라
        /// (예: 인원 수로 번호를 매기면 퇴장 후 재입장에서) 동점이 생길 수 있으므로,
        /// 부여하는 쪽을 믿지 않고 여기서 순서를 확정한다.
        /// </summary>
        public static void SortByStableOrder(List<LobbyPlayerState> players)
            => players?.Sort(CompareForDisplay);

        private static int CompareForDisplay(LobbyPlayerState left, LobbyPlayerState right)
        {
            var byOrder = left.StableOrder.CompareTo(right.StableOrder);

            return byOrder != 0 ? byOrder : left.Id.Value.CompareTo(right.Id.Value);
        }

        private static LobbyPlayerState? Find(IReadOnlyList<LobbyPlayerState> players, PlayerId id)
        {
            if (players == null) { return null; }

            for (var i = 0; i < players.Count; i++)
            {
                if (players[i].Id == id) { return players[i]; }
            }

            return null;
        }
    }
}
