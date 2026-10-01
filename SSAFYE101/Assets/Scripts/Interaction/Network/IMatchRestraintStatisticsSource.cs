namespace GetOut.Interaction.Network
{
    /// <summary>결과 조립기가 같은 경기 번호 검증 안에서 읽는 선택적 복제 통계.</summary>
    public interface IMatchRestraintStatisticsSource
    {
        int HomeownerRestrainCount { get; }
        bool TryGetRestraintStatistics(int actorId, out int restrainedCount, out int rescueCount, out bool restrainedAtEnd);
    }
}
