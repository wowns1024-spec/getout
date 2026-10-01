using System.Collections.Generic;
using NUnit.Framework;
using GetOut.Core;
using GetOut.Network;
using GetOut.Interaction.Network;

namespace GetOut.Interaction.Tests
{
    // 결과 조립기 — 네 단계 순서·거절 사유별 다음 행동·재시도 간격의 단위 검증.
    // 게시 표면은 둘로 세운다: 사유를 대본대로 돌려주는 가짜, 그리고 Network 의 실제 MatchResultStore 를 뒤에 둔 것
    // (조립한 스냅샷이 저쪽 완전성 검사를 실제로 통과하는지까지 본다).
    public class MatchResultAssemblerTests
    {
        private const int Homeowner = 10;
        private const int ThiefA = 21;
        private const int ThiefB = 22;
        private const int MatchNumber = 7777;

        // ----- 원천 가짜 -----
        private class FakeSource : IMatchResultSource
        {
            public int? Stamped = MatchNumber;
            public Queue<int?> StampedSequence;           // 있으면 호출마다 하나씩 꺼낸다(③ 검증용)
            public MatchEndReason EndReason { get; set; } = MatchEndReason.PoliceArrived;
            public bool HomeownerWon { get; set; } = true;
            public List<int> Thieves = new List<int> { ThiefA, ThiefB };
            public Dictionary<int, PersonalOutcome> Outcomes = new Dictionary<int, PersonalOutcome>
            {
                { ThiefA, PersonalOutcome.Arrested }, { ThiefB, PersonalOutcome.Escaped },
            };

            public bool TryGetMatchId(out int networkValue)
            {
                int? v = StampedSequence != null && StampedSequence.Count > 0 ? StampedSequence.Dequeue() : Stamped;
                networkValue = v ?? 0;
                return v.HasValue;
            }
            public int ThiefCount => Thieves.Count;
            public bool TryGetThiefActorId(int index, out int actorId)
            {
                if (index < 0 || index >= Thieves.Count) { actorId = 0; return false; }
                actorId = Thieves[index]; return true;
            }
            public bool TryGetOutcome(int actorId, out PersonalOutcome outcome) => Outcomes.TryGetValue(actorId, out outcome);
        }

        private sealed class StatisticsSource : FakeSource, IMatchRestraintStatisticsSource
        {
            public int HomeownerRestrainCount => 7;
            public bool Missing, ChangeMatch;
            public bool TryGetRestraintStatistics(int actorId, out int restrainedCount, out int rescueCount, out bool restrainedAtEnd)
            {
                restrainedCount = actorId == ThiefA ? 2 : 5;
                rescueCount = actorId == ThiefA ? 3 : 0;
                restrainedAtEnd = actorId == ThiefA;
                if (ChangeMatch) { Stamped = MatchNumber + 1; }
                return !Missing;
            }
        }

        [Test]
        public void ReplicatedStatisticsArePublishedWithTheirMatch()
        {
            var source = new StatisticsSource();
            var assembler = new MatchResultAssembler(source, _surface, 0);
            assembler.Tick(0);
            Assert.AreEqual(MatchResultAssembler.Phase.Published, assembler.State);
            var stats = _surface.Publisher.Last.RestraintStatistics;
            Assert.AreEqual(7, stats.HomeownerRestrainCount);
            Assert.AreEqual(2, stats.Thieves[0].RestrainedCount);
            Assert.AreEqual(3, stats.Thieves[0].RescueCount);
            Assert.IsTrue(stats.Thieves[0].RestrainedAtEnd);
            Assert.AreEqual(new PlayerId(ThiefB), stats.Thieves[1].Id);
        }

        [Test]
        public void MissingStatisticsRetryInsteadOfPublishingZero()
        {
            var source = new StatisticsSource { Missing = true };
            var assembler = new MatchResultAssembler(source, _surface, 0);
            assembler.Tick(0);
            Assert.AreEqual(0, _surface.Publisher.Publishes);
            source.Missing = false;
            assembler.Tick(1);
            Assert.AreEqual(1, _surface.Publisher.Publishes);
        }

        [Test]
        public void MatchChangeWhileReadingStatisticsDiscardsAssembly()
        {
            var assembler = new MatchResultAssembler(new StatisticsSource { ChangeMatch = true }, _surface, 0);
            assembler.Tick(0);
            Assert.AreEqual(0, _surface.Publisher.Publishes);
        }

        [Test]
        public void LegacySourceKeepsStatisticsUnavailable()
        {
            new MatchResultAssembler(new FakeSource(), _surface, 0).Tick(0);
            Assert.IsNull(_surface.Publisher.Last.RestraintStatistics);
        }

        // ----- 표면 가짜: 대본대로 -----
        private sealed class ScriptedPublisher : IMatchResultPublisher
        {
            public readonly Queue<MatchResultRejected?> Script = new Queue<MatchResultRejected?>(); // null = 성공
            public int Publishes; public int Releases; public MatchResultSnapshot Last;
            public bool TryPublish(in MatchResultSnapshot snapshot, out MatchResultRejected rejection)
            {
                Publishes++; Last = snapshot;
                MatchResultRejected? r = Script.Count > 0 ? Script.Dequeue() : null;
                rejection = r ?? default;
                return r == null;
            }
            public void Release() => Releases++;
        }

        private sealed class FakeSurface : IMatchResultSurface
        {
            public MatchId Current = MatchId.FromNetworkValue(MatchNumber);
            public bool CurrentReadable = true;
            public MatchResultRegisterRejected? RegisterRejection;   // null = 등록 성공
            public int Registers;
            public ScriptedPublisher Publisher = new ScriptedPublisher();
            public IReadOnlyList<MatchParticipant> Participants = Roster(selfId: Homeowner);

            public bool TryGetCurrentMatchId(out MatchId matchId) { matchId = CurrentReadable ? Current : MatchId.None; return CurrentReadable; }
            public bool TryGetParticipants(MatchId matchId, out IReadOnlyList<MatchParticipant> participants)
            {
                participants = System.Array.Empty<MatchParticipant>();
                if (!CurrentReadable || matchId != Current) { return false; }
                participants = Participants; return true;
            }
            public bool TryRegisterPublisher(out IMatchResultPublisher publisher, out MatchResultRegisterRejected rejection)
            {
                Registers++;
                if (RegisterRejection.HasValue) { publisher = null; rejection = RegisterRejection.Value; return false; }
                publisher = Publisher; rejection = default; return true;
            }
        }

        // ----- 표면: Network 의 실제 저장소를 뒤에 둔 것 -----
        private sealed class StoreSurface : IMatchResultSurface
        {
            public readonly MatchResultStore Store = new MatchResultStore();
            public MatchId Current = MatchId.FromNetworkValue(MatchNumber);
            public IReadOnlyList<MatchParticipant> Participants = Roster(selfId: ThiefA);
            private object _active;
            public int SettledEvents;

            public StoreSurface() { Store.OnMatchBegan(Current); }
            public bool TryGetCurrentMatchId(out MatchId matchId) { matchId = Current; return Current.IsValid; }
            public bool TryGetParticipants(MatchId matchId, out IReadOnlyList<MatchParticipant> participants)
            {
                participants = matchId == Current ? Participants : System.Array.Empty<MatchParticipant>();
                return matchId == Current;
            }
            public bool TryRegisterPublisher(out IMatchResultPublisher publisher, out MatchResultRegisterRejected rejection)
            {
                if (_active != null) { publisher = null; rejection = MatchResultRegisterRejected.AlreadyRegistered; return false; }
                var handle = new Handle(this); _active = handle; publisher = handle; rejection = default; return true;
            }
            private sealed class Handle : IMatchResultPublisher
            {
                private readonly StoreSurface _o; public Handle(StoreSurface o) { _o = o; }
                public bool TryPublish(in MatchResultSnapshot snapshot, out MatchResultRejected rejection)
                {
                    bool ok = _o.Store.EvaluatePublish(true, ReferenceEquals(_o._active, this), _o.Current, in snapshot, out rejection, out bool isNew, out _);
                    if (ok && isNew) { _o.Store.Settle(snapshot); _o.SettledEvents++; }
                    return ok;
                }
                public void Release() { if (ReferenceEquals(_o._active, this)) { _o._active = null; } }
            }
        }

        private static IReadOnlyList<MatchParticipant> Roster(int selfId) => new[]
        {
            new MatchParticipant(new PlayerId(Homeowner), "집주인", isHost: true, isSelf: selfId == Homeowner, FinalRole.Homeowner),
            new MatchParticipant(new PlayerId(ThiefA), "도둑A", isHost: false, isSelf: selfId == ThiefA, FinalRole.Thief),
            new MatchParticipant(new PlayerId(ThiefB), "도둑B", isHost: false, isSelf: selfId == ThiefB, FinalRole.Thief),
        };

        private FakeSource _source;
        private FakeSurface _surface;

        [SetUp]
        public void SetUp()
        {
            _source = new FakeSource();
            _surface = new FakeSurface();
        }

        private MatchResultAssembler NewAssembler(double interval = 0d) => new MatchResultAssembler(_source, _surface, interval);

        [Test]
        public void 종료_전에는_등록도_게시도_하지_않는다()
        {
            _source.EndReason = MatchEndReason.None;
            var a = NewAssembler();
            a.Tick(0); a.Tick(1);
            Assert.AreEqual(0, _surface.Registers);
            Assert.AreEqual(0, a.PublishAttempts);
            Assert.AreEqual(MatchResultAssembler.Phase.Pending, a.State);
        }

        [Test]
        public void 정상이면_한_틱에_등록하고_조립해_게시하고_핸들을_놓는다()
        {
            var a = NewAssembler();
            a.Tick(0);
            Assert.AreEqual(MatchResultAssembler.Phase.Published, a.State);
            Assert.AreEqual(1, _surface.Registers);
            Assert.AreEqual(1, _surface.Publisher.Publishes);
            Assert.AreEqual(1, _surface.Publisher.Releases);
            MatchResultSnapshot s = _surface.Publisher.Last;
            Assert.AreEqual(MatchId.FromNetworkValue(MatchNumber), s.MatchId);
            Assert.AreEqual(MatchEndReason.PoliceArrived, s.EndReason);
            Assert.IsTrue(s.HomeownerWins);
            Assert.AreEqual(3, s.Participants.Count);
            Assert.AreEqual(2, s.ThiefOutcomes.Count);
            Assert.AreEqual(new PlayerId(ThiefA), s.ThiefOutcomes[0].Id, "결과 순서는 명부 색인 순서다");
            Assert.AreEqual(PersonalOutcome.Arrested, s.ThiefOutcomes[0].Outcome);
            Assert.AreEqual(PersonalOutcome.Escaped, s.ThiefOutcomes[1].Outcome);
        }

        [Test]
        public void 게시한_뒤에는_틱을_더_불러도_아무것도_안_한다()
        {
            var a = NewAssembler();
            a.Tick(0); a.Tick(1); a.Tick(2);
            Assert.AreEqual(1, _surface.Publisher.Publishes);
            Assert.AreEqual(1, _surface.Registers);
        }

        [Test]
        public void 조립한_스냅샷은_Network_완전성_검사를_통과해_확정된다()
        {
            var store = new StoreSurface();
            var a = new MatchResultAssembler(_source, store, 0d);
            a.Tick(0);
            Assert.AreEqual(MatchResultAssembler.Phase.Published, a.State);
            Assert.IsTrue(store.Store.HasSettled);
            Assert.AreEqual(1, store.SettledEvents);
            Assert.IsTrue(store.Store.TryGetCurrent(true, store.Current, out MatchResultSnapshot got, out _));
            Assert.AreEqual(MatchId.FromNetworkValue(MatchNumber), got.MatchId);
        }

        [Test]
        public void 미확정_결과가_섞이면_Network가_Incomplete로_거절하고_확정되면_통과한다()
        {
            _source.Outcomes[ThiefB] = PersonalOutcome.Undetermined;
            var store = new StoreSurface();
            var a = new MatchResultAssembler(_source, store, 0d);
            a.Tick(0);
            Assert.AreEqual(MatchResultAssembler.Phase.Pending, a.State, "Incomplete 는 재시도 사유다");
            Assert.IsFalse(store.Store.HasSettled);
            _source.Outcomes[ThiefB] = PersonalOutcome.Arrested; // 복제가 도착했다
            a.Tick(1);
            Assert.AreEqual(MatchResultAssembler.Phase.Published, a.State);
            Assert.IsTrue(store.Store.HasSettled);
            Assert.AreEqual(2, a.PublishAttempts);
        }

        [Test]
        public void 등록이_번호없음으로_거절되면_다음_간격에_다시_등록한다()
        {
            _surface.RegisterRejection = MatchResultRegisterRejected.MatchIdNotSet;
            var a = NewAssembler();
            a.Tick(0);
            Assert.AreEqual(MatchResultAssembler.Phase.Pending, a.State);
            Assert.AreEqual(0, a.PublishAttempts);
            _surface.RegisterRejection = null;
            a.Tick(1);
            Assert.AreEqual(MatchResultAssembler.Phase.Published, a.State);
            Assert.AreEqual(2, _surface.Registers);
        }

        [TestCase(MatchResultRegisterRejected.AlreadyRegistered)]
        [TestCase(MatchResultRegisterRejected.ProvisionClosed)]
        [TestCase(MatchResultRegisterRejected.NoSession)]
        public void 등록_중단_사유는_그_자리에서_멈춘다(MatchResultRegisterRejected rejection)
        {
            _surface.RegisterRejection = rejection;
            var a = NewAssembler();
            a.Tick(0); a.Tick(1);
            Assert.AreEqual(MatchResultAssembler.Phase.Aborted, a.State);
            Assert.AreEqual(1, _surface.Registers, "중단 뒤 재등록하지 않는다");
            StringAssert.Contains(rejection.ToString(), a.AbortReason);
        }

        [Test]
        public void 명부에_번호가_안_찍혔으면_게시하지_않고_기다린다()
        {
            _source.Stamped = null;
            var a = NewAssembler();
            a.Tick(0);
            Assert.AreEqual(MatchResultAssembler.Phase.Pending, a.State);
            Assert.AreEqual(0, a.PublishAttempts);
            _source.Stamped = MatchNumber;
            a.Tick(1);
            Assert.AreEqual(MatchResultAssembler.Phase.Published, a.State);
        }

        // ③ — 읽는 도중 번호가 갈리면 그 조립을 버린다.
        [Test]
        public void 읽는_도중_번호가_갈리면_버리고_다음_틱에_다시_한다()
        {
            _surface.Current = MatchId.FromNetworkValue(8888);
            _source.StampedSequence = new Queue<int?>(new int?[] { 8888, 7777 }); // ①은 8888, ③에서 7777
            var a = NewAssembler();
            a.Tick(0);
            Assert.AreEqual(0, a.PublishAttempts, "갈린 조립은 올리지 않는다");
            Assert.AreEqual(MatchResultAssembler.Phase.Pending, a.State);
            _source.Stamped = 8888;
            a.Tick(1);
            Assert.AreEqual(MatchResultAssembler.Phase.Published, a.State);
        }

        // ④ — 시작 전부터 다른 경기였으면 중단.
        [Test]
        public void 명부_번호가_현재_경기와_다르면_중단한다()
        {
            _surface.Current = MatchId.FromNetworkValue(9999);
            var a = NewAssembler();
            a.Tick(0);
            Assert.AreEqual(MatchResultAssembler.Phase.Aborted, a.State);
            Assert.AreEqual(0, a.PublishAttempts);
            Assert.AreEqual(1, _surface.Publisher.Releases, "중단하면 핸들을 놓는다");
        }

        [Test]
        public void 현재_번호를_못_읽으면_다른_경기가_아니라_기다림이다()
        {
            _surface.CurrentReadable = false;
            var a = NewAssembler();
            a.Tick(0);
            Assert.AreEqual(MatchResultAssembler.Phase.Pending, a.State);
            _surface.CurrentReadable = true;
            a.Tick(1);
            Assert.AreEqual(MatchResultAssembler.Phase.Published, a.State);
        }

        [TestCase(MatchResultRejected.Incomplete)]
        [TestCase(MatchResultRejected.MatchIdNotSet)]
        public void 재시도_사유는_같은_핸들로_다시_올린다(MatchResultRejected rejection)
        {
            _surface.Publisher.Script.Enqueue(rejection);
            var a = NewAssembler();
            a.Tick(0);
            Assert.AreEqual(MatchResultAssembler.Phase.Pending, a.State);
            a.Tick(1);
            Assert.AreEqual(MatchResultAssembler.Phase.Published, a.State);
            Assert.AreEqual(2, a.PublishAttempts);
            Assert.AreEqual(1, _surface.Registers, "재등록하지 않는다");
        }

        [Test]
        public void NotRegistered면_재등록한_뒤_올린다()
        {
            _surface.Publisher.Script.Enqueue(MatchResultRejected.NotRegistered);
            var a = NewAssembler();
            a.Tick(0);
            Assert.AreEqual(MatchResultAssembler.Phase.Pending, a.State);
            Assert.AreEqual(1, _surface.Registers);
            a.Tick(1);
            Assert.AreEqual(2, _surface.Registers, "핸들이 죽었으면 새로 등록한다");
            Assert.AreEqual(MatchResultAssembler.Phase.Published, a.State);
        }

        [TestCase(MatchResultRejected.MatchIdMismatch)]
        [TestCase(MatchResultRejected.AlreadySettled)]
        [TestCase(MatchResultRejected.ProvisionClosed)]
        [TestCase(MatchResultRejected.NoSession)]
        public void 중단_사유는_그_자리에서_멈추고_핸들을_놓는다(MatchResultRejected rejection)
        {
            _surface.Publisher.Script.Enqueue(rejection);
            var a = NewAssembler();
            a.Tick(0); a.Tick(1);
            Assert.AreEqual(MatchResultAssembler.Phase.Aborted, a.State);
            Assert.AreEqual(1, a.PublishAttempts);
            Assert.AreEqual(1, _surface.Publisher.Releases);
            StringAssert.Contains(rejection.ToString(), a.AbortReason);
        }

        [Test]
        public void 재시도_간격_안에서는_다시_올리지_않는다()
        {
            _surface.Publisher.Script.Enqueue(MatchResultRejected.Incomplete);
            var a = NewAssembler(interval: 0.25);
            a.Tick(10.0);
            a.Tick(10.1);
            a.Tick(10.2);
            Assert.AreEqual(1, a.PublishAttempts, "0.25초 안에는 한 번뿐이다");
            a.Tick(10.25);
            Assert.AreEqual(2, a.PublishAttempts);
            Assert.AreEqual(MatchResultAssembler.Phase.Published, a.State);
        }

        [Test]
        public void 놓으면_핸들이_놓이고_상태는_그대로다()
        {
            _surface.Publisher.Script.Enqueue(MatchResultRejected.Incomplete);
            var a = NewAssembler();
            a.Tick(0);
            a.Release();
            a.Release();
            Assert.AreEqual(1, _surface.Publisher.Releases, "여러 번 불러도 한 번만 놓는다");
            Assert.AreEqual(MatchResultAssembler.Phase.Pending, a.State);
        }
    }
}
