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
        public bool CanMakeDecisions => State == MatchPlaybackState.Running ||
            State == MatchPlaybackState.Paused || State == MatchPlaybackState.HalfTime;

        internal MatchLiveStateSnapshot(MatchPlaybackState state, int minute, int speed,
            MatchTactics homeTactics, MatchTactics awayTactics, int homeSubs, int awaySubs)
        {
            State = state; Minute = minute; SpeedMultiplier = speed;
            HomeTactics = homeTactics; AwayTactics = awayTactics;
            HomePlannedSubstitutions = homeSubs; AwayPlannedSubstitutions = awaySubs;
        }
    }
}