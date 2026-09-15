using UnityEngine;

namespace GetOut.UI
{
    /// <summary>순서와 수량 문구는 공급자가 정한다. UI는 재고 규칙을 계산하지 않는다.</summary>
    public readonly struct HomeownerTrapHudItem
    {
        public string Id { get; }
        public string Name { get; }
        public string Quantity { get; }
        public string Availability { get; }
        public Texture2D Icon { get; }
        public HomeownerTrapHudItem(string id, string name, string quantity, string availability, Texture2D icon = null)
        {
            Id = id ?? string.Empty; Name = name ?? string.Empty;
            Quantity = quantity ?? string.Empty; Availability = availability ?? string.Empty; Icon = icon;
        }
    }
}
