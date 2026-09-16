using System;
namespace GetOut.UI
{
    public interface IInGameSettingsSource
    {
        InGameSettingsSnapshot CurrentSnapshot { get; }
        event Action Changed;
        void Request(InGameSettingsRequest request);
    }
}

