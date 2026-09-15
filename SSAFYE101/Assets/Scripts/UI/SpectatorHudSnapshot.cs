namespace GetOut.UI
{
    /// <summary>공급 단계에서 가시성 검증을 끝낸 관전 표시 모델. 카메라·게임 판정은 포함하지 않는다.</summary>
    public struct SpectatorHudSnapshot
    {
        public bool Active, RailVisible, InputEnabled, CanPrevious, CanNext, ReduceMotion;
        public SpectatorTargetAvailability Availability;
        public string ContextId, TargetId, Nickname;
        public string WatchingLabel, PreviousLabel, NextLabel, PreviousBinding, NextBinding;
        // 이전 대상이 여전히 유효할 때만 이름 교차 표시를 허용한다. 기본 false는 즉시 제거다.
        public bool PreviousTargetStillValid;
        public bool HasTarget => Availability == SpectatorTargetAvailability.Ready && !string.IsNullOrEmpty(TargetId);
    }
}
