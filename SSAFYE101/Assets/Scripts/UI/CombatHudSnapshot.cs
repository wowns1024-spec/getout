using UnityEngine;

namespace GetOut.UI
{
    /// <summary>UI 표시용 값이다. 실제 권한·무기 종류·조준 판정은 공급자가 결정한다.</summary>
    public readonly struct CombatHudSnapshot
    {
        public bool Visible { get; }
        public float? Health { get; }
        public float? MaxHealth { get; }
        public CombatHudWeaponState WeaponState { get; }
        public Texture2D WeaponIcon { get; }
        public string WeaponName { get; }
        public int? Ammo { get; }
        public int? AmmoCapacity { get; }
        public CombatHudCrosshairState Crosshair { get; }
        public bool MonochromeWeaponIcon { get; }
        public bool UsesAmmo { get; }

        public CombatHudSnapshot(bool visible, float? health, float? maxHealth,
            CombatHudWeaponState weaponState, Texture2D weaponIcon, string weaponName,
            int? ammo, int? ammoCapacity, CombatHudCrosshairState crosshair, bool monochromeWeaponIcon = false, bool usesAmmo = true)
        {
            Visible = visible;
            Health = health;
            MaxHealth = maxHealth;
            WeaponState = weaponState;
            WeaponIcon = weaponIcon;
            WeaponName = weaponName;
            Ammo = ammo;
            AmmoCapacity = ammoCapacity;
            Crosshair = crosshair;
            MonochromeWeaponIcon = monochromeWeaponIcon;
            UsesAmmo = usesAmmo;
        }
    }
}
