using System.Collections.Generic;
using Tactiqon.Domain.Competitions;
using Tactiqon.Domain.Players;

namespace Tactiqon.Presentation.UI
{
    /// <summary>Read-only presentation contract backed by the active generated career.</summary>
    public interface ITactiqonUiDataSource
    {
        string ClubName { get; }
        string CompetitionName { get; }
        string SeasonLabel { get; }
        string NextOpponent { get; }
        string NextMatchLabel { get; }
        long ClubBalance { get; }
        long TransferBudget { get; }
        long WeeklyWageBudget { get; }
        long WeeklyWageTotal { get; }
        IReadOnlyList<Tactiqon.Domain.Clubs.FinancialTransaction> RecentTransactions { get; }
        string StadiumName { get; }
        int StadiumCapacity { get; }
        int StadiumCondition { get; }
        int SupporterBase { get; }
        int SupporterMood { get; }
        int ClubReputation { get; }
        int LeaguePosition { get; }
        int LeaguePoints { get; }
        IReadOnlyList<Player> FirstTeamPlayers { get; }
        Player SelectedPlayer { get; }
        IReadOnlyList<LeagueTableEntry> LeagueStandings { get; }
        string GetClubName(string clubId);
        void SelectPlayer(string playerId);
    }

    /// <summary>Clearly-labelled fallback data used only when no career has been created.</summary>
    public sealed class TactiqonPreviewDataSource : ITactiqonUiDataSource
    {
        public string ClubName => "Tactiqon FC";
        public string CompetitionName => "Alsvik Liga";
        public string SeasonLabel => "Náhledová sezóna";
        public string NextOpponent => "Soupeř bude doplněn";
        public string NextMatchLabel => "Kariéra zatím není načtena";
        public long ClubBalance => 0;
        public long TransferBudget => 0;
        public long WeeklyWageBudget => 0;
        public long WeeklyWageTotal => 0;
        public IReadOnlyList<Tactiqon.Domain.Clubs.FinancialTransaction> RecentTransactions => new List<Tactiqon.Domain.Clubs.FinancialTransaction>();
        public string StadiumName => "Stadion není načten";
        public int StadiumCapacity => 0;
        public int StadiumCondition => 0;
        public int SupporterBase => 0;
        public int SupporterMood => 0;
        public int ClubReputation => 0;
        public int LeaguePosition => 0;
        public int LeaguePoints => 0;
        public IReadOnlyList<Player> FirstTeamPlayers => new List<Player>();
        public Player SelectedPlayer => null;
        public IReadOnlyList<LeagueTableEntry> LeagueStandings => new List<LeagueTableEntry>();
        public string GetClubName(string clubId) => clubId;
        public void SelectPlayer(string playerId) { }
    }
}