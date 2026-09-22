using System;
using System.Collections.Generic;

namespace GetOut.UI
{
    /// <summary>Host 확정 상태와 Localization 결과를 받은 표시 계약. 소유권·속도·장비 입력을 변경하지 않는다.</summary>
    public sealed class ThiefHudSnapshot
    {
        public bool Visible { get; set; }
        public IReadOnlyList<ThiefTeammateSnapshot> Teammates { get; set; } = Array.Empty<ThiefTeammateSnapshot>();
        public ThiefEquipmentSnapshot Equipment { get; set; }
        // null은 미수신이며 돈보따리 없음으로 추정하지 않는다.
        public bool? CarryingMoneyBag { get; set; }

        // 「내가 들었나」만으로는 「없음」·「바닥에 떨어짐」·「남이 듦」이 같은 값이 된다.
        // 승인 시안은 그 셋을 다르게 그리므로 자리를 따로 둔다. bool? 는 그대로 두었다 —
        // 뷰의 아이콘·강조가 그것을 보고, 하네스 84장이 그 동작을 이미 검사한다.
        public MoneyBagSlotState MoneyBagState { get; set; } = MoneyBagSlotState.Unknown;
        public string RoleLabel { get; set; } = string.Empty;
        public string MoneyBagLabel { get; set; } = string.Empty;
        public bool ShowCarryRestrictions { get; set; }
        public string SpeedLabel { get; set; } = string.Empty;
        public string RestrictionLabel { get; set; } = string.Empty;
        public string MissingNameLabel { get; set; } = string.Empty;
        public string MissingStatusLabel { get; set; } = string.Empty;
        public string AccessibleText { get; set; } = string.Empty;
        public long NoticeId { get; set; }
        public float NoticeDurationSeconds { get; set; }
        public string NoticeTitle { get; set; } = string.Empty;
        public string NoticeDetail { get; set; } = string.Empty;
        public bool NoticeCritical { get; set; }
    }
}
