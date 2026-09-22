using GetOut.Interaction;

namespace GetOut.UI
{
    /// <summary>
    /// 돈보따리 슬롯이 그릴 상태. <b>공급의 네 자리를 화면이 가르는 단위로 옮긴 것</b>이다.
    ///
    /// <para>
    /// 공급은 「어디 있는가」(<see cref="MoneyBagLocation"/>)만 말하는데, 화면은 그것과
    /// <b>「내가 든 것인가」를 같이 봐야</b> 갈린다 — 운반 중이어도 남이 들었으면 다른 화면이다.
    /// </para>
    /// </summary>
    public enum MoneyBagSlotState
    {
        /// <summary>아직 모른다. <b>「없음」으로 추정하지 않는다</b> — 경기 시작 전·스폰 전이 여기다.</summary>
        Unknown = 0,

        /// <summary>금고 안. 도둑에게는 「아직 못 얻었다」로 읽힌다.</summary>
        InSafe,

        /// <summary>바닥에 떨어져 있다. 누구든 주울 수 있다 — 승인 시안이 이 상태를 따로 그린다.</summary>
        OnGround,

        /// <summary>내가 나른다.</summary>
        CarriedByMe,

        /// <summary>동료나 집주인이 나른다. 빼앗을 수 없다.</summary>
        CarriedByOther,

        /// <summary>반출됐다. 승패 판정의 근거라 되돌아오지 않는다.</summary>
        Extracted,
    }

    /// <summary>
    /// <see cref="MoneyBagStatusFeed"/> 를 돈보따리 슬롯이 쓰는 모양으로 옮긴다.
    ///
    /// <para>
    /// <b>판단만 한다. 문구는 부르는 쪽이 입힌다</b> — <see cref="PersonalStatusMapping"/> 과 같은 이유로,
    /// 규칙을 검사할 때 문구 표를 들고 오지 않아도 되게 한다.
    /// </para>
    /// </summary>
    public static class MoneyBagSlotMapping
    {
        public static MoneyBagSlotState Read(in MoneyBagStatusState state)
        {
            // 「아직 모른다」와 「없다」를 가르는 것이 이 칸의 존재 이유다.
            // 모르는 동안 「없다」로 답하면 화면이 빈 슬롯을 사실처럼 그린다(공급 계약 주석).
            if (!state.IsReady) { return MoneyBagSlotState.Unknown; }

            switch (state.Location)
            {
                case MoneyBagLocation.InSafe: return MoneyBagSlotState.InSafe;
                case MoneyBagLocation.OnGround: return MoneyBagSlotState.OnGround;
                case MoneyBagLocation.Extracted: return MoneyBagSlotState.Extracted;
                case MoneyBagLocation.Carried:
                    return state.IsCarriedByMe ? MoneyBagSlotState.CarriedByMe : MoneyBagSlotState.CarriedByOther;
            }

            // 자리가 늘면 여기서 걸린다. 모르는 값을 「없음」으로 접지 않는다.
            return MoneyBagSlotState.Unknown;
        }

        /// <summary>
        /// 기존 <c>bool?</c> 칸의 값. <b>칸을 늘리면서도 이것을 지운 이유가 없다</b> —
        /// 뷰가 아이콘을 띄울지(<c>HasValue</c>)와 강조할지(<c>== true</c>)를 이것으로 정하고,
        /// 하네스 84장이 그 동작을 이미 검사한다.
        /// </summary>
        public static bool? Carrying(MoneyBagSlotState state)
        {
            switch (state)
            {
                case MoneyBagSlotState.Unknown: return null;
                case MoneyBagSlotState.CarriedByMe: return true;
                default: return false;
            }
        }
    }
}
