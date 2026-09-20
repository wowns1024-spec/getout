namespace GetOut.UI
{
    /// <summary>번역된 이름·원인·남은 시간은 공급자 소유. 시간 0도 해제 명령이 아니다.</summary>
    public struct PersonalStatusHudSnapshot
    {
        public bool Active;
        public string ContextId;
        public PersonalStatusEffect Effect;
        public string Label, Cause, RemainingText;
        public bool ShowSleepEntry, ReduceMotion;
    }
}
