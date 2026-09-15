using System;

namespace GetOut.UI
{
    public interface IPersonalStatusHudSource
    {
        PersonalStatusHudSnapshot CurrentSnapshot { get; }
        event Action Changed;
    }
}
