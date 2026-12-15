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
        public int FreeAgentsProcessed { get; }
        public IReadOnlyList<ClubSeasonReport> ClubReports { get; }

        internal WorldSeasonReport(int seasonNumber, List<ClubSeasonReport> reports,
            int freeAgentsProcessed = 0, int freeAgentsRetired = 0)
        {
            SeasonNumber = seasonNumber;
            ClubReports = reports.AsReadOnly();
            ClubsProcessed = reports.Count;

            int developed = 0;
            int promoted = 0;
            int released = 0;
            int retired = 0;
            int academyPlayers = 0;
            foreach (ClubSeasonReport report in reports)
            {
                developed += report.PlayersDeveloped;
                promoted += report.PlayersPromoted;
                released += report.PlayersReleased;
                retired += report.RetiredPlayers.Count;
                academyPlayers += report.NewAcademyPlayers.Count;
            }

            PlayersDeveloped = developed + freeAgentsProcessed;
            PlayersPromoted = promoted;
            PlayersReleased = released;
            PlayersRetired = retired + freeAgentsRetired;
            NewAcademyPlayers = academyPlayers;
            FreeAgentsProcessed = freeAgentsProcessed;
        }
    }
}