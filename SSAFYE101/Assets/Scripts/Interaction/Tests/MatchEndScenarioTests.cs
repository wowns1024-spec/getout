using System;
using System.Collections.Generic;
using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    // 종료 판정을 실제 탈출 규칙(하수구·자동차)·돈보따리·속박과 함께 굴리는 조합 시나리오.
    // 여기서 확인하려는 것은 개별 판정이 아니라 순서다 — 탈출이 먼저 확정되고,
    // 그다음에 탈출로가 소진되고, 그제서야 맵에 남은 도둑이 체포된다.
    public class MatchEndScenarioTests
    {
        private const int ThiefA = 1;
        private const int ThiefB = 2;
        private const int ThiefC = 3;
        private const int ThiefD = 4;

        private static readonly int[] Roster = { ThiefA, ThiefB, ThiefC, ThiefD };

        private RestraintLedger _restraints;
        private MoneyBagLedger _bag;
        private CarSeats _seats;
        private EscapeTimeWindow _window;
        private MatchResolution _match;

        [SetUp]
        public void SetUp()
        {
            _restraints = new RestraintLedger();
            _bag = new MoneyBagLedger(_restraints, MoneyBagLedgerTests.Settings());
            _seats = new CarSeats(new CarEscapeSettings(holdSeconds: 2f, maxInteractDistance: 3f, seatCapacity: 4));
            _window = new EscapeTimeWindow(opensAtSeconds: 300f, closesAtSeconds: 360f);
            _match = new MatchResolution(Roster, _bag, _restraints);
        }

        private static ActorSnapshot Thief(int actorId, float atSeconds = 330f) =>
            new ActorSnapshot(actorId, PlayerRole.Thief, 1f, true, IncapacitationKind.None, atSeconds);

        // 자동차를 실제로 출발시키고 그 결과를 종료 판정에 넘긴다.
        private EscapeResolution DepartCar(params int[] occupants)
        {
            for (int i = 0; i < occupants.Length; i++)
            {
                Assert.That(_seats.TryBoard(Thief(occupants[i])).Allowed, Is.True);
            }
            var rule = new CarDepartureRule(_seats, _window);
            Assert.That(rule.TryMarkDeparted(Thief(occupants[0]), out IReadOnlyList<int> departed), Is.True);
            return _match.ResolveCarDeparture(departed);
        }

        // 하수구를 실제로 사용하고 그 결과를 종료 판정에 넘긴다.
        private EscapeResolution EscapeThroughSewer(int actorId)
        {
            var rule = new SewerEscapeRule(new SewerEscapeSettings(2f, 3f), _window);
            Assert.That(rule.CanBegin(Thief(actorId)).Allowed, Is.True);
            rule.MarkUsed();
            return _match.ResolveSewerEscape(actorId);
        }

        // 이 티켓의 이유 자체 — "A 탈출, D만 체포".
        // 마지막 탈출로를 쓴 도둑이 같은 틱의 자동 체포에 쓸려가지 않아야 한다.
        [Test]
        public void LastRouteEscape_EscapeeIsNotArrestedWithTheRest()
        {
            DepartCar(ThiefB, ThiefC);

            EscapeResolution resolution = EscapeThroughSewer(ThiefA);

            Assert.That(resolution.MatchEnded, Is.True);
            Assert.That(resolution.EndReason, Is.EqualTo(MatchEndReason.EscapeRoutesExhausted));
            Assert.That(_match.GetOutcome(ThiefA), Is.EqualTo(PersonalOutcome.Escaped));
            Assert.That(_match.GetOutcome(ThiefB), Is.EqualTo(PersonalOutcome.Escaped));
            Assert.That(_match.GetOutcome(ThiefC), Is.EqualTo(PersonalOutcome.Escaped));
            // 맵에 남아 있던 것은 D 하나뿐이다.
            Assert.That(_match.GetOutcome(ThiefD), Is.EqualTo(PersonalOutcome.Arrested));
            // 아무도 돈보따리를 들고 나가지 않았으므로 집주인 승리다.
            Assert.That(_match.HomeownerWins, Is.True);
        }

        // 마지막 탈출로를 쓴 도둑이 돈보따리를 들고 있었다면 승리이고, 집주인은 패배다.
        [Test]
        public void LastRouteEscape_WithMoneyBag_EscapeeWinsAndHomeownerLoses()
        {
            _bag.ReleaseFromSafe();
            Assert.That(_bag.TryPickUp(Thief(ThiefA)).Allowed, Is.True);
            DepartCar(ThiefB);

            EscapeResolution resolution = EscapeThroughSewer(ThiefA);

            Assert.That(resolution.MoneyBagExtracted, Is.True);
            Assert.That(_match.GetOutcome(ThiefA), Is.EqualTo(PersonalOutcome.Victory));
            Assert.That(_match.GetOutcome(ThiefB), Is.EqualTo(PersonalOutcome.Escaped));
            Assert.That(_match.GetOutcome(ThiefC), Is.EqualTo(PersonalOutcome.Arrested));
            Assert.That(_match.GetOutcome(ThiefD), Is.EqualTo(PersonalOutcome.Arrested));
            Assert.That(_match.HomeownerWins, Is.False);
        }

        // "탈출 경로가 남아 있더라도 모든 도둑의 탈출·체포 결과가 이미 확정되면
        //  남은 시간을 기다리지 않고 경기를 종료한다."
        [Test]
        public void AllThievesAboard_EndsEarly_WithSewerStillUnused()
        {
            EscapeResolution resolution = DepartCar(ThiefA, ThiefB, ThiefC, ThiefD);

            Assert.That(resolution.EndReason, Is.EqualTo(MatchEndReason.AllOutcomesSettled));
            Assert.That(_match.IsRouteSpent(EscapeRoute.Sewer), Is.False);
            Assert.That(_match.RemainingThiefCount, Is.EqualTo(0));
        }

        // 마지막 탈출이 두 번째 탈출로를 소진하면서 동시에 전원의 결과를 확정하면,
        // 아무도 체포되지 않았으므로 종료 이유는 자동 체포가 아니라 전원 결과 확정이다.
        [Test]
        public void LastRouteEscape_TakingEveryoneLeft_ReportsAllOutcomesSettled()
        {
            EscapeThroughSewer(ThiefA);

            EscapeResolution resolution = DepartCar(ThiefB, ThiefC, ThiefD);

            Assert.That(resolution.EndReason, Is.EqualTo(MatchEndReason.AllOutcomesSettled));
            Assert.That(_match.IsRouteSpent(EscapeRoute.Car), Is.True);
            Assert.That(_match.IsRouteSpent(EscapeRoute.Sewer), Is.True);
            foreach (int actorId in Roster)
            {
                Assert.That(_match.GetOutcome(actorId), Is.EqualTo(PersonalOutcome.Escaped));
            }
        }

        // "돈보따리가 반출되지 않았고 남은 도둑 전원이 속박되어 구조 가능한 자유 도둑이
        //  없다면 집주인 승리로 즉시 종료한다."
        [Test]
        public void AllRemainingRestrained_WithoutExtraction_EndsWithHomeownerWin()
        {
            // 마지막 한 명이 묶이기 전까지는 구조 가능한 자유 도둑이 남아 있다.
            _restraints.Restrain(ThiefA);
            _restraints.Restrain(ThiefB);
            _restraints.Restrain(ThiefC);
            Assert.That(_match.EvaluateEnd(), Is.EqualTo(MatchEndReason.None));

            _restraints.Restrain(ThiefD);

            Assert.That(_match.EvaluateEnd(), Is.EqualTo(MatchEndReason.AllThievesRestrained));
            Assert.That(_match.HomeownerWins, Is.True);
            foreach (int actorId in Roster)
            {
                Assert.That(_match.GetOutcome(actorId), Is.EqualTo(PersonalOutcome.Arrested));
            }
        }

        // "이미 돈보따리가 반출되었다면 집주인의 패배는 유지하고 속박된 도둑의 개인
        //  결과만 체포됨으로 처리한다."
        [Test]
        public void AllRemainingRestrained_AfterExtraction_KeepsHomeownerDefeat()
        {
            _bag.ReleaseFromSafe();
            Assert.That(_bag.TryPickUp(Thief(ThiefA)).Allowed, Is.True);
            EscapeThroughSewer(ThiefA);

            _restraints.Restrain(ThiefB);
            _restraints.Restrain(ThiefC);
            _restraints.Restrain(ThiefD);

            Assert.That(_match.EvaluateEnd(), Is.EqualTo(MatchEndReason.AllThievesRestrained));
            Assert.That(_match.GetOutcome(ThiefA), Is.EqualTo(PersonalOutcome.Victory));
            Assert.That(_match.GetOutcome(ThiefB), Is.EqualTo(PersonalOutcome.Arrested));
            Assert.That(_match.HomeownerWins, Is.False);
        }

        // 조기 종료가 확정된 뒤의 구조는 판을 다시 열지 못한다 — 확정된 결과는 뒤집히지 않는다.
        [Test]
        public void RescueAfterEarlyEnd_DoesNotReopenTheMatch()
        {
            _restraints.Restrain(ThiefA);
            _restraints.Restrain(ThiefB);
            _restraints.Restrain(ThiefC);
            _restraints.Restrain(ThiefD);
            Assert.That(_match.EvaluateEnd(), Is.EqualTo(MatchEndReason.AllThievesRestrained));

            // 한 발 늦은 구조는 이미 확정된 결과를 되돌리지 못한다.
            _restraints.Release(ThiefD);
            Assert.That(_match.EvaluateEnd(), Is.EqualTo(MatchEndReason.AllThievesRestrained));
            Assert.That(_match.GetOutcome(ThiefD), Is.EqualTo(PersonalOutcome.Arrested));
        }

        // 경찰 도착: "경찰 도착 시 속박된 도둑은 체포됨으로 처리한다" —
        // 이미 탈출한 도둑의 결과는 그대로 남는다.
        [Test]
        public void PoliceArrival_KeepsEarlierEscapes_AndArrestsTheRest()
        {
            DepartCar(ThiefA, ThiefB);
            _restraints.Restrain(ThiefC);

            Assert.That(_match.ResolvePoliceArrival(), Is.EqualTo(MatchEndReason.PoliceArrived));
            Assert.That(_match.GetOutcome(ThiefA), Is.EqualTo(PersonalOutcome.Escaped));
            Assert.That(_match.GetOutcome(ThiefB), Is.EqualTo(PersonalOutcome.Escaped));
            Assert.That(_match.GetOutcome(ThiefC), Is.EqualTo(PersonalOutcome.Arrested));
            Assert.That(_match.GetOutcome(ThiefD), Is.EqualTo(PersonalOutcome.Arrested));
            Assert.That(_match.HomeownerWins, Is.True);
        }

        // "완료 시각이 6분 경찰 도착 시각과 같거나 빠를 때만 성공" — 정각 완료는 성공이므로
        // 같은 틱이면 탈출 처리가 경찰 도착보다 먼저 와야 한다. 순서를 뒤집은 호출은 막힌다.
        [Test]
        public void EscapeAtDeadline_MustBeResolvedBeforePoliceArrival()
        {
            var rule = new SewerEscapeRule(new SewerEscapeSettings(2f, 3f), _window);
            ActorSnapshot atDeadline = Thief(ThiefA, atSeconds: 360f);
            Assert.That(rule.CanContinue(atDeadline).Allowed, Is.True);

            rule.MarkUsed();
            EscapeResolution resolution = _match.ResolveSewerEscape(ThiefA);
            Assert.That(resolution.Outcome, Is.EqualTo(PersonalOutcome.Escaped));

            Assert.That(_match.ResolvePoliceArrival(), Is.EqualTo(MatchEndReason.PoliceArrived));
            Assert.That(_match.GetOutcome(ThiefA), Is.EqualTo(PersonalOutcome.Escaped));

            Assert.Throws<InvalidOperationException>(() => _match.ResolveSewerEscape(ThiefB));
        }

        // 하수구 홀드 도중 연결이 끊긴 도둑의 완료 통보가 뒤늦게 들어와도 하수구는
        // 소모되지 않는다 — "예약자의 상호작용이 취소되면 하수구를 소모하지 않고 다른
        // 도둑이 즉시 예약할 수 있다".
        [Test]
        public void LateSewerCompletion_ByDisconnectedThief_DoesNotConsumeTheSewer()
        {
            _bag.ReleaseFromSafe();
            Assert.That(_bag.TryPickUp(Thief(ThiefA)).Allowed, Is.True);
            Assert.That(_match.ResolveDisconnect(ThiefA), Is.EqualTo(MatchEndReason.None));

            EscapeResolution late = _match.ResolveSewerEscape(ThiefA);

            Assert.That(late.Settled, Is.False);
            Assert.That(_bag.IsExtracted, Is.False);
            Assert.That(_match.IsRouteSpent(EscapeRoute.Sewer), Is.False);

            // 떨어진 돈보따리를 주운 다른 도둑이 같은 하수구로 나간다.
            Assert.That(_bag.TryPickUp(Thief(ThiefB)).Allowed, Is.True);
            Assert.That(EscapeThroughSewer(ThiefB).Outcome, Is.EqualTo(PersonalOutcome.Victory));
        }

        // 운반자가 이탈하면 돈보따리는 바닥에 남는다 — 반출도 아니고 사라지지도 않는다.
        // 남은 도둑이 그것을 주워 나가면 집주인은 패배한다.
        [Test]
        public void CarrierDisconnects_BagStaysInPlay()
        {
            _bag.ReleaseFromSafe();
            Assert.That(_bag.TryPickUp(Thief(ThiefA)).Allowed, Is.True);

            Assert.That(_match.ResolveDisconnect(ThiefA), Is.EqualTo(MatchEndReason.None));
            Assert.That(_match.GetOutcome(ThiefA), Is.EqualTo(PersonalOutcome.Disconnected));
            Assert.That(_bag.Location, Is.EqualTo(MoneyBagLocation.OnGround));

            Assert.That(_bag.TryPickUp(Thief(ThiefB)).Allowed, Is.True);
            EscapeResolution resolution = EscapeThroughSewer(ThiefB);

            Assert.That(resolution.Outcome, Is.EqualTo(PersonalOutcome.Victory));
            Assert.That(_match.ResolvePoliceArrival(), Is.EqualTo(MatchEndReason.PoliceArrived));
            Assert.That(_match.HomeownerWins, Is.False);
        }
    }
}
