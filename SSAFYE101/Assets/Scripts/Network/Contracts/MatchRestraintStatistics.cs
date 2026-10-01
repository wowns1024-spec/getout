using System;
using System.Collections.Generic;
using GetOut.Core;

namespace GetOut.Network
{
    /// <summary>확정 결과에 붙는 속박 기록. null 공급은 미제공이며 0회와 다르다.</summary>
    public sealed class MatchRestraintStatistics
    {
        // 기존 복제 카운터는 byte 포화값이다. 255는 정확한 횟수가 아니라 255회 이상이다.
        public const int SaturatedCount = byte.MaxValue;
        public int HomeownerRestrainCount { get; }
        public IReadOnlyList<ThiefEntry> Thieves { get; }

        public readonly struct ThiefEntry
        {
            public PlayerId Id { get; }
            public int RestrainedCount { get; }
            public int RescueCount { get; }
            public bool RestrainedAtEnd { get; }

            public ThiefEntry(PlayerId id, int restrainedCount, int rescueCount, bool restrainedAtEnd)
            {
                Id = id;
                RestrainedCount = restrainedCount;
                RescueCount = rescueCount;
                RestrainedAtEnd = restrainedAtEnd;
            }
        }

        public MatchRestraintStatistics(int homeownerRestrainCount, IReadOnlyList<ThiefEntry> thieves)
        {
            HomeownerRestrainCount = homeownerRestrainCount;
            var copy = new ThiefEntry[thieves?.Count ?? 0];
            for (int i = 0; i < copy.Length; i++) { copy[i] = thieves[i]; }
            Thieves = Array.AsReadOnly(copy);
        }
    }
}
