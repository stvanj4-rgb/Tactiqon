using System;

namespace Tactiqon.Simulation.Matches
{
    /// <summary>A tactical instruction change scheduled for a specific match minute.</summary>
    public sealed class MatchTacticalChange
    {
        public int Minute { get; }
        public MatchTactics Tactics { get; }

        public MatchTacticalChange(int minute, MatchTactics tactics)
        {
            if (minute < 1 || minute > 90) throw new ArgumentOutOfRangeException(nameof(minute));
            Minute = minute;
            Tactics = tactics ?? throw new ArgumentNullException(nameof(tactics));
        }
    }
}