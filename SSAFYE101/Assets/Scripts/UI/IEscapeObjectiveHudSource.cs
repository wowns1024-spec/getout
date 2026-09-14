using System;

namespace GetOut.UI
{
    public interface IEscapeObjectiveHudSource
    {
        EscapeObjectiveHudSnapshot CurrentSnapshot { get; }
        event Action Changed;
    }
}
