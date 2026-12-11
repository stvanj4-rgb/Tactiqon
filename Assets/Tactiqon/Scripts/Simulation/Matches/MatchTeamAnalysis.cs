using System;
namespace Tactiqon.Simulation.Matches
{
    public sealed class MatchTeamAnalysis
    {
        public string MorePossessionTeamId { get; }
        public string MoreShotsTeamId { get; }
        public string MoreAccuratePassingTeamId { get; }
        public string DisciplineAdvantageTeamId { get; }
        public decimal HomePassAccuracy { get; }
        public decimal AwayPassAccuracy { get; }
        public string Summary { get; }
        public MatchTeamAnalysis(MatchDayResult result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            MorePossessionTeamId = Compare(result.HomeStatistics.Possession, result.AwayStatistics.Possession, result.HomeClubId, result.AwayClubId);
            MoreShotsTeamId = Compare(result.HomeStatistics.Shots, result.AwayStatistics.Shots, result.HomeClubId, result.AwayClubId);
            HomePassAccuracy = Accuracy(result.HomeStatistics); AwayPassAccuracy = Accuracy(result.AwayStatistics);
            MoreAccuratePassingTeamId = Compare(HomePassAccuracy, AwayPassAccuracy, result.HomeClubId, result.AwayClubId);
            int homeDiscipline = result.HomeStatistics.Fouls + result.HomeStatistics.YellowCards * 2 + result.HomeStatistics.RedCards * 4;
            int awayDiscipline = result.AwayStatistics.Fouls + result.AwayStatistics.YellowCards * 2 + result.AwayStatistics.RedCards * 4;
            DisciplineAdvantageTeamId = Compare(awayDiscipline, homeDiscipline, result.HomeClubId, result.AwayClubId);
            Summary = "Possession: " + result.HomeStatistics.Possession + "%–" + result.AwayStatistics.Possession +
                "%. Shots: " + result.HomeStatistics.Shots + "–" + result.AwayStatistics.Shots +
                ". Pass accuracy: " + HomePassAccuracy + "%–" + AwayPassAccuracy + "%.";
        }
        private static decimal Accuracy(MatchTeamStatistics s) => s.PassesAttempted == 0 ? 0m :
            decimal.Round(100m * s.PassesCompleted / s.PassesAttempted, 1);
        private static string Compare<T>(T home, T away, string homeId, string awayId) where T : IComparable<T>
        {
            int value = home.CompareTo(away); return value == 0 ? null : value > 0 ? homeId : awayId;
        }
    }
}