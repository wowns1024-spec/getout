using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 방 생성·참가 흐름 테스트.
    /// 가짜 백엔드와 조작 가능한 시계를 끼워 Fusion 없이 전체 경로를 검증한다.
    /// </summary>
    public class SessionCoordinatorTests
    {
        private const string ValidCode = "K7XM29";

        /// <summary>지정한 결과를 순서대로 돌려주는 가짜 백엔드.</summary>
        private sealed class FakeBackend : ISessionBackend
        {
            private readonly Queue<SessionStartOutcome> _hostOutcomes = new Queue<SessionStartOutcome>();
            private readonly Queue<SessionStartOutcome> _clientOutcomes = new Queue<SessionStartOutcome>();

            public readonly List<string> HostCalls = new List<string>();
            public readonly List<string> ClientCalls = new List<string>();

            public TaskCompletionSource<SessionStartOutcome> PendingHost;
            public Exception ClientException;

            public void EnqueueHost(params SessionStartOutcome[] outcomes)
            {
                foreach (var outcome in outcomes) { _hostOutcomes.Enqueue(outcome); }
            }

            public void EnqueueClient(params SessionStartOutcome[] outcomes)
            {
                foreach (var outcome in outcomes) { _clientOutcomes.Enqueue(outcome); }
            }

            public Task<SessionStartOutcome> StartHostAsync(string sessionName)
            {
                HostCalls.Add(sessionName);

                if (PendingHost != null) { return PendingHost.Task; }

                return Task.FromResult(_hostOutcomes.Count > 0 ? _hostOutcomes.Dequeue() : SessionStartOutcome.Success);
            }

            public Task<SessionStartOutcome> StartClientAsync(string sessionName)
            {
                ClientCalls.Add(sessionName);

                if (ClientException != null) { throw ClientException; }

                return Task.FromResult(_clientOutcomes.Count > 0 ? _clientOutcomes.Dequeue() : SessionStartOutcome.Success);
            }
        }

        /// <summary>테스트가 직접 밀어 올리는 시계.</summary>
        private sealed class FakeClock
        {
            public double Now;
            public double Read() => Now;
        }

        private FakeBackend _backend;
        private FakeClock _clock;
        private Queue<string> _codes;
        private SessionCoordinator _sut;

        [SetUp]
        public void SetUp()
        {
            _backend = new FakeBackend();
            _clock = new FakeClock();
            _codes = new Queue<string>();
            _sut = new SessionCoordinator(_backend, NextCode, _clock.Read);
        }

        private string NextCode() => _codes.Count > 0 ? _codes.Dequeue() : ValidCode;

        // --- 생성자 ---

        [Test]
        public void 생성자_인자가_null이면_예외를_던진다()
        {
            Assert.Throws<ArgumentNullException>(() => new SessionCoordinator(null, NextCode, _clock.Read));
            Assert.Throws<ArgumentNullException>(() => new SessionCoordinator(_backend, null, _clock.Read));
            Assert.Throws<ArgumentNullException>(() => new SessionCoordinator(_backend, NextCode, null));
        }

        [Test]
        public void 초기_상태는_대기이며_생성과_참가가_모두_가능하다()
        {
            Assert.AreEqual(AsyncOperationState.Idle, _sut.CreateRoomState);
            Assert.AreEqual(AsyncOperationState.Idle, _sut.JoinRoomState);
            Assert.IsTrue(_sut.CanCreateRoom);
            Assert.IsTrue(_sut.CanRequestJoin);
        }

        // --- 방 생성 ---

        [Test]
        public void 방_생성에_성공하면_로비에_진입한다()
        {
            var lobbyEntered = 0;
            _sut.LobbyEntered += () => lobbyEntered++;

            _sut.RequestCreateRoom();

            Assert.AreEqual(AsyncOperationState.Success, _sut.CreateRoomState);
            Assert.AreEqual(1, lobbyEntered);
            Assert.AreEqual(1, _backend.HostCalls.Count);
        }

        [Test]
        public void 로비에_진입하면_더_이상_생성도_참가도_할_수_없다()
        {
            _sut.RequestCreateRoom();

            Assert.IsFalse(_sut.CanCreateRoom);
            Assert.IsFalse(_sut.CanRequestJoin);
        }

        [Test]
        public void 생성_진행_중에는_중복_요청을_받지_않는다()
        {
            _backend.PendingHost = new TaskCompletionSource<SessionStartOutcome>();

            _sut.RequestCreateRoom();

            Assert.AreEqual(AsyncOperationState.Loading, _sut.CreateRoomState);
            Assert.IsFalse(_sut.CanCreateRoom);
            Assert.IsFalse(_sut.CanRequestJoin, "생성 중에는 참가도 막아야 한다");

            _sut.RequestCreateRoom();
            _sut.RequestJoinRoom(ValidCode);

            Assert.AreEqual(1, _backend.HostCalls.Count);
            Assert.AreEqual(0, _backend.ClientCalls.Count);
        }

        [Test]
        public void 방_코드가_충돌하면_다시_뽑아_재시도한다()
        {
            _codes.Enqueue("BBBBBB");
            _codes.Enqueue("CCCCCC");
            _codes.Enqueue("DDDDDD");
            _backend.EnqueueHost(
                SessionStartOutcome.RoomCodeTaken,
                SessionStartOutcome.RoomCodeTaken,
                SessionStartOutcome.Success);

            _sut.RequestCreateRoom();

            Assert.AreEqual(AsyncOperationState.Success, _sut.CreateRoomState);
            CollectionAssert.AreEqual(new[] { "BBBBBB", "CCCCCC", "DDDDDD" }, _backend.HostCalls);
        }

        [Test]
        public void 충돌이_상한까지_이어지면_실패로_끝난다()
        {
            for (var i = 0; i < SessionCoordinator.MaxRoomCodeAttempts + 3; i++)
            {
                _backend.EnqueueHost(SessionStartOutcome.RoomCodeTaken);
            }

            _sut.RequestCreateRoom();

            Assert.AreEqual(AsyncOperationState.Error, _sut.CreateRoomState);
            Assert.AreEqual(SessionCoordinator.MaxRoomCodeAttempts, _backend.HostCalls.Count, "무한 재시도를 하면 안 된다");
        }

        [Test]
        public void 충돌이_아닌_실패는_재시도하지_않는다()
        {
            _backend.EnqueueHost(SessionStartOutcome.NetworkError);

            _sut.RequestCreateRoom();

            Assert.AreEqual(AsyncOperationState.Error, _sut.CreateRoomState);
            Assert.AreEqual(1, _backend.HostCalls.Count);
        }

        [Test]
        public void 생성에_실패하면_다시_시도할_수_있다()
        {
            _backend.EnqueueHost(SessionStartOutcome.NetworkError);

            _sut.RequestCreateRoom();

            Assert.IsTrue(_sut.CanCreateRoom, "생성 실패에는 쿨다운을 걸지 않는다");
        }

        // --- 방 참가 ---

        [Test]
        public void 참가에_성공하면_결과와_로비_진입을_알린다()
        {
            JoinRoomResult? result = null;
            var lobbyEntered = 0;
            _sut.JoinRoomCompleted += r => result = r;
            _sut.LobbyEntered += () => lobbyEntered++;

            _sut.RequestJoinRoom(ValidCode);

            Assert.IsTrue(result.HasValue);
            Assert.IsTrue(result.Value.IsSuccess);
            Assert.AreEqual(1, lobbyEntered);
        }

        [Test]
        public void 소문자와_공백이_섞인_입력도_정규화해_전달한다()
        {
            _sut.RequestJoinRoom(" k7-xm 29 ");

            CollectionAssert.AreEqual(new[] { ValidCode }, _backend.ClientCalls);
        }

        [Test]
        public void 형식이_틀리면_백엔드를_호출하지_않는다()
        {
            JoinRoomResult? result = null;
            _sut.JoinRoomCompleted += r => result = r;

            _sut.RequestJoinRoom("K7XM2!");

            Assert.AreEqual(0, _backend.ClientCalls.Count, "형식 오류는 네트워크에 나가기 전에 걸러야 한다");
            Assert.IsTrue(result.HasValue);
            Assert.AreEqual(JoinRoomFailure.InvalidCode, result.Value.Failure);
            Assert.AreEqual(AsyncOperationState.Error, _sut.JoinRoomState);
        }

        [TestCase(SessionStartOutcome.RoomNotFound, JoinRoomFailure.NotFound, TestName = "방없음은_NotFound로_변환한다")]
        [TestCase(SessionStartOutcome.RoomFull, JoinRoomFailure.RoomFull, TestName = "정원초과는_RoomFull로_변환한다")]
        [TestCase(SessionStartOutcome.MatchInProgress, JoinRoomFailure.MatchInProgress, TestName = "경기중은_MatchInProgress로_변환한다")]
        [TestCase(SessionStartOutcome.NetworkError, JoinRoomFailure.NetworkError, TestName = "연결오류는_NetworkError로_변환한다")]
        public void 백엔드_실패를_계약_값으로_변환한다(SessionStartOutcome outcome, JoinRoomFailure expected)
        {
            JoinRoomResult? result = null;
            _sut.JoinRoomCompleted += r => result = r;
            _backend.EnqueueClient(outcome);

            _sut.RequestJoinRoom(ValidCode);

            Assert.IsTrue(result.HasValue);
            Assert.AreEqual(expected, result.Value.Failure);
        }

        [Test]
        public void 경기중인_방은_재시도할_수_없고_코드를_남기지_않는다()
        {
            JoinRoomResult? result = null;
            _sut.JoinRoomCompleted += r => result = r;
            _backend.EnqueueClient(SessionStartOutcome.MatchInProgress);

            _sut.RequestJoinRoom(ValidCode);

            Assert.IsFalse(result.Value.CanRetry);
            Assert.IsFalse(result.Value.PreserveRoomCode);
        }

        [Test]
        public void 오타일_수_있는_실패는_코드를_남긴다()
        {
            JoinRoomResult? result = null;
            _sut.JoinRoomCompleted += r => result = r;
            _backend.EnqueueClient(SessionStartOutcome.RoomNotFound);

            _sut.RequestJoinRoom(ValidCode);

            Assert.IsTrue(result.Value.PreserveRoomCode);
            Assert.IsTrue(result.Value.CanRetry);
        }

        [Test]
        public void 백엔드가_예외를_던져도_밖으로_새지_않는다()
        {
            JoinRoomResult? result = null;
            _sut.JoinRoomCompleted += r => result = r;
            _backend.ClientException = new InvalidOperationException("연결 실패");

            Assert.DoesNotThrow(() => _sut.RequestJoinRoom(ValidCode));

            Assert.IsTrue(result.HasValue);
            Assert.AreEqual(JoinRoomFailure.NetworkError, result.Value.Failure);
            Assert.AreEqual(AsyncOperationState.Error, _sut.JoinRoomState);
        }

        // --- 쿨다운 ---

        [Test]
        public void 참가에_실패하면_쿨다운이_걸린다()
        {
            _backend.EnqueueClient(SessionStartOutcome.RoomNotFound);

            _sut.RequestJoinRoom(ValidCode);

            Assert.IsFalse(_sut.CanRequestJoin);
        }

        [Test]
        public void 쿨다운_중_요청은_무시한다()
        {
            _backend.EnqueueClient(SessionStartOutcome.RoomNotFound);
            _sut.RequestJoinRoom(ValidCode);

            _sut.RequestJoinRoom(ValidCode);

            Assert.AreEqual(1, _backend.ClientCalls.Count);
        }

        [Test]
        public void 쿨다운이_지나면_다시_참가할_수_있다()
        {
            _backend.EnqueueClient(SessionStartOutcome.RoomNotFound);
            _sut.RequestJoinRoom(ValidCode);

            _clock.Now += SessionCoordinator.JoinFailureCooldownSeconds;

            Assert.IsTrue(_sut.CanRequestJoin);
        }

        [Test]
        public void 참가에_성공하면_쿨다운을_걸지_않는다()
        {
            var beforeLobby = new SessionCoordinator(_backend, NextCode, _clock.Read);

            beforeLobby.RequestJoinRoom(ValidCode);

            // 로비에 들어갔으므로 참가는 막히지만, 쿨다운 때문이 아니라 이미 로비에 있기 때문이다.
            Assert.AreEqual(AsyncOperationState.Success, beforeLobby.JoinRoomState);
        }

        [Test]
        public void 쿨다운_종료는_Tick에서_가용성_변경으로_알린다()
        {
            _backend.EnqueueClient(SessionStartOutcome.RoomNotFound);
            _sut.RequestJoinRoom(ValidCode);

            var changed = 0;
            _sut.SessionAvailabilityChanged += () => changed++;

            _sut.Tick();
            Assert.AreEqual(0, changed, "쿨다운 중에는 값이 그대로라 이벤트가 없어야 한다");

            _clock.Now += SessionCoordinator.JoinFailureCooldownSeconds;
            _sut.Tick();

            Assert.AreEqual(1, changed, "쿨다운이 끝나는 순간 한 번 알려야 한다");
        }

        [Test]
        public void 참가_실패_직후에도_참가는_계속_막혀_있다()
        {
            // UI 와 합의한 사양의 핵심이다. 요청 중에 false 가 된 CanRequestJoin 이
            // 실패 처리 과정에서 잠깐이라도 true 로 돌아가면 안 된다.
            // 되돌아가면 캐시된 값이 어긋나 쿨다운 종료 이벤트가 아예 발생하지 않는다.
            _backend.EnqueueClient(SessionStartOutcome.RoomNotFound);

            _sut.RequestJoinRoom(ValidCode);

            Assert.IsFalse(_sut.CanRequestJoin, "쿨다운 때문에 계속 막혀 있어야 한다");
            Assert.IsTrue(_sut.CanCreateRoom, "참가 실패가 방 생성까지 막지는 않는다");
        }

        // --- 이벤트 순서 ---

        [Test]
        public void 참가_성공은_결과를_먼저_알리고_로비_진입을_나중에_알린다()
        {
            var order = new List<string>();
            _sut.JoinRoomCompleted += _ => order.Add("completed");
            _sut.LobbyEntered += () => order.Add("lobby");

            _sut.RequestJoinRoom(ValidCode);

            CollectionAssert.AreEqual(new[] { "completed", "lobby" }, order,
                "결과를 모른 채 로비 화면으로 넘어가면 안 된다");
        }

        [Test]
        public void 로비_진입_알림_시점에는_상태가_이미_확정되어_있다()
        {
            AsyncOperationState stateSeenAtLobbyEntered = AsyncOperationState.Idle;
            _sut.LobbyEntered += () => stateSeenAtLobbyEntered = _sut.CreateRoomState;

            _sut.RequestCreateRoom();

            Assert.AreEqual(AsyncOperationState.Success, stateSeenAtLobbyEntered,
                "로비에 들어갔다고 알리면서 생성이 아직 진행 중인 것처럼 보이면 안 된다");
        }

        // --- 로비 퇴장 ---

        [Test]
        public void 로비에서_나오면_다시_방을_만들_수_있다()
        {
            _sut.RequestCreateRoom();
            Assert.IsFalse(_sut.CanCreateRoom);

            _sut.NotifyLobbyExited();

            Assert.IsTrue(_sut.CanCreateRoom, "로비를 나온 뒤에는 다시 시작할 수 있어야 한다");
            Assert.IsTrue(_sut.CanRequestJoin);
            Assert.AreEqual(AsyncOperationState.Idle, _sut.CreateRoomState);
            Assert.AreEqual(AsyncOperationState.Idle, _sut.JoinRoomState);
        }

        [Test]
        public void 로비_퇴장은_가용성_변경을_알린다()
        {
            _sut.RequestCreateRoom();

            var changed = 0;
            _sut.SessionAvailabilityChanged += () => changed++;

            _sut.NotifyLobbyExited();

            Assert.AreEqual(1, changed);
        }

        [Test]
        public void 로비에_없을_때_퇴장_통보는_아무_일도_하지_않는다()
        {
            var changed = 0;
            _sut.SessionAvailabilityChanged += () => changed++;

            _sut.NotifyLobbyExited();

            Assert.AreEqual(0, changed);
            Assert.IsTrue(_sut.CanCreateRoom);
        }

        [Test]
        public void 참가_성공_시점에는_참가_가능_상태가_노출되지_않는다()
        {
            // 성공 처리 도중 잠깐이라도 CanRequestJoin 이 true 로 보이면,
            // 그 사이 들어온 요청이 이미 성공한 세션 위에서 두 번째 참가를 시도한다.
            var seenAvailableAfterStart = false;
            _sut.SessionAvailabilityChanged += () =>
            {
                if (_sut.CanRequestJoin) { seenAvailableAfterStart = true; }
            };

            _sut.RequestJoinRoom(ValidCode);

            Assert.IsFalse(seenAvailableAfterStart, "참가가 진행되는 동안 참가 가능이 다시 노출되면 안 된다");
            Assert.AreEqual(1, _backend.ClientCalls.Count);
        }

        [Test]
        public void 형식_오류에도_쿨다운을_건다()
        {
            // 네트워크에 나가지 않았더라도 연타는 막아야 한다.
            _sut.RequestJoinRoom("K7XM2!");

            Assert.IsFalse(_sut.CanRequestJoin);

            _clock.Now += SessionCoordinator.JoinFailureCooldownSeconds;

            Assert.IsTrue(_sut.CanRequestJoin);
        }

        // ─── 계약 v1.1 · 서비스 수용량 초과 ───────────────────────────────

        [Test]
        public void 생성_수용량_초과는_사유를_구분하고_로비에_들어가지_않는다()
        {
            _backend.EnqueueHost(SessionStartOutcome.ServiceCapacityReached);

            _sut.RequestCreateRoom();

            Assert.AreEqual(AsyncOperationState.Error, _sut.CreateRoomState);
            Assert.AreEqual(CreateRoomFailure.ServiceCapacityReached, _sut.LastCreateRoomFailure);
            Assert.IsTrue(_sut.CanCreateRoom, "로비에 들어가지 않았으므로 다시 만들 수 있어야 한다");
        }

        [Test]
        public void 생성_실패_사유는_상태_이벤트보다_먼저_확정된다()
        {
            // UI 는 CreateRoomStateChanged(Error) 를 받은 자리에서 사유를 읽는다.
            // 순서가 뒤바뀌면 그 시점에 아직 None 이 보인다.
            var failureSeenInHandler = CreateRoomFailure.None;
            _sut.CreateRoomStateChanged += state =>
            {
                if (state == AsyncOperationState.Error) { failureSeenInHandler = _sut.LastCreateRoomFailure; }
            };
            _backend.EnqueueHost(SessionStartOutcome.ServiceCapacityReached);

            _sut.RequestCreateRoom();

            Assert.AreEqual(CreateRoomFailure.ServiceCapacityReached, failureSeenInHandler);
        }

        [Test]
        public void 생성_성공이면_사유는_None_이고_이벤트_순서가_유지된다()
        {
            var order = new List<string>();
            _sut.CreateRoomStateChanged += state => order.Add($"state:{state}");
            _sut.LobbyEntered += () => order.Add("lobby");

            _sut.RequestCreateRoom();

            Assert.AreEqual(CreateRoomFailure.None, _sut.LastCreateRoomFailure);
            Assert.AreEqual("state:Success", order[order.Count - 2]);
            Assert.AreEqual("lobby", order[order.Count - 1]);
        }

        [Test]
        public void 생성_재요청은_이전_실패_사유를_먼저_지운다()
        {
            _backend.EnqueueHost(SessionStartOutcome.ServiceCapacityReached);
            _sut.RequestCreateRoom();
            Assert.AreEqual(CreateRoomFailure.ServiceCapacityReached, _sut.LastCreateRoomFailure);

            // 두 번째 요청이 Loading 으로 바뀌는 시점에 이미 사유가 지워져 있어야 한다.
            var failureAtLoading = CreateRoomFailure.ServiceCapacityReached;
            _sut.CreateRoomStateChanged += state =>
            {
                if (state == AsyncOperationState.Loading) { failureAtLoading = _sut.LastCreateRoomFailure; }
            };
            _backend.PendingHost = new TaskCompletionSource<SessionStartOutcome>();

            _sut.RequestCreateRoom();

            Assert.AreEqual(CreateRoomFailure.None, failureAtLoading);
        }

        [Test]
        public void 생성_일반_실패는_NetworkError_로_남는다()
        {
            _backend.EnqueueHost(SessionStartOutcome.NetworkError);

            _sut.RequestCreateRoom();

            Assert.AreEqual(CreateRoomFailure.NetworkError, _sut.LastCreateRoomFailure);
        }

        [Test]
        public void 로비를_나오면_생성_실패_사유가_초기화된다()
        {
            // 생성에 실패한 뒤 대신 방에 참가해 로비에 들어간 경우.
            // 생성 실패만으로는 로비에 들어가지 않으므로 퇴장 통보도 성립하지 않는다.
            _backend.EnqueueHost(SessionStartOutcome.ServiceCapacityReached);
            _sut.RequestCreateRoom();
            Assert.AreEqual(CreateRoomFailure.ServiceCapacityReached, _sut.LastCreateRoomFailure);

            _clock.Now += SessionCoordinator.JoinFailureCooldownSeconds;
            _sut.RequestJoinRoom(ValidCode);

            _sut.NotifyLobbyExited();

            Assert.AreEqual(CreateRoomFailure.None, _sut.LastCreateRoomFailure);
        }

        [Test]
        public void 참가_수용량_초과는_코드를_유지하고_재시도를_허용한다()
        {
            JoinRoomResult result = default;
            _sut.JoinRoomCompleted += r => result = r;
            _backend.EnqueueClient(SessionStartOutcome.ServiceCapacityReached);

            _sut.RequestJoinRoom(ValidCode);

            Assert.AreEqual(JoinRoomFailure.ServiceCapacityReached, result.Failure);
            Assert.IsTrue(result.PreserveRoomCode);
            Assert.IsTrue(result.CanRetry);
        }

        [Test]
        public void 참가_수용량_초과도_기존_1초_쿨다운만_적용한다()
        {
            // Photon 전용 쿨다운을 따로 두지 않기로 합의했다 (계약 v1.1).
            _backend.EnqueueClient(SessionStartOutcome.ServiceCapacityReached);
            _sut.RequestJoinRoom(ValidCode);

            Assert.IsFalse(_sut.CanRequestJoin);

            _clock.Now += SessionCoordinator.JoinFailureCooldownSeconds;

            Assert.IsTrue(_sut.CanRequestJoin);
        }

        [Test]
        public void 방이_찬_것과_서비스가_찬_것은_다른_값으로_전달된다()
        {
            // RoomFull 은 특정 방의 5인 정원이고 ServiceCapacityReached 는 서비스 전체다.
            // 구독을 두 번 걸면 앞 결과가 덮이므로 한 번만 걸고 순서대로 모은다.
            var results = new List<JoinRoomResult>();
            _sut.JoinRoomCompleted += r => results.Add(r);

            _backend.EnqueueClient(SessionStartOutcome.RoomFull);
            _sut.RequestJoinRoom(ValidCode);

            _clock.Now += SessionCoordinator.JoinFailureCooldownSeconds;

            _backend.EnqueueClient(SessionStartOutcome.ServiceCapacityReached);
            _sut.RequestJoinRoom(ValidCode);

            Assert.AreEqual(2, results.Count);
            Assert.AreEqual(JoinRoomFailure.RoomFull, results[0].Failure);
            Assert.AreEqual(JoinRoomFailure.ServiceCapacityReached, results[1].Failure);
        }
    }
}
