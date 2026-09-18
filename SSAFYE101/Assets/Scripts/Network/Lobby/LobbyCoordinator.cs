using System;
using System.Collections.Generic;

namespace GetOut.Network
{
    /// <summary>
    /// 로비 흐름을 담는 순수 C# 코어. <see cref="ILobbyService"/> 를 구현한다.
    /// Unity 와 Fusion 에 의존하지 않으므로 EditMode 로 전체 흐름을 검증할 수 있다.
    ///
    /// 판정은 Host 만 한다. 클라이언트는 <see cref="ILobbyBackend.SendRequest"/> 로
    /// 요청만 보내고, Host 가 <see cref="LobbyRules"/> 로 검사해 반영하거나 거절한다.
    /// 클라이언트가 UI 를 우회해 요청해도 같은 검사를 거친다.
    ///
    /// 이벤트는 값이 실제로 바뀔 때만 나간다. 상태를 먼저 확정하고 알림을 마지막에 내는
    /// 순서는 세션(SessionCoordinator)과 같다. 순서가 뒤바뀌면 구독자가 어중간한 상태를 본다.
    /// </summary>
    public sealed class LobbyCoordinator : ILobbyService
    {
        /// <summary>카운트다운 길이(초). UI 는 5,4,3,2,1 을 본다.</summary>
        public const int CountdownSeconds = 5;

        private readonly ILobbyBackend _backend;
        private readonly IRoleAssignmentPolicy _rolePolicy;
        private readonly Func<double> _now;
        private readonly Action _notifySessionExited;

        /// <summary>
        /// 세션을 끊는 통로. <b>백엔드가 아니라 세션 쪽이 준다</b> (S15P21E101-126).
        ///
        /// 예전에는 <c>ILobbyBackend.LeaveSession()</c> 이었는데, 그 구현이 로비 씬과 함께
        /// 죽는 스폰 오브젝트라 경기 씬에서는 러너 참조가 null 이었다. 예외 없이 조용히
        /// 돌아서서 <b>러너가 살아남았다</b> — 화면은 메인 메뉴인데 원격 스폰이 계속
        /// 도착했다 (2026-09-10 2피어 실측).
        ///
        /// <b>선택 인자로 두지 않는다.</b> 안 넘기면 나가기가 예외 없이 세션을 남기고,
        /// 화면만 메인 메뉴로 간다 — 이 티켓이 고치는 증상과 같다. 컴파일도 테스트도
        /// 통과하므로 빠뜨린 것을 알 방법이 없다.
        /// </summary>
        private readonly Action _leaveSession;

        /// <summary>
        /// 신규 접수를 열거나 닫는 통로 (S15P21E101-459).
        ///
        /// <b>부르는 곳은 둘이고 짝이다</b> — <c>StartCountdown</c> 에서 닫고
        /// <c>AbortCountdown</c> 에서 연다. <b>한쪽만 두면 취소된 방이 영원히 닫힌다.</b>
        /// 카운트다운이 끝까지 가면 경기로 넘어가므로 그 자리에서는 열지 않는다 —
        /// 파티 로비로 돌아올 때 세션 쪽이 다시 연다.
        /// </summary>
        private readonly Action<bool> _setSessionOpen;

        private readonly List<LobbyPlayerState> _players = new List<LobbyPlayerState>();
        private readonly List<LobbyPlayerInfo> _playerInfos = new List<LobbyPlayerInfo>();

        private PlayerId _hostPlayerId;
        private string _roomCode = string.Empty;
        private string _roomName = string.Empty;

        private LobbyPhase _phase = LobbyPhase.Waiting;
        private int _countdownRemainingSeconds;
        private double _countdownEndsAt;

        /// <summary>
        /// 다음 입장자에게 줄 정렬 키. 절대 줄어들지 않는다.
        /// 인원 수로 매기면 퇴장 후 재입장에서 앞사람과 겹쳐 목록 순서가 갈린다.
        /// </summary>
        private int _nextStableOrder;

        private bool _hasExited;

        /// <summary>이번 카운트다운에서 역할을 이미 알렸는지. 알림은 한 번뿐이다.</summary>
        private bool _finalRoleAnnounced;

        // 값이 바뀔 때만 이벤트를 내기 위해 직전 값을 들고 있는다.
        private LobbyRoomInfo _room;
        private LobbyPermissions _permissions;

        /// <param name="setSessionOpen">
        /// 세션의 신규 접수를 열거나 닫는 통로 (S15P21E101-459).
        ///
        /// <para>
        /// <b>카운트다운이 시작되면 닫고, 접히면 다시 연다.</b> 그 둘이 짝이라
        /// 한 파일에 붙여 둔다 — 닫는 쪽만 옮기면 <b>취소된 방이 영원히 닫힌다.</b>
        /// </para>
        ///
        /// <para>
        /// <b>왜 카운트다운 시작인가.</b> 전에는 씬 전파 직전에만 닫았다. 그 사이,
        /// 즉 카운트다운이 도는 동안에는 접수가 열려 있어서 <b>역할 배정 뒤에 들어온
        /// 사람이 역할 없이 경기로 간다.</b> 인원 조건이 정확히 5명이던 때는 6번째가
        /// 정원에 막혀 드러나지 않았고, 시작 인원이 2~5 로 바뀌면서 열렸다.
        /// </para>
        /// </param>
        public LobbyCoordinator(
            ILobbyBackend backend,
            IRoleAssignmentPolicy rolePolicy,
            Func<double> now,
            Action notifySessionExited,
            Action leaveSession,
            Action<bool> setSessionOpen)
        {
            _backend = backend ?? throw new ArgumentNullException(nameof(backend));
            _rolePolicy = rolePolicy ?? throw new ArgumentNullException(nameof(rolePolicy));
            _now = now ?? throw new ArgumentNullException(nameof(now));

            // 아래 셋은 선택 인자가 아니다. 빠뜨리면 컴파일도 테스트도 통과하는데
            // 이탈이나 접수만 조용히 반쪽이 된다 (S15P21E101-126). 각 필드 설명을 볼 것.
            _notifySessionExited = notifySessionExited
                ?? throw new ArgumentNullException(nameof(notifySessionExited));

            _leaveSession = leaveSession ?? throw new ArgumentNullException(nameof(leaveSession));

            _setSessionOpen = setSessionOpen ?? throw new ArgumentNullException(nameof(setSessionOpen));
        }

        public LobbyRoomInfo Room => _room;

        public IReadOnlyList<LobbyPlayerInfo> Players => _playerInfos;

        public LobbyPermissions Permissions => _permissions;

        public bool IsCountdownActive => _phase == LobbyPhase.Countdown;

        /// <summary>
        /// <b>지금 새 참가를 받아도 되는가</b> (S15P21E101-459). 대기 국면에서만 참이다.
        ///
        /// <para>
        /// <b>세션 계층이 접속 요청을 거절할 때 이 값을 본다.</b> 카운트다운이 시작되면
        /// 역할 배정이 이미 끝나 있어서, 그 뒤에 들어온 사람은 확정 역할이 없다.
        /// 경기 씬에서 <c>NetworkMatchSpawner</c> 가 「역할 미확정 배우 — 명부·지급에서
        /// 제외」로 걸러내므로, 그 사람은 무기도 명부도 없이 경기 씬에 갇힌다
        /// (2026-09-18 실측).
        /// </para>
        ///
        /// <para>
        /// <b>신규 접수 닫기만으로는 안 막힌다.</b> 접수를 닫는 것은 Photon 클라우드 쪽
        /// 문이고, 닫기 직전에 승인을 받은 접속은 그 뒤에 호스트로 온다 — 간격 사다리로
        /// 그 구간을 쟀다(승인 ~800ms · 호스트 도착 ~1.3초). 이 술어가 그 구간을 막는다.
        /// </para>
        /// </summary>
        public bool AcceptsNewPlayers => _phase == LobbyPhase.Waiting;

        public int CountdownRemainingSeconds => _countdownRemainingSeconds;

        public event Action<LobbyRoomInfo> RoomChanged;
        public event Action PlayerListChanged;
        public event Action<LobbyPermissions> PermissionsChanged;
        public event Action<int> CountdownTicked;
        public event Action<CountdownAbortReason> CountdownAborted;
        public event Action<FinalRole, bool> FinalRoleAssigned;
        public event Action GameSceneTransitionRequested;
        public event Action<LobbyExitReason> LobbyExited;
        public event Action<LobbyRequestRejection> RequestRejected;

        // ─── UI 가 부르는 요청 ───────────────────────────────────

        public void RequestChangePreferredRole(RolePreference preference)
            => _backend.SendRequest(LobbyRequestKind.ChangePreferredRole, preference, ready: false);

        public void RequestSetReady(bool ready)
            => _backend.SendRequest(
                ready ? LobbyRequestKind.SetReady : LobbyRequestKind.UnsetReady,
                RolePreference.Thief,
                ready);

        public void RequestStartGame()
            => _backend.SendRequest(LobbyRequestKind.StartGame, RolePreference.Thief, ready: false);

        /// <summary>
        /// 로비를 떠난다. 세션을 닫고 이 피어는 곧바로 빠져나온다.
        ///
        /// Host 에게 이탈 요청을 먼저 보낸다. 도착하면 Host 가 즉시 목록에서 지운다.
        /// 보낸 직후 연결을 닫으므로 도착이 보장되지는 않는다. 도착하지 않으면
        /// Host 가 끊김을 감지해 <see cref="NotifyPlayerLeft"/> 로 정리한다.
        ///
        /// 둘 중 하나만 두지 않는 이유는 서로 메우는 구멍이 다르기 때문이다.
        /// 요청만 두면 창을 강제로 닫은 경우를 놓치고, 끊김 감지만 두면 반영이
        /// 몇 초 늦는다. 멀티플레이에서는 즉시 반영이 맞다 (팀장 지시, 2026-08-26).
        ///
        /// Host 의 확인을 기다리지 않는 이유는, 기다리면 응답이 오지 않는 경우
        /// (Host 가 이미 나갔거나 연결이 끊긴 경우) 영영 로비에 갇히기 때문이다.
        /// </summary>
        public void RequestLeaveLobby()
        {
            // 연타 방어. Exit 은 한 번만 동작하지만 세션 종료 통로는 부른 만큼 나가고,
            // 첫 호출로 이미 종료된 러너를 두 번째 호출이 다시 건드린다.
            if (_hasExited) { return; }

            // 요청을 먼저 보낸다. 세션을 닫은 뒤에는 보낼 통로가 없다.
            _backend.SendRequest(LobbyRequestKind.LeaveLobby, RolePreference.Thief, ready: false);

            // 백엔드가 아니라 세션 통로로 끊는다. 백엔드는 로비 씬과 함께 죽어서
            // 경기 중에는 러너를 못 잡는다 (S15P21E101-126).
            _leaveSession();

            Exit(LobbyExitReason.SelfLeft);
        }

        // ─── 백엔드가 부르는 통보 ────────────────────────────────

        /// <summary>
        /// 로비에 들어왔음을 알린다. 방을 만들거나 참가한 직후 한 번 호출한다.
        ///
        /// 이 객체는 앱 수명 동안 재사용되므로 지난 로비의 흔적을 지운다.
        /// 특히 _hasExited 를 되돌리지 않으면 두 번째 로비에서는 퇴장이 통보되지 않고,
        /// 세션이 "로비 안"으로 남아 방 생성·참가가 영구히 막힌다.
        ///
        /// 참가자 목록과 단계는 <b>Host 에서만</b> 지운다. 목록은 Host 가 소유하고
        /// 클라이언트는 ApplyPlayers 로만 받는데, 이 호출과 복제 중 어느 것이 먼저
        /// 도착할지 이 계층이 보장할 수 없다. 클라이언트에서 지우면 이미 받은 목록을
        /// 덮어써 버리고, 아무도 상태를 바꾸지 않으면 다음 전파가 없어 빈 로비가
        /// 계속 보인다. 지우지 않으면 잠깐 지난 목록이 보이지만 첫 복제에서 바로 고쳐진다.
        ///
        /// _nextStableOrder 는 일부러 되돌리지 않는다. 줄어들면 지난 로비에서 쓰던 값과
        /// 겹칠 수 있고, 겹치면 클라이언트마다 목록 순서가 갈린다.
        /// </summary>
        public void NotifyLobbyOpened(string roomCode, string roomName, PlayerId hostPlayerId)
        {
            _roomCode = roomCode ?? string.Empty;
            _roomName = roomName ?? string.Empty;
            _hostPlayerId = hostPlayerId;

            // 로컬 플래그는 복제와 무관하므로 항상 되돌린다.
            _hasExited = false;
            _finalRoleAnnounced = false;

            if (_backend.IsHost)
            {
                _players.Clear();
                _phase = LobbyPhase.Waiting;
                _countdownRemainingSeconds = 0;
                _countdownEndsAt = 0d;
            }

            RefreshDerived();
        }

        /// <summary>
        /// 참가자가 들어왔다. Host 에서만 호출된다.
        ///
        /// <para>
        /// <b>국면을 보지 않는다. 막는 일은 두 층이 앞에서 한다</b> (S15P21E101-459).
        /// </para>
        ///
        /// <code>
        /// 신규 접수 닫기          카운트다운이 시작될 때.  Photon 클라우드가 거절한다
        /// 접속 요청 거절          <see cref="AcceptsNewPlayers"/> — 클라우드를 이미 지난 접속을 막는다
        /// </code>
        ///
        /// <para>
        /// <b>전에는 인원 조건이 이 일도 겸했다.</b> 최소 인원이 정원과 같아
        /// 카운트다운이 시작될 때 방이 언제나 꽉 차 있었다. 시작 인원을 2~5 로
        /// 내리면서 「자리는 남았는데 카운트다운 중」인 구간이 생겼고, 그 구간에서
        /// <b>역할 없는 사람이 실제로 경기까지 따라갔다</b> (2026-09-18 실측).
        /// </para>
        ///
        /// <para>
        /// <b>여기에 가드를 두지 않는 이유.</b> 이 함수에 도달했다는 것은 이미 세션에
        /// 들어왔다는 뜻이라, 여기서 막으면 <b>들어온 사람을 도로 내보내야</b> 한다 —
        /// 그쪽은 UI 계약에 퇴장 사유가 하나 는다. 앞에서 막으면 참가 실패 경로로
        /// 끝나고 그 계약은 이미 있다.
        /// </para>
        /// </summary>
        public void NotifyPlayerJoined(PlayerId id, string displayName)
        {
            if (_backend.IsHost == false) { return; }
            if (IndexOf(id) >= 0) { return; }

            _players.Add(LobbyPlayerState.Joined(id, displayName, _nextStableOrder));
            _nextStableOrder++;

            PublishAndRefresh();
        }

        /// <summary>참가자가 나갔다. Host 에서만 호출된다.</summary>
        public void NotifyPlayerLeft(PlayerId id)
        {
            if (_backend.IsHost == false) { return; }

            var index = IndexOf(id);

            if (index < 0) { return; }

            _players.RemoveAt(index);

            // 카운트다운이 도는 중에 구성이 깨지면 대기로 되돌린다.
            //
            // ★ 인원이 아니라 역할을 본다 (S15P21E101-459). 시작 인원이 2~5 로 바뀌면서
            // 「인원이 찼나」와 「집주인이 남아 있나」가 갈라졌다 — 전에는 최소 인원이
            // 정원과 같아 누가 나가도 무조건 접혔고, 그래서 둘이 한 조건으로 붙어 있었다.
            // 그대로 인원만 세면 집주인이 나가도 머릿수가 남아 집주인 없는 경기가 시작된다.
            if (_phase == LobbyPhase.Countdown && LobbyRules.CanContinueCountdown(_players) == false)
            {
                AbortCountdown(CountdownAbortReason.NotEnoughPlayers);
                return;
            }

            PublishAndRefresh();
        }

        /// <summary>Host 가 전파한 참가자 목록을 반영한다. 클라이언트에서 호출된다.</summary>
        public void ApplyPlayers(IReadOnlyList<LobbyPlayerState> players)
        {
            _players.Clear();

            if (players != null)
            {
                for (var i = 0; i < players.Count; i++) { _players.Add(players[i]); }
            }

            LobbyRules.SortByStableOrder(_players);
            RefreshDerived();

            // 단계가 먼저 도착해 역할 알림을 미뤄뒀다면 여기서 낸다.
            // 배정이 이제 막 도착했을 수 있다.
            if (_phase == LobbyPhase.Countdown) { RaiseFinalRoleAssigned(); }
        }

        /// <summary>Host 가 전파한 단계를 반영한다. 클라이언트에서 호출된다.</summary>
        public void ApplyPhase(LobbyPhase phase, int countdownRemainingSeconds)
            => SetPhase(phase, countdownRemainingSeconds, publish: false);

        /// <summary>Host 가 보낸 거절을 UI 로 전달한다. 요청한 본인에게만 도착한다.</summary>
        public void ApplyRejection(LobbyRequestKind kind, RequestRejectionReason reason)
            => RequestRejected?.Invoke(new LobbyRequestRejection(kind, reason));

        /// <summary>
        /// 경기 씬 전환이 실패했다. <b>대기로 되돌린다</b> (S15P21E101-459).
        ///
        /// <para>
        /// <b>왜 되돌리나.</b> 카운트다운 시작에 신규 접수를 닫는데, 전환이 실패하면
        /// 그것을 여는 짝(<c>AbortCountdown</c>)을 아무도 안 탄다 — <b>전원이 로비에
        /// 멈춘 채 방만 닫힌다.</b> 방 번호를 아는 사람도 못 들어와 상황을 못 본다.
        /// </para>
        ///
        /// <para>
        /// <b>대기로 되돌리는 것이 맞는 이유.</b> 전환 실패는 「경기가 안 섰다」다.
        /// 접수 열기·역할 지우기·국면 되돌리기가 전부 그 한 경로에 이미 있으므로,
        /// 새 통로를 만드는 것보다 <b>상태를 한 곳에 모으는 쪽</b>이 어긋날 여지가 적다.
        /// </para>
        ///
        /// <para>
        /// <b>국면을 보고 거른다.</b> 전환을 요청한 판이 아니면 아무 일도 하지 않는다 —
        /// 파티 복귀처럼 카운트다운 없이 씬을 읽는 경로가 이 함수를 불러도 안전해야 한다.
        /// </para>
        /// </summary>
        public void NotifyGameSceneTransitionFailed()
        {
            if (_backend.IsHost == false) { return; }

            // 카운트다운이 끝나면 국면이 TransitionToGame 이다. 그 상태에서만 되돌린다.
            if (_phase != LobbyPhase.TransitionToGame) { return; }

            AbortCountdown(CountdownAbortReason.SceneTransitionFailed);
        }

        /// <summary>
        /// Host 가 전파한 카운트다운 중단 사유를 UI 로 전달한다. 클라이언트에서 호출된다.
        ///
        /// Host 는 <c>AbortCountdown</c> 에서 직접 이벤트를 내므로 이 경로를 타지 않는다.
        /// 백엔드가 Host 에게 되돌려 보내면 같은 안내가 두 번 뜬다.
        /// </summary>
        public void ApplyCountdownAborted(CountdownAbortReason reason)
            => CountdownAborted?.Invoke(reason);

        /// <summary>
        /// 클라이언트 요청을 처리한다. Host 에서만 호출된다.
        /// 권한 검사는 UI 가 아니라 여기서 끝난다.
        /// </summary>
        public void HandleRequest(PlayerId from, LobbyRequestKind kind, RolePreference preference, bool ready)
        {
            if (_backend.IsHost == false) { return; }

            // 이탈은 권한 검사 없이 항상 받아들인다. 막을 이유가 없고 막아서도 안 된다.
            if (kind == LobbyRequestKind.LeaveLobby)
            {
                HandleLeave(from);
                return;
            }

            var index = IndexOf(from);

            if (index < 0)
            {
                Reject(from, kind, RequestRejectionReason.NotInLobby);
                return;
            }

            var permissions = LobbyRules.BuildPermissions(_players, _phase, _hostPlayerId, from);

            switch (kind)
            {
                case LobbyRequestKind.ChangePreferredRole:
                    HandleChangePreferredRole(from, index, preference, permissions);
                    return;

                case LobbyRequestKind.SetReady:
                    HandleSetReady(from, index, permissions);
                    return;

                case LobbyRequestKind.UnsetReady:
                    HandleUnsetReady(from, index, permissions);
                    return;

                case LobbyRequestKind.StartGame:
                    HandleStartGame(from, permissions);
                    return;
            }
        }

        /// <summary>Host 가 이탈해 세션이 끝났다.</summary>
        public void NotifyHostLeft() => Exit(LobbyExitReason.HostLeft);

        /// <summary>연결이 끊겼다.</summary>
        public void NotifyDisconnected() => Exit(LobbyExitReason.NetworkError);

        /// <summary>
        /// 매 프레임 호출한다. 카운트다운을 진행시킨다.
        /// Host 만 시간을 재고 결과를 전파한다. 피어마다 각자 재면 값이 어긋난다.
        /// </summary>
        public void Tick()
        {
            if (_backend.IsHost == false) { return; }
            if (_phase != LobbyPhase.Countdown) { return; }

            var remaining = RemainingSeconds();

            if (remaining > 0)
            {
                if (remaining != _countdownRemainingSeconds)
                {
                    SetPhase(LobbyPhase.Countdown, remaining, publish: true);
                }

                return;
            }

            SetPhase(LobbyPhase.TransitionToGame, 0, publish: true);
        }

        // ─── 요청 처리 ──────────────────────────────────────────

        private void HandleChangePreferredRole(
            PlayerId from, int index, RolePreference preference, LobbyPermissions permissions)
        {
            if (permissions.CanChangePreferredRole == false)
            {
                Reject(from, LobbyRequestKind.ChangePreferredRole, ReasonForBlockedAction(index));
                return;
            }

            if (_players[index].PreferredRole == preference) { return; }

            _players[index] = _players[index].WithPreferredRole(preference);
            PublishAndRefresh();
        }

        private void HandleSetReady(PlayerId from, int index, LobbyPermissions permissions)
        {
            if (permissions.CanSetReady == false)
            {
                Reject(from, LobbyRequestKind.SetReady, ReasonForBlockedAction(index));
                return;
            }

            _players[index] = _players[index].WithReady(ReadyState.Ready);
            PublishAndRefresh();
        }

        private void HandleUnsetReady(PlayerId from, int index, LobbyPermissions permissions)
        {
            if (permissions.CanUnsetReady == false)
            {
                // 준비 상태가 아닌데 해제를 요청한 경우와 단계가 맞지 않는 경우를 나눈다.
                var reason = _phase != LobbyPhase.Waiting
                    ? RequestRejectionReason.PhaseNotAllowed
                    : RequestRejectionReason.NotReady;

                Reject(from, LobbyRequestKind.UnsetReady, reason);
                return;
            }

            _players[index] = _players[index].WithReady(ReadyState.Waiting);
            PublishAndRefresh();
        }

        private void HandleStartGame(PlayerId from, LobbyPermissions permissions)
        {
            if (permissions.CanStartGame == false)
            {
                Reject(from, LobbyRequestKind.StartGame, ToRejectionReason(permissions.StartBlockedReason));
                return;
            }

            StartCountdown();
        }

        /// <summary>
        /// 이탈 통보를 Host 쪽 목록에 반영한다.
        ///
        /// 나가는 본인의 퇴장 처리는 <see cref="RequestLeaveLobby"/> 가 자기 피어에서 이미 했다.
        /// 여기서는 남은 사람들이 보는 목록만 손본다. Host 가 나간 경우는 세션 자체가 끝나므로
        /// 남은 피어가 백엔드에서 <see cref="NotifyHostLeft"/> 를 받는다.
        /// 방장 교체는 하지 않는다(계약 주석).
        /// </summary>
        private void HandleLeave(PlayerId from) => NotifyPlayerLeft(from);

        /// <summary>
        /// 준비·역할 변경이 막힌 이유를 고른다.
        /// 단계가 우선이고, 그 다음이 현재 준비 상태다.
        /// </summary>
        private RequestRejectionReason ReasonForBlockedAction(int index)
        {
            if (_phase != LobbyPhase.Waiting) { return RequestRejectionReason.PhaseNotAllowed; }

            return _players[index].Ready == ReadyState.Ready
                ? RequestRejectionReason.AlreadyReady
                : RequestRejectionReason.NotReady;
        }

        private static RequestRejectionReason ToRejectionReason(StartBlockedReason reason)
        {
            switch (reason)
            {
                case StartBlockedReason.PhaseNotAllowed:
                    return RequestRejectionReason.PhaseNotAllowed;

                case StartBlockedReason.NotHost:
                    return RequestRejectionReason.NotHost;

                // 인원 부족과 준비 미완은 둘 다 "조건을 아직 못 채웠다"이다.
                // 구체적인 사유는 LobbyPermissions.StartBlockedReason 이 이미 전달한다.
                default:
                    return RequestRejectionReason.ConditionNotMet;
            }
        }

        private void Reject(PlayerId target, LobbyRequestKind kind, RequestRejectionReason reason)
        {
            // Host 자신의 요청이면 네트워크를 타지 않고 곧바로 알린다.
            if (target == _backend.LocalPlayerId)
            {
                ApplyRejection(kind, reason);
                return;
            }

            _backend.SendRejection(target, kind, reason);
        }

        // ─── 카운트다운 ─────────────────────────────────────────

        private void StartCountdown()
        {
            // ★ 접수를 먼저 닫는다 (S15P21E101-459). 역할 배정보다 앞이어야 한다 —
            // 배정 뒤에 닫으면 그 틈에 들어온 사람이 역할 없이 경기로 간다.
            // 접히면 AbortCountdown 이 다시 연다. 그 둘이 짝이다.
            _setSessionOpen(false);

            // 역할을 먼저 확정한다. 카운트다운이 도는 동안 UI 가 역할을 보여줘야 한다.
            var assignments = _rolePolicy.Assign(_players);

            for (var i = 0; i < assignments.Count; i++)
            {
                var index = IndexOf(assignments[i].PlayerId);

                if (index < 0) { continue; }

                _players[index] = _players[index]
                    .WithFinalRole(assignments[i].Role, assignments[i].WasRandomlyAssigned);
            }

            _countdownEndsAt = _now() + CountdownSeconds;

            _backend.PublishPlayers(_players);

            // 상태를 모두 확정한 뒤에 알림을 낸다.
            SetPhase(LobbyPhase.Countdown, CountdownSeconds, publish: true);
        }

        /// <summary>
        /// 카운트다운을 접고 대기로 되돌린다. <b>구성이 깨졌을 때만 부른다.</b>
        /// 배정된 역할도 지운다. 남겨두면 다음 시작에서 이전 배정이 화면에 스쳐 보이고,
        /// 규칙상 역할은 매 경기 새로 정해야 한다.
        ///
        /// <para>
        /// ★ <b>접수를 다시 연다 (S15P21E101-459).</b> <c>StartCountdown</c> 이 닫은 것을
        /// 여기서 짝으로 되돌린다 — <b>안 열면 취소된 방이 영원히 닫혀</b> 나간 자리를
        /// 아무도 못 채운다. 대기로 돌아간 방은 사람을 받아야 한다.
        /// </para>
        /// </summary>
        private void AbortCountdown(CountdownAbortReason reason)
        {
            for (var i = 0; i < _players.Count; i++)
            {
                _players[i] = _players[i].WithFinalRole(FinalRole.Unassigned, wasRandomlyAssigned: false);
            }

            _countdownEndsAt = 0d;
            _finalRoleAnnounced = false;

            // ★ 상태를 되돌리기 전에 연다. 순서는 중요하지 않지만 닫은 것과 같은
            // 함수 안에 두어 짝이 눈에 보이게 한다.
            _setSessionOpen(true);

            _backend.PublishPlayers(_players);
            SetPhase(LobbyPhase.Waiting, 0, publish: true);

            // 상태를 되돌린 뒤에 알린다. UI 가 안내를 띄우는 시점에는
            // 이미 대기 화면 데이터가 준비돼 있어야 한다.
            _backend.PublishCountdownAborted(reason);
            CountdownAborted?.Invoke(reason);
        }

        /// <summary>남은 초. 0.4초가 남았어도 화면에는 1 로 보여야 하므로 올림한다.</summary>
        private int RemainingSeconds()
        {
            var remaining = _countdownEndsAt - _now();

            if (remaining <= 0d) { return 0; }

            return (int)Math.Ceiling(remaining);
        }

        private void SetPhase(LobbyPhase phase, int countdownRemainingSeconds, bool publish)
        {
            var phaseChanged = _phase != phase;
            var secondsChanged = _countdownRemainingSeconds != countdownRemainingSeconds;

            if (phaseChanged == false && secondsChanged == false) { return; }

            var startedCountdown = phaseChanged && phase == LobbyPhase.Countdown;

            _phase = phase;
            _countdownRemainingSeconds = countdownRemainingSeconds;

            if (publish) { _backend.PublishPhase(phase, countdownRemainingSeconds); }

            RefreshDerived();

            // 역할을 먼저 알린다. UI 는 역할 소개를 띄운 뒤 남은 시간을 센다.
            if (startedCountdown) { RaiseFinalRoleAssigned(); }

            if (phase == LobbyPhase.Countdown && countdownRemainingSeconds > 0)
            {
                CountdownTicked?.Invoke(countdownRemainingSeconds);
            }

            if (phaseChanged && phase == LobbyPhase.TransitionToGame)
            {
                GameSceneTransitionRequested?.Invoke();
            }
        }

        /// <summary>
        /// 최종 역할을 알린다. 아직 배정이 도착하지 않았으면 알리지 않는다.
        ///
        /// Host 는 역할을 먼저 전파하고 단계를 나중에 보내지만, 클라이언트 쪽에서
        /// 어느 것이 먼저 적용될지는 이 계층이 보장할 수 없다. 단계가 먼저 오면
        /// 역할이 Unassigned 인 채로 알림이 나가고, 이 이벤트는 한 번뿐이라
        /// 나중에 역할이 도착해도 복구되지 않는다. 그래서 배정을 확인하고 낸다.
        /// </summary>
        private void RaiseFinalRoleAssigned()
        {
            if (_finalRoleAnnounced) { return; }

            var index = IndexOf(_backend.LocalPlayerId);

            if (index < 0) { return; }
            if (_players[index].FinalRole == FinalRole.Unassigned) { return; }

            _finalRoleAnnounced = true;

            FinalRoleAssigned?.Invoke(_players[index].FinalRole, _players[index].WasRandomlyAssigned);
        }

        // ─── 퇴장 ──────────────────────────────────────────────

        private void Exit(LobbyExitReason reason)
        {
            if (_hasExited) { return; }

            _hasExited = true;

            // 세션 상태를 먼저 되돌린다. 알림을 먼저 내면 구독자가 로비를 떠나자마자
            // 방을 만들려 할 때 세션이 아직 "로비 안"이라 요청이 무시된다.
            _notifySessionExited();

            LobbyExited?.Invoke(reason);
        }

        // ─── 파생값 갱신 ────────────────────────────────────────

        private void PublishAndRefresh()
        {
            _backend.PublishPlayers(_players);
            RefreshDerived();
        }

        /// <summary>
        /// 목록·방 정보·권한을 다시 만들고, 값이 바뀐 것만 알린다.
        /// 알림 순서는 목록 → 방 → 권한이다. 권한이 가장 파생적이라 마지막에 둔다.
        /// </summary>
        private void RefreshDerived()
        {
            var viewer = _backend.LocalPlayerId;

            RebuildPlayerInfos(viewer, out var playersChanged);

            var room = LobbyRules.BuildRoomInfo(_players, _roomCode, _roomName, _hostPlayerId, _phase);
            var roomChanged = RoomEquals(_room, room) == false;
            _room = room;

            var permissions = LobbyRules.BuildPermissions(_players, _phase, _hostPlayerId, viewer);
            var permissionsChanged = PermissionsEqual(_permissions, permissions) == false;
            _permissions = permissions;

            if (playersChanged) { PlayerListChanged?.Invoke(); }
            if (roomChanged) { RoomChanged?.Invoke(room); }
            if (permissionsChanged) { PermissionsChanged?.Invoke(permissions); }
        }

        private void RebuildPlayerInfos(PlayerId viewer, out bool changed)
        {
            changed = _playerInfos.Count != _players.Count;

            if (changed == false)
            {
                for (var i = 0; i < _players.Count; i++)
                {
                    if (PlayerInfoEquals(_playerInfos[i], _players[i], _hostPlayerId, viewer)) { continue; }

                    changed = true;
                    break;
                }
            }

            if (changed == false) { return; }

            _playerInfos.Clear();

            for (var i = 0; i < _players.Count; i++)
            {
                _playerInfos.Add(LobbyRules.ToPlayerInfo(_players[i], _hostPlayerId, viewer));
            }
        }

        private int IndexOf(PlayerId id)
        {
            for (var i = 0; i < _players.Count; i++)
            {
                if (_players[i].Id == id) { return i; }
            }

            return -1;
        }

        // 계약 DTO 는 값 비교를 제공하지 않는다. ValueType.Equals 는 박싱과 리플렉션을 써서
        // 매 프레임 도는 자리에 두기에 비싸므로 필드를 직접 비교한다 (GIT_RULES 3장).

        private static bool RoomEquals(LobbyRoomInfo left, LobbyRoomInfo right)
            => left.RoomCode == right.RoomCode
               && left.RoomName == right.RoomName
               && left.HostPlayerId == right.HostPlayerId
               && left.CurrentPlayerCount == right.CurrentPlayerCount
               && left.MaxPlayerCount == right.MaxPlayerCount
               && left.Phase == right.Phase
               && left.AllPlayersReady == right.AllPlayersReady
               && left.HasDuplicatedHomeownerPreference == right.HasDuplicatedHomeownerPreference;

        private static bool PermissionsEqual(LobbyPermissions left, LobbyPermissions right)
            => left.CanChangePreferredRole == right.CanChangePreferredRole
               && left.CanSetReady == right.CanSetReady
               && left.CanUnsetReady == right.CanUnsetReady
               && left.CanStartGame == right.CanStartGame
               && left.StartBlockedReason == right.StartBlockedReason
               && left.CanMove == right.CanMove
               && left.CanShoot == right.CanShoot
               && left.CanPlaceTrap == right.CanPlaceTrap
               && left.IsInputLocked == right.IsInputLocked;

        private static bool PlayerInfoEquals(
            LobbyPlayerInfo info, LobbyPlayerState state, PlayerId hostPlayerId, PlayerId viewer)
            => info.Id == state.Id
               && info.DisplayName == state.DisplayName
               && info.IsHost == (state.Id == hostPlayerId)
               && info.IsSelf == (state.Id == viewer)
               && info.PreferredRole == state.PreferredRole
               && info.Ready == state.Ready
               && info.FinalRole == state.FinalRole
               && info.WasRandomlyAssigned == state.WasRandomlyAssigned
               && info.StableOrder == state.StableOrder;
    }
}
