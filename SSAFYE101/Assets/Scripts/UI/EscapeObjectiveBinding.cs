using GetOut.Network;

namespace GetOut.UI
{
    /// <summary>표시 수명과 공지 소비를 View 밖에 보관한다. 권한 있는 경기 값은 읽기만 한다.</summary>
    public sealed class EscapeObjectiveBinding
    {
        private bool _observed, _consumedEscape, _previousVisible;
        private MatchPhase _previousPhase;
        public string ContextId { get; private set; } = "";
        public string NoticeId { get; private set; } = "";
        public string ObjectiveKey { get; private set; } = "";
        public string PreviousObjectiveKey { get; private set; } = "";
        public bool Visible { get; private set; }
        public bool RequestNotice { get; private set; }

        public void Suspend()
        {
            _observed = _previousVisible = false;
            Visible = RequestNotice = false;
        }

        public void Observe(EscapeObjectiveMatchState state, bool languageReady)
        {
            RequestNotice = false;
            if (!state.Ready || (!MatchHudState.FromSnapshot(state.Match).Visible && state.Match.Phase != MatchPhase.Ended))
            {
                Suspend();
                return;
            }
            if (ContextId != state.ContextId)
            {
                ContextId = state.ContextId;
                _observed = _consumedEscape = _previousVisible = false;
                NoticeId = ObjectiveKey = PreviousObjectiveKey = "";
            }
            bool roleReady = state.Role == FinalRole.Homeowner || state.Role == FinalRole.Thief;
            Visible = languageReady && state.PresentationAllowed && roleReady &&
                state.Match.Phase != MatchPhase.Ended;
            string nextObjective = state.Match.Phase == MatchPhase.Escape
                ? (state.Role == FinalRole.Homeowner ? "homeowner-escape" : "awaiting-objective")
                : "role-objective";
            if (state.Match.Phase == MatchPhase.Escape && !_consumedEscape)
            {
                // 늦은 연결·숨겨진 동안의 전환은 소비만 한다. 나중에 메뉴를 닫아도 재생하지 않는다.
                RequestNotice = _observed && _previousPhase != MatchPhase.Escape &&
                    _previousPhase != MatchPhase.Ended && _previousVisible && Visible;
                PreviousObjectiveKey = RequestNotice ? ObjectiveKey : nextObjective;
                _consumedEscape = true;
                NoticeId = "escape";
            }
            ObjectiveKey = nextObjective;
            _previousPhase = state.Match.Phase;
            _previousVisible = Visible;
            _observed = true;
        }
    }
}
