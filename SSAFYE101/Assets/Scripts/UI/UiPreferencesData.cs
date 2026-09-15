using System;
using UnityEngine;

namespace GetOut.UI
{
    [Serializable]
    public sealed class UiPreferencesData
    {
        public int version = 1;
        public string quality;
        public string language;
        public int width, height;
        public FullScreenMode mode;
        public UiPreferencesData Copy() => (UiPreferencesData)MemberwiseClone();
        public bool SameDisplay(UiPreferencesData other) => other != null && width == other.width && height == other.height && mode == other.mode;
    }
}
