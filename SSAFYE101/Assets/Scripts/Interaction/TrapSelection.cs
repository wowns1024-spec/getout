using System;

namespace GetOut.Interaction
{
    // 든 함정 종류가 떨어졌을 때 손이 넘어갈 "다음 보유 종류" — 현재 종류 다음의 첫 보유 종류를 선언
    // 순서(Lego → Banana → Slime)로 고른다. 끝에 닿으면 None(호출자가 None부터 다시 돌거나 손을 비운다),
    // None에서 시작하면 첫 보유 종류다. 보유 0인 종류는 건너뛴다 — 현재 종류가 방금 다 떨어졌어도 이어서 찾는다.
    //
    // 종류 선택 자체는 함정 휠(UI)이 하고(A안 2026-09-06), 여기는 재고 소진 뒤의 자동 이동만 맡는다
    // (HandSelection.Revalidate). 순수 계산이라 EditMode로 고정한다.
    public static class TrapSelection
    {
        private static readonly TrapKind[] Kinds = (TrapKind[])Enum.GetValues(typeof(TrapKind));

        public static TrapKind NextCarriedKind(TrapInventory inventory, int ownerId, TrapKind current)
        {
            if (inventory == null)
            {
                throw new ArgumentNullException(nameof(inventory));
            }
            bool passedCurrent = current == TrapKind.None;
            for (int i = 0; i < Kinds.Length; i++)
            {
                TrapKind kind = Kinds[i];
                if (kind == TrapKind.None)
                {
                    continue;
                }
                if (!passedCurrent)
                {
                    if (kind == current)
                    {
                        passedCurrent = true;
                    }
                    continue;
                }
                if (inventory.CountOf(ownerId, kind) > 0)
                {
                    return kind;
                }
            }
            return TrapKind.None;
        }
    }
}
