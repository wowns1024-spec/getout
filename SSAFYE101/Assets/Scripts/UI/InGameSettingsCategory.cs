using System;
namespace GetOut.UI
{
    public sealed class InGameSettingsCategory
    {
        public string Id { get; set; }
        public string Label { get; set; }
        public string IconResource { get; set; }
        public bool CanReset { get; set; }
        public string ResetTitle { get; set; }
        public string ResetDescription { get; set; }
        public string ResetFeedback { get; set; }
        public string ResetDisabledReason { get; set; }
        public InGameSettingRow[] Rows { get; set; } = Array.Empty<InGameSettingRow>();
    }
}

