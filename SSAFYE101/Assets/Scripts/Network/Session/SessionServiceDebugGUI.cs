#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Fusion;
using UnityEngine;

namespace GetOut.Network
{
    /// <summary>
    /// 세션 서비스 수동 검증용 임시 GUI. UI 가 붙기 전까지만 사용한다.
    /// 릴리스 빌드에는 포함되지 않는다 (GIT_RULES 156·157행).
    ///
    /// 확인 대상
    /// - 방 생성이 방 코드를 만들어 Host 로 시작하는가
    /// - 없는 방 코드로 참가하면 NotFound 로 변환되는가
    /// - 실패 후 1초 쿨다운 동안 참가가 막히고 그 뒤 풀리는가
    /// </summary>
    [RequireComponent(typeof(NetworkServices))]
    public sealed class SessionServiceDebugGUI : MonoBehaviour
    {
        private NetworkServices _services;
        private ISessionService _session;

        private string _roomCodeInput = string.Empty;
        private string _lastEvent = "-";

        private void Awake() => _services = GetComponent<NetworkServices>();

        private void OnEnable() => TrySubscribe();

        private void Update()
        {
            // NetworkServices.Awake 순서에 따라 아직 준비되지 않았을 수 있어 늦게라도 붙는다.
            if (_session == null) { TrySubscribe(); }
        }

        private void TrySubscribe()
        {
            if (_session != null) { return; }
            if (_services == null) { return; }
            if (_services.Session == null) { return; }

            _session = _services.Session;

            _session.CreateRoomStateChanged += OnCreateRoomStateChanged;
            _session.JoinRoomStateChanged += OnJoinRoomStateChanged;
            _session.JoinRoomCompleted += OnJoinRoomCompleted;
            _session.SessionAvailabilityChanged += OnSessionAvailabilityChanged;
            _session.LobbyEntered += OnLobbyEntered;
        }

        private void OnDisable()
        {
            if (_session == null) { return; }

            _session.CreateRoomStateChanged -= OnCreateRoomStateChanged;
            _session.JoinRoomStateChanged -= OnJoinRoomStateChanged;
            _session.JoinRoomCompleted -= OnJoinRoomCompleted;
            _session.SessionAvailabilityChanged -= OnSessionAvailabilityChanged;
            _session.LobbyEntered -= OnLobbyEntered;

            _session = null;
        }

        private void OnCreateRoomStateChanged(AsyncOperationState state)
            => Record($"CreateRoomState = {state} 사유={_session.LastCreateRoomFailure}");

        private void OnJoinRoomStateChanged(AsyncOperationState state) => Record($"JoinRoomState = {state}");

        private void OnJoinRoomCompleted(JoinRoomResult result)
            => Record($"JoinRoomCompleted 성공={result.IsSuccess} 사유={result.Failure} 코드유지={result.PreserveRoomCode} 재시도={result.CanRetry}");

        private void OnSessionAvailabilityChanged()
            => Record($"가용성 변경 생성={_session.CanCreateRoom} 참가={_session.CanRequestJoin}");

        private void OnLobbyEntered() => Record("LobbyEntered");

        /// <summary>
        /// 현재 세션 이름(= 방 코드)을 러너에서 직접 읽는다.
        /// 계약에는 방 코드를 노출하는 멤버가 없고(ILobbyService.Room 이 담당 예정),
        /// Host 가 만든 코드를 Client 에 입력해야 검증이 되므로 디버그 화면에서만 보여준다.
        /// </summary>
        private static string CurrentSessionName()
        {
            var runner = FindAnyObjectByType<NetworkRunner>();

            if (runner == null) { return "-"; }
            if (runner.IsRunning == false) { return "-"; }

            var sessionInfo = runner.SessionInfo;

            return sessionInfo == null ? "-" : sessionInfo.Name;
        }

        /// <summary>
        /// 지금 붙어 있는 Photon 지역을 돌려준다. 못 알아내면 <c>-</c>.
        /// </summary>
        /// <remarks>
        /// <para>
        /// <b>지금은 저장소에서 <c>kr</c> 로 고정돼 있다</b> (Task 127, 2026-09-01).
        /// 아래는 고정 전에 무슨 일이 있었는지, 그리고 누가 비워두면 무슨 일이 나는지다.
        ///
        /// <para>
        /// <b>지역이 고정돼 있지 않으면 프로세스마다 다른 곳에 붙는다.</b>
        /// <c>IsBestRegion</c> 이 <c>UseNameServer &amp;&amp; string.IsNullOrEmpty(FixedRegion)</c>
        /// 이라, 비워두면 각자 핑을 재서 고른다. Host 와 참가자가 갈리면
        /// Host 는 멀쩡한데 참가만 <c>32758 'Game does not exist'</c> 로 실패한다.
        /// 2피어에서 두 번 봤다 (2026-08-28, 08-29).
        /// </para>
        ///
        /// <para>
        /// <b>해외를 열면 다시 봐야 한다.</b> <c>kr</c> 고정은 개발용이다.
        /// Steam 출시 때 국외 이용자를 받으려면 고정을 풀거나 지역을 늘려야 하고,
        /// 그때 위 문단이 다시 현재형이 된다 (MR !92 리뷰 지적).
        /// </para>
        ///
        /// <para>
        /// 그래서 <b>"붙었다" 가 아니라 "어디에 붙었다" 를 봐야 한다.</b>
        /// 붙는 것은 고정 전에도 대부분 됐다. 갈리는 순간에만 실패한다.
        /// 이 값이 전원 같아야 한다 (Task 127).
        /// </para>
        /// </remarks>
        private static string CurrentRegion()
        {
            var runner = FindAnyObjectByType<NetworkRunner>();

            if (runner == null) { return "-"; }
            if (runner.IsRunning == false) { return "-"; }

            var sessionInfo = runner.SessionInfo;

            if (sessionInfo == null) { return "-"; }

            var region = sessionInfo.Region;

            return string.IsNullOrEmpty(region) ? "-" : region;
        }

        private void Record(string message)
        {
            _lastEvent = message;
            Debug.Log($"[Session] {message}");
        }

        private void OnGUI()
        {
            if (_session == null)
            {
                GUILayout.Label("세션 서비스가 아직 준비되지 않았습니다.");
                return;
            }

            GUILayout.BeginArea(new Rect(10f, 10f, 460f, 400f), GUI.skin.box);

            // 계약 v1.1: 생성 실패 사유는 완료 이벤트가 아니라 속성으로 노출된다.
            // 수용량 초과와 일반 오류가 실제로 갈리는지 눈으로 확인하려면 여기 보여야 한다.
            GUILayout.Label($"생성 상태  {_session.CreateRoomState}");
            GUILayout.Label($"생성 실패 사유  {_session.LastCreateRoomFailure}");
            GUILayout.Label($"참가 상태  {_session.JoinRoomState}");
            GUILayout.Label($"생성 가능  {_session.CanCreateRoom}    참가 가능  {_session.CanRequestJoin}");
            GUILayout.Label($"현재 방 코드  {CurrentSessionName()}");
            GUILayout.Label($"접속 지역  {CurrentRegion()}");
            GUILayout.Label($"최근 이벤트  {_lastEvent}");

            GUILayout.Space(8f);

            GUI.enabled = _session.CanCreateRoom;
            if (GUILayout.Button("방 만들기 (Host)")) { _session.RequestCreateRoom(); }

            GUILayout.Space(8f);

            GUI.enabled = true;
            GUILayout.Label("방 코드");
            _roomCodeInput = GUILayout.TextField(_roomCodeInput, RoomCode.MaxRawLength);

            GUI.enabled = _session.CanRequestJoin;
            if (GUILayout.Button("참가 (Client)")) { _session.RequestJoinRoom(_roomCodeInput); }

            GUI.enabled = true;
            GUILayout.EndArea();
        }
    }
}
#endif
