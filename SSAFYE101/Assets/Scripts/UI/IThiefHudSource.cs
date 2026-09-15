using System;

namespace GetOut.UI
{
    public interface IThiefHudSource
    {
        ThiefHudSnapshot CurrentSnapshot { get; }
        event Action Changed;
    }
}
