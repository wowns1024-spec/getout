namespace GetOut.UI
{
    /// <summary>Localization 테이블에서 해석한 문구를 주입한다. 언어 서비스를 이 뷰에 중복 구현하지 않는다.</summary>
    public readonly struct CombatHudCopy
    {
        public string Health { get; }
        public string Waiting { get; }
        public string NoWeapon { get; }
        public CombatHudCopy(string health, string waiting, string noWeapon)
        {
            Health = health ?? string.Empty;
            Waiting = waiting ?? string.Empty;
            NoWeapon = noWeapon ?? string.Empty;
        }
    }
}
