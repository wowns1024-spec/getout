namespace GetOut.UI
{
    /// <summary>어댑터가 로컬 참가자를 제외한 공개 동료 정보만 공급한다.</summary>
    public sealed class ThiefTeammateSnapshot
    {
        public string ParticipantId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public ThiefTeammateState State { get; set; }
        public string StatusLabel { get; set; } = string.Empty;
    }
}
