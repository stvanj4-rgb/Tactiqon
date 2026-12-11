using System;

namespace Tactiqon.Application.Seasons
{
    public sealed class ClubDailyReport
    {
        public string ClubId { get; }
        public DateTime Date { get; }
        public int PlayersProcessed { get; }
        public int PlayersStillInjured { get; }
        public int PlayersRecovered { get; }
        public int TeamMorale { get; }
        public int Chemistry { get; }

        internal ClubDailyReport(string clubId, DateTime date, int processed, int injured,
            int recovered, int teamMorale, int chemistry)
        {
            ClubId = clubId; Date = date; PlayersProcessed = processed;
            PlayersStillInjured = injured; PlayersRecovered = recovered;
            TeamMorale = teamMorale; Chemistry = chemistry;
        }
    }
}