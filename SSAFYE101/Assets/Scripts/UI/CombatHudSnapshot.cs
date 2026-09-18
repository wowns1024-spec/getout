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
        // 스태미너 — Player 가 LocalPlayerStamina 로 게시할 때만 값이 있다. 없으면 막대를 숨긴다(2026-09-18).
        public float? Stamina { get; }
        public float? MaxStamina { get; }
        // 1·2번 전환 표시 — 번호가 바뀐 순간만 뷰가 1.5초 보여준다. 0 = 아직 전환 없음.
        public int SwitchNoticeId { get; }
        public string SwitchKey { get; }
        public Texture2D SwitchIcon { get; }
        public bool SwitchMonochromeIcon { get; }
        public CombatHudSnapshot(bool visible, float? health, float? maxHealth,
            CombatHudWeaponState weaponState, Texture2D weaponIcon, string weaponName,
            int? ammo, int? ammoCapacity, CombatHudCrosshairState crosshair, bool monochromeWeaponIcon = false, bool usesAmmo = true,
            float? stamina = null, float? maxStamina = null,
            int switchNoticeId = 0, string switchKey = null, Texture2D switchIcon = null, bool switchMonochromeIcon = false)
        {
            Stamina = stamina;
            MaxStamina = maxStamina;
            SwitchNoticeId = switchNoticeId;
            SwitchKey = switchKey;
            SwitchIcon = switchIcon;
            SwitchMonochromeIcon = switchMonochromeIcon;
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
