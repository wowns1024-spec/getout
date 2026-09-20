namespace GetOut.UI
{
    /// <summary>동일한 확정 경기 상태에서 해석한 표시 문구. 역할·시계·탈출 위치·승패 판정은 포함하지 않는다.</summary>
    public sealed class EscapeObjectiveHudSnapshot
    {
        public bool Visible { get; set; }
        public bool ShowObjective { get; set; } = true;
        // 경기/로컬 참가자 표시 수명이 바뀌면 공급자가 새 ContextId를 지정한다.
        public string ContextId { get; set; } = string.Empty;
        public string ObjectiveLabel { get; set; } = string.Empty;
        public string ObjectiveText { get; set; } = string.Empty;
        public string ObjectiveDuringNotice { get; set; } = string.Empty;
        public string EscapeNoticeId { get; set; } = string.Empty;
        // 늦은 구독 등 공지가 필요 없는 현재값은 false. ID는 제공해 재전송을 소비 처리한다.
        public bool RequestEscapeNotice { get; set; }
        public string NoticeCategory { get; set; } = string.Empty;
        public string NoticeTitle { get; set; } = string.Empty;
        public string NoticeDetail { get; set; } = string.Empty;
        // 공지 배너 아이콘 리소스 이름. 비면 출구 아이콘.
        public string NoticeIcon { get; set; } = string.Empty;
        public bool ReduceMotion { get; set; }
    }
}
