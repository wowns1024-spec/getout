using System;
using System.Threading.Tasks;

namespace GetOut.Network
{
    /// <summary>
    /// 방 생성·참가 흐름을 담는 순수 C# 코어. <see cref="ISessionService"/> 를 구현한다.
    /// Unity 와 Fusion 에 의존하지 않으므로 EditMode 로 전체 흐름을 검증할 수 있다.
    /// 실제 네트워크 호출은 <see cref="ISessionBackend"/> 에, 시각은 주입받은 함수에 위임한다.
    /// </summary>
    public sealed class SessionCoordinator : ISessionService
    {
        /// <summary>참가 실패 후 다시 시도할 수 있을 때까지의 대기 시간(초).</summary>
        public const double JoinFailureCooldownSeconds = 1d;

        /// <summary>방 코드 충돌 시 재생성 시도 상한. 무한 루프를 막는다.</summary>
        public const int MaxRoomCodeAttempts = 5;

        private readonly ISessionBackend _backend;
        private readonly Func<string> _generateRoomCode;
        private readonly Func<double> _now;

        private AsyncOperationState _createRoomState = AsyncOperationState.Idle;
        private AsyncOperationState _joinRoomState = AsyncOperationState.Idle;
        private CreateRoomFailure _lastCreateRoomFailure = CreateRoomFailure.None;
        private bool _isInLobby;
        private double _joinCooldownUntil;

        // 이벤트를 "값이 바뀔 때만" 쏘기 위해 직전 값을 들고 있는다.
        private bool _lastCanCreateRoom;
        private bool _lastCanRequestJoin;

        public SessionCoordinator(ISessionBackend backend, Func<string> generateRoomCode, Func<double> now)
        {
            _backend = backend ?? throw new ArgumentNullException(nameof(backend));
            _generateRoomCode = generateRoomCode ?? throw new ArgumentNullException(nameof(generateRoomCode));
            _now = now ?? throw new ArgumentNullException(nameof(now));

            _lastCanCreateRoom = CanCreateRoom;
            _lastCanRequestJoin = CanRequestJoin;
        }

        public bool CanCreateRoom => IsIdle;

        public bool CanRequestJoin => IsIdle && _now() >= _joinCooldownUntil;

        public AsyncOperationState CreateRoomState => _createRoomState;

        public AsyncOperationState JoinRoomState => _joinRoomState;

        public CreateRoomFailure LastCreateRoomFailure => _lastCreateRoomFailure;

        public event Action SessionAvailabilityChanged;
        public event Action<AsyncOperationState> CreateRoomStateChanged;
        public event Action<AsyncOperationState> JoinRoomStateChanged;
        public event Action<JoinRoomResult> JoinRoomCompleted;
        /// <summary>
        /// 지금 로비 안인가. <c>LobbyEntered</c> 의 현재값 짝이다 —
        /// 늦게 켜진 화면이 그 이벤트를 놓쳤을 때 물어볼 곳이다.
        /// </summary>
        public bool IsInLobby => _isInLobby;

        public event Action LobbyEntered;

        /// <summary>진행 중인 작업이 없고 아직 로비에 들어가지 않은 상태.</summary>
        private bool IsIdle
            => _isInLobby == false
               && _createRoomState != AsyncOperationState.Loading
               && _joinRoomState != AsyncOperationState.Loading;

        /// <summary>
        /// 매 프레임 호출한다. 쿨다운이 끝나는 순간을 감지해 가용성 변경 이벤트를 쏘기 위한 것이다.
        /// 쿨다운은 시각 경과로 풀리므로 누군가 확인해주지 않으면 UI 가 버튼을 다시 켤 시점을 모른다.
        /// </summary>
        public void Tick() => RaiseAvailabilityIfChanged();

        /// <summary>
        /// 로비에서 나왔음을 알린다. 퇴장 판단은 <c>ILobbyService</c> 가 하므로 여기서는 통보만 받는다.
        /// 이 통로가 없으면 한 번 로비에 들어간 뒤로는 방 생성·참가가 영구히 막힌다.
        /// </summary>
        public void NotifyLobbyExited()
        {
            if (_isInLobby == false) { return; }

            _isInLobby = false;

            // 다음 화면에서 바로 다시 시도할 수 있도록 진행 상태도 초기값으로 되돌린다.
            _lastCreateRoomFailure = CreateRoomFailure.None;
            SetCreateRoomState(AsyncOperationState.Idle);
            SetJoinRoomState(AsyncOperationState.Idle);
            RaiseAvailabilityIfChanged();
        }

        public void RequestCreateRoom()
        {
            if (CanCreateRoom == false) { return; }

            _ = CreateRoomAsync();
        }

        public void RequestJoinRoom(string roomCode)
        {
            if (CanRequestJoin == false) { return; }

            // 형식 검증은 UI 도 하지만 Network 가 최종 안전망이다. UI 를 신뢰하지 않는다.
            if (RoomCode.TryNormalize(roomCode, out var normalized) == false)
            {
                // 쿨다운을 상태 변경보다 먼저 건다. 순서가 뒤바뀌면 가용성을 다시 계산하는 시점에
                // 쿨다운이 아직 없어서 "참가 가능"으로 잘못 캐시되고, 그 뒤로 이벤트가 끊긴다.
                StartJoinCooldown();
                SetJoinRoomState(AsyncOperationState.Error);
                CompleteJoin(new JoinRoomResult(JoinRoomFailure.InvalidCode, preserveRoomCode: true, canRetry: true));
                return;
            }

            _ = JoinRoomAsync(normalized);
        }

        /// <summary>
        /// 방 생성 흐름.
        ///
        /// <b><c>try</c> 는 백엔드 호출만 감싼다.</b> 참가 경로(<see cref="JoinRoomAsync"/>)와 같은 모양이다.
        ///
        /// 예전에는 성공 처리와 알림까지 <c>try</c> 안에 있었다. 그러면 <c>LobbyEntered</c> 구독자가
        /// 던진 예외를 여기서 삼켜 <c>CreateRoomFailure.NetworkError</c> 로 보고했다.
        /// 네트워크는 멀쩡한데 네트워크 오류라고 말하는 셈이고, 예외 내용은 아무 데도 남지 않았다.
        /// 게다가 <c>MarkInLobby</c> 는 이미 실행된 뒤라 "상태는 Error 인데 로비 안" 이 되었다.
        /// 2026-08-27 에 실제로 그 상태를 관측했다.
        ///
        /// 지금은 구독자 예외가 이 메서드 밖으로 나간다. 호출부가 <c>_ =</c> 로 버리므로
        /// 조용히 사라지지만, 적어도 거짓 사유를 만들지는 않는다. 이 부분은 참가 경로도 같다.
        /// </summary>
        private async Task CreateRoomAsync()
        {
            // 새 요청이므로 이전 실패 사유를 먼저 지운다. 상태보다 먼저 지워야
            // Loading 을 받은 구독자가 지난 실패를 읽지 않는다 (계약 v1.1).
            _lastCreateRoomFailure = CreateRoomFailure.None;
            SetCreateRoomState(AsyncOperationState.Loading);

            var outcome = SessionStartOutcome.NetworkError;

            for (var attempt = 0; attempt < MaxRoomCodeAttempts; attempt++)
            {
                try
                {
                    outcome = await _backend.StartHostAsync(_generateRoomCode());
                }
                catch (Exception)
                {
                    // 백엔드가 던진 것만 여기서 삼킨다. 결과는 상태와 사유로만 알린다.
                    outcome = SessionStartOutcome.NetworkError;
                }

                // 같은 코드의 방이 이미 있으면 다시 뽑는다. 그 밖의 결과는 재시도해도 소용없다.
                if (outcome != SessionStartOutcome.RoomCodeTaken)
                {
                    break;
                }
            }

            if (outcome == SessionStartOutcome.Success)
            {
                // 참가 성공 경로와 같은 이유로 로비 진입을 먼저 확정하고, 알림은 마지막에 낸다.
                MarkInLobby();
                SetCreateRoomState(AsyncOperationState.Success);
                RaiseLobbyEntered();
                return;
            }

            FailCreateRoom(ToCreateRoomFailure(outcome));
        }

        /// <summary>
        /// 생성 실패를 확정한다. 사유를 상태보다 먼저 저장하는 것이 핵심이다.
        /// 순서가 뒤바뀌면 구독자가 CreateRoomStateChanged(Error) 를 처리하는 시점에
        /// 아직 None 을 읽는다 (계약 v1.1).
        /// </summary>
        private void FailCreateRoom(CreateRoomFailure failure)
        {
            _lastCreateRoomFailure = failure;
            SetCreateRoomState(AsyncOperationState.Error);
        }

        /// <summary>
        /// 생성 경로에서는 RoomNotFound·RoomFull·MatchInProgress 가 발생하지 않는다.
        /// RoomCodeTaken 은 재시도 상한까지 갔다는 뜻인데 계약에 표현할 자리가 없어
        /// NetworkError 로 둔다. 코드 공간이 넓어 실제로 도달할 일이 없다.
        ///
        /// <para>
        /// ★★ <b>IdentityAlreadyInRoom 은 생성 경로에 ★ 도달하지 않는다. 쟀다</b>
        /// (2026-10-02). 방 코드 생성기를 고정값으로 바꿔 충돌을 강제하고 같은
        /// 식별자로 생성을 시도했더니, 자리가 <b>활성일 때도 비활성일 때도</b>
        /// Photon 이 <c>ShutdownReason.GameIdAlreadyExists</c>(ErrorCode 32766)를
        /// 돌려줬다. 그것은 <c>SessionStartOutcome.RoomCodeTaken</c> 으로 먼저 갈려
        /// 위의 재시도 고리로 가고, <c>IdentityAlreadyInRoom</c> 판별이 들어 있는
        /// 갈래까지 가지 않는다.
        /// </para>
        ///
        /// <para>
        /// ★ <b>왜 그 두 경우로 충분한가</b> — 생성 경로에서 「내 자리가 그 방에
        /// 남아 있다」가 참이려면 <b>그 방이 존재해야 한다.</b> 두 조건은 항상 같이
        /// 참이고, 방 존재 쪽이 이기는 것을 <b>충돌이 가장 센 경우</b>에서 봤다.
        /// </para>
        ///
        /// <para>
        /// ★ <b>안 본 것</b> — 두 기계와 다른 리전에서는 재지 않았다. 그리고 관측한
        /// 것은 <b>결과의 순서</b>이지 서버 안의 검사 순서가 아니다. 생성 실패에
        /// 32746·32749 가 보이면 여기를 다시 본다. 그때도 아래 삼항은 그것을
        /// NetworkError 로 보낸다 — <c>CreateRoomFailure</c> 에 값을 더하지 않기로
        /// 했기 때문이다 (2026-10-02 UI 합의).
        /// </para>
        /// </summary>
        private static CreateRoomFailure ToCreateRoomFailure(SessionStartOutcome outcome)
            => outcome == SessionStartOutcome.ServiceCapacityReached
                ? CreateRoomFailure.ServiceCapacityReached
                : CreateRoomFailure.NetworkError;

        private async Task JoinRoomAsync(string normalizedRoomCode)
        {
            SetJoinRoomState(AsyncOperationState.Loading);

            SessionStartOutcome outcome;
            try
            {
                outcome = await _backend.StartClientAsync(normalizedRoomCode);
            }
            catch (Exception)
            {
                outcome = SessionStartOutcome.NetworkError;
            }

            if (outcome == SessionStartOutcome.Success)
            {
                // 로비 진입을 상태 변경보다 먼저 확정한다. 순서가 뒤바뀌면 상태를 Success 로 바꾸는
                // 순간 아직 로비 밖으로 계산되어 "참가 가능"이 잠깐 노출되고, 그 사이 들어온
                // 요청이 이미 성공한 세션 위에서 두 번째 참가를 시도한다.
                MarkInLobby();
                SetJoinRoomState(AsyncOperationState.Success);
                CompleteJoin(JoinRoomResult.Success());

                // 알림은 마지막이다. 구독자가 JoinRoomCompleted 보다 먼저 LobbyEntered 를 받으면
                // 결과도 모르는 채 로비 화면으로 넘어가게 된다.
                RaiseLobbyEntered();
                return;
            }

            // 쿨다운을 상태 변경보다 먼저 건다. 이유는 RequestJoinRoom 의 형식 오류 처리와 같다.
            StartJoinCooldown();
            SetJoinRoomState(AsyncOperationState.Error);
            CompleteJoin(ToJoinRoomResult(outcome));
        }

        /// <summary>
        /// 실패 결과가 확정된 뒤부터 쿨다운을 건다. 요청 중에는 이미 참가가 막혀 있으므로
        /// 시작 시점에는 가용성 값이 바뀌지 않고, 따라서 이벤트도 발생하지 않는다.
        /// </summary>
        private void StartJoinCooldown() => _joinCooldownUntil = _now() + JoinFailureCooldownSeconds;

        private static JoinRoomResult ToJoinRoomResult(SessionStartOutcome outcome)
        {
            switch (outcome)
            {
                // 코드는 맞는데 방이 없다. 오타일 수 있으니 입력을 남겨 고쳐 쓸 수 있게 한다.
                case SessionStartOutcome.RoomNotFound:
                    return new JoinRoomResult(JoinRoomFailure.NotFound, preserveRoomCode: true, canRetry: true);

                // 정원이 찼다. 같은 방을 다시 노려볼 수 있으므로 코드를 남긴다.
                case SessionStartOutcome.RoomFull:
                    return new JoinRoomResult(JoinRoomFailure.RoomFull, preserveRoomCode: true, canRetry: true);

                // 경기가 시작된 방이다. 기다려도 못 들어간다.
                case SessionStartOutcome.MatchInProgress:
                    return new JoinRoomResult(JoinRoomFailure.MatchInProgress, preserveRoomCode: false, canRetry: false);

                // 서비스 전체 수용량 초과. 방 코드가 원인이 아니므로 유지하고, 잠시 뒤 같은 코드로 재시도할 수 있다.
                case SessionStartOutcome.ServiceCapacityReached:
                    return new JoinRoomResult(JoinRoomFailure.ServiceCapacityReached, preserveRoomCode: true, canRetry: true);

                // 같은 계정의 접속 정보가 이 방에 남아 있다. 방 코드는 맞으므로 유지하고,
                // 잠시 뒤 같은 코드로 들어갈 수 있으므로 재시도도 의미가 있다.
                //
                // ★ RoomFull 과 플래그가 같지만 뜻이 다르다 — 그쪽은 남이 꽉 채운 것이고
                //   이쪽은 내 자리가 남아 있는 것이다. 화면 문구가 갈려야 해서 값을 나눴다.
                case SessionStartOutcome.IdentityAlreadyInRoom:
                    return new JoinRoomResult(JoinRoomFailure.IdentityAlreadyInRoom, preserveRoomCode: true, canRetry: true);

                // 생성 경로 전용 값이 참가 경로로 오면 계약상 표현할 자리가 없다. 연결 오류로 처리한다.
                case SessionStartOutcome.RoomCodeTaken:
                case SessionStartOutcome.NetworkError:
                default:
                    return new JoinRoomResult(JoinRoomFailure.NetworkError, preserveRoomCode: true, canRetry: true);
            }
        }

        private void SetCreateRoomState(AsyncOperationState state)
        {
            if (_createRoomState == state) { return; }

            _createRoomState = state;
            CreateRoomStateChanged?.Invoke(state);
            RaiseAvailabilityIfChanged();
        }

        private void SetJoinRoomState(AsyncOperationState state)
        {
            if (_joinRoomState == state) { return; }

            _joinRoomState = state;
            JoinRoomStateChanged?.Invoke(state);
            RaiseAvailabilityIfChanged();
        }

        private void CompleteJoin(JoinRoomResult result) => JoinRoomCompleted?.Invoke(result);

        /// <summary>
        /// 로비 진입을 상태에만 반영한다. 알림은 <see cref="RaiseLobbyEntered"/> 가 따로 맡는다.
        /// 둘을 나눈 이유는 순서 때문이다. 진입 사실은 다른 상태를 바꾸기 전에 확정해야
        /// 가용성이 잘못 계산되지 않고, 알림은 모든 상태가 확정된 뒤에 나가야
        /// 구독자가 어중간한 상태를 보지 않는다.
        /// </summary>
        private void MarkInLobby()
        {
            _isInLobby = true;
            RaiseAvailabilityIfChanged();
        }

        private void RaiseLobbyEntered() => LobbyEntered?.Invoke();

        private void RaiseAvailabilityIfChanged()
        {
            var canCreateRoom = CanCreateRoom;
            var canRequestJoin = CanRequestJoin;

            if (canCreateRoom == _lastCanCreateRoom && canRequestJoin == _lastCanRequestJoin) { return; }

            _lastCanCreateRoom = canCreateRoom;
            _lastCanRequestJoin = canRequestJoin;
            SessionAvailabilityChanged?.Invoke();
        }
    }
}
