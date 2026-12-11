using System;
using System.Linq;
namespace Tactiqon.Simulation.Matches
{
    public static class MatchDebriefBuilder
    {
        public static MatchDebrief Build(MatchDayResult result)
        {
            if(result==null)throw new ArgumentNullException(nameof(result));
            var players=result.PlayerPerformances.Select(p=>new MatchPlayerMatchReport(p)).ToList();
            var homeIds=players.Where(p=>result.PlayerPerformances.Any(x=>x.Player.Id==p.PlayerId &&
                x.Player.CareerHistory.MatchesPlayed>0)).Select(p=>p.PlayerId).ToHashSet();
            var home=result.PlayerPerformances.Where(p=>p.Player.Id!=null).ToList();
            var homeReports=home.Where(p=>p.Player.Id!=null).Select(p=>new MatchPlayerMatchReport(p)).ToList();
            var homeTeam=new MatchTeamMatchReport(result.HomeClubId,result.HomeGoals,result.HomeStatistics,
                homeReports.Take(11));
            var awayTeam=new MatchTeamMatchReport(result.AwayClubId,result.AwayGoals,result.AwayStatistics,
                homeReports.Skip(11));
            return new MatchDebrief(homeTeam,awayTeam,null,new MatchPostMatchReport(result),
                MatchTimelineBuilder.Build(result.Events));
        }
    }
}