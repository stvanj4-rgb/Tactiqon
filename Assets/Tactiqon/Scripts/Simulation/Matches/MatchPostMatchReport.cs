using System;
using System.Linq;

namespace Tactiqon.Simulation.Matches
{
    /// <summary>Compact post-match analysis built from the authoritative match result.</summary>
    public sealed class MatchPostMatchReport
    {
        public string HomeClubId { get; }
        public string AwayClubId { get; }
        public int HomeGoals { get; }
        public int AwayGoals { get; }
        public string Outcome { get; }
        public MatchPlayerPerformance PlayerOfTheMatch { get; }
        public System.Collections.Generic.IReadOnlyList<MatchPlayerPerformance> TopPerformers { get; }
        public System.Collections.Generic.IReadOnlyList<MatchEvent> KeyEvents { get; }
        public int TotalShots { get; }
        public int TotalShotsOnTarget { get; }
        public int TotalCards { get; }
        public int TotalSubstitutions { get; }
        public int TotalSaves { get; }
        public int TotalKeyPasses { get; }
        public int TotalTackles { get; }
        public decimal PassAccuracy { get; }

        public MatchPostMatchReport(MatchDayResult result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            HomeClubId = result.HomeClubId;
            AwayClubId = result.AwayClubId;
            HomeGoals = result.HomeGoals;
            AwayGoals = result.AwayGoals;
            Outcome = HomeGoals > AwayGoals ? "HomeWin" : AwayGoals > HomeGoals ? "AwayWin" : "Draw";
            TopPerformers = result.PlayerPerformances.Where(player => player.MinutesPlayed > 0)
                .OrderByDescending(player => player.Rating)
                .ThenByDescending(player => player.Goals + player.Assists)
                .ThenByDescending(player => player.MinutesPlayed)
                .Take(5).ToList().AsReadOnly();
            PlayerOfTheMatch = TopPerformers.FirstOrDefault();
            KeyEvents = result.Events.Where(item => item.Type == MatchEventType.Goal ||
                item.Type == MatchEventType.RedCard || item.Type == MatchEventType.HalfTime ||
                item.Type == MatchEventType.FullTime || item.Type == MatchEventType.Save ||
                item.Type == MatchEventType.KeyPass || item.Type == MatchEventType.Tackle)
                .Take(25).ToList().AsReadOnly();
            TotalShots = result.HomeStatistics.Shots + result.AwayStatistics.Shots;
            TotalShotsOnTarget = result.HomeStatistics.ShotsOnTarget + result.AwayStatistics.ShotsOnTarget;
            TotalCards = result.HomeStatistics.YellowCards + result.AwayStatistics.YellowCards +
                         result.HomeStatistics.RedCards + result.AwayStatistics.RedCards;
            TotalSubstitutions = result.Substitutions.Count;
            TotalSaves = result.HomeStatistics.Saves + result.AwayStatistics.Saves;
            TotalKeyPasses = result.PlayerPerformances.Sum(player => player.KeyPasses);
            TotalTackles = result.PlayerPerformances.Sum(player => player.Tackles);
            int attempted = result.HomeStatistics.PassesAttempted + result.AwayStatistics.PassesAttempted;
            int completed = result.HomeStatistics.PassesCompleted + result.AwayStatistics.PassesCompleted;
            PassAccuracy = attempted == 0 ? 0m : decimal.Round(100m * completed / attempted, 1);
        }
    }
}