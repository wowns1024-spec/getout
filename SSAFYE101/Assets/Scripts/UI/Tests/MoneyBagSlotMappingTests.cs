using GetOut.Interaction;
using GetOut.UI;
using NUnit.Framework;

namespace GetOut.Tests
{
    /// <summary>
    /// 돈보따리 슬롯의 판단.
    ///
    /// <para>
    /// <b>재는 것은 「모른다」와 「없다」가 갈리는가다.</b> 전에는 공급이 없어 슬롯이 늘
    /// 「소유 확인 중」이었다. 이제 값이 오는데, 그때 모르는 동안을 「없다」로 접으면
    /// <b>화면이 빈 슬롯을 사실처럼 그린다</b>(공급 계약 주석).
    /// </para>
    /// </summary>
    public sealed class MoneyBagSlotMappingTests
    {
        private static MoneyBagStatusState State(MoneyBagLocation where, bool mine = false,
            bool ready = true, int carrier = 0)
            => new MoneyBagStatusState(ready, where, mine, carrier);

        [Test]
        public void 공급이_서기_전에는_모른다()
        {
            var read = MoneyBagSlotMapping.Read(State(MoneyBagLocation.InSafe, ready: false));

            Assert.AreEqual(MoneyBagSlotState.Unknown, read, "모르는 동안을 「없음」으로 접지 않는다");
            Assert.IsNull(MoneyBagSlotMapping.Carrying(read), "null 이어야 뷰가 아이콘을 띄우지 않는다");
        }

        [Test]
        public void 자리마다_제_상태를_고른다()
        {
            Assert.AreEqual(MoneyBagSlotState.InSafe, MoneyBagSlotMapping.Read(State(MoneyBagLocation.InSafe)));
            Assert.AreEqual(MoneyBagSlotState.OnGround, MoneyBagSlotMapping.Read(State(MoneyBagLocation.OnGround)));
            Assert.AreEqual(MoneyBagSlotState.Extracted, MoneyBagSlotMapping.Read(State(MoneyBagLocation.Extracted)));
        }

        [Test]
        public void 운반_중이어도_남이_들었으면_다른_화면이다()
        {
            var mine = MoneyBagSlotMapping.Read(State(MoneyBagLocation.Carried, mine: true));
            var other = MoneyBagSlotMapping.Read(State(MoneyBagLocation.Carried, mine: false, carrier: 4));

            Assert.AreEqual(MoneyBagSlotState.CarriedByMe, mine);
            Assert.AreEqual(MoneyBagSlotState.CarriedByOther, other);
            Assert.AreNotEqual(mine, other, "승인 시안이 둘을 다르게 그린다");
        }

        [Test]
        public void 내가_들었을_때만_들었다고_답한다()
        {
            Assert.IsTrue(MoneyBagSlotMapping.Carrying(MoneyBagSlotState.CarriedByMe));
            Assert.IsFalse(MoneyBagSlotMapping.Carrying(MoneyBagSlotState.CarriedByOther));
            Assert.IsFalse(MoneyBagSlotMapping.Carrying(MoneyBagSlotState.OnGround));
            Assert.IsFalse(MoneyBagSlotMapping.Carrying(MoneyBagSlotState.InSafe));
        }

        [Test]
        public void 바닥과_없음이_같은_값이_되지_않는다()
        {
            // 이 갈림이 칸을 늘린 이유다. bool? 로는 둘 다 false 라 구분이 사라진다.
            Assert.AreNotEqual(MoneyBagSlotMapping.Read(State(MoneyBagLocation.OnGround)),
                               MoneyBagSlotMapping.Read(State(MoneyBagLocation.InSafe)));
        }
    }
}
