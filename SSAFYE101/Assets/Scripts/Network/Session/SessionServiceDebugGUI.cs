#if UNITY_EDITOR || DEVELOPMENT_BUILD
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

        private void OnCreateRoomStateChanged(AsyncOperationState state) => Record($"CreateRoomState = {state}");

        private void OnJoinRoomStateChanged(AsyncOperationState state) => Record($"JoinRoomState = {state}");

        private void OnJoinRoomCompleted(JoinRoomResult result)
            => Record($"JoinRoomCompleted 성공={result.IsSuccess} 사유={result.Failure} 코드유지={result.PreserveRoomCode} 재시도={result.CanRetry}");

        private void OnSessionAvailabilityChanged()
            => Record($"가용성 변경 생성={_session.CanCreateRoom} 참가={_session.CanRequestJoin}");

        private void OnLobbyEntered() => Record("LobbyEntered");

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

            GUILayout.BeginArea(new Rect(10f, 10f, 460f, 260f), GUI.skin.box);

            GUILayout.Label($"생성 상태  {_session.CreateRoomState}");
            GUILayout.Label($"참가 상태  {_session.JoinRoomState}");
            GUILayout.Label($"생성 가능  {_session.CanCreateRoom}    참가 가능  {_session.CanRequestJoin}");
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
