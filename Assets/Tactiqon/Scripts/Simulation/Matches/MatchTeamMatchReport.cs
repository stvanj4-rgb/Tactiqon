using System.Collections.Generic;
using System.Linq;
namespace Tactiqon.Simulation.Matches
{
    public sealed class MatchTeamMatchReport
    {
        public string ClubId { get; }
        public int Goals { get; }
        public MatchTeamStatistics Statistics { get; }
        public decimal PassAccuracy { get; }
        public IReadOnlyList<MatchPlayerMatchReport> Players { get; }
        public MatchTeamMatchReport(string id,int goals,MatchTeamStatistics stats,IEnumerable<MatchPlayerMatchReport> players)
        {
            ClubId=id; Goals=goals; Statistics=stats;
            PassAccuracy=stats.PassesAttempted==0?0m:decimal.Round(100m*stats.PassesCompleted/stats.PassesAttempted,1);
            Players=(players??Enumerable.Empty<MatchPlayerMatchReport>()).ToList().AsReadOnly();
        }
    }
}