using System;
using System.Linq;
namespace Tactiqon.Simulation.Matches
{
    public static class MatchDebriefBuilder
    {
        public static MatchDebrief Build(MatchDayResult result)
        {
            if(result==null)throw new ArgumentNullException(nameof(result));
            var performances=result.PlayerPerformances;
            var homeReports=performances.Take(result.HomePlayerCount).Select(p=>new MatchPlayerMatchReport(p)).ToList();
            var awayReports=performances.Skip(result.HomePlayerCount).Take(result.AwayPlayerCount)
                .Select(p=>new MatchPlayerMatchReport(p)).ToList();
            var home=new MatchTeamMatchReport(result.HomeClubId,result.HomeGoals,result.HomeStatistics,homeReports);
            var away=new MatchTeamMatchReport(result.AwayClubId,result.AwayGoals,result.AwayStatistics,awayReports);
            return new MatchDebrief(home,away,null,new MatchPostMatchReport(result),
                MatchTimelineBuilder.Build(result.Events));
        }
    }
}