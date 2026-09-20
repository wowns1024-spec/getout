using System;

namespace GetOut.UI
{
    public interface ICombatHudSource
    {
        CombatHudSnapshot CurrentSnapshot { get; }
        event Action Changed;
    }
}
