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

        /// <summary>
        /// 둘째 줄 — <b>이 물건이 어디에 쓰이는가</b>. 비어 있으면 줄 자체를 그리지 않는다.
        ///
        /// <para>
        /// 규칙이 아니라 처음 보는 사람을 위한 짐작조다("…있을 것 같다"). 판정·조건을 약속하지
        /// 않는다 — 실제 성사는 여전히 Host 가 정하고, 안 되는 이유는 거절 문구가 말한다.
        /// </para>
        /// </summary>
        public string Hint { get; }

        public InteractionPromptSnapshot(string targetId, InteractionPromptState state, string binding,
            string primary, string secondary, float? progress01 = null, string shortSecondary = null,
            string accessibleText = null, bool secondaryFirst = false, string hint = null)
        {
            TargetId = targetId ?? string.Empty;
            State = state;
            Binding = binding ?? string.Empty;
            Primary = primary ?? string.Empty;
            Secondary = secondary ?? string.Empty;
            Progress01 = progress01;
            ShortSecondary = shortSecondary;
            Hint = hint;
            AccessibleText = accessibleText ?? (string.IsNullOrEmpty(hint)
                ? Primary + " " + Secondary
                : Primary + " " + Secondary + " " + hint);
            SecondaryFirst = secondaryFirst;
        }

        public bool SameContent(InteractionPromptSnapshot other) => TargetId == other.TargetId && State == other.State &&
            Binding == other.Binding && Primary == other.Primary && Secondary == other.Secondary &&
            ShortSecondary == other.ShortSecondary && AccessibleText == other.AccessibleText &&
            SecondaryFirst == other.SecondaryFirst && Hint == other.Hint;

        public InteractionPromptSnapshot WithProgress(float progress) => new(TargetId, State, Binding, Primary, Secondary,
            progress, ShortSecondary, AccessibleText, SecondaryFirst, Hint);
    }
}
