using System;
using System.Linq;
using NUnit.Framework;

namespace GetOut.Interaction.Tests
{
    // 함정 종류 → 원인. 대응이 한 자리에 있는지와, <b>빠진 종류가 조용히 남의 이름을 쓰지 않는지</b>가 전부다.
    public sealed class TrapCauseMappingTests
    {
        [Test]
        public void 행동_불가를_거는_함정은_제_이름으로_온다()
        {
            Assert.AreEqual(IncapacitationCause.TrapLego, TrapCauseMapping.CauseOf(TrapKind.Lego));
            Assert.AreEqual(IncapacitationCause.TrapPunch, TrapCauseMapping.CauseOf(TrapKind.Punch));
            Assert.AreEqual(IncapacitationCause.TrapFlour, TrapCauseMapping.CauseOf(TrapKind.Flour));
            Assert.AreEqual(IncapacitationCause.TrapBounce, TrapCauseMapping.CauseOf(TrapKind.Bounce));
        }

        // 화면이 갈리는 것이 이 표의 목적이다 — 둘이 같은 값으로 오면 알약도 같아진다.
        [Test]
        public void 서로_다른_함정은_서로_다른_원인이다()
        {
            var causes = new[] { TrapKind.Lego, TrapKind.Punch, TrapKind.Flour, TrapKind.Bounce }
                .Select(TrapCauseMapping.CauseOf)
                .ToArray();

            CollectionAssert.AllItemsAreUnique(causes);
        }

        // 함정은 정의 데이터로 늘어나는 축이라 칸을 안 낸 종류가 반드시 생긴다.
        // 그때 「함정 작동」으로 뭉뚱그리는 것이 맞다 — 가장 가까운 남의 이름을 붙이면 화면이 거짓말을 한다.
        [Test]
        public void 칸이_없는_종류는_뭉뚱그린_함정이다()
        {
            Assert.AreEqual(IncapacitationCause.Trap, TrapCauseMapping.CauseOf(TrapKind.None));
            Assert.AreEqual(IncapacitationCause.Trap, TrapCauseMapping.CauseOf((TrapKind)999));
        }

        // 행동 불가를 걸지 않는 함정들 — 여기 올 일이 없지만, 오더라도 남의 이름을 쓰지는 않는다.
        [Test]
        public void 행동_불가를_걸지_않는_함정은_제_칸을_갖지_않는다()
        {
            foreach (var kind in new[] { TrapKind.Banana, TrapKind.Slime, TrapKind.Collapse })
            {
                Assert.AreEqual(IncapacitationCause.Trap, TrapCauseMapping.CauseOf(kind), kind.ToString());
            }
        }

        // 복제되는 바이트라 순서가 곧 계약이다(IncapacitationCause 주석). 값이 앞으로 끼어들면
        // 구버전 피어가 「테이저」를 「레고」로 읽는다.
        [Test]
        public void 원인_번호는_계약이다()
        {
            Assert.AreEqual(0, (byte)IncapacitationCause.Unknown);
            Assert.AreEqual(1, (byte)IncapacitationCause.TranquilizerGun);
            Assert.AreEqual(2, (byte)IncapacitationCause.TaserGun);
            Assert.AreEqual(3, (byte)IncapacitationCause.Trap);
            Assert.AreEqual(4, (byte)IncapacitationCause.CableTie);
            Assert.AreEqual(5, (byte)IncapacitationCause.TrapLego);
            Assert.AreEqual(6, (byte)IncapacitationCause.TrapPunch);
            Assert.AreEqual(7, (byte)IncapacitationCause.TrapFlour);
            Assert.AreEqual(8, (byte)IncapacitationCause.TrapBounce);
            Assert.AreEqual(9, Enum.GetValues(typeof(IncapacitationCause)).Length,
                "값을 더했으면 맨 뒤인지, 이 표를 같이 고쳤는지 확인하라");
        }
    }
}
