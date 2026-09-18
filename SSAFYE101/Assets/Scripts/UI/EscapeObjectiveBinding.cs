using GetOut.Network;

namespace GetOut.UI
{
    /// <summary>표시 수명과 공지 소비를 View 밖에 보관한다. 권한 있는 경기 값은 읽기만 한다.</summary>
    public sealed class EscapeObjectiveBinding
    {
        private bool _observed, _consumedEscape, _consumedIntrusion, _previousVisible;
        private MatchPhase _previousPhase;
        private FinalRole _role;
        public string ContextId { get; private set; } = "";
        public string NoticeId { get; private set; } = "";
        public string ObjectiveKey { get; private set; } = "";
        public string PreviousObjectiveKey { get; private set; } = "";
        public bool Visible { get; private set; }
        public bool RequestNotice { get; private set; }
        /// <summary>현재 공지의 문구 키. 탈출 공지는 역할 공통, 본게임 시작 공지는 역할별이다.</summary>
        public string NoticeTitleKey => NoticeId switch
        {
            "escape" => "notice-title",
            "intrusion" => _role == FinalRole.Homeowner ? "intrusion-title-homeowner" : "intrusion-title-thief",
            _ => ""
        };
        public string NoticeDetailKey => NoticeId switch
        {
            "escape" => "notice-detail",
            "intrusion" => _role == FinalRole.Homeowner ? "intrusion-detail-homeowner" : "intrusion-detail-thief",
            _ => ""
        };
        /// <summary>공지 배너 왼쪽 아이콘. 탈출은 출구, 본게임 시작은 내 역할 타일.</summary>
        public string NoticeIcon => NoticeId switch
        {
            "escape" => "escape-hud-exit",
            "intrusion" => _role == FinalRole.Homeowner ? "role-homeowner-standard" : "role-thief-standard",
            _ => ""
        };
        /// <summary>
        /// 역할·국면별 목표 문구 키. 탈출 국면의 둘은 기존 것(집주인=반출 저지, 도둑=돈보따리 미수신이라 미확정).
        /// 모르는 조합은 역할 공통 문구로 떨어진다 — 빈칸을 그리지 않는다.
        /// </summary>
        public static string ObjectiveFor(FinalRole role, MatchPhase phase)
        {
            bool homeowner = role == FinalRole.Homeowner;
            switch (phase)
            {
                case MatchPhase.Preparation: return homeowner ? "homeowner-preparation" : "thief-preparation";
                case MatchPhase.Intrusion: return homeowner ? "homeowner-intrusion" : "thief-intrusion";
                case MatchPhase.Escape: return homeowner ? "homeowner-escape" : "awaiting-objective";
                default: return "role-objective";
            }
        }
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
                _observed = _consumedEscape = _consumedIntrusion = _previousVisible = false;
                NoticeId = ObjectiveKey = PreviousObjectiveKey = "";
            }
            bool roleReady = state.Role == FinalRole.Homeowner || state.Role == FinalRole.Thief;
            _role = state.Role;
            Visible = languageReady && state.PresentationAllowed && roleReady &&
                state.Match.Phase != MatchPhase.Ended;
            // 역할×국면 목표(2026-09-18 팀 테스트: 「본게임」만 보여 뭘 해야 할지 모른다). 준비 1분·본게임 5분에도 역할별 한 줄.
            string nextObjective = ObjectiveFor(state.Role, state.Match.Phase);
            if (state.Match.Phase == MatchPhase.Intrusion && !_consumedIntrusion)
            {
                // 본게임 시작 공지 — 실제로 준비→본게임 전환을 본 경우에만. 늦은 연결·숨김 중 전환은 소비만 한다.
                RequestNotice = _observed && _previousPhase == MatchPhase.Preparation && _previousVisible && Visible;
                PreviousObjectiveKey = RequestNotice ? ObjectiveKey : nextObjective;
                _consumedIntrusion = true;
                NoticeId = "intrusion";
            }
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
