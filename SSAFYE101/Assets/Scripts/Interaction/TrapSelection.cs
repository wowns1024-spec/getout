using System;

namespace GetOut.Interaction
{
    // 설치 모드의 종류 순환 — "현재 종류 다음"의 첫 보유 종류를 선언 순서(Lego → Banana → Slime)로
    // 고른다. 끝에 닿으면 None(모드 종료), None에서 시작하면 첫 보유 종류다. 보유 0인 종류는
    // 건너뛴다 — 현재 종류가 방금 다 떨어졌어도 그 다음부터 이어서 찾는다.
    //
    // 종류 선택 UI가 없는 구조라 버튼 하나(우클릭)로 3종을 고른다. 순수 계산이라 EditMode로 고정한다.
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
