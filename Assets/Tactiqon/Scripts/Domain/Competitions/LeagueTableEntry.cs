namespace Tactiqon.Domain.Competitions
{
    /// <summary>Season statistics for one club in a league table.</summary>
    public sealed class LeagueTableEntry
    {
        public string ClubId { get; }
        public int Played { get; internal set; }
        public int Won { get; internal set; }
        public int Drawn { get; internal set; }
        public int Lost { get; internal set; }
        public int GoalsFor { get; internal set; }
        public int GoalsAgainst { get; internal set; }
        public int GoalDifference => GoalsFor - GoalsAgainst;
        public int Points => Won * 3 + Drawn;

        public LeagueTableEntry(string clubId)
        {
            ClubId = clubId;
        }
    }
}
