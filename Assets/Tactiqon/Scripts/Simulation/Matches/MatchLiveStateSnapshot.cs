using System.Collections.Generic;

namespace Tactiqon.Simulation.Matches
{
    /// <summary>Read-only state for a match HUD, halftime panel or manager controls.</summary>
    public sealed class MatchLiveStateSnapshot
    {
        public MatchPlaybackState State { get; }
        public int Minute { get; }
        public int SpeedMultiplier { get; }
        public MatchTactics HomeTactics { get; }
        public MatchTactics AwayTactics { get; }
        public int HomePlannedSubstitutions { get; }
        public int AwayPlannedSubstitutions { get; }
        public int HomeGoals { get; }
        public int AwayGoals { get; }
        public MatchTeamStatistics HomeStatistics { get; }
        public MatchTeamStatistics AwayStatistics { get; }
        public IReadOnlyList<MatchEvent> Events { get; }
        public bool CanMakeDecisions => State == MatchPlaybackState.Running ||
            State == MatchPlaybackState.Paused || State == MatchPlaybackState.HalfTime;

        internal MatchLiveStateSnapshot(MatchPlaybackState state, int minute, int speed,
            MatchTactics homeTactics, MatchTactics awayTactics, int homeSubs, int awaySubs,
            int homeGoals, int awayGoals, MatchTeamStatistics homeStatistics,
            MatchTeamStatistics awayStatistics, IReadOnlyList<MatchEvent> events)
        {
            State = state; Minute = minute; SpeedMultiplier = speed;
            HomeTactics = homeTactics; AwayTactics = awayTactics;
            HomePlannedSubstitutions = homeSubs; AwayPlannedSubstitutions = awaySubs;
            HomeGoals = homeGoals; AwayGoals = awayGoals;
            HomeStatistics = homeStatistics; AwayStatistics = awayStatistics;
            Events = events == null ? new List<MatchEvent>().AsReadOnly() : new List<MatchEvent>(events).AsReadOnly();
        }
    }
}