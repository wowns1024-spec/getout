using UnityEngine;

namespace GetOut.UI
{
    public interface IUiPreferencesPlatform
    {
        string[] Qualities { get; }
        Vector2Int[] Resolutions { get; }
        bool SupportsDisplay { get; }
        UiPreferencesData Read();
        void ApplyQuality(string quality);
        void ApplyLanguage(string language);
        void ApplyDisplay(UiPreferencesData value);
    }
}
