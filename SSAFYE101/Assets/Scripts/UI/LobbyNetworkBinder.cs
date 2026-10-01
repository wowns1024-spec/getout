using System.Runtime.CompilerServices;
using GetOut.Network;
using UnityEngine;

namespace GetOut.UI
{
    /// <summary>
    /// 로비 화면과 네트워크 서비스를 잇는다.
    /// <see cref="LobbyUiIntegrationSlot"/> 이 붙은 오브젝트에 함께 붙인다.
    ///
    /// <para>
    /// 이 클래스는 <b>옮겨 담기만 한다.</b> 판단하거나 계산하지 않는다.
    /// 화면이 낸 요청은 서비스 메서드로, 서비스가 낸 알림은 <c>Present*</c> 로 넘긴다.
    /// 문구를 만드는 것도 화면 쪽 일이라 여기서 하지 않는다.
    /// </para>
    ///
    /// <para>
    /// <b>세션과 로비는 생기는 시점이 다르다.</b>
    /// 세션은 앱이 켜져 있는 내내 있고, 로비는 방에 들어가야 생긴다.
    /// 게다가 <c>LobbyEntered</c> 를 받은 순간에도 로비는 아직 없다 —
    /// 백엔드가 스폰돼 자리를 잡는 데 몇 프레임이 걸린다.
    /// 그래서 <see cref="NetworkServices.LobbyAvailable"/> 을 기다린다.
    /// </para>
    ///
    /// 이 어셈블리(<c>GetOut.UI</c>)는 <c>GetOut.Network</c> 를 참조한다.
    /// 반대 방향은 순환 참조라 만들 수 없다. 그래서 잇는 코드가 이쪽에 있다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LobbyUiIntegrationSlot))]
    public sealed class LobbyNetworkBinder : MonoBehaviour
    {
        private LobbyUiController _controller;
        private NetworkServices _services;
        private ISessionService _session;
        private ILobbyService _lobby;
        private ILobbyLoadoutService _loadout;
        private bool _hasPendingExitNotice;
        private LobbyExitReason _pendingExitReason;

        /// <summary>
        /// <c>Awake</c> 가 아니라 <c>Start</c> 에서 붙는다.
        /// <see cref="NetworkServices"/> 가 자기 <c>Awake</c> 에서 스스로를 등록하므로
        /// 그보다 먼저 읽으면 못 찾는다.
        /// </summary>
        private void Start()
        {
            _controller = GetComponent<LobbyUiIntegrationSlot>().Controller;

            if (_controller == null)
            {
                Debug.LogError(
                    $"{nameof(LobbyUiIntegrationSlot)} 에 Controller 가 비어 있습니다. " +
                    "인스펙터에서 지정해주세요.",
                    this);

                return;
            }

            _services = NetworkServices.Instance;

            if (_services == null)
            {
                // 로비 씬만 단독으로 열면 서비스가 없다.
                // 그 경우 화면의 로컬 미리보기를 그대로 두어 UI 작업이 막히지 않게 한다.
                Debug.LogWarning(
                    "NetworkServices 를 찾지 못했습니다. Bootstrap 씬부터 실행해야 합니다. " +
                    "지금은 로컬 미리보기 상태로 둡니다.",
                    this);

                return;
            }

            // 여기서부터 화면의 값은 네트워크가 채운다. 미리보기를 끈다.
            _controller.SetLocalPreviewEnabled(false);

            // 종료 사유를 먼저 보관하게 구독 순서를 고정한다. 이 UI가 사라져도 경기 중 통보를 받는다.
            LobbyExitNoticeRelay.Ensure(_services);

            BindController();
            BindSession();

            _services.LobbyAvailable += HandleLobbyAvailable;

            // 이 오브젝트가 늦게 켜졌다면 알림이 이미 지나갔을 수 있다.
            // 구독 직후에 한 번 더 확인해야 그 경우를 놓치지 않는다.
            HandleLobbyAvailable();

            PresentPendingExitNotice();
        }

        private void OnDestroy()
        {
            PreservePendingExitNotice();

            if (_controller != null) { UnbindController(); }

            if (_session != null) { UnbindSession(); }

            if (_loadout != null) { UnbindLoadout(); }

            if (_services != null) { _services.LobbyAvailable -= HandleLobbyAvailable; }

            DetachLobby();
        }

        // ────────────────────────────────────────────────────────────
        //  화면 -> 네트워크
        // ────────────────────────────────────────────────────────────

        private void BindController()
        {
            _controller.CreateRoomRequested += HandleCreateRoomRequested;
            _controller.JoinRoomRequested += HandleJoinRoomRequested;
            _controller.PreferredRoleRequested += HandlePreferredRoleRequested;
            _controller.ReadyStateRequested += HandleReadyStateRequested;
            _controller.StartGameRequested += HandleStartGameRequested;
            _controller.LeaveLobbyRequested += HandleLeaveLobbyRequested;
        }

        private void UnbindController()
        {
            _controller.CreateRoomRequested -= HandleCreateRoomRequested;
            _controller.JoinRoomRequested -= HandleJoinRoomRequested;
            _controller.PreferredRoleRequested -= HandlePreferredRoleRequested;
            _controller.ReadyStateRequested -= HandleReadyStateRequested;
            _controller.StartGameRequested -= HandleStartGameRequested;
            _controller.LeaveLobbyRequested -= HandleLeaveLobbyRequested;
        }

        private void HandleCreateRoomRequested() => _session?.RequestCreateRoom();

        private void HandleJoinRoomRequested(string roomCode) => _session?.RequestJoinRoom(roomCode);

        // 아래 넷은 로비가 있어야 의미가 있다.
        // 방에 들어가기 전에 눌릴 일은 없지만, 화면이 먼저 열려 있을 수 있어 막아둔다.
        private void HandlePreferredRoleRequested(RolePreference preference)
            => _lobby?.RequestChangePreferredRole(preference);

        private void HandleReadyStateRequested(bool ready) => _lobby?.RequestSetReady(ready);

        private void HandleStartGameRequested() => _lobby?.RequestStartGame();

        private void HandleLeaveLobbyRequested() => _lobby?.RequestLeaveLobby();

        // ────────────────────────────────────────────────────────────
        //  세션 -> 화면
        // ────────────────────────────────────────────────────────────

        private void BindSession()
        {
            _session = _services.Session;

            if (_session == null)
            {
                Debug.LogError("세션 서비스가 없습니다. NetworkServices 초기화가 실패했을 수 있습니다.", this);
                return;
            }

            _session.SessionAvailabilityChanged += HandleSessionAvailabilityChanged;
            _session.CreateRoomStateChanged += HandleCreateRoomStateChanged;
            _session.JoinRoomStateChanged += HandleJoinRoomStateChanged;
            _session.JoinRoomCompleted += HandleJoinRoomCompleted;
            _session.LobbyEntered += HandleLobbyEntered;

            // 구독만 하면 첫 화면이 비어 있다. 지금 값으로 한 번 채운다.
            HandleSessionAvailabilityChanged();
            HandleCreateRoomStateChanged(_session.CreateRoomState);
            HandleJoinRoomStateChanged(_session.JoinRoomState);

            // 복귀로 새로 생긴 UI는 LobbyEntered를 다시 받지 못한다. 데이터 도착은 별도로 기다린다.
            if (_session.IsInLobby) { HandleLobbyEntered(); }
        }

        private void UnbindSession()
        {
            _session.SessionAvailabilityChanged -= HandleSessionAvailabilityChanged;
            _session.CreateRoomStateChanged -= HandleCreateRoomStateChanged;
            _session.JoinRoomStateChanged -= HandleJoinRoomStateChanged;
            _session.JoinRoomCompleted -= HandleJoinRoomCompleted;
            _session.LobbyEntered -= HandleLobbyEntered;
        }

        private void BindLoadout()
        {
            if (ReferenceEquals(_loadout, _services.LobbyLoadout)) return;
            if (_loadout != null) UnbindLoadout();
            _loadout = _services.LobbyLoadout;
            if (_loadout == null)
            {
                Debug.LogWarning("로비 장비 서비스를 찾지 못해 장비 HUD를 비워둡니다.", this);
                _controller.PresentLoadout(null, null);
                return;
            }

            _loadout.LoadoutChanged += HandleLoadoutChanged;
            HandleLoadoutChanged();
        }

        private void UnbindLoadout()
        {
            _loadout.LoadoutChanged -= HandleLoadoutChanged;
            _loadout = null;
        }

        private void HandleLoadoutChanged()
        {
            if (_loadout == null) return;
            // 「대기방에서는 함정을 설치하지 않는다」(Interaction 계약 2026-09-19, S15P21E101-463).
            // 축구장 바닥에는 TrapSurface 분류가 없어 함정을 쥐여 줘도 어디를 조준하든 설치가 거부된다 —
            // 눌러도 되지 않는 안내를 띄우지 않으려고 <b>화면에서</b> 거른다. 공급(LobbyLoadoutCatalog)과
            // 계약은 그대로 두었다: 대기방에 함정을 여는 날 이 한 줄만 되돌리면 된다.
            _controller.PresentLoadout(_loadout.Weapons, System.Array.Empty<TrapSlotState>());
        }

        private void HandleSessionAvailabilityChanged()
            => _controller.PresentSessionAvailability(_session.CanCreateRoom, _session.CanRequestJoin);

        private void HandleCreateRoomStateChanged(AsyncOperationState state)
            => _controller.PresentCreateRoomState(state, _session.LastCreateRoomFailure);

        private void HandleJoinRoomStateChanged(AsyncOperationState state)
            => _controller.PresentJoinRoomState(state);

        private void HandleJoinRoomCompleted(JoinRoomResult result)
            => _controller.PresentJoinRoomCompleted(result);

        /// <summary>
        /// 방에 들어갔다. <b>화면 전환용이다. 이 시점에 로비는 아직 없다.</b>
        /// 로비 값은 <see cref="HandleLobbyAvailable"/> 에서 채운다.
        /// </summary>
        private void HandleLobbyEntered()
        {
            _hasPendingExitNotice = false;
            LobbyExitNoticeStore.Clear(_services);
            _controller.PresentLobbyEntered();
        }

        // ────────────────────────────────────────────────────────────
        //  로비 -> 화면
        // ────────────────────────────────────────────────────────────

        private void HandleLobbyAvailable()
        {
            if (_services == null) { return; }

            // 로드아웃은 방 입장 완료 직전에 생성된다. 메인 메뉴의 null을 계속 보존하지 않는다.
            BindLoadout();
            if (_lobby != null) { return; }

            _lobby = _services.Lobby;

            if (_lobby == null) { return; }

            _lobby.RoomChanged += HandleRoomChanged;
            _lobby.PlayerListChanged += HandlePlayerListChanged;
            _lobby.PermissionsChanged += HandlePermissionsChanged;
            _lobby.CountdownTicked += HandleCountdownTicked;
            _lobby.CountdownAborted += HandleCountdownAborted;
            _lobby.FinalRoleAssigned += HandleFinalRoleAssigned;
            _lobby.GameSceneTransitionRequested += HandleGameSceneTransitionRequested;
            _lobby.RequestRejected += HandleRequestRejected;
            _lobby.LobbyExited += HandleLobbyExited;

            // 첫 화면을 지금 값으로 채운다.
            HandleRoomChanged(_lobby.Room);
            HandlePlayerListChanged();
            HandlePermissionsChanged(_lobby.Permissions);

            // 늦게 붙었다면 이미 세고 있는 중일 수 있다.
            if (_lobby.IsCountdownActive) { HandleCountdownTicked(_lobby.CountdownRemainingSeconds); }
        }

        /// <summary>
        /// 로비가 끝났다. 구독을 풀고 참조를 버린다.
        ///
        /// <b>참조를 안 버리면 다음 방에서 지난 로비를 계속 붙잡는다.</b>
        /// 화면을 비우는 것은 <c>PresentLobbyExited</c> 를 받은 쪽이 한다.
        /// </summary>
        private void DetachLobby()
        {
            if (_loadout != null) UnbindLoadout();
            if (_controller != null) _controller.PresentLoadout(null, null);
            if (_lobby == null) { return; }

            _lobby.RoomChanged -= HandleRoomChanged;
            _lobby.PlayerListChanged -= HandlePlayerListChanged;
            _lobby.PermissionsChanged -= HandlePermissionsChanged;
            _lobby.CountdownTicked -= HandleCountdownTicked;
            _lobby.CountdownAborted -= HandleCountdownAborted;
            _lobby.FinalRoleAssigned -= HandleFinalRoleAssigned;
            _lobby.GameSceneTransitionRequested -= HandleGameSceneTransitionRequested;
            _lobby.RequestRejected -= HandleRequestRejected;
            _lobby.LobbyExited -= HandleLobbyExited;

            _lobby = null;
        }

        private void HandleRoomChanged(LobbyRoomInfo room) => _controller.PresentRoom(room);

        /// <summary>
        /// 목록이 바뀌었다. <b>전체를 다시 읽어 넘긴다.</b>
        /// 무엇이 바뀌었는지는 알려주지 않는 것이 계약이다 — 부분 갱신은 어긋나기 쉽다.
        /// 순서는 서비스가 <c>StableOrder</c> 로 이미 맞춰 준다.
        /// </summary>
        private void HandlePlayerListChanged() => _controller.PresentPlayers(_lobby.Players);

        private void HandlePermissionsChanged(LobbyPermissions permissions)
            => _controller.PresentPermissions(permissions);

        private void HandleCountdownTicked(int remainingSeconds)
            => _controller.PresentCountdownTick(remainingSeconds);

        private void HandleCountdownAborted(CountdownAbortReason reason)
            => _controller.PresentCountdownAborted(reason);

        private void HandleFinalRoleAssigned(FinalRole role, bool wasRandomlyAssigned)
            => _controller.PresentFinalRole(role, wasRandomlyAssigned);

        private void HandleGameSceneTransitionRequested()
            => _controller.PresentGameSceneTransitionRequested();

        private void HandleRequestRejected(LobbyRequestRejection rejection)
            => _controller.PresentRequestRejected(rejection);

        /// <summary>
        /// 로비가 끝났다. 화면에 먼저 알리고 그다음에 구독을 푼다.
        /// 순서가 반대면 알림을 보내야 할 상대를 이미 놓아버린 뒤가 된다.
        /// </summary>
        private void HandleLobbyExited(LobbyExitReason reason)
        {
            // Multiple Peer의 러너가 Lobby 씬을 소유하므로, 세션 종료 시 이 UI도 함께 사라진다.
            // 실제로 파괴될 때만 영구 서비스별 저장소에 옮겨 새 UI가 한 번 소비하게 한다.
            _pendingExitReason = reason;
            _hasPendingExitNotice = true;
            _controller.PresentLobbyExited(reason);
            // 화면이 살아 있으면 중복 보류를 소비한다. 이후 실제 파괴 때는 기존 경로로 다시 넘긴다.
            LobbyExitNoticeStore.Clear(_services);

            DetachLobby();
        }

        private void PreservePendingExitNotice()
        {
            if (_hasPendingExitNotice == false || _services == null) { return; }

            LobbyExitNoticeStore.Publish(_services, _pendingExitReason);
            _hasPendingExitNotice = false;
        }

        private void PresentPendingExitNotice()
        {
            if (_services.Lobby != null)
            {
                // 이미 새 방이 붙었다면 지난 퇴장 안내가 현재 파티 화면을 덮으면 안 된다.
                LobbyExitNoticeStore.Clear(_services);
                return;
            }

            if (LobbyExitNoticeStore.TryConsume(_services, out var reason) == false) { return; }

            _controller.PresentLobbyExited(reason);
        }
    }

    /// <summary>
    /// 사라지는 Lobby UI와 새로 열린 Lobby UI 사이에서 퇴장 사유 하나만 넘긴다.
    /// NetworkServices 인스턴스를 키로 사용해 Fusion Multiple Peer의 피어별 상태를 섞지 않는다.
    /// </summary>
    internal static class LobbyExitNoticeStore
    {
        private sealed class Notice
        {
            public bool HasValue;
            public LobbyExitReason Reason;
        }

        private static readonly ConditionalWeakTable<NetworkServices, Notice> Notices = new();

        public static void Publish(NetworkServices services, LobbyExitReason reason)
        {
            if (services == null) { return; }

            var notice = Notices.GetOrCreateValue(services);
            notice.Reason = reason;
            notice.HasValue = true;
        }

        public static bool TryConsume(NetworkServices services, out LobbyExitReason reason)
        {
            reason = default;
            if (services == null || Notices.TryGetValue(services, out var notice) == false ||
                notice.HasValue == false) { return false; }

            reason = notice.Reason;
            notice.HasValue = false;
            return true;
        }

        public static void Clear(NetworkServices services)
        {
            if (services == null || Notices.TryGetValue(services, out var notice) == false) { return; }

            notice.HasValue = false;
        }
    }
}
