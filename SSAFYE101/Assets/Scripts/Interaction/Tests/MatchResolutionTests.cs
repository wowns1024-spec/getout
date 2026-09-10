using System;
using System.Collections.Generic;
using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    // GAME_RULES 승패·결과 판정 절의 단위 검증.
    public class MatchResolutionTests
    {
        private const int ThiefA = 1;
        private const int ThiefB = 2;
        private const int ThiefC = 3;
        private const int ThiefD = 4;

        private static readonly int[] Roster = { ThiefA, ThiefB, ThiefC, ThiefD };

        private RestraintLedger _restraints;
        private MoneyBagLedger _bag;
        private MatchResolution _match;

        internal static ActorSnapshot Thief(int actorId) =>
            new ActorSnapshot(actorId, PlayerRole.Thief, 1f, true, IncapacitationKind.None, 300f);

        [SetUp]
        public void SetUp()
        {
            _restraints = new RestraintLedger();
            _bag = new MoneyBagLedger(_restraints, new MoneyBagSettings(0.5f, 2f));
            _match = new MatchResolution(Roster, _bag, _restraints);
        }

        // 돈보따리를 지정한 도둑의 손에 쥐여 준다.
        private void GiveBagTo(int actorId)
        {
            _bag.ReleaseFromSafe();
            Assert.IsTrue(_bag.TryPickUp(Thief(actorId)).Allowed);
        }

        [Test]
        public void Constructor_InvalidArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new MatchResolution(null, _bag, _restraints));
            Assert.Throws<ArgumentNullException>(() => new MatchResolution(Roster, null, _restraints));
            Assert.Throws<ArgumentNullException>(() => new MatchResolution(Roster, _bag, null));
            Assert.Throws<ArgumentException>(() => new MatchResolution(Array.Empty<int>(), _bag, _restraints));
            Assert.Throws<ArgumentException>(() => new MatchResolution(new[] { ThiefA, ThiefA }, _bag, _restraints));
        }

        [Test]
        public void FreshMatch_AllUndetermined_AndNotEnded()
        {
            Assert.AreEqual(4, _match.RemainingThiefCount);
            Assert.AreEqual(MatchEndReason.None, _match.EndReason);
            Assert.IsFalse(_match.IsEnded);
            // 반출이 없어도 종료 전에는 집주인 승리가 아직 확정되지 않았다.
            Assert.IsFalse(_match.HomeownerWins);
            Assert.IsFalse(_match.IsRouteSpent(EscapeRoute.Car));
            Assert.IsFalse(_match.IsRouteSpent(EscapeRoute.Sewer));
            foreach (int actorId in Roster)
            {
                Assert.AreEqual(PersonalOutcome.Undetermined, _match.GetOutcome(actorId));
            }
        }

        [Test]
        public void UnknownActor_IsRejected()
        {
            Assert.Throws<ArgumentException>(() => _match.GetOutcome(99));
            Assert.Throws<ArgumentException>(() => _match.ResolveSewerEscape(99));
            Assert.Throws<ArgumentOutOfRangeException>(() => _match.IsRouteSpent((EscapeRoute)99));
        }

        [Test]
        public void SewerEscape_WithMoneyBag_IsVictory()
        {
            GiveBagTo(ThiefA);

            EscapeResolution resolution = _match.ResolveSewerEscape(ThiefA);

            Assert.IsTrue(resolution.MoneyBagExtracted);
            Assert.AreEqual(PersonalOutcome.Victory, resolution.Outcome);
            Assert.AreEqual(PersonalOutcome.Victory, _match.GetOutcome(ThiefA));
            Assert.IsTrue(_bag.IsExtracted);
            Assert.IsTrue(_match.IsRouteSpent(EscapeRoute.Sewer));
            // 자동차가 남아 있고 다른 도둑도 남아 있으므로 경기는 계속된다.
            Assert.IsFalse(resolution.MatchEnded);
            Assert.AreEqual(3, _match.RemainingThiefCount);
        }

        [Test]
        public void SewerEscape_WithoutMoneyBag_IsEscapedOnly()
        {
            EscapeResolution resolution = _match.ResolveSewerEscape(ThiefA);

            Assert.IsFalse(resolution.MoneyBagExtracted);
            Assert.AreEqual(PersonalOutcome.Escaped, resolution.Outcome);
            Assert.IsFalse(_bag.IsExtracted);
        }

        [Test]
        public void CarDeparture_BagCarriedByRearPassenger_AllOccupantsWin()
        {
            // "운전자가 아닌 탑승자가 돈보따리를 들고 있어도 자동차에 돈보따리가 실린 것으로 판정한다."
            GiveBagTo(ThiefC);

            EscapeResolution resolution = _match.ResolveCarDeparture(new[] { ThiefA, ThiefB, ThiefC });

            Assert.IsTrue(resolution.MoneyBagExtracted);
            Assert.AreEqual(PersonalOutcome.Victory, resolution.Outcome);
            Assert.AreEqual(PersonalOutcome.Victory, _match.GetOutcome(ThiefA));
            Assert.AreEqual(PersonalOutcome.Victory, _match.GetOutcome(ThiefB));
            Assert.AreEqual(PersonalOutcome.Victory, _match.GetOutcome(ThiefC));
            Assert.AreEqual(PersonalOutcome.Undetermined, _match.GetOutcome(ThiefD));
            Assert.IsTrue(_match.IsRouteSpent(EscapeRoute.Car));
        }

        [Test]
        public void CarDeparture_WithoutBag_EveryoneIsEscapedOnly()
        {
            EscapeResolution resolution = _match.ResolveCarDeparture(new[] { ThiefA, ThiefB });

            Assert.AreEqual(PersonalOutcome.Escaped, resolution.Outcome);
            Assert.AreEqual(PersonalOutcome.Escaped, _match.GetOutcome(ThiefA));
            Assert.AreEqual(PersonalOutcome.Escaped, _match.GetOutcome(ThiefB));
        }

        [Test]
        public void CarDeparture_InvalidOccupantList_IsRejected()
        {
            Assert.Throws<ArgumentNullException>(() => _match.ResolveCarDeparture(null));
            Assert.Throws<ArgumentException>(() => _match.ResolveCarDeparture(Array.Empty<int>()));
            Assert.Throws<ArgumentException>(() => _match.ResolveCarDeparture(new[] { ThiefA, 99 }));
            Assert.AreEqual(4, _match.RemainingThiefCount);
            Assert.IsFalse(_match.IsRouteSpent(EscapeRoute.Car));
        }

        // 출발은 되돌릴 수 없다. 이미 결과가 확정된 탑승자(이탈 등으로 좌석에 남은 도둑)가
        // 섞여 있어도 정말로 탈출한 나머지가 미확정으로 남으면 안 된다.
        [Test]
        public void CarDeparture_SettledOccupantInList_IsSkippedNotThrown()
        {
            _match.ResolveDisconnect(ThiefA);

            _match.ResolveCarDeparture(new[] { ThiefA, ThiefB });

            Assert.AreEqual(PersonalOutcome.Disconnected, _match.GetOutcome(ThiefA));
            Assert.AreEqual(PersonalOutcome.Escaped, _match.GetOutcome(ThiefB));
            Assert.IsTrue(_match.IsRouteSpent(EscapeRoute.Car));
        }

        // 홀드 도중 연결이 끊긴 도둑이 이탈로 확정된 뒤 그 홀드가 완료되는 경로가 있다.
        // 예외로 Host를 죽이는 대신 확정 없이 돌려보내고, 하수구도 소진하지 않는다.
        [Test]
        public void SewerEscape_ByAlreadySettledThief_IsNoOp()
        {
            _match.ResolveDisconnect(ThiefA);

            EscapeResolution resolution = _match.ResolveSewerEscape(ThiefA);

            Assert.IsFalse(resolution.Settled);
            Assert.AreEqual(PersonalOutcome.Undetermined, resolution.Outcome);
            Assert.AreEqual(PersonalOutcome.Disconnected, _match.GetOutcome(ThiefA));
            Assert.IsFalse(_match.IsRouteSpent(EscapeRoute.Sewer));

            // 하수구는 그대로 남아 다른 도둑이 쓸 수 있다.
            Assert.IsTrue(_match.ResolveSewerEscape(ThiefB).Settled);
            Assert.AreEqual(PersonalOutcome.Escaped, _match.GetOutcome(ThiefB));
            Assert.IsTrue(_match.IsRouteSpent(EscapeRoute.Sewer));
        }

        // "하수구는 한 판에 한 번, 도둑 한 명만" / "자동차는 한 판에 한 번만 출발할 수 있고" —
        // 완료 통보가 두 번 들어와도 두 번째 도둑이 같은 길로 나가지 못한다.
        [Test]
        public void SpentSewer_CannotBeUsedTwice()
        {
            _match.ResolveSewerEscape(ThiefA);

            Assert.Throws<InvalidOperationException>(() => _match.ResolveSewerEscape(ThiefB));
            Assert.AreEqual(PersonalOutcome.Undetermined, _match.GetOutcome(ThiefB));
        }

        [Test]
        public void SpentCar_CannotDepartTwice()
        {
            _match.ResolveCarDeparture(new[] { ThiefA });

            Assert.Throws<InvalidOperationException>(() => _match.ResolveCarDeparture(new[] { ThiefB }));
            Assert.AreEqual(PersonalOutcome.Undetermined, _match.GetOutcome(ThiefB));
        }

        [Test]
        public void Escape_AfterMatchEnded_IsRejectedLoudly()
        {
            // 같은 틱이면 탈출이 먼저다. 순서가 뒤집힌 호출은 조용히 무시되지 않는다.
            _match.ResolvePoliceArrival();

            Assert.Throws<InvalidOperationException>(() => _match.ResolveSewerEscape(ThiefA));
            Assert.AreEqual(PersonalOutcome.Arrested, _match.GetOutcome(ThiefA));
        }

        [Test]
        public void PoliceArrival_ArrestsRemaining_AndIsIdempotent()
        {
            _match.ResolveSewerEscape(ThiefA);

            Assert.AreEqual(MatchEndReason.PoliceArrived, _match.ResolvePoliceArrival());
            Assert.AreEqual(PersonalOutcome.Escaped, _match.GetOutcome(ThiefA));
            Assert.AreEqual(PersonalOutcome.Arrested, _match.GetOutcome(ThiefB));
            Assert.AreEqual(PersonalOutcome.Arrested, _match.GetOutcome(ThiefC));
            Assert.AreEqual(PersonalOutcome.Arrested, _match.GetOutcome(ThiefD));
            Assert.AreEqual(0, _match.RemainingThiefCount);
            // 두 번째 도착 통보가 종료 이유를 덮어쓰지 않는다.
            Assert.AreEqual(MatchEndReason.PoliceArrived, _match.ResolvePoliceArrival());
        }

        [Test]
        public void Disconnect_DropsCarriedBag_AndSettlesAsDisconnected()
        {
            GiveBagTo(ThiefA);

            Assert.AreEqual(MatchEndReason.None, _match.ResolveDisconnect(ThiefA));

            Assert.AreEqual(PersonalOutcome.Disconnected, _match.GetOutcome(ThiefA));
            Assert.AreEqual(MoneyBagLocation.OnGround, _bag.Location);
            Assert.IsFalse(_bag.IsExtracted);
            // 두 번째 통보는 결과를 바꾸지 않는다.
            Assert.AreEqual(MatchEndReason.None, _match.ResolveDisconnect(ThiefA));
            Assert.AreEqual(PersonalOutcome.Disconnected, _match.GetOutcome(ThiefA));
            // 종료 후 통보는 이미 확정된 결과를 덮지 않는다.
            _match.ResolvePoliceArrival();
            Assert.AreEqual(MatchEndReason.PoliceArrived, _match.ResolveDisconnect(ThiefB));
            Assert.AreEqual(PersonalOutcome.Arrested, _match.GetOutcome(ThiefB));
        }

        // 마지막 미확정 도둑이 이탈하면 이탈도 경기를 끝낸다 — 그래서 종료 이유를 돌려준다.
        [Test]
        public void Disconnect_OfLastRemainingThief_EndsMatch()
        {
            _match.ResolveCarDeparture(new[] { ThiefA, ThiefB, ThiefC });

            Assert.AreEqual(MatchEndReason.AllOutcomesSettled, _match.ResolveDisconnect(ThiefD));
            Assert.IsTrue(_match.IsEnded);
            Assert.IsTrue(_match.HomeownerWins);
        }

        // 집주인도 "떨어진 돈보따리를 들어 다른 위치로 옮길 수 있다" — 그가 들고 나가면
        // 돈보따리는 아무도 주울 수 없는 상태로 남는다. 명부에 없다고 던져서도 안 된다.
        [Test]
        public void Disconnect_OfHomeownerCarryingBag_DropsItWithoutThrowing()
        {
            const int Homeowner = 9;
            _bag.ReleaseFromSafe();
            Assert.IsTrue(_bag.TryPickUp(
                new ActorSnapshot(Homeowner, PlayerRole.Homeowner, 1f, true, IncapacitationKind.None, 300f)).Allowed);

            Assert.AreEqual(MatchEndReason.None, _match.ResolveDisconnect(Homeowner));

            Assert.AreEqual(MoneyBagLocation.OnGround, _bag.Location);
            Assert.AreEqual(4, _match.RemainingThiefCount);
            Assert.IsTrue(_bag.TryPickUp(Thief(ThiefA)).Allowed);
        }

        [Test]
        public void EvaluateEnd_WhileFreeThiefRemains_KeepsRunning()
        {
            _restraints.Restrain(ThiefA);
            _restraints.Restrain(ThiefB);
            _restraints.Restrain(ThiefC);

            Assert.AreEqual(MatchEndReason.None, _match.EvaluateEnd());
            Assert.IsFalse(_match.IsEnded);
        }

        [Test]
        public void Thieves_ExposesRosterOrder()
        {
            IReadOnlyList<int> thieves = _match.Thieves;

            Assert.AreEqual(Roster.Length, thieves.Count);
            for (int i = 0; i < Roster.Length; i++)
            {
                Assert.AreEqual(Roster[i], thieves[i]);
            }
        }
    }
}
