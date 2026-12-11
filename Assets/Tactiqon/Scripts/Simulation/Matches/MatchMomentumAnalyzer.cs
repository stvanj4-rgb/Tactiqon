using System;
using System.Linq;
namespace Tactiqon.Simulation.Matches
{
    /// <summary>Estimates recent momentum from observable match events and live statistics.</summary>
    public static class MatchMomentumAnalyzer
    {
        public static MatchMomentumReport Analyze(MatchLiveStateSnapshot snapshot,string homeId,string awayId,int windowMinutes=15)
        {
            if(snapshot==null)throw new ArgumentNullException(nameof(snapshot));
            int from=Math.Max(0,snapshot.Minute-Math.Max(1,windowMinutes));
            int home=50,away=50;
            foreach(var e in snapshot.Events.Where(e=>e.Minute>=from && e.Minute<=snapshot.Minute))
            {
                int weight=e.Type==MatchEventType.Goal?18:e.Type==MatchEventType.Shot?5:
                    e.Type==MatchEventType.Save?3:e.Type==MatchEventType.Corner?2:
                    e.Type==MatchEventType.RedCard?10:e.Type==MatchEventType.KeyPass?2:0;
                if(e.TeamId==homeId)home+=weight;
                else if(e.TeamId==awayId)away+=weight;
            }
            int homeShots=snapshot.HomeStatistics?.Shots??0, awayShots=snapshot.AwayStatistics?.Shots??0;
            home+=Math.Min(12,homeShots); away+=Math.Min(12,awayShots);
            string explanation=home==away?"The recent match flow is balanced.":
                home>away?"The home side has created more recent attacking pressure.":"The away side has created more recent attacking pressure.";
            return new MatchMomentumReport(home,away,explanation);
        }
    }
}