using System;
using System.Collections.Generic;
using System.Linq;

namespace Tactiqon.Simulation.Matches
{
    /// <summary>
    /// Aggregates completed seeded matches for tuning; never modifies simulation outcomes.
    /// Invalid or internally inconsistent match records are rejected instead of hidden
    /// inside aggregate averages.
    /// </summary>
    public static class MatchSimulationBalanceAnalyzer
    {
        public static MatchSimulationBalanceReport Analyze(IEnumerable<MatchDayResult> results)
        {
            if (results == null) throw new ArgumentNullException(nameof(results));
            List<MatchDayResult> matches = results.ToList();
            if (matches.Count == 0)
                throw new ArgumentException("At least one completed match is required.", nameof(results));

            foreach (MatchDayResult match in matches)
                ValidateMatch(match);

            decimal count = matches.Count;
            decimal homeWins = matches.Count(r => r.HomeGoals > r.AwayGoals);
            decimal draws = matches.Count(r => r.HomeGoals == r.AwayGoals);
            decimal awayWins = matches.Count(r => r.HomeGoals < r.AwayGoals);
            decimal totalShots = matches.Sum(r =>
                (decimal)r.HomeStatistics.Shots + r.AwayStatistics.Shots);
            decimal totalShotsOnTarget = matches.Sum(r =>
                (decimal)r.HomeStatistics.ShotsOnTarget + r.AwayStatistics.ShotsOnTarget);
            decimal attemptedPasses = matches.Sum(r =>
                (decimal)r.HomeStatistics.PassesAttempted + r.AwayStatistics.PassesAttempted);
            decimal completedPasses = matches.Sum(r =>
                (decimal)r.HomeStatistics.PassesCompleted + r.AwayStatistics.PassesCompleted);

            return new MatchSimulationBalanceReport(
                matches.Count,
                matches.Average(r => (decimal)(r.HomeGoals + r.AwayGoals)),
                matches.Average(r => (decimal)r.HomeGoals),
                matches.Average(r => (decimal)r.AwayGoals),
                matches.Average(r => (decimal)(r.HomeGoals - r.AwayGoals)),
                100m * homeWins / count,
                100m * draws / count,
                100m * awayWins / count,
                matches.Average(r => (decimal)(r.HomeStatistics.Shots + r.AwayStatistics.Shots)),
                matches.Average(r => (decimal)(r.HomeStatistics.ShotsOnTarget + r.AwayStatistics.ShotsOnTarget)),
                totalShots == 0 ? 0m : 100m * totalShotsOnTarget / totalShots,
                attemptedPasses == 0 ? 0m : 100m * completedPasses / attemptedPasses,
                100m * matches.Count(r => r.HomeGoals > 0 && r.AwayGoals > 0) / count,
                100m * matches.Count(r => r.HomeGoals == 0 && r.AwayGoals == 0) / count,
                100m * matches.Count(r => r.HomeGoals + r.AwayGoals >= 5) / count);
        }

        private static void ValidateMatch(MatchDayResult match)
        {
            if (match == null)
                throw new ArgumentException("Completed match results cannot contain null entries.", nameof(match));
            if (match.HomeStatistics == null || match.AwayStatistics == null)
                throw new ArgumentException("Completed matches must contain both teams' statistics.", nameof(match));
            if (match.HomeGoals < 0 || match.AwayGoals < 0 ||
                match.HomeStatistics.Goals != match.HomeGoals ||
                match.AwayStatistics.Goals != match.AwayGoals)
                throw new ArgumentException("Match scores must be non-negative and agree with team statistics.", nameof(match));

            ValidateTeamStatistics(match.HomeStatistics, nameof(match.HomeStatistics));
            ValidateTeamStatistics(match.AwayStatistics, nameof(match.AwayStatistics));
        }

        private static void ValidateTeamStatistics(MatchTeamStatistics statistics, string parameterName)
        {
            if (statistics.Shots < 0 || statistics.ShotsOnTarget < 0 ||
                statistics.ShotsOnTarget > statistics.Shots ||
                statistics.PassesAttempted < 0 || statistics.PassesCompleted < 0 ||
                statistics.PassesCompleted > statistics.PassesAttempted)
                throw new ArgumentException("Match statistics contain impossible shot or passing totals.", parameterName);
        }
    }
}