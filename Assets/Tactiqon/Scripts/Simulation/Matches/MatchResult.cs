using System.Collections.Generic;

namespace Tactiqon.Simulation.Matches
{
    /// <summary>Immutable outcome produced by the match simulation.</summary>
    public sealed class MatchResult
    {
        public string HomeTeamId { get; }
        public string AwayTeamId { get; }
        public int HomeGoals { get; }
        public int AwayGoals { get; }
        public int HomeShots { get; }
        public int AwayShots { get; }
        public int HomePossession { get; }
        public int AwayPossession => 100 - HomePossession;
        public IReadOnlyList<MatchEvent> Events { get; }

        public MatchResult(string homeTeamId, string awayTeamId, int homeGoals, int awayGoals,
            int homeShots, int awayShots, int homePossession, IList<MatchEvent> events)
        {
            HomeTeamId = homeTeamId;
            AwayTeamId = awayTeamId;
            HomeGoals = homeGoals;
            AwayGoals = awayGoals;
            HomeShots = homeShots;
            AwayShots = awayShots;
            HomePossession = homePossession;
            Events = new List<MatchEvent>(events).AsReadOnly();
        }
    }
}
