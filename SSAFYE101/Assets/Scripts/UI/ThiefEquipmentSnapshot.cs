using UnityEngine;

namespace GetOut.UI
{
    /// <summary>기본 무기를 제외한 교환 장비 한 칸. 사용 가능 여부는 UI가 판정하지 않는다.</summary>
    public sealed class ThiefEquipmentSnapshot
    {
        public bool Occupied { get; set; }
        public bool Unavailable { get; set; }
        public string ItemId { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string AvailabilityLabel { get; set; } = string.Empty;
        public Texture Icon { get; set; }
        public bool MonochromeIcon { get; set; }
    }
}
