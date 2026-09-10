using System;
using NUnit.Framework;
using GetOut.Interaction.Network;

namespace GetOut.Interaction.Tests
{
    // 숫자키 비트 착륙 감지(SlotButtonContract) — "값이 아니라 이름으로" 규칙의 고정.
    // 릴레이는 이 마스크로만 6~9번 비트를 읽는다. 여기서 틀리면 다른 모듈이 6번을 먼저 쓴 순간 그 키가 손을 바꾼다.
    public class SlotButtonContractTests
    {
        private const int FirstBit = 6;
        private const int Count = 4;

        // 지금의 PlayerInputButton과 같은 모양 — 0~5까지만 있다.
        private enum NotLanded { Jump = 0, Sprint, Interact, Fire, AltFire, Drop }

        // 다른 모듈이 6번을 앉기로 먼저 쓰고 Slot1은 7번으로 밀린 경우.
        private enum CrouchTookSix { Jump = 0, Sprint, Interact, Fire, AltFire, Drop, Crouch = 6, Slot1 = 7, Slot2 = 8 }

        // 요청한 계약 v1.2 그대로.
        private enum Landed { Jump = 0, Sprint, Interact, Fire, AltFire, Drop, Slot1 = 6, Slot2 = 7, Slot3 = 8, Slot4 = 9, TrapWheel = 10 }

        // 앞 둘만 먼저 온 경우.
        private enum Partial { Jump = 0, Sprint, Interact, Fire, AltFire, Drop, Slot1 = 6, Slot2 = 7 }

        // 밑 형식이 byte여도 같은 규칙.
        private enum ByteBacked : byte { Jump = 0, Slot1 = 6 }

        private static int Detect(Type buttonEnum) => SlotButtonContract.DetectMask(buttonEnum, FirstBit, Count);

        [Test]
        public void 착륙_전엔_아무_비트도_읽지_않는다()
        {
            Assert.That(Detect(typeof(NotLanded)), Is.EqualTo(0));
        }

        // 핵심 — 6번이 앉기면 앉을 때 손이 바뀌면 안 된다. Slot1이 7번에 있어도 "Slot2 자리에 Slot1"이라 그 비트도 안 켠다.
        [Test]
        public void 다른_버튼이_6번을_차지하면_그_비트는_읽지_않는다()
        {
            Assert.That(Detect(typeof(CrouchTookSix)), Is.EqualTo(0));
        }

        [Test]
        public void 요청대로_append되면_넷_다_켜진다()
        {
            int mask = Detect(typeof(Landed));

            Assert.That(mask, Is.EqualTo(0b1111));
            for (int i = 0; i < Count; i++)
            {
                Assert.That(SlotButtonContract.IsLanded(mask, i), Is.True, $"Slot{i + 1}");
            }
        }

        [Test]
        public void 일부만_왔으면_그만큼만_켜진다()
        {
            int mask = Detect(typeof(Partial));

            Assert.That(mask, Is.EqualTo(0b0011));
            Assert.That(SlotButtonContract.IsLanded(mask, 2), Is.False, "Slot3 미착륙");
            Assert.That(SlotButtonContract.IsLanded(mask, 3), Is.False, "Slot4 미착륙");
        }

        [Test]
        public void byte_기반_enum도_같은_규칙이다()
        {
            Assert.That(Detect(typeof(ByteBacked)), Is.EqualTo(0b0001));
        }

        [Test]
        public void 잘못된_인자는_던진다()
        {
            Assert.Throws<ArgumentNullException>(() => SlotButtonContract.DetectMask(null, FirstBit, Count));
            Assert.Throws<ArgumentException>(() => SlotButtonContract.DetectMask(typeof(int), FirstBit, Count));
            Assert.Throws<ArgumentOutOfRangeException>(() => SlotButtonContract.DetectMask(typeof(Landed), 30, 4));
            Assert.Throws<ArgumentOutOfRangeException>(() => SlotButtonContract.DetectMask(typeof(Landed), -1, 4));
        }
    }
}
