using System.Collections.Generic;

namespace Tactiqon.Simulation.Matches
{
    public sealed class MatchDayResult
    {
        public string HomeClubId { get; }
        public string AwayClubId { get; }
        public int HomeGoals { get; }
        public int AwayGoals { get; }
        public MatchTeamStatistics HomeStatistics { get; }
        public MatchTeamStatistics AwayStatistics { get; }
        public IReadOnlyList<MatchEvent> Events { get; }
        public IReadOnlyList<MatchPlayerPerformance> PlayerPerformances { get; }
        public IReadOnlyList<MatchSubstitutionRecord> Substitutions { get; }
        public int HomePlayerCount { get; }
        public int AwayPlayerCount { get; }

        internal MatchDayResult(string homeId, string awayId, int homeGoals, int awayGoals,
            MatchTeamStatistics home, MatchTeamStatistics away, List<MatchEvent> events,
            List<MatchPlayerPerformance> performances, List<MatchSubstitutionRecord> substitutions, int homePlayerCount)
        {
            HomeClubId = homeId; AwayClubId = awayId; HomeGoals = homeGoals; AwayGoals = awayGoals;
            HomeStatistics = home; AwayStatistics = away;
            Events = events.AsReadOnly(); PlayerPerformances = performances.AsReadOnly();
            Substitutions = substitutions.AsReadOnly();
            HomePlayerCount = homePlayerCount < 0 ? 0 : homePlayerCount > performances.Count ? performances.Count : homePlayerCount;
            AwayPlayerCount = performances.Count - HomePlayerCount;
        }
    }

    public sealed class MatchSubstitutionRecord
    {
        public int Minute { get; }
        public string PlayerOffId { get; }
        public string PlayerOnId { get; }

        internal MatchSubstitutionRecord(int minute, string offId, string onId)
        { Minute = minute; PlayerOffId = offId; PlayerOnId = onId; }
    }
}