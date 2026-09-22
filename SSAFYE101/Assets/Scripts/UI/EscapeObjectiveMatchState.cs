using GetOut.Network;

namespace GetOut.UI
{
    /// <summary>UI가 한 번에 읽는 경기 경계. 시계 숫자로 국면을 추정하지 않는다.</summary>
    public readonly struct EscapeObjectiveMatchState
    {
        public readonly string ContextId;
        public readonly MatchPhaseSnapshot Match;
        public readonly FinalRole Role;
        public readonly bool Ready, PresentationAllowed;

        public EscapeObjectiveMatchState(string contextId, MatchPhaseSnapshot match, FinalRole role,
            bool ready, bool presentationAllowed)
        {
            ContextId = contextId;
            Match = match;
            Role = role;
            Ready = ready && !string.IsNullOrEmpty(contextId);
            PresentationAllowed = presentationAllowed;
        }
    }
}
