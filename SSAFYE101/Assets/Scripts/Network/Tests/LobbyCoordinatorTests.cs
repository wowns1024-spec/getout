using System.Collections.Generic;
using NUnit.Framework;

namespace GetOut.Network.Tests
{
    /// <summary>
    /// 로비 흐름 테스트.
    /// 가짜 백엔드와 조작 가능한 시계를 끼워 Fusion 없이 전체 경로를 검증한다.
    /// </summary>
    public class LobbyCoordinatorTests
    {
        private sealed class Rejection
        {
            public PlayerId Target;
            public LobbyRequestKind Kind;
            public RequestRejectionReason Reason;
        }

        private sealed class FakeBackend : ILobbyBackend
        {
            public bool IsHost { get; set; } = true;

            public PlayerId LocalPlayerId { get; set; } = new PlayerId(1);

            public int PublishPlayersCalls;
            public LobbyPhase LastPhase = LobbyPhase.Waiting;
            public int LastRemainingSeconds;

            public readonly List<LobbyRequestKind> Requests = new List<LobbyRequestKind>();
            public readonly List<CountdownAbortReason> PublishedAbortReasons = new List<CountdownAbortReason>();
            public readonly List<Rejection> Rejections = new List<Rejection>();

            public void PublishPlayers(IReadOnlyList<LobbyPlayerState> players) => PublishPlayersCalls++;

            public void PublishPhase(LobbyPhase phase, int countdownRemainingSeconds)
            {
                LastPhase = phase;
                LastRemainingSeconds = countdownRemainingSeconds;
            }

            public void PublishCountdownAborted(CountdownAbortReason reason)
                => PublishedAbortReasons.Add(reason);

            public void SendRequest(LobbyRequestKind kind, RolePreference preference, bool ready)
                => Requests.Add(kind);

            public void SendRejection(PlayerId target, LobbyRequestKind kind, RequestRejectionReason reason)
                => Rejections.Add(new Rejection { Target = target, Kind = kind, Reason = reason });
        }

        private sealed class FakeClock
        {
            public double Now;
            public double Read() => Now;
        }

        private FakeBackend _backend;
        private FakeClock _clock;
        private LobbyCoordinator _sut;
        private int _sessionExitedCalls;

        /// <summary>
        /// 세션을 실제로 끊은 횟수. <b>백엔드가 아니라 생성자 통로로 센다</b>
        /// (S15P21E101-126).
        ///
        /// 예전에는 <c>FakeBackend.LeaveCalls</c> 였는데, 진짜 구현이 로비 씬과 함께 죽는
        /// 오브젝트라 경기 중에는 러너를 못 잡았다. 예외 없이 조용히 돌아서서 러너가
        /// 살아남는 것을 2피어 실측으로 봤고, 통로를 세션 쪽으로 옮겼다.
        /// </summary>
        private int _leaveSessionCalls;

        /// <summary>
        /// 신규 접수를 여닫은 이력 (S15P21E101-459).
        ///
        /// <b>횟수가 아니라 순서를 담는다.</b> 「닫고 열었나」와 「열고 닫았나」가
        /// 뜻이 정반대인데 횟수로는 갈리지 않는다.
        /// </summary>
        private readonly List<bool> _sessionOpenCalls = new List<bool>();

        private static readonly PlayerId Host = new PlayerId(1);

        [SetUp]
        public void SetUp()
        {
            _backend = new FakeBackend();
            _clock = new FakeClock();
            _sessionExitedCalls = 0;
            _leaveSessionCalls = 0;
            _sessionOpenCalls.Clear();

            // 후보 목록의 첫 자리를 고르는 고정 난수원.
            _sut = new LobbyCoordinator(
                _backend,
                new PreferenceRandomRoleAssignment(_ => 0),
                _clock.Read,
                () => _sessionExitedCalls++,
                () => _leaveSessionCalls++,
                open => _sessionOpenCalls.Add(open));

            _sut.NotifyLobbyOpened("K7XM29", "테스트 방", Host);
        }

        /// <summary>1번부터 count 명을 입장시킨다. 1번이 방장이다.</summary>
        private void JoinPlayers(int count)
        {
            for (var i = 1; i <= count; i++)
            {
                _sut.NotifyPlayerJoined(new PlayerId(i), $"P{i}");
            }
        }

        private void ReadyAll(int count)
        {
            for (var i = 1; i <= count; i++)
            {
                _sut.HandleRequest(new PlayerId(i), LobbyRequestKind.SetReady, RolePreference.Thief, true);
            }
        }

        /// <summary>
        /// 전원을 준비시키되 지정한 한 명만 집주인 희망으로 둔다 (S15P21E101-459).
        ///
        /// <para>
        /// <b>왜 필요한가.</b> 카운트다운 중단 조건이 인원에서 역할로 바뀌었다 —
        /// 집주인이 남아 있으면 인원이 줄어도 계속한다. 그래서 「구성이 깨진다」를
        /// 재현하려면 <b>집주인으로 배정된 사람</b>을 내보내야 한다.
        /// </para>
        ///
        /// <para>
        /// <b>희망자를 하나만 두면 그 사람이 집주인이 된다.</b> 고정 난수원이 후보
        /// 목록의 첫 자리를 고르는데, 희망자가 하나면 후보가 그 하나뿐이다.
        /// <b>아무도 희망하지 않으면 전체가 후보가 되어 첫 사람(방장)이 뽑힌다</b> —
        /// 그래서 <see cref="ReadyAll"/> 로는 방장이 집주인이 되고, 방장 이탈은
        /// 다른 경로를 탄다.
        /// </para>
        ///
        /// <para>
        /// <b>⚠️ 희망 역할을 먼저 바꾸고 나서 준비시킨다.</b> <c>SetReady</c> 는
        /// <c>preference</c> 인자를 <b>쓰지 않는다</b> — 희망 역할은
        /// <c>ChangePreferredRole</c> 로만 바뀐다. 그리고 준비를 마치면 역할 변경이
        /// 거절되므로 <b>순서를 뒤집으면 조용히 아무 일도 안 일어난다.</b>
        /// (<see cref="ReadyAll"/> 이 넘기는 <c>Thief</c> 도 실은 버려진다.)
        /// </para>
        /// </summary>
        private void ReadyAllWithHomeowner(int count, int homeownerId)
        {
            _sut.HandleRequest(
                new PlayerId(homeownerId),
                LobbyRequestKind.ChangePreferredRole,
                RolePreference.Homeowner,
                false);

            for (var i = 1; i <= count; i++)
            {
                _sut.HandleRequest(new PlayerId(i), LobbyRequestKind.SetReady, RolePreference.Thief, true);
            }
        }

        /// <summary>
        /// 위 도우미가 실제로 그 사람을 집주인으로 만드는지 본다 (S15P21E101-459).
        ///
        /// <para>
        /// <b>★ 이 검사가 없으면 조용히 헛돈다.</b> 처음에 <c>SetReady</c> 에
        /// 희망 역할을 같이 넘겼는데 그 인자는 쓰이지 않아 아무 일도 안 일어났고,
        /// 그 바람에 「집주인이 나가면 접힌다」를 검증하는 테스트 다섯이
        /// <b>도둑을 내보내면서 통과를 기다리고</b> 있었다.
        /// </para>
        /// </summary>
        [Test]
        public void 도우미가_지정한_사람을_집주인으로_만든다()
        {
            JoinPlayers(5);
            ReadyAllWithHomeowner(5, 3);

            // ★ 역할은 카운트다운이 시작될 때 실린다. 이 줄이 없으면 배정 전을 보게 되어
            // 언제나 Unassigned 다 — 처음에 이 줄을 빼먹어 엉뚱한 실패를 봤다.
            _sut.HandleRequest(Host, LobbyRequestKind.StartGame, RolePreference.Thief, false);

            Assert.AreEqual(
                FinalRole.Homeowner,
                _sut.Players[2].FinalRole,
                "3번이 집주인이어야 한다. 아니면 이 도우미로 세운 판이 엉뚱한 사람을 내보낸다.");
        }

        // ─── 신규 접수 여닫기 (S15P21E101-459) ─────────────────────
        //
        // ★ 짝으로 본다. 닫기만 검증하면 「취소된 방이 영원히 닫힌 상태」를 못 잡는다.

        [Test]
        public void 카운트다운이_시작되면_신규_접수를_닫는다()
        {
            JoinPlayers(2);
            ReadyAll(2);

            _sut.HandleRequest(Host, LobbyRequestKind.StartGame, RolePreference.Thief, false);

            CollectionAssert.AreEqual(
                new[] { false },
                _sessionOpenCalls,
                "카운트다운 시작에 한 번 닫아야 한다. 그 사이에 들어온 사람은 역할이 없다.");
        }

        [Test]
        public void 카운트다운이_접히면_신규_접수를_다시_연다()
        {
            JoinPlayers(5);
            ReadyAllWithHomeowner(5, 3);
            _sut.HandleRequest(Host, LobbyRequestKind.StartGame, RolePreference.Thief, false);

            _sut.NotifyPlayerLeft(new PlayerId(3));

            CollectionAssert.AreEqual(
                new[] { false, true },
                _sessionOpenCalls,
                "닫은 뒤 접히면 다시 열어야 한다. 안 열면 대기로 돌아간 방이 사람을 못 받는다.");
        }

        /// <summary>
        /// 씬 전환이 실패하면 대기로 되돌리고 접수를 다시 연다 (S15P21E101-459).
        ///
        /// <para>
        /// <b>★ 이 경로가 없으면 방이 닫힌 채 멈춘다.</b> 카운트다운 시작에 닫는데
        /// 전환이 실패하면 여는 짝을 아무도 안 탄다. 부르는 쪽은 로그만 내고
        /// 상태를 되돌리지 않는다.
        /// </para>
        /// </summary>
        [Test]
        public void 씬_전환이_실패하면_대기로_되돌리고_접수를_연다()
        {
            JoinPlayers(2);
            ReadyAll(2);
            _sut.HandleRequest(Host, LobbyRequestKind.StartGame, RolePreference.Thief, false);
            _clock.Now += LobbyCoordinator.CountdownSeconds + 1d;
            _sut.Tick();

            _sut.NotifyGameSceneTransitionFailed();

            Assert.AreEqual(LobbyPhase.Waiting, _backend.LastPhase, "대기로 되돌아가야 한다");
            CollectionAssert.AreEqual(new[] { false, true }, _sessionOpenCalls, "접수를 다시 열어야 한다");
            CollectionAssert.AreEqual(
                new[] { CountdownAbortReason.SceneTransitionFailed },
                _backend.PublishedAbortReasons,
                "사유가 인원 부족이면 아무도 안 나갔는데 나갔다고 알린다");
        }

        [Test]
        public void 전환을_요청하지_않은_판에서는_실패_알림이_아무_일도_하지_않는다()
        {
            // 파티 복귀처럼 카운트다운 없이 씬을 읽는 경로가 이 함수를 불러도 안전해야 한다.
            JoinPlayers(2);
            ReadyAll(2);

            _sut.NotifyGameSceneTransitionFailed();

            Assert.AreEqual(LobbyPhase.Waiting, _backend.LastPhase);
            CollectionAssert.IsEmpty(_sessionOpenCalls, "닫은 적이 없으면 열지도 않는다");
            CollectionAssert.IsEmpty(_backend.PublishedAbortReasons);
        }

        [Test]
        public void 카운트다운이_끝까지_가면_다시_열지_않는다()
        {
            // 경기로 넘어가는 길이다. 여기서 열면 씬을 읽는 동안 들어온 사람이
            // 로비를 거치지 않아 역할이 없다 — 세션 쪽이 파티 복귀에서 다시 연다.
            JoinPlayers(2);
            ReadyAll(2);
            _sut.HandleRequest(Host, LobbyRequestKind.StartGame, RolePreference.Thief, false);

            _clock.Now += LobbyCoordinator.CountdownSeconds + 1d;
            _sut.Tick();

            CollectionAssert.AreEqual(new[] { false }, _sessionOpenCalls);
        }

        // ─── 새 참가를 받는 국면 (S15P21E101-459) ──────────────────
        //
        // ★ 신규 접수 닫기와 짝이지만 막는 자리가 다르다. 접수 닫기는 Photon 클라우드가
        //   거절하고, 이 술어는 그 문을 이미 지난 접속을 호스트에서 거절하는 데 쓴다.
        //   닫기만으로는 안 막힌다 — 닫기 직전에 승인받은 접속이 그 뒤에 도착한다
        //   (2026-09-18 간격 사다리: 승인 ~800ms · 호스트 도착 ~1.3초).
        //
        // 국면 셋을 다 본다. 「대기에서 참」만 확인하면 카운트다운과 전환 중 한쪽만
        //   막혀도 통과한다 — 실제로 막아야 하는 것은 그 둘이다.

        [Test]
        public void 대기_국면에서는_새_참가를_받는다()
        {
            JoinPlayers(2);

            Assert.IsTrue(_sut.AcceptsNewPlayers, "대기 중에는 받아야 한다");
        }

        [Test]
        public void 카운트다운_중에는_새_참가를_받지_않는다()
        {
            // 역할이 이 시점에 이미 배정됐다. 뒤에 들어오면 확정 역할이 없다.
            JoinPlayers(2);
            ReadyAll(2);
            _sut.HandleRequest(Host, LobbyRequestKind.StartGame, RolePreference.Thief, false);

            Assert.IsTrue(_sut.IsCountdownActive, "판을 잘못 세웠다");
            Assert.IsFalse(_sut.AcceptsNewPlayers);
        }

        [Test]
        public void 경기로_넘어가는_중에도_새_참가를_받지_않는다()
        {
            // 카운트다운이 끝나고 씬 전파를 기다리는 구간이다. 여기가 안 막히면
            // 경기 씬으로 따라 들어간다 — 2026-09-18 실측에서 실제로 그렇게 됐다.
            JoinPlayers(2);
            ReadyAll(2);
            _sut.HandleRequest(Host, LobbyRequestKind.StartGame, RolePreference.Thief, false);
            _clock.Now += LobbyCoordinator.CountdownSeconds + 1d;
            _sut.Tick();

            Assert.IsFalse(_sut.AcceptsNewPlayers);
        }

        [Test]
        public void 카운트다운이_접히면_새_참가를_다시_받는다()
        {
            JoinPlayers(5);
            ReadyAllWithHomeowner(5, 3);
            _sut.HandleRequest(Host, LobbyRequestKind.StartGame, RolePreference.Thief, false);

            _sut.NotifyPlayerLeft(new PlayerId(3));

            Assert.IsTrue(_sut.AcceptsNewPlayers, "대기로 돌아간 방은 사람을 받아야 한다");
        }

        // ─── 요청 반영 ──────────────────────────────────────────

        [Test]
        public void 준비_요청은_상태에_반영되고_전파된다()
        {
            JoinPlayers(2);
            var before = _backend.PublishPlayersCalls;

            _sut.HandleRequest(Host, LobbyRequestKind.SetReady, RolePreference.Thief, true);

            Assert.AreEqual(ReadyState.Ready, _sut.Players[0].Ready);
            Assert.Greater(_backend.PublishPlayersCalls, before, "Host 는 확정 결과를 전파해야 한다");
        }

        [Test]
        public void 역할_변경_요청이_반영된다()
        {
            JoinPlayers(2);

            _sut.HandleRequest(Host, LobbyRequestKind.ChangePreferredRole, RolePreference.Homeowner, false);

            Assert.AreEqual(RolePreference.Homeowner, _sut.Players[0].PreferredRole);
        }

        [Test]
        public void UI_요청은_백엔드로_나간다()
        {
            // 이탈은 여기서 다루지 않는다. 요청과 세션 종료를 함께 하므로
            // 별도 테스트에서 본다 (이탈은_요청을_보내고_세션도_닫는다 참고).
            _sut.RequestSetReady(true);
            _sut.RequestSetReady(false);
            _sut.RequestStartGame();
            _sut.RequestChangePreferredRole(RolePreference.Homeowner);

            CollectionAssert.AreEqual(
                new[]
                {
                    LobbyRequestKind.SetReady,
                    LobbyRequestKind.UnsetReady,
                    LobbyRequestKind.StartGame,
                    LobbyRequestKind.ChangePreferredRole
                },
                _backend.Requests);
        }

        // ─── 거절 ──────────────────────────────────────────────

        [Test]
        public void 이미_준비한_사람의_준비_요청은_거절된다()
        {
            JoinPlayers(2);
            _sut.HandleRequest(Host, LobbyRequestKind.SetReady, RolePreference.Thief, true);

            LobbyRequestRejection rejection = default;
            _sut.RequestRejected += r => rejection = r;

            _sut.HandleRequest(Host, LobbyRequestKind.SetReady, RolePreference.Thief, true);

            Assert.AreEqual(LobbyRequestKind.SetReady, rejection.Kind);
            Assert.AreEqual(RequestRejectionReason.AlreadyReady, rejection.Reason);
        }

        [Test]
        public void 준비하지_않은_사람의_해제_요청은_거절된다()
        {
            JoinPlayers(2);

            LobbyRequestRejection rejection = default;
            _sut.RequestRejected += r => rejection = r;

            _sut.HandleRequest(Host, LobbyRequestKind.UnsetReady, RolePreference.Thief, false);

            Assert.AreEqual(RequestRejectionReason.NotReady, rejection.Reason);
        }

        [Test]
        public void 준비를_마치면_역할_변경이_거절된다()
        {
            JoinPlayers(2);
            _sut.HandleRequest(Host, LobbyRequestKind.SetReady, RolePreference.Thief, true);

            LobbyRequestRejection rejection = default;
            _sut.RequestRejected += r => rejection = r;

            _sut.HandleRequest(Host, LobbyRequestKind.ChangePreferredRole, RolePreference.Homeowner, false);

            Assert.AreEqual(RequestRejectionReason.AlreadyReady, rejection.Reason);
            Assert.AreEqual(RolePreference.Thief, _sut.Players[0].PreferredRole, "거절됐으므로 바뀌면 안 된다");
        }

        [Test]
        public void 목록에_없는_사람의_요청은_NotInLobby_로_거절된다()
        {
            JoinPlayers(2);
            var stranger = new PlayerId(99);

            _sut.HandleRequest(stranger, LobbyRequestKind.SetReady, RolePreference.Thief, true);

            Assert.AreEqual(1, _backend.Rejections.Count);
            Assert.AreEqual(stranger, _backend.Rejections[0].Target);
            Assert.AreEqual(RequestRejectionReason.NotInLobby, _backend.Rejections[0].Reason);
        }

        [Test]
        public void 방장이_아닌_사람의_시작_요청은_본인에게만_거절이_간다()
        {
            JoinPlayers(5);
            ReadyAll(5);
            var other = new PlayerId(2);

            _sut.HandleRequest(other, LobbyRequestKind.StartGame, RolePreference.Thief, false);

            Assert.AreEqual(1, _backend.Rejections.Count);
            Assert.AreEqual(other, _backend.Rejections[0].Target, "요청한 사람만 봐야 한다");
            Assert.AreEqual(RequestRejectionReason.NotHost, _backend.Rejections[0].Reason);
            Assert.IsFalse(_sut.IsCountdownActive);
        }

        [Test]
        public void 조건을_못_채운_시작_요청은_ConditionNotMet_로_거절된다()
        {
            // ★ 인원을 3 에서 1 로 내렸다 (S15P21E101-459). 최소가 2 가 되어
            // 3명 전원 준비는 이제 조건을 채운다 — 판정하는 규칙은 그대로고 경계만 옮겼다.
            JoinPlayers(1);
            ReadyAll(1);

            LobbyRequestRejection rejection = default;
            _sut.RequestRejected += r => rejection = r;

            _sut.HandleRequest(Host, LobbyRequestKind.StartGame, RolePreference.Thief, false);

            Assert.AreEqual(RequestRejectionReason.ConditionNotMet, rejection.Reason);
        }

        [TestCase(2, false)]
        [TestCase(3, true)]
        [TestCase(4, true)]
        [TestCase(5, true)]
        public void 대기중_준비된_참가자_이탈후_남은_인원으로_시작권한을_갱신한다(int count, bool canStart)
        {
            JoinPlayers(count);
            ReadyAll(count);

            _sut.NotifyPlayerLeft(new PlayerId(count));

            Assert.AreEqual(count - 1, _sut.Players.Count);
            foreach (var player in _sut.Players)
            {
                Assert.AreEqual(ReadyState.Ready, player.Ready);
            }
            Assert.AreEqual(canStart, _sut.Permissions.CanStartGame);
            Assert.IsFalse(_sut.IsCountdownActive);
        }

        // ─── 이벤트 발생 조건 ────────────────────────────────────

        [Test]
        public void 같은_값으로_바꾸면_아무_일도_일어나지_않는다()
        {
            JoinPlayers(2);
            var publishes = _backend.PublishPlayersCalls;
            var listChanges = 0;
            _sut.PlayerListChanged += () => listChanges++;

            // 기본값이 이미 도둑이다.
            _sut.HandleRequest(Host, LobbyRequestKind.ChangePreferredRole, RolePreference.Thief, false);

            Assert.AreEqual(publishes, _backend.PublishPlayersCalls);
            Assert.AreEqual(0, listChanges);
        }

        [Test]
        public void 인원이_늘면_방_정보와_목록이_함께_갱신된다()
        {
            var listChanges = 0;
            var roomChanges = 0;
            _sut.PlayerListChanged += () => listChanges++;
            _sut.RoomChanged += _ => roomChanges++;

            JoinPlayers(1);

            Assert.AreEqual(1, listChanges);
            Assert.AreEqual(1, roomChanges);
            Assert.AreEqual(1, _sut.Room.CurrentPlayerCount);
        }

        [Test]
        public void 이미_있는_사람이_다시_들어오면_무시한다()
        {
            JoinPlayers(2);
            var count = _sut.Players.Count;

            _sut.NotifyPlayerJoined(Host, "P1");

            Assert.AreEqual(count, _sut.Players.Count);
        }

        // ─── StableOrder ────────────────────────────────────────

        [Test]
        public void 퇴장_후_재입장해도_StableOrder가_겹치지_않는다()
        {
            // 인원 수로 번호를 매기면 여기서 겹친다. 겹치면 클라이언트마다 목록 순서가 갈린다.
            JoinPlayers(3);
            _sut.NotifyPlayerLeft(new PlayerId(2));

            _sut.NotifyPlayerJoined(new PlayerId(4), "P4");

            var orders = new HashSet<int>();

            for (var i = 0; i < _sut.Players.Count; i++)
            {
                Assert.IsTrue(orders.Add(_sut.Players[i].StableOrder), "StableOrder 가 겹쳤다");
            }

            Assert.AreEqual(3, _sut.Players.Count);
        }

        // ─── 카운트다운 ─────────────────────────────────────────

        [Test]
        public void 시작하면_카운트다운이_5부터_1까지_내려간다()
        {
            JoinPlayers(5);
            ReadyAll(5);
            var ticks = new List<int>();
            _sut.CountdownTicked += t => ticks.Add(t);

            _sut.HandleRequest(Host, LobbyRequestKind.StartGame, RolePreference.Thief, false);

            for (var i = 1; i <= LobbyCoordinator.CountdownSeconds; i++)
            {
                _clock.Now += 1d;
                _sut.Tick();
            }

            CollectionAssert.AreEqual(new[] { 5, 4, 3, 2, 1 }, ticks);
        }

        [Test]
        public void 카운트다운이_끝나면_Scene_전환을_요청한다()
        {
            JoinPlayers(5);
            ReadyAll(5);
            var transitions = 0;
            _sut.GameSceneTransitionRequested += () => transitions++;

            _sut.HandleRequest(Host, LobbyRequestKind.StartGame, RolePreference.Thief, false);
            _clock.Now += LobbyCoordinator.CountdownSeconds;
            _sut.Tick();

            Assert.AreEqual(1, transitions);
            Assert.AreEqual(LobbyPhase.TransitionToGame, _sut.Room.Phase);
            Assert.IsFalse(_sut.IsCountdownActive);
        }

        [Test]
        public void 최종_역할은_카운트다운_시작_직후_한_번만_알린다()
        {
            JoinPlayers(5);
            ReadyAll(5);
            var assigned = 0;
            _sut.FinalRoleAssigned += (_, __) => assigned++;

            _sut.HandleRequest(Host, LobbyRequestKind.StartGame, RolePreference.Thief, false);

            for (var i = 1; i <= LobbyCoordinator.CountdownSeconds; i++)
            {
                _clock.Now += 1d;
                _sut.Tick();
            }

            Assert.AreEqual(1, assigned);
        }

        [Test]
        public void 역할_알림_시점에는_이미_역할이_확정되어_있다()
        {
            // 알림보다 상태가 먼저다. 순서가 뒤바뀌면 구독자가 Unassigned 를 읽는다.
            JoinPlayers(5);
            ReadyAll(5);
            var roleAtNotify = FinalRole.Unassigned;
            var phaseAtNotify = LobbyPhase.Waiting;
            _sut.FinalRoleAssigned += (role, _) =>
            {
                roleAtNotify = role;
                phaseAtNotify = _sut.Room.Phase;
            };

            _sut.HandleRequest(Host, LobbyRequestKind.StartGame, RolePreference.Thief, false);

            Assert.AreNotEqual(FinalRole.Unassigned, roleAtNotify);
            Assert.AreEqual(LobbyPhase.Countdown, phaseAtNotify);
        }

        [Test]
        public void 역할_알림이_카운트다운_알림보다_먼저다()
        {
            JoinPlayers(5);
            ReadyAll(5);
            var order = new List<string>();
            _sut.FinalRoleAssigned += (_, __) => order.Add("role");
            _sut.CountdownTicked += _ => order.Add("tick");

            _sut.HandleRequest(Host, LobbyRequestKind.StartGame, RolePreference.Thief, false);

            CollectionAssert.AreEqual(new[] { "role", "tick" }, order);
        }

        [Test]
        public void 카운트다운_중에는_준비_해제가_거절된다()
        {
            JoinPlayers(5);
            ReadyAll(5);
            _sut.HandleRequest(Host, LobbyRequestKind.StartGame, RolePreference.Thief, false);

            LobbyRequestRejection rejection = default;
            _sut.RequestRejected += r => rejection = r;

            _sut.HandleRequest(Host, LobbyRequestKind.UnsetReady, RolePreference.Thief, false);

            Assert.AreEqual(RequestRejectionReason.PhaseNotAllowed, rejection.Reason);
        }

        [Test]
        public void 클라이언트는_카운트다운_시간을_스스로_재지_않는다()
        {
            // 피어마다 각자 재면 값이 어긋난다. Host 가 전파한 값을 그대로 쓴다.
            _backend.IsHost = false;
            var ticks = new List<int>();
            _sut.CountdownTicked += t => ticks.Add(t);

            _sut.ApplyPhase(LobbyPhase.Countdown, 5);
            _clock.Now += 10d;
            _sut.Tick();

            CollectionAssert.AreEqual(new[] { 5 }, ticks);
            Assert.AreEqual(5, _sut.CountdownRemainingSeconds);
        }

        [Test]
        public void 카운트다운_중_인원이_깨지면_대기로_되돌린다()
        {
            // 그대로 두면 집주인으로 배정된 사람이 나간 뒤에도 0까지 내려가
            // 집주인 없는 4인 경기가 시작된다.
            JoinPlayers(5);
            ReadyAllWithHomeowner(5, 3);   // ★ 내보낼 3번을 집주인으로 (S15P21E101-459)
            _sut.HandleRequest(Host, LobbyRequestKind.StartGame, RolePreference.Thief, false);
            Assert.IsTrue(_sut.IsCountdownActive);

            var transitions = 0;
            _sut.GameSceneTransitionRequested += () => transitions++;

            _sut.NotifyPlayerLeft(new PlayerId(3));

            _clock.Now += LobbyCoordinator.CountdownSeconds + 1d;
            _sut.Tick();

            Assert.IsFalse(_sut.IsCountdownActive);
            Assert.AreEqual(LobbyPhase.Waiting, _sut.Room.Phase);
            Assert.AreEqual(0, transitions, "경기가 시작되면 안 된다");
        }

        [Test]
        public void 카운트다운이_접히면_배정된_역할도_지워진다()
        {
            JoinPlayers(5);
            ReadyAllWithHomeowner(5, 3);   // ★ 내보낼 3번을 집주인으로 (S15P21E101-459)
            _sut.HandleRequest(Host, LobbyRequestKind.StartGame, RolePreference.Thief, false);

            _sut.NotifyPlayerLeft(new PlayerId(3));

            for (var i = 0; i < _sut.Players.Count; i++)
            {
                Assert.AreEqual(FinalRole.Unassigned, _sut.Players[i].FinalRole);
            }
        }

        // ─── 카운트다운 중단 사유 ────────────────────────────────

        [Test]
        public void 인원이_깨져_카운트다운이_멈추면_사유가_올라온다()
        {
            // 사유 없이 카운트다운이 사라지면 사용자에게는 버그로 보인다
            // (팀장 지시, 2026-08-26).
            JoinPlayers(5);
            ReadyAllWithHomeowner(5, 3);   // ★ 내보낼 3번을 집주인으로 (S15P21E101-459)
            _sut.HandleRequest(Host, LobbyRequestKind.StartGame, RolePreference.Thief, false);

            var reasons = new List<CountdownAbortReason>();
            _sut.CountdownAborted += reasons.Add;

            _sut.NotifyPlayerLeft(new PlayerId(3));

            CollectionAssert.AreEqual(new[] { CountdownAbortReason.NotEnoughPlayers }, reasons);
        }

        [Test]
        public void 중단_사유는_다른_피어에게도_전파된다()
        {
            // 클라이언트는 단계 변화만으로 "왜" 를 알 수 없다.
            JoinPlayers(5);
            ReadyAllWithHomeowner(5, 3);   // ★ 내보낼 3번을 집주인으로 (S15P21E101-459)
            _sut.HandleRequest(Host, LobbyRequestKind.StartGame, RolePreference.Thief, false);

            _sut.NotifyPlayerLeft(new PlayerId(3));

            CollectionAssert.AreEqual(
                new[] { CountdownAbortReason.NotEnoughPlayers },
                _backend.PublishedAbortReasons);
        }

        [Test]
        public void 사유는_대기로_되돌린_뒤에_올라온다()
        {
            // UI 가 안내를 띄우는 시점에는 대기 화면 데이터가 준비돼 있어야 한다.
            JoinPlayers(5);
            ReadyAllWithHomeowner(5, 3);   // ★ 내보낼 3번을 집주인으로 (S15P21E101-459)
            _sut.HandleRequest(Host, LobbyRequestKind.StartGame, RolePreference.Thief, false);

            var phaseWhenNotified = LobbyPhase.Countdown;
            _sut.CountdownAborted += _ => phaseWhenNotified = _sut.Room.Phase;

            _sut.NotifyPlayerLeft(new PlayerId(3));

            Assert.AreEqual(LobbyPhase.Waiting, phaseWhenNotified);
        }

        [Test]
        public void 카운트다운이_완주하면_중단_사유는_올라오지_않는다()
        {
            JoinPlayers(5);
            ReadyAll(5);
            _sut.HandleRequest(Host, LobbyRequestKind.StartGame, RolePreference.Thief, false);

            var reasons = new List<CountdownAbortReason>();
            _sut.CountdownAborted += reasons.Add;

            _clock.Now += LobbyCoordinator.CountdownSeconds;
            _sut.Tick();

            CollectionAssert.IsEmpty(reasons);
            CollectionAssert.IsEmpty(_backend.PublishedAbortReasons);
        }

        [Test]
        public void 클라이언트는_전파받은_사유를_그대로_올린다()
        {
            _backend.IsHost = false;

            var reasons = new List<CountdownAbortReason>();
            _sut.CountdownAborted += reasons.Add;

            _sut.ApplyCountdownAborted(CountdownAbortReason.NotEnoughPlayers);

            CollectionAssert.AreEqual(new[] { CountdownAbortReason.NotEnoughPlayers }, reasons);
        }

        [Test]
        public void 클라이언트는_사유를_다시_전파하지_않는다()
        {
            // 전파는 Host 만 한다. 클라이언트가 되보내면 방 전체에 안내가 겹친다.
            _backend.IsHost = false;

            _sut.ApplyCountdownAborted(CountdownAbortReason.NotEnoughPlayers);

            CollectionAssert.IsEmpty(_backend.PublishedAbortReasons);
        }

        [Test]
        public void 역할이_아직_안_왔으면_알림을_미룬다()
        {
            // 클라이언트에서 단계가 역할보다 먼저 적용될 수 있다.
            // 그때 알리면 Unassigned 가 나가고, 이벤트는 한 번뿐이라 복구되지 않는다.
            _backend.IsHost = false;
            var announced = new List<FinalRole>();
            _sut.FinalRoleAssigned += (role, _) => announced.Add(role);

            _sut.ApplyPhase(LobbyPhase.Countdown, 5);

            Assert.AreEqual(0, announced.Count, "역할이 없는 동안에는 알리지 않는다");

            _sut.ApplyPlayers(new List<LobbyPlayerState>
            {
                LobbyPlayerState.Joined(Host, "P1", 0).WithFinalRole(FinalRole.Homeowner, true)
            });

            CollectionAssert.AreEqual(new[] { FinalRole.Homeowner }, announced);
        }

        [Test]
        public void 역할_알림은_늦게_와도_한_번만_나간다()
        {
            _backend.IsHost = false;
            var announced = 0;
            _sut.FinalRoleAssigned += (_, __) => announced++;

            _sut.ApplyPhase(LobbyPhase.Countdown, 5);

            var players = new List<LobbyPlayerState>
            {
                LobbyPlayerState.Joined(Host, "P1", 0).WithFinalRole(FinalRole.Thief, false)
            };

            _sut.ApplyPlayers(players);
            _sut.ApplyPhase(LobbyPhase.Countdown, 4);
            _sut.ApplyPlayers(players);

            Assert.AreEqual(1, announced);
        }

        // ─── 퇴장 ──────────────────────────────────────────────

        [Test]
        public void Host가_나가면_HostLeft로_알린다()
        {
            JoinPlayers(3);
            LobbyExitReason? reason = null;
            _sut.LobbyExited += r => reason = r;

            _sut.NotifyHostLeft();

            Assert.AreEqual(LobbyExitReason.HostLeft, reason);
        }

        [Test]
        public void 퇴장하면_세션에_먼저_알린_뒤_이벤트를_낸다()
        {
            // 순서가 뒤바뀌면 구독자가 로비를 떠나자마자 방을 만들려 할 때
            // 세션이 아직 "로비 안"이라 요청이 조용히 무시된다.
            JoinPlayers(3);
            var sessionCallsAtEvent = -1;
            _sut.LobbyExited += _ => sessionCallsAtEvent = _sessionExitedCalls;

            _sut.NotifyHostLeft();

            Assert.AreEqual(1, sessionCallsAtEvent);
        }

        [Test]
        public void 퇴장은_한_번만_알린다()
        {
            JoinPlayers(3);
            var exits = 0;
            _sut.LobbyExited += _ => exits++;

            _sut.NotifyHostLeft();
            _sut.NotifyDisconnected();

            Assert.AreEqual(1, exits);
            Assert.AreEqual(1, _sessionExitedCalls);
        }

        [Test]
        public void 이탈_통보를_받아도_세션을_다시_닫지_않는다()
        {
            // 세션을 닫는 것은 나가는 본인의 몫이다(RequestLeaveLobby).
            // Host 가 통보를 받고 또 닫으면 자기 이탈에서 세션 종료가 두 번 불린다.
            JoinPlayers(3);

            _sut.HandleRequest(Host, LobbyRequestKind.LeaveLobby, RolePreference.Thief, false);
            _sut.HandleRequest(new PlayerId(2), LobbyRequestKind.LeaveLobby, RolePreference.Thief, false);

            Assert.AreEqual(0, _leaveSessionCalls);
        }

        [Test]
        public void 방장도_이탈하면_목록에서_빠진다()
        {
            // 방장이라고 목록 처리가 달라지지 않는다. 방장 교체를 하지 않으므로
            // 남은 사람들은 백엔드에서 NotifyHostLeft 를 따로 받는다.
            JoinPlayers(3);

            _sut.HandleRequest(Host, LobbyRequestKind.LeaveLobby, RolePreference.Thief, false);

            Assert.AreEqual(2, _sut.Players.Count);
        }

        [Test]
        public void 남은_사람_입장에서는_이탈자가_목록에서만_빠진다()
        {
            // Host 관점. 남은 사람의 로비는 유지된다.
            JoinPlayers(3);
            var exits = 0;
            _sut.LobbyExited += _ => exits++;

            _sut.HandleRequest(new PlayerId(2), LobbyRequestKind.LeaveLobby, RolePreference.Thief, false);

            Assert.AreEqual(2, _sut.Players.Count);
            Assert.AreEqual(0, exits, "남은 사람의 로비는 유지된다");
        }

        [Test]
        public void 이탈을_요청한_본인은_곧바로_로비에서_빠져나온다()
        {
            // 이탈자 관점. Host 응답을 기다리면, 응답이 오지 않을 때 로비에 갇힌다.
            // 세션을 풀지 않으면 그 뒤로 방 생성·참가가 영구히 막힌다.
            JoinPlayers(3);
            LobbyExitReason? reason = null;
            _sut.LobbyExited += r => reason = r;

            _sut.RequestLeaveLobby();

            Assert.AreEqual(LobbyExitReason.SelfLeft, reason);
            Assert.AreEqual(1, _sessionExitedCalls, "세션이 풀려야 다시 방을 만들 수 있다");
            Assert.AreEqual(1, _leaveSessionCalls);
        }

        [Test]
        public void 이탈은_요청을_보내고_세션도_닫는다()
        {
            // 요청은 도착하면 즉시 반영되고, 도착하지 않으면 끊김 감지가 대신 처리한다.
            // 둘 중 하나만 두면 각각 다른 구멍이 남는다 (팀장 지시, 2026-08-26).
            JoinPlayers(3);

            _sut.RequestLeaveLobby();

            CollectionAssert.AreEqual(new[] { LobbyRequestKind.LeaveLobby }, _backend.Requests);
            Assert.AreEqual(1, _leaveSessionCalls);
        }

        [Test]
        public void 이탈을_연타해도_세션은_한_번만_닫는다()
        {
            // 첫 호출로 이미 종료된 러너를 두 번째 호출이 다시 건드린다.
            JoinPlayers(3);
            var exits = 0;
            _sut.LobbyExited += _ => exits++;

            _sut.RequestLeaveLobby();
            _sut.RequestLeaveLobby();
            _sut.RequestLeaveLobby();

            Assert.AreEqual(1, _leaveSessionCalls);
            Assert.AreEqual(1, exits);
        }

        [Test]
        public void 클라이언트에서는_로비_진입이_받은_목록을_지우지_않는다()
        {
            // NotifyLobbyOpened 와 복제 중 어느 것이 먼저 올지 이 계층은 보장할 수 없다.
            // 복제가 먼저 왔는데 지워버리면, 아무도 상태를 바꾸지 않는 동안 빈 로비가 계속 보인다.
            _backend.IsHost = false;
            _sut.ApplyPlayers(new List<LobbyPlayerState>
            {
                LobbyPlayerState.Joined(Host, "P1", 0),
                LobbyPlayerState.Joined(new PlayerId(2), "P2", 1)
            });

            _sut.NotifyLobbyOpened("A2B3C4", "새 방", Host);

            Assert.AreEqual(2, _sut.Players.Count, "받은 목록이 지워지면 안 된다");
            Assert.AreEqual("A2B3C4", _sut.Room.RoomCode);
        }

        // ─── 재입장 ─────────────────────────────────────────────

        [Test]
        public void 다시_로비에_들어오면_지난_로비의_흔적이_지워진다()
        {
            JoinPlayers(3);
            _sut.NotifyHostLeft();

            _sut.NotifyLobbyOpened("A2B3C4", "새 방", Host);

            Assert.AreEqual(0, _sut.Players.Count, "이전 참가자가 남으면 안 된다");
            Assert.AreEqual("A2B3C4", _sut.Room.RoomCode);
            Assert.AreEqual(LobbyPhase.Waiting, _sut.Room.Phase);
        }

        [Test]
        public void 두_번째_로비에서도_퇴장이_통보된다()
        {
            // _hasExited 를 되돌리지 않으면 두 번째 로비의 퇴장이 조용히 삼켜지고
            // 세션이 "로비 안"으로 남아 방 생성·참가가 영구히 막힌다.
            JoinPlayers(3);
            _sut.NotifyHostLeft();

            _sut.NotifyLobbyOpened("A2B3C4", "새 방", Host);
            JoinPlayers(2);

            var exits = 0;
            _sut.LobbyExited += _ => exits++;

            _sut.NotifyHostLeft();

            Assert.AreEqual(1, exits);
            Assert.AreEqual(2, _sessionExitedCalls, "두 번 모두 세션이 풀려야 한다");
        }

        [Test]
        public void 재입장해도_StableOrder는_지난_로비와_겹치지_않는다()
        {
            JoinPlayers(3);
            var before = new HashSet<int>();

            for (var i = 0; i < _sut.Players.Count; i++) { before.Add(_sut.Players[i].StableOrder); }

            _sut.NotifyHostLeft();
            _sut.NotifyLobbyOpened("A2B3C4", "새 방", Host);
            JoinPlayers(2);

            for (var i = 0; i < _sut.Players.Count; i++)
            {
                Assert.IsFalse(before.Contains(_sut.Players[i].StableOrder), "지난 로비 값과 겹쳤다");
            }
        }

        // ─── 생성자 방어 ────────────────────────────────────────

        /// <summary>
        /// 다섯 인자 모두 필수다.
        ///
        /// <b>뒤의 두 통로도 검사한다</b> (S15P21E101-126). 선택 인자로 두면 빠뜨려도
        /// 컴파일과 테스트가 통과하는데, 나가기만 조용히 반쪽이 된다 — 예외 없이
        /// 세션이 남고 화면만 메인 메뉴로 간다. 그 상태를 2피어로 실측했다.
        ///
        /// 인자 이름까지 확인한다. 이름을 안 보면 「어느 것이 null 이어도 던지니까
        /// 통과」가 되어, 정작 검사가 빠진 자리를 못 잡는다.
        /// </summary>
        [Test]
        public void 생성자_인자가_null이면_예외를_던진다()
        {
            var policy = new PreferenceRandomRoleAssignment(_ => 0);
            System.Action notify = () => { };
            System.Action leave = () => { };
            System.Action<bool> setOpen = _ => { };

            Assert.That(
                () => new LobbyCoordinator(null, policy, _clock.Read, notify, leave, setOpen),
                Throws.ArgumentNullException.With.Property("ParamName").EqualTo("backend"));
            Assert.That(
                () => new LobbyCoordinator(_backend, null, _clock.Read, notify, leave, setOpen),
                Throws.ArgumentNullException.With.Property("ParamName").EqualTo("rolePolicy"));
            Assert.That(
                () => new LobbyCoordinator(_backend, policy, null, notify, leave, setOpen),
                Throws.ArgumentNullException.With.Property("ParamName").EqualTo("now"));
            Assert.That(
                () => new LobbyCoordinator(_backend, policy, _clock.Read, null, leave, setOpen),
                Throws.ArgumentNullException.With.Property("ParamName").EqualTo("notifySessionExited"));
            Assert.That(
                () => new LobbyCoordinator(_backend, policy, _clock.Read, notify, null, setOpen),
                Throws.ArgumentNullException.With.Property("ParamName").EqualTo("leaveSession"));

            // ★ 접수 통로도 필수다 (S15P21E101-459). 빠뜨리면 카운트다운 시작에서 터진다.
            Assert.That(
                () => new LobbyCoordinator(_backend, policy, _clock.Read, notify, leave, null),
                Throws.ArgumentNullException.With.Property("ParamName").EqualTo("setSessionOpen"));
        }
    }
}
