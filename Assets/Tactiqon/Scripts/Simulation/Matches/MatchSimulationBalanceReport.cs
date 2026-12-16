namespace Tactiqon.Simulation.Matches
{
    /// <summary>Descriptive outcome and match-flow metrics for a completed match batch.</summary>
    public sealed class MatchSimulationBalanceReport
    {
        public int MatchesAnalyzed { get; }
        public decimal AverageTotalGoals { get; }
        public decimal AverageHomeGoals { get; }
        public decimal AverageAwayGoals { get; }
        public decimal AverageGoalDifference { get; }
        public decimal HomeWinRate { get; }
        public decimal DrawRate { get; }
        public decimal AwayWinRate { get; }
        public decimal AverageShots { get; }
        public decimal AverageShotsOnTarget { get; }
        public decimal ShotOnTargetRate { get; }
        public decimal AveragePassAccuracy { get; }
        public decimal BothTeamsScoredRate { get; }
        public decimal ScorelessMatchRate { get; }
        public decimal FivePlusGoalMatchRate { get; }

        public MatchSimulationBalanceReport(int count, decimal goals, decimal homeGoals,
            decimal awayGoals, decimal goalDifference, decimal home, decimal draw, decimal away,
            decimal shots, decimal onTarget, decimal shotOnTargetRate, decimal accuracy,
            decimal bothScored, decimal scoreless, decimal fivePlusGoals)
        {
            MatchesAnalyzed = count;
            AverageTotalGoals = goals;
            AverageHomeGoals = homeGoals;
            AverageAwayGoals = awayGoals;
            AverageGoalDifference = goalDifference;
            HomeWinRate = home;
            DrawRate = draw;
            AwayWinRate = away;
            AverageShots = shots;
            AverageShotsOnTarget = onTarget;
            ShotOnTargetRate = shotOnTargetRate;
            AveragePassAccuracy = accuracy;
            BothTeamsScoredRate = bothScored;
            ScorelessMatchRate = scoreless;
            FivePlusGoalMatchRate = fivePlusGoals;
        }
    }
}