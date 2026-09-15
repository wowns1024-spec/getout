using System;
using System.Globalization;
using GetOut.Network;

namespace GetOut.UI
{
    /// <summary>경기 판정 없이 한 스냅샷을 표시 상태로 바꾼다.</summary>
    public readonly struct MatchHudState : IEquatable<MatchHudState>
    {
        public bool Visible { get; }
        public string PhaseKey { get; }
        public long Seconds { get; }
        public bool IsEscape { get; }
        public string TimeText => Visible
            ? (Seconds / 60).ToString("00", CultureInfo.InvariantCulture) + ":" +
              (Seconds % 60).ToString("00", CultureInfo.InvariantCulture)
            : string.Empty;

        private MatchHudState(string phaseKey, long seconds, bool escape)
        {
            Visible = true;
            PhaseKey = phaseKey;
            Seconds = seconds;
            IsEscape = escape;
        }

        public static MatchHudState FromSnapshot(MatchPhaseSnapshot snapshot)
        {
            if (!snapshot.HasClock || snapshot.Phase == MatchPhase.Ended || snapshot.RemainingSeconds < 0) return default;
            double seconds = Math.Ceiling(snapshot.RemainingSeconds);
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0 || seconds >= long.MaxValue)
                return default;
            return snapshot.Phase switch
            {
                MatchPhase.Preparation => new MatchHudState(HudTextKeys.Preparation, (long)seconds, false),
                MatchPhase.Intrusion => new MatchHudState(HudTextKeys.Match, (long)seconds, false),
                MatchPhase.Escape => new MatchHudState(HudTextKeys.Match, (long)seconds, true),
                _ => default
            };
        }

        public bool Equals(MatchHudState other) => Visible == other.Visible &&
            PhaseKey == other.PhaseKey && Seconds == other.Seconds && IsEscape == other.IsEscape;
        public override bool Equals(object obj) => obj is MatchHudState other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Visible, PhaseKey, Seconds, IsEscape);
    }
}
