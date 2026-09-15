using System;

namespace GetOut.UI
{
    public interface IHomeownerTrapHudSource
    {
        HomeownerTrapHudSnapshot CurrentSnapshot { get; }
        event Action Changed;
    }
}
