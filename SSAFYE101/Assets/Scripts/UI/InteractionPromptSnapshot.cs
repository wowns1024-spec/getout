namespace GetOut.UI
{
    /// <summary>게임 계약의 복제가 아닌 표시 모델. 문구·키 표시값·진행률은 외부에서 공급한다.</summary>
    public readonly struct InteractionPromptSnapshot
    {
        public string TargetId { get; }
        public InteractionPromptState State { get; }
        public string Binding { get; }
        public string Primary { get; }
        public string Secondary { get; }
        public string ShortSecondary { get; }
        public string AccessibleText { get; }
        public bool SecondaryFirst { get; }
        public float? Progress01 { get; }

        public InteractionPromptSnapshot(string targetId, InteractionPromptState state, string binding,
            string primary, string secondary, float? progress01 = null, string shortSecondary = null,
            string accessibleText = null, bool secondaryFirst = false)
        {
            TargetId = targetId ?? string.Empty;
            State = state;
            Binding = binding ?? string.Empty;
            Primary = primary ?? string.Empty;
            Secondary = secondary ?? string.Empty;
            Progress01 = progress01;
            ShortSecondary = shortSecondary;
            AccessibleText = accessibleText ?? (Primary + " " + Secondary);
            SecondaryFirst = secondaryFirst;
        }

        public bool SameContent(InteractionPromptSnapshot other) => TargetId == other.TargetId && State == other.State &&
            Binding == other.Binding && Primary == other.Primary && Secondary == other.Secondary &&
            ShortSecondary == other.ShortSecondary && AccessibleText == other.AccessibleText && SecondaryFirst == other.SecondaryFirst;

        public InteractionPromptSnapshot WithProgress(float progress) => new(TargetId, State, Binding, Primary, Secondary,
            progress, ShortSecondary, AccessibleText, SecondaryFirst);
    }
}
