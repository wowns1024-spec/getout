using System;
namespace GetOut.UI
{
    public sealed class InGameSettingsSnapshot
    {
        public bool Available { get; set; }
        public bool InputEnabled { get; set; }
        public bool ReduceMotion { get; set; }
        public int? InputSceneHandle { get; set; }
        public string ContextId { get; set; }
        public string MenuSessionId { get; set; }
        public long Revision { get; set; }
        public string InitialCategoryId { get; set; }
        public string Title { get; set; }
        public string BackLabel { get; set; }
        public string BackAccessibleName { get; set; }
        public string Warning { get; set; }
        public string ResetLabel { get; set; }
        public string CancelLabel { get; set; }
        public string RetryLabel { get; set; }
        public string RebindingLabel { get; set; }
        public string RebindingRowId { get; set; }
        public string CountdownLabel { get; set; }
        public string SecondsFormat { get; set; }
        public string PausedLabel { get; set; }
        public string ToastId { get; set; }
        public string ToastText { get; set; }
        public float ToastDuration { get; set; }
        public InGameSettingsDialog Dialog { get; set; }
        public InGameSettingsCategory[] Categories { get; set; } = Array.Empty<InGameSettingsCategory>();
    }
}

