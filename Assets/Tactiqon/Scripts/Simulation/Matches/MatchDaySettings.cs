using System;

namespace Tactiqon.Simulation.Matches
{
    public sealed class MatchDaySettings
    {
        public int Seed { get; }
        public int SeasonNumber { get; }
        public DateTime MatchDate { get; }
        public int MatchIntensity { get; }
        public string MatchId { get; }

        public MatchDaySettings(int seed, int seasonNumber, DateTime matchDate, int matchIntensity = 65, string matchId = null)
        {
            if (seasonNumber < 1) throw new ArgumentOutOfRangeException(nameof(seasonNumber));
            if (matchIntensity < 1 || matchIntensity > 100) throw new ArgumentOutOfRangeException(nameof(matchIntensity));
            if (matchId != null && string.IsNullOrWhiteSpace(matchId)) throw new ArgumentException("Match id cannot be blank.", nameof(matchId));
            Seed = seed; SeasonNumber = seasonNumber; MatchDate = matchDate.Date; MatchIntensity = matchIntensity; MatchId = matchId;
        }
    }
}