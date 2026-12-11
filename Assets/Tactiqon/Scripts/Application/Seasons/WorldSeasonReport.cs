using System.Collections.Generic;

namespace Tactiqon.Application.Seasons
{
    public sealed class WorldSeasonReport
    {
        public int SeasonNumber { get; }
        public int ClubsProcessed { get; }
        public int PlayersDeveloped { get; }
        public int PlayersPromoted { get; }
        public int PlayersReleased { get; }
        public int PlayersRetired { get; }
        public int NewAcademyPlayers { get; }
        public IReadOnlyList<ClubSeasonReport> ClubReports { get; }

        internal WorldSeasonReport(int seasonNumber, List<ClubSeasonReport> reports)
        {
            SeasonNumber = seasonNumber;
            ClubReports = reports.AsReadOnly();
            ClubsProcessed = reports.Count;
            foreach (ClubSeasonReport report in reports)
            {
                PlayersDeveloped += report.PlayersDeveloped;
                PlayersPromoted += report.PlayersPromoted;
                PlayersReleased += report.PlayersReleased;
                PlayersRetired += report.RetiredPlayers.Count;
                NewAcademyPlayers += report.NewAcademyPlayers.Count;
            }
        }
    }
}