using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Application.Career;
using Tactiqon.Application.Competitions;
using Tactiqon.Domain;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Competitions;
using Tactiqon.Domain.Players;

namespace Tactiqon.Presentation.UI
{
    /// <summary>Connects UI screens to the generated world, club squads and league season.</summary>
    public sealed class TactiqonCareerUiDataSource : ITactiqonUiDataSource
    {
        private readonly GeneratedFootballWorld _world;
        private readonly Club _club;
        private readonly LeagueDefinition _leagueDefinition;
        private readonly LeagueSeason _leagueSeason;
        private readonly CareerState _career;
        private string _selectedPlayerId;

        public TactiqonCareerUiDataSource(GeneratedFootballWorld world, string activeClubId,
            WorldCompetitionManager competitions, CareerState career)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            if (!_world.TryGetClub(activeClubId, out Club activeClub))
                throw new ArgumentException("The active club does not exist in the generated world.", nameof(activeClubId));
            _club = activeClub;
            if (competitions == null) throw new ArgumentNullException(nameof(competitions));
            _career = career ?? throw new ArgumentNullException(nameof(career));

            _leagueDefinition = _world.World.Countries
                .SelectMany(country => country.Leagues)
                .FirstOrDefault(league => league.ClubIds.Contains(activeClubId));
            if (_leagueDefinition == null)
                throw new InvalidOperationException("The active club is not assigned to a league.");
            _leagueSeason = competitions.GetLeague(_leagueDefinition.Id);
            Player firstPlayer = _club.Squad.FirstOrDefault();
            _selectedPlayerId = firstPlayer?.Id;
        }

        public string ClubName => _club.Name;
        public string CompetitionName => _leagueDefinition.Name;
        public string SeasonLabel => "Sezóna " + _career.CurrentDate.Year + "/" + (_career.CurrentDate.Year + 1).ToString().Substring(2);
        public long ClubBalance => _club.Finances.Balance;
        public long TransferBudget => _club.Finances.TransferBudget;
        public long WeeklyWageBudget => _club.Finances.WeeklyWageBudget;
        public long WeeklyWageTotal => _club.Finances.WeeklyWageTotal;
        public IReadOnlyList<Tactiqon.Domain.Clubs.FinancialTransaction> RecentTransactions =>
            _club.Finances.Transactions.OrderByDescending(item => item.Date).Take(8).ToList().AsReadOnly();
        public string StadiumName => _club.Commercial.Stadium.Name;
        public int StadiumCapacity => _club.Commercial.Stadium.Capacity;
        public int StadiumCondition => _club.Commercial.Stadium.Condition;
        public int SupporterBase => _club.Commercial.Supporters.SupporterBase;
        public int SupporterMood => _club.Commercial.Supporters.Mood;
        public int ClubReputation => _club.Commercial.Reputation.Value;
        public int LeaguePosition
        {
            get
            {
                IReadOnlyList<LeagueTableEntry> standings = _leagueSeason.Table.Standings;
                if (standings.All(entry => entry.Played == 0)) return 0;
                int index = standings.ToList().FindIndex(entry => entry.ClubId == _club.Id);
                return index < 0 ? 0 : index + 1;
            }
        }
        public int LeaguePoints => _leagueSeason.Table.Standings.FirstOrDefault(entry => entry.ClubId == _club.Id)?.Points ?? 0;
        public IReadOnlyList<Player> FirstTeamPlayers => _club.Squad;
        public Player SelectedPlayer => _club.Squad.FirstOrDefault(player => player.Id == _selectedPlayerId);
        public IReadOnlyList<LeagueTableEntry> LeagueStandings => _leagueSeason.Table.Standings;

        public string NextOpponent
        {
            get
            {
                LeagueFixture fixture = FindNextFixture();
                if (fixture == null) return "Program dokončen";
                string opponentId = fixture.HomeClubId == _club.Id ? fixture.AwayClubId : fixture.HomeClubId;
                return _world.TryGetClub(opponentId, out Club opponent) ? opponent.Name : "Neznámý soupeř";
            }
        }

        public string NextMatchLabel
        {
            get
            {
                LeagueFixture fixture = FindNextFixture();
                return fixture == null ? "Všechna utkání odehrána" :
                    fixture.Round + ". kolo • " + (fixture.HomeClubId == _club.Id ? "DOMA" : "VENKU");
            }
        }

        private LeagueFixture FindNextFixture()
        {
            for (int i = 0; i < _leagueSeason.Fixtures.Count; i++)
            {
                LeagueFixture fixture = _leagueSeason.Fixtures[i];
                if (!_leagueSeason.IsFixturePlayed(i) &&
                    (fixture.HomeClubId == _club.Id || fixture.AwayClubId == _club.Id))
                    return fixture;
            }
            return null;
        }

        public string GetClubName(string clubId)
        {
            return _world.TryGetClub(clubId, out Club club) ? club.Name : clubId;
        }

        public void SelectPlayer(string playerId)
        {
            if (!_club.Squad.Any(player => player.Id == playerId))
                throw new ArgumentException("The selected player is not in the active first team.", nameof(playerId));
            _selectedPlayerId = playerId;
        }
    }
}