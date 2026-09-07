using System.Collections.Generic;
using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    // 돈보따리 장부를 탈출 경로(자동차·하수구)와 함께 굴리는 조합 시나리오.
    // 반출 판정은 두 경로가 한 문장으로 수렴하는지가 핵심이다.
    public class MoneyBagScenarioTests
    {
        private const int Carrier = 1;   // 돈보따리를 든 도둑
        private const int Driver = 2;    // 조수석(출발 권한) 도둑

        private RestraintLedger _restraints;
        private MoneyBagLedger _bag;
        private CarSeats _seats;
        private EscapeTimeWindow _window;

        [SetUp]
        public void SetUp()
        {
            _restraints = new RestraintLedger();
            _bag = new MoneyBagLedger(_restraints, MoneyBagLedgerTests.Settings());
            _seats = new CarSeats(new CarEscapeSettings(holdSeconds: 2f, maxInteractDistance: 3f, seatCapacity: 4));
            _window = new EscapeTimeWindow(opensAtSeconds: 300f, closesAtSeconds: 360f);
            _bag.ReleaseFromSafe();
        }

        private static ActorSnapshot Thief(int actorId, float distance = 1f, float atSeconds = 330f) =>
            new ActorSnapshot(actorId, PlayerRole.Thief, distance, true, IncapacitationKind.None, atSeconds);

        // "운전자가 아닌 탑승자가 돈보따리를 들고 있어도 자동차에 돈보따리가 실린 것으로 판정한다"
        [Test]
        public void CarDeparture_PassengerCarrying_MarksExtracted()
        {
            Assert.That(_bag.TryPickUp(Thief(Carrier)).Allowed, Is.True);

            // 조수석이 먼저 타고(출발 권한), 돈보따리를 든 도둑이 뒷좌석에 탄다
            Assert.That(_seats.TryBoard(Thief(Driver)).Allowed, Is.True);
            Assert.That(_seats.TryBoard(Thief(Carrier)).Allowed, Is.True);

            var rule = new CarDepartureRule(_seats, _window);
            Assert.That(rule.TryMarkDeparted(Thief(Driver), out IReadOnlyList<int> departed), Is.True);

            // 출발한 탑승자 목록을 그대로 넘기면 운반자를 빠뜨릴 수 없다
            Assert.That(_bag.TryExtractCarriedByAny(departed), Is.True);
            Assert.That(_bag.IsExtracted, Is.True);
        }

        // 운반자가 차에 타지 않았으면 실리지 않는다 — 두고 간 것이다
        [Test]
        public void CarDeparture_CarrierLeftBehind_NotExtracted()
        {
            Assert.That(_bag.TryPickUp(Thief(Carrier)).Allowed, Is.True);
            Assert.That(_seats.TryBoard(Thief(Driver)).Allowed, Is.True);

            var rule = new CarDepartureRule(_seats, _window);
            Assert.That(rule.TryMarkDeparted(Thief(Driver), out IReadOnlyList<int> departed), Is.True);

            Assert.That(_bag.TryExtractCarriedByAny(departed), Is.False);
            Assert.That(_bag.IsExtracted, Is.False);
            Assert.That(_bag.CarrierId, Is.EqualTo(Carrier));
        }

        // 하수구는 나가는 도둑 본인만 본다 — 자동차와 같은 한 문장으로 수렴한다
        [Test]
        public void SewerEscape_CarrierEscapes_MarksExtracted()
        {
            Assert.That(_bag.TryPickUp(Thief(Carrier)).Allowed, Is.True);

            var sewer = new SewerEscapeRule(new SewerEscapeSettings(holdSeconds: 2f, maxInteractDistance: 3f), _window);
            Assert.That(sewer.CanBegin(Thief(Carrier)).Allowed, Is.True);
            sewer.MarkUsed();

            Assert.That(_bag.TryExtractCarriedBy(Carrier), Is.True);
            Assert.That(_bag.IsExtracted, Is.True);
        }

        // 탑승 중 기절하면 차량 밖에 떨어진다 — 실린 것으로 판정되지 않는다
        [Test]
        public void CarrierKnockedOutAboard_DropsBeforeDeparture()
        {
            Assert.That(_bag.TryPickUp(Thief(Carrier)).Allowed, Is.True);
            Assert.That(_seats.TryBoard(Thief(Driver)).Allowed, Is.True);
            Assert.That(_seats.TryBoard(Thief(Carrier)).Allowed, Is.True);

            // "탑승 중 체력이 소진되어 완전히 기절하면 ... 돈보따리를 소지했다면 같은 지점에 떨어뜨린다"
            _seats.ApplyIncapacitation(Carrier, IncapacitationKind.KnockedOut);
            Assert.That(_bag.ForceDrop(Carrier, MoneyBagDropCause.KnockedOut), Is.True);

            var rule = new CarDepartureRule(_seats, _window);
            Assert.That(rule.TryMarkDeparted(Thief(Driver), out IReadOnlyList<int> departed), Is.True);

            Assert.That(_bag.TryExtractCarriedByAny(departed), Is.False);
            Assert.That(_bag.Location, Is.EqualTo(MoneyBagLocation.OnGround));
        }

        // 운반자가 묶이면 돈보따리는 기절 시점에 이미 바닥에 있고, 묶인 본인은 다시 줍지 못한다
        [Test]
        public void CarrierRestrained_CannotRepickUp()
        {
            Assert.That(_bag.TryPickUp(Thief(Carrier)).Allowed, Is.True);
            Assert.That(_bag.ForceDrop(Carrier, MoneyBagDropCause.KnockedOut), Is.True);
            _restraints.Restrain(Carrier);

            Assert.That(_bag.TryPickUp(Thief(Carrier)).Reason, Is.EqualTo(MoneyBagPickupDenyReason.ActorRestrained));

            // 구조되면 다시 주울 수 있다
            _restraints.Release(Carrier);
            Assert.That(_bag.TryPickUp(Thief(Carrier)).Allowed, Is.True);
        }

        // 소유권 릴레이: 내려놓고 다른 도둑이 이어받아 나간다
        [Test]
        public void HandoffThroughGround_ThenExtract()
        {
            Assert.That(_bag.TryPickUp(Thief(Carrier, atSeconds: 330f)).Allowed, Is.True);
            // "다른 도둑에게 직접 건넬 수 없으며, 소유권을 넘기려면 바닥에 내려놓은 뒤
            //  다른 도둑이 새로 획득해야 한다"
            Assert.That(_bag.TryDropVoluntarily(Thief(Carrier, atSeconds: 330f), true).Allowed, Is.True);
            Assert.That(_bag.TryPickUp(Thief(Driver, atSeconds: 330f)).Allowed, Is.True);
            Assert.That(_bag.CarrierId, Is.EqualTo(Driver));

            Assert.That(_bag.TryExtractCarriedBy(Driver), Is.True);
            Assert.That(_bag.IsExtracted, Is.True);
        }
    }
}
