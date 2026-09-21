namespace GetOut.UI
{
    /// <summary>번역된 이름·원인·남은 시간은 공급자 소유. 시간 0도 해제 명령이 아니다.</summary>
    public struct PersonalStatusHudSnapshot
    {
        public bool Active;
        public string ContextId;
        public PersonalStatusEffect Effect;
        public string Label, Cause, RemainingText;

        /// <summary>
        /// 알약 아이콘의 리소스 이름. <b>고르는 쪽은 공급자다</b>(<see cref="PersonalStatusIcons"/>) —
        /// 상태만으로는 못 고르고 원인이 필요한데, 원인 열거형은 뷰가 읽는 값이 아니다.
        /// 비어 있으면 뷰가 상태 기본값을 쓴다.
        /// </summary>
        public string IconName;

        /// <summary>수면 진입(1.1초) 화면인가. 뷰가 시간을 센다.</summary>
        public bool ShowSleepEntry;

        /// <summary>원인 줄을 걸려 있는 동안 내내 그리는가. 지금은 행동 불가만 참이다.</summary>
        public bool ShowCause;

        public bool ReduceMotion;
    }
}
