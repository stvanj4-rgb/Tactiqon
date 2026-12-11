using System;
using System.Collections.Generic;
using System.Linq;
namespace Tactiqon.Simulation.Matches
{
    /// <summary>Aggregates completed seeded matches for tuning; never modifies simulation outcomes.</summary>
    public static class MatchSimulationBalanceAnalyzer
    {
        public static MatchSimulationBalanceReport Analyze(IEnumerable<MatchDayResult> results)
        {
            if(results==null)throw new ArgumentNullException(nameof(results));
            var matches=results.Where(r=>r!=null).ToList();
            if(matches.Count==0)throw new ArgumentException("At least one completed match is required.",nameof(results));
            decimal count=matches.Count;
            decimal home=matches.Count(r=>r.HomeGoals>r.AwayGoals), draw=matches.Count(r=>r.HomeGoals==r.AwayGoals),
                away=matches.Count(r=>r.HomeGoals<r.AwayGoals);
            decimal shots=matches.Average(r=>(decimal)(r.HomeStatistics.Shots+r.AwayStatistics.Shots));
            decimal target=matches.Average(r=>(decimal)(r.HomeStatistics.ShotsOnTarget+r.AwayStatistics.ShotsOnTarget));
            decimal attempted=matches.Sum(r=>r.HomeStatistics.PassesAttempted+r.AwayStatistics.PassesAttempted);
            decimal completed=matches.Sum(r=>r.HomeStatistics.PassesCompleted+r.AwayStatistics.PassesCompleted);
            return new MatchSimulationBalanceReport(matches.Count,
                matches.Average(r=>(decimal)(r.HomeGoals+r.AwayGoals)),100m*home/count,100m*draw/count,100m*away/count,
                shots,target,attempted==0?0m:100m*completed/attempted);
        }
    }
}