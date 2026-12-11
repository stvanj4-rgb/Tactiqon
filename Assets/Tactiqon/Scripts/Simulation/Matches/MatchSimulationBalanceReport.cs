namespace Tactiqon.Simulation.Matches
{
    public sealed class MatchSimulationBalanceReport
    {
        public int MatchesAnalyzed { get; }
        public decimal AverageTotalGoals { get; }
        public decimal HomeWinRate { get; }
        public decimal DrawRate { get; }
        public decimal AwayWinRate { get; }
        public decimal AverageShots { get; }
        public decimal AverageShotsOnTarget { get; }
        public decimal AveragePassAccuracy { get; }
        public MatchSimulationBalanceReport(int count,decimal goals,decimal home,decimal draw,decimal away,
            decimal shots,decimal onTarget,decimal accuracy)
        { MatchesAnalyzed=count; AverageTotalGoals=goals; HomeWinRate=home; DrawRate=draw; AwayWinRate=away;
          AverageShots=shots; AverageShotsOnTarget=onTarget; AveragePassAccuracy=accuracy; }
    }
}