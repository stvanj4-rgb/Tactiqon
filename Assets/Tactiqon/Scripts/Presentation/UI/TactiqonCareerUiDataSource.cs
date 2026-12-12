using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Application.Career;
using Tactiqon.Application.Competitions;
using Tactiqon.Domain;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Competitions;
using Tactiqon.Domain.Players;
using Tactiqon.Simulation.Matches;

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
        private readonly WorldCompetitionManager _competitions;
        private MatchPlaybackSession _matchPlayback;
        private WorldCompetitionReport _lastMatchdayReport;
        private string _matchHomeName;
        private string _matchAwayName;
        private string _selectedPlayerId;

        public TactiqonCareerUiDataSource(GeneratedFootballWorld world, string activeClubId,
            WorldCompetitionManager competitions, CareerState career)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            if (!_world.TryGetClub(activeClubId, out Club activeClub))
                throw new ArgumentException("The active club does not exist in the generated world.", nameof(activeClubId));
            _club = activeClub;
            _competitions = competitions ?? throw new ArgumentNullException(nameof(competitions));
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
        public bool HasNextMatchday => FindNextFixture() != null;
        public string NextMatchdayLabel
        {
            get
            {
                LeagueFixture fixture = FindNextFixture();
                return fixture == null ? "Program ligy dokončen" :
                    fixture.Round + ". kolo • " + (fixture.HomeClubId == _club.Id ? "DOMA" : "VENKU");
            }
        }
        public bool HasMatchPlayback => _matchPlayback != null;
        public bool MatchPlaybackIsComplete => _matchPlayback != null && _matchPlayback.IsComplete;
        public bool MatchPlaybackIsHalfTime => _matchPlayback != null &&
            _matchPlayback.State == MatchPlaybackState.HalfTime;
        public int MatchPlaybackMinute => _matchPlayback == null ? 0 : _matchPlayback.CurrentMinute;
        public int MatchPlaybackSpeed => _matchPlayback == null ? 1 : _matchPlayback.SpeedMultiplier;
        public int MatchHomeGoals => _matchPlayback == null ? 0 : _matchPlayback.HomeGoals;
        public int MatchAwayGoals => _matchPlayback == null ? 0 : _matchPlayback.AwayGoals;
        public MatchTeamStatistics MatchHomeStatistics => _matchPlayback?.FinalResult?.HomeStatistics;
        public MatchTeamStatistics MatchAwayStatistics => _matchPlayback?.FinalResult?.AwayStatistics;
        public string MatchHomeName => _matchHomeName ?? string.Empty;
        public string MatchAwayName => _matchAwayName ?? string.Empty;
        public int LastMatchdayMatchCount => _lastMatchdayReport == null ? 0 : _lastMatchdayReport.MatchesPlayed;
        public IReadOnlyList<MatchEvent> MatchPlaybackEvents => _matchPlayback == null
            ? Array.Empty<MatchEvent>() : _matchPlayback.VisibleEvents;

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
            int index = FindNextFixtureIndex();
            return index < 0 ? null : _leagueSeason.Fixtures[index];
        }

        public string GetClubName(string clubId)
        {
            return _world.TryGetClub(clubId, out Club club) ? club.Name : clubId;
        }

        /// <summary>
        /// Simulates the next complete world matchday, including every league, then exposes
        /// the managed club's already-authoritative match as a paced presentation replay.
        /// </summary>
        public void PlayNextMatchday()
        {
            if (_matchPlayback != null && !_matchPlayback.IsComplete)
                throw new InvalidOperationException("Finish the current match presentation before starting another matchday.");

            int fixtureIndex = FindNextFixtureIndex();
            if (fixtureIndex < 0)
                throw new InvalidOperationException("There are no remaining league fixtures for the active club.");

            LeagueFixture fixture = _leagueSeason.Fixtures[fixtureIndex];
            Club home = GetClub(fixture.HomeClubId);
            Club away = GetClub(fixture.AwayClubId);
            MatchFormation formation = MatchFormation.Create433();
            MatchSquadRecommendation recommendation = MatchSquadAnalyzer.RecommendFirstTeam(_club, formation);
            MatchLineup managedLineup = MatchSquadAnalyzer.CreateLineup(_club, recommendation);
            var managedTactics = new MatchTactics(pressing: 58, tempo: 54, width: 52,
                defensiveLine: 50, mentality: 55);

            int seed = unchecked(20261212 + fixture.Round * 7919 + _career.SeasonNumber * 104729);
            _lastMatchdayReport = _competitions.PlayRound(fixture.Round, _career.CurrentDate,
                seed, _club.Id, managedLineup, managedTactics);

            MatchDayResult managedResult = _lastMatchdayReport.Matches.FirstOrDefault(match =>
                match.HomeClubId == _club.Id || match.AwayClubId == _club.Id);
            if (managedResult == null)
                throw new InvalidOperationException("The active club's match was not included in the simulated world round.");

            _matchHomeName = GetClubName(managedResult.HomeClubId);
            _matchAwayName = GetClubName(managedResult.AwayClubId);
            _matchPlayback = new MatchPlaybackSession(managedResult);
            _matchPlayback.Start();
        }

        public void AdvanceMatchPlayback(double realSeconds)
        {
            if (_matchPlayback == null)
                throw new InvalidOperationException("There is no match presentation to advance.");
            _matchPlayback.AdvanceFrame(realSeconds);
        }

        public void ContinueAfterHalfTime()
        {
            if (_matchPlayback == null)
                throw new InvalidOperationException("There is no match presentation to continue.");
            _matchPlayback.ContinueAfterHalfTime();
        }

        public void SetMatchPlaybackSpeed(int multiplier)
        {
            if (_matchPlayback == null)
                throw new InvalidOperationException("There is no match presentation to adjust.");
            _matchPlayback.SetSpeed(multiplier);
        }

        private int FindNextFixtureIndex()
        {
            for (int i = 0; i < _leagueSeason.Fixtures.Count; i++)
            {
                LeagueFixture fixture = _leagueSeason.Fixtures[i];
                if (!_leagueSeason.IsFixturePlayed(i) &&
                    (fixture.HomeClubId == _club.Id || fixture.AwayClubId == _club.Id))
                    return i;
            }
            return -1;
        }

        private Club GetClub(string clubId)
        {
            if (!_world.TryGetClub(clubId, out Club club))
                throw new InvalidOperationException("A scheduled club is missing from the generated world: " + clubId);
            return club;
        }

        public void SelectPlayer(string playerId)
        {
            if (!_club.Squad.Any(player => player.Id == playerId))
                throw new ArgumentException("The selected player is not in the active first team.", nameof(playerId));
            _selectedPlayerId = playerId;
        }
    }
}