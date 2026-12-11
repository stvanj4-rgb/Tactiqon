using System;
using System.Collections.Generic;

namespace Tactiqon.Application.Seasons
{
    public sealed class WorldDailyReport
    {
        public DateTime Date { get; }
        public int ClubsProcessed { get; }
        public int PlayersProcessed { get; }
        public int PlayersStillInjured { get; }
        public int PlayersRecovered { get; }
        public int AverageTeamMorale { get; }
        public int AverageChemistry { get; }
        public IReadOnlyList<ClubDailyReport> ClubReports { get; }

        internal WorldDailyReport(DateTime date, List<ClubDailyReport> reports)
        {
            Date = date.Date;
            ClubReports = reports.AsReadOnly();
            ClubsProcessed = reports.Count;
            int players = 0, injured = 0, recovered = 0, morale = 0, chemistry = 0;
            foreach (ClubDailyReport report in reports)
            {
                players += report.PlayersProcessed;
                injured += report.PlayersStillInjured;
                recovered += report.PlayersRecovered;
                morale += report.TeamMorale;
                chemistry += report.Chemistry;
            }
            PlayersProcessed = players;
            PlayersStillInjured = injured;
            PlayersRecovered = recovered;
            AverageTeamMorale = reports.Count == 0 ? 0 : morale / reports.Count;
            AverageChemistry = reports.Count == 0 ? 0 : chemistry / reports.Count;
        }
    }
}