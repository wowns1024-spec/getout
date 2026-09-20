using System;
namespace GetOut.UI
{
    // 옵션·수치 범위·문구·현재값·저장 결과는 실제 서비스가 제공한다.
    public sealed class InGameSettingRow
    {
        public string Id { get; set; }
        public string Section { get; set; }
        public string Label { get; set; }
        public string Description { get; set; }
        public InGameSettingKind Kind { get; set; }
        public bool Enabled { get; set; }
        public bool HasValue { get; set; }
        public string DisabledReason { get; set; }
        public double Value { get; set; }
        public double Minimum { get; set; }
        public double Maximum { get; set; }
        public double Step { get; set; }
        public double LargeStep { get; set; }
        public string ValueLabel { get; set; }
        public string OptionId { get; set; }
        public string[] OptionIds { get; set; } = Array.Empty<string>();
        public string[] OptionLabels { get; set; } = Array.Empty<string>();
        public string FeedbackId { get; set; }
        public string Success { get; set; }
        public string Error { get; set; }
        public bool CanRetry { get; set; }
        public bool Editing { get; set; }
    }
}

