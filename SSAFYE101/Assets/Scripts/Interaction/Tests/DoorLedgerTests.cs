using System;
using NUnit.Framework;
using GetOut.Core;

namespace GetOut.Interaction.Tests
{
    // 문 여닫기(신설 규칙 — 즉시형·잠금 없음·역할 제한 없음)의 단위 검증.
    public class DoorLedgerTests
    {
        private const int Homeowner = 1;
        private const int ThiefA = 2;
        private const int ThiefB = 3;
        private const int FrontDoor = 10;
        private const float MaxDist = 3f;

        private RestraintLedger _restraints;
        private CarSeats _carSeats;
        private DoorLedger _doors;

        [SetUp]
        public void SetUp()
        {
            _restraints = new RestraintLedger();
            _carSeats = new CarSeats(new CarEscapeSettings(2f, MaxDist, 4));
            _doors = new DoorLedger(_restraints, _carSeats, new DoorSettings(MaxDist));
            _doors.Register(FrontDoor);
        }

        private static ActorSnapshot Actor(
            int id,
            PlayerRole role = PlayerRole.Thief,
            float distance = 1f,
            bool sight = true,
            IncapacitationKind incapacitation = IncapacitationKind.None,
            float matchTime = 100f)
            => new ActorSnapshot(id, role, distance, sight, incapacitation, matchTime);

        [Test]
        public void 등록_초기_상태는_닫힘이고_중복_등록은_던진다()
        {
            Assert.That(_doors.IsOpen(FrontDoor), Is.False);
            Assert.Throws<InvalidOperationException>(() => _doors.Register(FrontDoor));
        }

        [Test]
        public void 여닫기_열고_닫으면_장부_상태가_그대로_따라온다()
        {
            DoorOperationResult open = _doors.TryOperate(Actor(ThiefA), FrontDoor, true);
            Assert.That(open.Allowed, Is.True);
            Assert.That(open.IsOpenNow, Is.True);
            Assert.That(_doors.IsOpen(FrontDoor), Is.True);

            DoorOperationResult close = _doors.TryOperate(Actor(ThiefA), FrontDoor, false);
            Assert.That(close.Allowed, Is.True);
            Assert.That(close.IsOpenNow, Is.False);
            Assert.That(_doors.IsOpen(FrontDoor), Is.False);
        }

        [Test]
        public void 여닫기_역할_제한이_없다_집주인도_연다()
        {
            Assert.That(_doors.TryOperate(Actor(Homeowner, PlayerRole.Homeowner), FrontDoor, true).Allowed, Is.True);
        }

        [Test]
        public void 여닫기_동시_요청의_두_번째는_이미_도달한_상태를_만나_거부된다()
        {
            _doors.TryOperate(Actor(ThiefA), FrontDoor, true);

            DoorOperationResult second = _doors.TryOperate(Actor(ThiefB), FrontDoor, true);

            Assert.That(second.Allowed, Is.False);
            Assert.That(second.Reason, Is.EqualTo(DoorOperationDenyReason.AlreadyOpen));
            Assert.That(_doors.IsOpen(FrontDoor), Is.True, "두 번째 요청이 문을 되돌리지 않는다");

            Assert.That(_doors.TryOperate(Actor(ThiefB), FrontDoor, false).Allowed, Is.True);
            Assert.That(_doors.TryOperate(Actor(ThiefA), FrontDoor, false).Reason,
                Is.EqualTo(DoorOperationDenyReason.AlreadyClosed));
        }

        [Test]
        public void 여닫기_기절_속박_탑승은_각각_거부된다()
        {
            Assert.That(_doors.TryOperate(Actor(ThiefA, incapacitation: IncapacitationKind.Asleep), FrontDoor, true).Reason,
                Is.EqualTo(DoorOperationDenyReason.ActorIncapacitated));

            _restraints.Restrain(ThiefA);
            Assert.That(_doors.TryOperate(Actor(ThiefA), FrontDoor, true).Reason,
                Is.EqualTo(DoorOperationDenyReason.ActorRestrained));
            _restraints.Release(ThiefA);

            _carSeats.TryBoard(Actor(ThiefA));
            Assert.That(_doors.TryOperate(Actor(ThiefA), FrontDoor, true).Reason,
                Is.EqualTo(DoorOperationDenyReason.AboardCar));
            _carSeats.Disembark(ThiefA);

            Assert.That(_doors.TryOperate(Actor(ThiefA), FrontDoor, true).Allowed, Is.True, "차단이 풀리면 열린다");
        }

        [Test]
        public void 여닫기_거리_초과는_거부_정확히_최대_거리는_허용()
        {
            Assert.That(_doors.TryOperate(Actor(ThiefA, distance: MaxDist + 0.01f), FrontDoor, true).Reason,
                Is.EqualTo(DoorOperationDenyReason.TooFar));
            Assert.That(_doors.TryOperate(Actor(ThiefA, distance: MaxDist), FrontDoor, true).Allowed, Is.True);
        }

        // 준비 시간에는 도둑이 문을 못 연다(사용자 확정 2026-09-04) — 침입 경로를 고르는 시간이지 침입 시간이 아니다.
        // 집주인은 파밍하러 오가므로 예외. 경계는 "음수만 잠금" — 본게임 0초부터 도둑도 연다(변이 검사 2026-09-06에서 빈 자리 발견).
        [Test]
        public void 여닫기_준비_시간엔_도둑은_잠기고_집주인은_연다()
        {
            Assert.That(_doors.TryOperate(Actor(ThiefA, matchTime: -30f), FrontDoor, true).Reason,
                Is.EqualTo(DoorOperationDenyReason.PreparationLocked));
            Assert.That(_doors.IsOpen(FrontDoor), Is.False);

            Assert.That(_doors.TryOperate(Actor(Homeowner, PlayerRole.Homeowner, matchTime: -30f), FrontDoor, true).Allowed, Is.True);
            Assert.That(_doors.TryOperate(Actor(Homeowner, PlayerRole.Homeowner, matchTime: -30f), FrontDoor, false).Allowed, Is.True);

            Assert.That(_doors.TryOperate(Actor(ThiefA, matchTime: 0f), FrontDoor, true).Allowed, Is.True, "본게임 0초부터 도둑도 연다");
        }

        [Test]
        public void 여닫기_시야가_막히면_거부된다()
        {
            Assert.That(_doors.TryOperate(Actor(ThiefA, sight: false), FrontDoor, true).Reason,
                Is.EqualTo(DoorOperationDenyReason.NoLineOfSight));
        }

        [Test]
        public void 미등록_문은_조회도_조작도_던진다()
        {
            Assert.Throws<InvalidOperationException>(() => _doors.IsOpen(999));
            Assert.Throws<InvalidOperationException>(() => _doors.TryOperate(Actor(ThiefA), 999, true));
        }

        [Test]
        public void 설정_default_우회는_생성자가_막는다()
        {
            Assert.Throws<ArgumentException>(() => new DoorLedger(_restraints, _carSeats, default));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DoorSettings(0f));
        }
    }
}
