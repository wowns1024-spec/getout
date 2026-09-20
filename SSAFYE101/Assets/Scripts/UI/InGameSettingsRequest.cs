namespace GetOut.UI
{
    public readonly struct InGameSettingsRequest
    {
        public InGameSettingsAction Action { get; }
        public string ContextId { get; }
        public long Revision { get; }
        public string TargetId { get; }
        public string Token { get; }
        public double Number { get; }
        public string OptionId { get; }
        public bool InteractionEnded { get; }
        public InGameSettingsRequest(InGameSettingsAction action, string context, long revision, string target, string token = null,
            double number = 0, string option = null, bool ended = true)
        { Action = action; ContextId = context; Revision = revision; TargetId = target; Token = token; Number = number; OptionId = option; InteractionEnded = ended; }
    }
}

