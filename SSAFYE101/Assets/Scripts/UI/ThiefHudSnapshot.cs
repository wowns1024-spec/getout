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
