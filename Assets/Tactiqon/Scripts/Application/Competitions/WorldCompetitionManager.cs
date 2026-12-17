using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Application.Seasons;
using Tactiqon.Domain;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Competitions;
using Tactiqon.Domain.Players;
using Tactiqon.Simulation.Matches;

namespace Tactiqon.Application.Competitions
{
    /// <summary>
    /// Owns all domestic and continental competitions for one generated world.
    /// The managed club's fixture is deferred to the live controller; AI fixtures
    /// use deterministic quick simulation while retaining full career consequences.
    /// </summary>
    public sealed class WorldCompetitionManager
    {
        private readonly GeneratedFootballWorld _world;
        private readonly int _seasonNumber;
        private readonly Dictionary<string, LeagueSeason> _leagues =
            new Dictionary<string, LeagueSeason>(StringComparer.Ordinal);
        private readonly HashSet<int> _playedWorldRounds = new HashSet<int>();
        private readonly AcademyCompetitionManager _academyCompetitions;
        private readonly BTeamCompetitionManager _bTeamCompetitions;
        private readonly DomesticCupManager _domesticCups;
        private ChampionsLeagueSeason _championsLeague;
        private DeferredManagedRound _deferredManagedRound;
        private LiveMatchController _deferredLiveController;
        private bool _seasonFinalized;
        private int _activeWorldRoundSeed;

        private sealed class DeferredManagedRound
        {
            public int Round;
            public DateTime MatchDate;
            public List<MatchDayResult> Results;
            public List<MatchDayResult> LeagueResults;
            public LeagueSeason League;
            public int FixtureIndex;
            public Club Home;
            public Club Away;
            public MatchDaySettings Settings;
            public double WeatherFactor;
            public double MatchImportance;
            public bool IsOptionalTeamMatch;
            public int OptionalTeamType;
            public int MatchKind;
            public int WorldRoundSeed;
            public string CompetitionId;
            public string ManagedClubId;
            public KnockoutCompetitionSeason Knockout;
            public MatchLineup HomeLineup;
            public MatchLineup AwayLineup;
            public MatchTactics HomeTactics;
            public MatchTactics AwayTactics;
        }

        public int SeasonNumber => _seasonNumber;
        internal bool HasFinalizedSeason => _seasonFinalized;
        public AcademyCompetitionManager AcademyCompetitions => _academyCompetitions;
        public BTeamCompetitionManager BTeamCompetitions => _bTeamCompetitions;
        public DomesticCupManager DomesticCups => _domesticCups;
        public ChampionsLeagueSeason ChampionsLeague => _championsLeague;
        public LeagueMovementReport LastBTeamMovementReport { get; private set; }
        public bool IsSeasonReadyToFinalize => IsReadyToFinalize;
        internal bool HasDeferredManagedRound => _deferredManagedRound != null;
        public bool HasDeferredManagedMatch => _deferredManagedRound != null;
        public LiveMatchController DeferredLiveController => _deferredLiveController;
        internal int DeferredRoundNumber => _deferredManagedRound == null ? 0 : _deferredManagedRound.Round;
        internal DateTime DeferredRoundDate => _deferredManagedRound == null ? default(DateTime) : _deferredManagedRound.MatchDate;
        internal string DeferredLeagueId => _deferredManagedRound == null ? null :
            (_deferredManagedRound.League == null ? _deferredManagedRound.CompetitionId :
                _deferredManagedRound.League.LeagueId);
        internal int DeferredFixtureIndex => _deferredManagedRound == null ? -1 : _deferredManagedRound.FixtureIndex;
        internal double DeferredWeatherFactor => _deferredManagedRound == null ? 0 : _deferredManagedRound.WeatherFactor;
        internal double DeferredMatchImportance => _deferredManagedRound == null ? 0 : _deferredManagedRound.MatchImportance;
        internal int DeferredMatchKind => _deferredManagedRound == null ? 0 :
            _deferredManagedRound.MatchKind;
        internal int DeferredTeamType => _deferredManagedRound == null ? 0 : _deferredManagedRound.OptionalTeamType;
        internal string DeferredManagedClubId => _deferredManagedRound == null ? null : _deferredManagedRound.ManagedClubId;
        internal int DeferredWorldRoundSeed => _deferredManagedRound == null ? 0 : _deferredManagedRound.WorldRoundSeed;
        public Club DeferredHomeClub => _deferredManagedRound?.Home;
        public Club DeferredAwayClub => _deferredManagedRound?.Away;
        public MatchLineup DeferredHomeLineup => _deferredManagedRound?.HomeLineup;
        public MatchLineup DeferredAwayLineup => _deferredManagedRound?.AwayLineup;
        public MatchTactics DeferredHomeTactics => _deferredManagedRound?.HomeTactics;
        public MatchTactics DeferredAwayTactics => _deferredManagedRound?.AwayTactics;

        public void UpdateDeferredManagedLineup(string managedClubId,
            MatchLineup lineup, MatchTactics tactics)
        {
            if (_deferredManagedRound == null || _deferredManagedRound.IsOptionalTeamMatch ||
                _deferredLiveController != null)
                throw new InvalidOperationException("A first-team deferred lineup can only be updated before its live match starts.");
            if (string.IsNullOrWhiteSpace(managedClubId) ||
                managedClubId != _deferredManagedRound.ManagedClubId ||
                lineup == null || tactics == null)
                throw new ArgumentException("Managed club, lineup and tactics are required.");
            if (_deferredManagedRound.Home.Id == managedClubId)
            {
                _deferredManagedRound.HomeLineup = lineup;
                _deferredManagedRound.HomeTactics = tactics;
                _deferredManagedRound.AwayLineup = BuildAiLineup(
                    _deferredManagedRound.Away, ~_deferredManagedRound.Settings.Seed);
                _deferredManagedRound.AwayTactics = BuildAiTactics(
                    _deferredManagedRound.Away, _deferredManagedRound.Home);
            }
            else if (_deferredManagedRound.Away.Id == managedClubId)
            {
                _deferredManagedRound.AwayLineup = lineup;
                _deferredManagedRound.AwayTactics = tactics;
                _deferredManagedRound.HomeLineup = BuildAiLineup(
                    _deferredManagedRound.Home, _deferredManagedRound.Settings.Seed);
                _deferredManagedRound.HomeTactics = BuildAiTactics(
                    _deferredManagedRound.Home, _deferredManagedRound.Away);
            }
            else
            {
                throw new InvalidOperationException("The deferred fixture does not contain the managed club.");
            }
        }

        public void RegisterDeferredLiveController(LiveMatchController controller)
        {
            if (_deferredManagedRound == null)
                throw new InvalidOperationException("There is no deferred managed fixture to attach a live controller to.");
            if (controller == null) throw new ArgumentNullException(nameof(controller));
            LiveMatchControllerSaveSnapshot checkpoint = controller.CaptureSaveSnapshot();
            if (checkpoint.MatchId != _deferredManagedRound.Settings.MatchId ||
                checkpoint.HomeClubId != _deferredManagedRound.Home.Id ||
                checkpoint.AwayClubId != _deferredManagedRound.Away.Id)
                throw new InvalidOperationException("The live controller does not match the deferred world fixture.");
            _deferredLiveController = controller;
        }

        internal void RestoreDeferredManagedRound(int round, DateTime matchDate, string leagueId,
            int fixtureIndex, double weatherFactor, double matchImportance, int matchKind,
            int teamType, LiveMatchControllerSaveSnapshot liveMatch, string managedClubId = null,
            int worldRoundSeed = 0)
        {
            if (_deferredManagedRound != null || _playedWorldRounds.Contains(round) ||
                round < 1 || round > 35 || string.IsNullOrWhiteSpace(leagueId) ||
                fixtureIndex < 0 || double.IsNaN(weatherFactor) || double.IsInfinity(weatherFactor) ||
                weatherFactor <= 0 || double.IsNaN(matchImportance) ||
                double.IsInfinity(matchImportance) || matchImportance <= 0 || liveMatch == null)
                throw new FormatException("Saved deferred managed fixture metadata is invalid.");

            LeagueSeason league = null;
            KnockoutCompetitionSeason knockout = null;
            LeagueFixture leagueFixture = null;
            KnockoutFixture knockoutFixture = null;
            Club home;
            Club away;
            string expectedId;
            bool optional = matchKind == 1 || matchKind == 2;

            if (matchKind >= 0 && matchKind <= 2)
            {
                if (matchKind == 0) _leagues.TryGetValue(leagueId, out league);
                else if (matchKind == 1) _bTeamCompetitions.Leagues.TryGetValue(leagueId, out league);
                else _academyCompetitions.Leagues.TryGetValue(leagueId, out league);
                if (league == null || fixtureIndex >= league.Fixtures.Count)
                    throw new FormatException("Saved deferred league fixture references an unknown competition.");
                leagueFixture = league.Fixtures[fixtureIndex];
                if (leagueFixture.Round != round || league.IsFixturePlayed(fixtureIndex))
                    throw new FormatException("Saved deferred league fixture is already played or belongs to another round.");
                home = GetClub(leagueFixture.HomeClubId);
                away = GetClub(leagueFixture.AwayClubId);
                expectedId = leagueId + "_season_" + _seasonNumber +
                    "_round_" + round + "_fixture_" + fixtureIndex +
                    (optional ? "_team_" + teamType : string.Empty);
                if (optional && teamType != (int)ClubTeamType.BTeam &&
                    teamType != (int)ClubTeamType.U15 && teamType != (int)ClubTeamType.U19)
                    throw new FormatException("Saved optional team type is invalid.");
            }
            else if (matchKind == 3)
            {
                int cupRound = round / 4;
                if (round % 4 != 0 || cupRound < 1 || cupRound > 7)
                    throw new FormatException("Saved domestic cup world round is invalid.");
                string countryId = leagueId.EndsWith("_domestic_cup", StringComparison.Ordinal)
                    ? leagueId.Substring(0, leagueId.Length - "_domestic_cup".Length) : null;
                if (string.IsNullOrWhiteSpace(countryId))
                    throw new FormatException("Saved domestic cup competition identity is invalid.");
                knockout = _domesticCups.GetCup(countryId);
                knockoutFixture = knockout.GetCurrentFixture(fixtureIndex);
                if (knockoutFixture == null || knockoutFixture.Round != cupRound ||
                    knockoutFixture.Result != null)
                    throw new FormatException("Saved domestic cup fixture is invalid.");
                home = GetClub(knockoutFixture.HomeClubId);
                away = GetClub(knockoutFixture.AwayClubId);
                _domesticCups.RestoreDeferredManagedFixture(countryId, cupRound,
                    fixtureIndex, matchDate, liveMatch.Seed);
                expectedId = knockout.CompetitionId + "_season_" + _seasonNumber +
                    "_round_" + cupRound + "_fixture_" + fixtureIndex;
            }
            else if (matchKind == 4)
            {
                if (leagueId != "champions_league")
                    throw new FormatException("Saved Champions League competition identity is invalid.");
                int championsRound = (round - 2) / 4 + 1;
                if (round < 2 || round > 30 || (round - 2) % 4 != 0)
                    throw new FormatException("Saved Champions League league-phase world round is invalid.");
                if (fixtureIndex >= _championsLeague.LeagueFixtures.Count)
                    throw new FormatException("Saved Champions League fixture index is invalid.");
                leagueFixture = _championsLeague.LeagueFixtures[fixtureIndex];
                if (leagueFixture.Round != championsRound ||
                    _championsLeague.LeagueResults.ContainsKey(fixtureIndex) ||
                    _championsLeague.PlayedLeagueRounds.Contains(championsRound))
                    throw new FormatException("Saved Champions League fixture is already played or belongs to another round.");
                home = GetClub(leagueFixture.HomeClubId);
                away = GetClub(leagueFixture.AwayClubId);
                expectedId = "champions_league_season_" + _seasonNumber +
                    "_round_" + championsRound + "_fixture_" + fixtureIndex;
            }
            else if (matchKind == 5 || matchKind == 6)
            {
                knockout = matchKind == 5 ? _championsLeague.Playoff : _championsLeague.Knockout;
                if (knockout == null || knockout.CompetitionId != leagueId)
                    throw new FormatException("Saved Champions League knockout competition is missing or mismatched.");
                knockoutFixture = knockout.GetCurrentFixture(fixtureIndex);
                if (knockoutFixture == null || knockoutFixture.Result != null ||
                    (matchKind == 5 && knockoutFixture.Round != 1) ||
                    (matchKind == 6 && knockoutFixture.Round != round - 31))
                    throw new FormatException("Saved Champions League knockout fixture is invalid.");
                home = GetClub(knockoutFixture.HomeClubId);
                away = GetClub(knockoutFixture.AwayClubId);
                if (matchKind == 5)
                    _championsLeague.RestoreDeferredPlayoffFixture(fixtureIndex, matchDate, liveMatch.Seed);
                else
                    _championsLeague.RestoreDeferredKnockoutFixture(fixtureIndex, matchDate, liveMatch.Seed);
                expectedId = knockout.CompetitionId + "_season_" + _seasonNumber +
                    "_round_" + knockoutFixture.Round + "_fixture_" + fixtureIndex;
            }
            else
            {
                throw new FormatException("Saved deferred match competition type is invalid.");
            }

            var settings = new MatchDaySettings(liveMatch.Seed, _seasonNumber,
                matchDate, liveMatch.MatchIntensity, liveMatch.MatchId);
            DateTime liveMatchDate = DateTime.Parse(liveMatch.MatchDate,
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.RoundtripKind);
            if (liveMatchDate.Date != matchDate.Date || settings.MatchId != expectedId ||
                (optional && (liveMatch.HomeTeam != teamType || liveMatch.AwayTeam != teamType)) ||
                (!optional && (liveMatch.HomeTeam != (int)ClubTeamType.FirstTeam ||
                    liveMatch.AwayTeam != (int)ClubTeamType.FirstTeam)))
                throw new FormatException("Saved live controller does not match the deferred fixture identity.");

            var results = new List<MatchDayResult>();
            var leagueResults = new List<MatchDayResult>();
            if (matchKind == 0)
            {
                foreach (LeagueSeason item in _leagues.Values)
                foreach (KeyValuePair<int, MatchDayResult> result in item.DetailedResults)
                    if (item.Fixtures[result.Key].Round == round)
                    {
                        results.Add(result.Value);
                        leagueResults.Add(result.Value);
                    }
            }
            if (string.IsNullOrWhiteSpace(managedClubId) ||
                (home.Id != managedClubId && away.Id != managedClubId))
                throw new FormatException("Saved deferred match does not contain the managed career club.");
            _deferredManagedRound = new DeferredManagedRound
            {
                Round = round, MatchDate = matchDate.Date, Results = results,
                LeagueResults = leagueResults, League = league,
                FixtureIndex = fixtureIndex, Home = home, Away = away,
                Settings = settings, WeatherFactor = weatherFactor,
                MatchImportance = matchImportance, IsOptionalTeamMatch = optional,
                OptionalTeamType = teamType, MatchKind = matchKind,
                CompetitionId = leagueId, Knockout = knockout,
                ManagedClubId = managedClubId, WorldRoundSeed = worldRoundSeed
            };
            _deferredLiveController = liveMatch.Restore(_world);
            _deferredManagedRound.HomeLineup = _deferredLiveController.HomeLineup;
            _deferredManagedRound.AwayLineup = _deferredLiveController.AwayLineup;
            _deferredManagedRound.HomeTactics = _deferredLiveController.HomeTactics;
            _deferredManagedRound.AwayTactics = _deferredLiveController.AwayTactics;
        }
        internal IReadOnlyCollection<int> PlayedWorldRounds => _playedWorldRounds;

        internal void RestoreLeague(LeagueSeason league)
        {
            if (league == null || !_leagues.ContainsKey(league.LeagueId))
                throw new FormatException("Saved competition references an unknown league.");
            _leagues[league.LeagueId] = league;
        }

        internal void RestoreAcademyLeague(LeagueSeason league)
        {
            _academyCompetitions.RestoreLeague(league);
        }

        internal void RestoreBTeamLeague(LeagueSeason league)
        {
            _bTeamCompetitions.RestoreLeague(league);
        }

        internal void RestorePlayedBTeamRounds(IEnumerable<int> rounds)
        {
            _bTeamCompetitions.RestorePlayedRounds(rounds);
        }

        internal void RestoreDomesticCup(KnockoutCompetitionSeason cup)
        {
            if (cup == null || !cup.CompetitionId.EndsWith("_domestic_cup", StringComparison.Ordinal))
                throw new FormatException("Saved domestic cup identity is invalid.");
            string countryId = cup.CompetitionId.Substring(0,
                cup.CompetitionId.Length - "_domestic_cup".Length);
            _domesticCups.RestoreCup(countryId, cup);
        }

        internal void RestorePlayedDomesticCupRounds(IEnumerable<int> rounds)
        {
            _domesticCups.RestorePlayedRounds(rounds);
        }

        internal void RestoreChampionsLeague(ChampionsLeagueSeason season)
        {
            if (season == null || season.SeasonNumber != _seasonNumber)
                throw new FormatException("Saved Champions League season does not match the world competition season.");
            _championsLeague = season;
        }

        internal void RestorePlayedWorldRounds(IEnumerable<int> rounds)
        {
            if (rounds == null) throw new ArgumentNullException(nameof(rounds));
            foreach (int round in rounds)
            {
                if (round < 1 || round > 35 || !_playedWorldRounds.Add(round))
                    throw new FormatException("Saved world competition rounds are invalid or duplicated.");
            }
        }
        public int LeagueCount => _leagues.Count;
        public IReadOnlyDictionary<string, LeagueSeason> Leagues => _leagues;

        public bool IsReadyToFinalize =>
            !_seasonFinalized &&
            _deferredManagedRound == null &&
            _playedWorldRounds.Count == 35 &&
            Enumerable.Range(1, 35).All(round => _playedWorldRounds.Contains(round)) &&
            _leagues.Values.All(league => league.IsComplete) &&
            _academyCompetitions.Leagues.Values.All(league => league.IsComplete) &&
            _bTeamCompetitions.IsComplete &&
            _domesticCups.IsComplete &&
            _championsLeague.IsComplete;

        public WorldCompetitionManager(GeneratedFootballWorld world, int seasonNumber)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            if (seasonNumber < 1) throw new ArgumentOutOfRangeException(nameof(seasonNumber));
            _seasonNumber = seasonNumber;
            _academyCompetitions = new AcademyCompetitionManager(world);
            _bTeamCompetitions = new BTeamCompetitionManager(world, seasonNumber);
            _domesticCups = new DomesticCupManager(world, seasonNumber,
                world.Seed ^ StableHash("domestic_cups"));
            _championsLeague = new ChampionsLeagueSeason(world, seasonNumber,
                world.Seed ^ StableHash("champions_league"));

            foreach (FootballCountry country in world.World.Countries)
            foreach (LeagueDefinition definition in country.Leagues)
            {
                if (_leagues.ContainsKey(definition.Id))
                    throw new InvalidOperationException("Duplicate league id in generated world: " + definition.Id);
                _leagues.Add(definition.Id, new LeagueSeason(definition.Id, definition.ClubIds));
            }
        }

        /// <summary>
        /// Closes a fully completed domestic season and applies three automatic promotion
        /// and relegation places between each adjacent senior tier. Create the next
        /// WorldCompetitionManager only after this transition has completed.
        /// </summary>
        public void ValidateCanFinalizeSeason()
        {
            if (_seasonFinalized)
                throw new InvalidOperationException("This competition season has already been finalized.");
            if (_deferredManagedRound != null)
                throw new InvalidOperationException("A deferred managed match must be completed before the season can be finalized.");
            if (_playedWorldRounds.Count != 35 ||
                Enumerable.Range(1, 35).Any(round => !_playedWorldRounds.Contains(round)))
                throw new InvalidOperationException("All 35 world calendar rounds must be completed before the career season can close.");
            if (_leagues.Values.Any(league => !league.IsComplete))
                throw new InvalidOperationException("Every senior league fixture must be completed before promotion and relegation.");
            if (_academyCompetitions.Leagues.Values.Any(league => !league.IsComplete))
                throw new InvalidOperationException("Every academy league fixture must be completed before the world season can close.");
            if (!_bTeamCompetitions.IsComplete)
                throw new InvalidOperationException("Every B-team league fixture must be completed before reserve promotion and relegation.");
            if (!_domesticCups.IsComplete)
                throw new InvalidOperationException("Every domestic cup must be completed before the world season can close.");
            if (!_championsLeague.IsComplete)
                throw new InvalidOperationException("The Champions League final must be completed before the world season can close.");
            LeagueMovementProcessor.ValidateCanApply(_world, _leagues);
            _bTeamCompetitions.ValidateCanFinalizeSeason();
        }

        public LeagueMovementReport FinalizeSeason()
        {
            ValidateCanFinalizeSeason();
            // Preflight reserve movement before the senior processor mutates any league
            // membership, so a malformed B-team division cannot leave a half-closed world.
            LeagueMovementReport report = LeagueMovementProcessor.Apply(_world, _leagues);
            LastBTeamMovementReport = _bTeamCompetitions.FinalizeSeason();
            _seasonFinalized = true;
            return report;
        }

        public LeagueSeason GetLeague(string leagueId)
        {
            if (string.IsNullOrWhiteSpace(leagueId)) throw new ArgumentException("League id is required.", nameof(leagueId));
            if (!_leagues.TryGetValue(leagueId, out LeagueSeason season))
                throw new KeyNotFoundException("League does not exist in this world: " + leagueId);
            return season;
        }

        public WorldCompetitionReport PlayRound(int round, DateTime matchDate, int seed,
            string managedClubId = null, MatchLineup managedLineup = null,
            MatchTactics managedTactics = null, bool deferManagedMatch = false)
        {
            if (round < 1 || round > 35)
                throw new ArgumentOutOfRangeException(nameof(round),
                    "The world competition calendar contains exactly 35 matchday weeks.");
            if (_seasonFinalized)
                throw new InvalidOperationException("A finalized competition season cannot accept more fixtures.");
            _activeWorldRoundSeed = seed;
            if (_playedWorldRounds.Contains(round))
                throw new InvalidOperationException("This world competition round has already been played.");
            if (_deferredManagedRound != null)
                throw new InvalidOperationException("Complete the currently managed live match before starting another world round.");
            if (deferManagedMatch && string.IsNullOrWhiteSpace(managedClubId))
                throw new ArgumentException("A managed club is required when deferring its live match.", nameof(managedClubId));
            if (!string.IsNullOrWhiteSpace(managedClubId) &&
                (!_world.TryGetClub(managedClubId, out _) || managedLineup == null || managedTactics == null))
                throw new InvalidOperationException("A managed club requires a valid club id, lineup and tactics.");

            var results = new List<MatchDayResult>();
            var seniorLeagueResults = new List<MatchDayResult>();
            foreach (FootballCountry country in _world.World.Countries)
            foreach (LeagueDefinition definition in country.Leagues)
            {
                LeagueSeason league = GetLeague(definition.Id);
                for (int index = 0; index < league.Fixtures.Count; index++)
                {
                    LeagueFixture fixture = league.Fixtures[index];
                    if (fixture.Round != round || league.IsFixturePlayed(index)) continue;

                    Club home = GetClub(fixture.HomeClubId);
                    Club away = GetClub(fixture.AwayClubId);
                    bool isManagedFixture = fixture.HomeClubId == managedClubId || fixture.AwayClubId == managedClubId;
                    int matchSeed = seed ^ StableHash(definition.Id) ^ (index * 7919);
                    var settings = new MatchDaySettings(matchSeed, _seasonNumber, matchDate, 65,
                        definition.Id + "_season_" + _seasonNumber + "_round_" + round + "_fixture_" + index);
                    if (isManagedFixture && deferManagedMatch)
                    {
                        if (_deferredManagedRound != null)
                            throw new InvalidOperationException("Only one managed fixture can be deferred in a world round.");
                        MatchLineup deferredHomeLineup = fixture.HomeClubId == managedClubId
                            ? managedLineup : BuildAiLineup(home, matchSeed);
                        MatchLineup deferredAwayLineup = fixture.AwayClubId == managedClubId
                            ? managedLineup : BuildAiLineup(away, ~matchSeed);
                        MatchTactics deferredHomeTactics = fixture.HomeClubId == managedClubId
                            ? managedTactics : BuildAiTactics(home, away);
                        MatchTactics deferredAwayTactics = fixture.AwayClubId == managedClubId
                            ? managedTactics : BuildAiTactics(away, home);
                        _deferredManagedRound = new DeferredManagedRound
                        {
                            Round = round, MatchDate = matchDate.Date, Results = results,
                            LeagueResults = seniorLeagueResults, League = league,
                            FixtureIndex = index, Home = home, Away = away,
                            Settings = settings,
                            WeatherFactor = 0.88 + ((matchSeed & int.MaxValue) % 23) / 100.0,
                            MatchImportance = round >= league.Fixtures.Max(item => item.Round) - 1 ? 1.15 : 1.0,
                            MatchKind = 0, CompetitionId = definition.Id, ManagedClubId = managedClubId,
                            WorldRoundSeed = seed,
                            HomeLineup = deferredHomeLineup, AwayLineup = deferredAwayLineup,
                            HomeTactics = deferredHomeTactics, AwayTactics = deferredAwayTactics
                        };
                        continue;
                    }

                    MatchLineup homeLineup = fixture.HomeClubId == managedClubId
                        ? managedLineup : BuildAiLineup(home, seed ^ StableHash(home.Id) ^ index);
                    MatchLineup awayLineup = fixture.AwayClubId == managedClubId
                        ? managedLineup : BuildAiLineup(away, seed ^ StableHash(away.Id) ^ index);
                    MatchTactics homeTactics = fixture.HomeClubId == managedClubId
                        ? managedTactics : BuildAiTactics(home, away);
                    MatchTactics awayTactics = fixture.AwayClubId == managedClubId
                        ? managedTactics : BuildAiTactics(away, home);

                    MatchDayResult result = league.PlayQuickFixture(index, home, away,
                        homeLineup, awayLineup, homeTactics, awayTactics, settings);
                    results.Add(result);
                    seniorLeagueResults.Add(result);
                    string matchId = definition.Id + "_season_" + _seasonNumber + "_round_" + round + "_fixture_" + index;
                    double weatherFactor = 0.88 + ((matchSeed & int.MaxValue) % 23) / 100.0;
                    double matchImportance = round >= league.Fixtures.Max(item => item.Round) - 1 ? 1.15 : 1.0;
                    home.Commercial.ProcessHomeMatch(matchId, matchDate, home.Finances,
                        away.Commercial.Reputation.Value, matchImportance, weatherFactor,
                        result.HomeGoals, result.AwayGoals);
                }
            }

            bool championsLeagueRound = IsChampionsLeagueScheduledRound(round);
            // The calendar is continuous for all 35 weeks. Managed first-team ties in
            // cups and Europe are deferred in sequence after the league fixture.
            if (_deferredManagedRound == null)
            {
                if (_academyCompetitions.Leagues.Values.Any(league =>
                    league.Fixtures.Any(fixture => fixture.Round == round)))
                    _academyCompetitions.PlayRound(round, seed ^ StableHash("academy"), _seasonNumber);
                results.AddRange(_bTeamCompetitions.PlayRound(round, matchDate.AddDays(2),
                    seed ^ StableHash("b_teams")));

                bool cupDeferred = false;
                if (round % 4 == 0 && round / 4 <= 7)
                {
                    if (deferManagedMatch && !string.IsNullOrWhiteSpace(managedClubId))
                        cupDeferred = TryPrepareManagedCupMatch(round, matchDate, seed,
                            managedClubId, managedLineup, managedTactics, results, seniorLeagueResults);
                    else
                        results.AddRange(_domesticCups.PlayRound(round / 4, matchDate.AddDays(3),
                            seed ^ StableHash("domestic_cups")));
                }

                if (!cupDeferred && championsLeagueRound)
                {
                    if (deferManagedMatch && !string.IsNullOrWhiteSpace(managedClubId))
                        TryPrepareManagedChampionsLeagueMatch(round, matchDate, seed,
                            managedClubId, managedLineup, managedTactics, results, seniorLeagueResults);
                    else
                        results.AddRange(PlayChampionsLeagueRound(round, matchDate.AddDays(4), seed));
                }

                if (_deferredManagedRound == null) _playedWorldRounds.Add(round);
            }
            return new WorldCompetitionReport(round, matchDate.Date, _leagues.Count, seniorLeagueResults);
        }

        private bool TryPrepareManagedCupMatch(int worldRound, DateTime worldMatchDate,
            int seed, string managedClubId, MatchLineup managedLineup,
            MatchTactics managedTactics, List<MatchDayResult> results,
            List<MatchDayResult> leagueResults)
        {
            if (worldRound % 4 != 0 || worldRound / 4 > 7) return false;
            DateTime cupDate = worldMatchDate.AddDays(3);
            string countryId;
            KnockoutFixture fixture = _domesticCups.PlayRoundWithDeferredManagedFixture(
                worldRound / 4, cupDate, seed ^ StableHash("domestic_cups"),
                managedClubId, out countryId);
            if (fixture == null) return false;

            KnockoutCompetitionSeason cup = _domesticCups.GetCup(countryId);
            SetDeferredKnockoutMatch(worldRound, cupDate, cup.DeferredMatchSeed,
                cup.CompetitionId, 3, cup, fixture, managedClubId, managedLineup,
                managedTactics, results, leagueResults, 65,
                1.0 + Math.Min(0.25, fixture.Round * 0.035));
            return true;
        }

        private bool TryPrepareManagedChampionsLeagueMatch(int worldRound,
            DateTime worldMatchDate, int seed, string managedClubId,
            MatchLineup managedLineup, MatchTactics managedTactics,
            List<MatchDayResult> results, List<MatchDayResult> leagueResults)
        {
            if (!IsChampionsLeagueScheduledRound(worldRound)) return false;
            DateTime matchDate = worldMatchDate.AddDays(4);

            if (worldRound >= 2 && worldRound <= 30 && (worldRound - 2) % 4 == 0)
            {
                int championsRound = (worldRound - 2) / 4 + 1;
                int phaseSeed = seed ^ StableHash("champions_league");
                results.AddRange(_championsLeague.PlayLeagueRoundWithDeferredManagedFixture(
                    championsRound, matchDate, phaseSeed, managedClubId,
                    out int fixtureIndex));
                if (fixtureIndex < 0) return false;
                LeagueFixture fixture = _championsLeague.LeagueFixtures[fixtureIndex];
                int matchSeed = phaseSeed ^ StableHash("champions_league") ^
                    (championsRound * 7919) ^ (fixtureIndex * 104729);
                Club home = GetClub(fixture.HomeClubId);
                Club away = GetClub(fixture.AwayClubId);
                string matchId = "champions_league_season_" + _seasonNumber +
                    "_round_" + championsRound + "_fixture_" + fixtureIndex;
                SetDeferredFirstTeamMatch(worldRound, matchDate, matchSeed,
                    "champions_league", 4, fixtureIndex, matchId, home, away,
                    null, managedClubId, managedLineup, managedTactics,
                    results, leagueResults, 70, 1.2);
                return true;
            }

            if (worldRound == 31)
            {
                int phaseSeed = seed ^ StableHash("champions_playoff");
                KnockoutFixture fixture = _championsLeague.PlayPlayoffWithDeferredManagedFixture(
                    matchDate, phaseSeed, managedClubId);
                if (fixture == null) return false;
                KnockoutCompetitionSeason playoff = _championsLeague.Playoff;
                string matchId = playoff.CompetitionId + "_season_" + _seasonNumber +
                    "_round_" + fixture.Round + "_fixture_" + fixture.Index;
                SetDeferredKnockoutMatch(worldRound, matchDate, playoff.DeferredMatchSeed,
                    playoff.CompetitionId, 5, playoff, fixture, managedClubId,
                    managedLineup, managedTactics, results, leagueResults, 65, 1.25);
                return true;
            }

            int knockoutSeed = seed ^ StableHash("champions_knockout") ^ worldRound;
            KnockoutFixture knockoutFixture = _championsLeague.PlayKnockoutRoundWithDeferredManagedFixture(
                matchDate, knockoutSeed, managedClubId);
            if (knockoutFixture == null) return false;
            KnockoutCompetitionSeason knockout = _championsLeague.Knockout;
            SetDeferredKnockoutMatch(worldRound, matchDate, knockout.DeferredMatchSeed,
                knockout.CompetitionId, 6, knockout, knockoutFixture, managedClubId,
                managedLineup, managedTactics, results, leagueResults, 65, 1.25);
            return true;
        }

        private void SetDeferredKnockoutMatch(int worldRound, DateTime matchDate,
            int matchSeed, string competitionId, int matchKind,
            KnockoutCompetitionSeason knockout, KnockoutFixture fixture,
            string managedClubId, MatchLineup managedLineup, MatchTactics managedTactics,
            List<MatchDayResult> results, List<MatchDayResult> leagueResults,
            int intensity, double importance)
        {
            Club home = GetClub(fixture.HomeClubId);
            Club away = GetClub(fixture.AwayClubId);
            string matchId = competitionId + "_season_" + _seasonNumber +
                "_round_" + fixture.Round + "_fixture_" + fixture.Index;
            SetDeferredFirstTeamMatch(worldRound, matchDate, matchSeed,
                competitionId, matchKind, fixture.Index, matchId, home, away,
                knockout, managedClubId, managedLineup, managedTactics,
                results, leagueResults, intensity, importance);
        }

        private void SetDeferredFirstTeamMatch(int worldRound, DateTime matchDate,
            int matchSeed, string competitionId, int matchKind, int fixtureIndex,
            string matchId, Club home, Club away, KnockoutCompetitionSeason knockout,
            string managedClubId, MatchLineup managedLineup, MatchTactics managedTactics,
            List<MatchDayResult> results, List<MatchDayResult> leagueResults,
            int intensity, double importance)
        {
            if (_deferredManagedRound != null)
                throw new InvalidOperationException("Only one managed live fixture can be active at a time.");
            if (managedLineup == null || managedTactics == null ||
                (home.Id != managedClubId && away.Id != managedClubId))
                throw new InvalidOperationException("A managed first-team fixture requires the active club's lineup and tactics.");

            MatchLineup homeLineup = home.Id == managedClubId
                ? managedLineup : BuildAiLineup(home, matchSeed);
            MatchLineup awayLineup = away.Id == managedClubId
                ? managedLineup : BuildAiLineup(away, ~matchSeed);
            MatchTactics homeTactics = home.Id == managedClubId
                ? managedTactics : BuildAiTactics(home, away);
            MatchTactics awayTactics = away.Id == managedClubId
                ? managedTactics : BuildAiTactics(away, home);
            var settings = new MatchDaySettings(matchSeed, _seasonNumber,
                matchDate.Date, intensity, matchId);
            _deferredManagedRound = new DeferredManagedRound
            {
                Round = worldRound, MatchDate = matchDate.Date,
                Results = results, LeagueResults = leagueResults,
                League = null, FixtureIndex = fixtureIndex, Home = home, Away = away,
                Settings = settings, WeatherFactor = 1.0,
                MatchImportance = importance, MatchKind = matchKind,
                CompetitionId = competitionId, ManagedClubId = managedClubId,
                Knockout = knockout, WorldRoundSeed = _activeWorldRoundSeed,
                HomeLineup = homeLineup, AwayLineup = awayLineup,
                HomeTactics = homeTactics, AwayTactics = awayTactics
            };
        }

        private static bool IsChampionsLeagueScheduledRound(int round)
        {
            return (round >= 2 && round <= 30 && (round - 2) % 4 == 0) ||
                (round >= 31 && round <= 35);
        }

        private IReadOnlyList<MatchDayResult> PlayChampionsLeagueRound(int worldRound,
            DateTime matchDate, int seed)
        {
            if (worldRound >= 2 && worldRound <= 30 && (worldRound - 2) % 4 == 0)
                return _championsLeague.PlayLeagueRound((worldRound - 2) / 4 + 1,
                    matchDate, seed ^ StableHash("champions_league"));
            if (worldRound == 31)
                return _championsLeague.PlayPlayoff(matchDate, seed ^ StableHash("champions_playoff"));
            return _championsLeague.PlayKnockoutRound(matchDate,
                seed ^ StableHash("champions_knockout") ^ worldRound);
        }

        public int GetNextWorldRound()
        {
            for (int round = 1; round <= 35; round++)
                if (!_playedWorldRounds.Contains(round)) return round;
            return 36;
        }

        public bool HasScheduledRound(int round)
        {
            // Every calendar week through the final Champions League fixture is
            // advanceable, including weeks in which the managed club has no fixture.
            // PlayRound safely processes weeks with no scheduled senior-league fixtures.
            return round >= 1 && round <= 35;
        }

        public bool HasManagedFirstTeamFixture(int round, string managedClubId)
        {
            if (round < 1 || round > 35 || string.IsNullOrWhiteSpace(managedClubId) ||
                !_world.Clubs.TryGetValue(managedClubId, out Club managedClub))
                return false;
            if (_leagues.Values.Any(league => league.Fixtures.Select((fixture, index) =>
                new { fixture, index }).Any(item => item.fixture.Round == round &&
                    !league.IsFixturePlayed(item.index) &&
                    (item.fixture.HomeClubId == managedClubId ||
                     item.fixture.AwayClubId == managedClubId))))
                return true;

            if (round % 4 == 0 && round / 4 <= 7)
            {
                KnockoutCompetitionSeason cup = _domesticCups.GetCup(managedClub.CountryId);
                if (cup.CurrentFixtures.Any(fixture =>
                    fixture.HomeClubId == managedClubId || fixture.AwayClubId == managedClubId))
                    return true;
            }

            if (round >= 2 && round <= 30 && (round - 2) % 4 == 0)
            {
                int championsRound = (round - 2) / 4 + 1;
                return _championsLeague.LeagueFixtures.Any(fixture =>
                    fixture.Round == championsRound &&
                    (fixture.HomeClubId == managedClubId || fixture.AwayClubId == managedClubId));
            }
            if (round == 31)
            {
                int rank = _championsLeague.Standings.ToList()
                    .FindIndex(item => item.ClubId == managedClubId);
                return rank >= 8 && rank < 24;
            }
            if (round >= 32 && round <= 35 && _championsLeague.Knockout != null)
                return _championsLeague.Knockout.CurrentFixtures.Any(fixture =>
                    fixture.HomeClubId == managedClubId || fixture.AwayClubId == managedClubId);
            return false;
        }

        public bool IsRoundPlayed(int round) => _playedWorldRounds.Contains(round);

        /// <summary>
        /// Starts an optional live B-team or academy fixture without advancing the senior
        /// world calendar. Its result is committed to the selected youth league at full-time.
        /// </summary>
        public void PrepareOptionalManagedMatch(string leagueId, int fixtureIndex,
            ClubTeamType team, DateTime matchDate, int seed, string managedClubId)
        {
            if (_deferredManagedRound != null)
                throw new InvalidOperationException("Finish the current live match before starting another.");
            if (team != ClubTeamType.BTeam && team != ClubTeamType.U15 && team != ClubTeamType.U19)
                throw new ArgumentOutOfRangeException(nameof(team));
            if (string.IsNullOrWhiteSpace(leagueId))
                throw new ArgumentException("Youth league id is required.", nameof(leagueId));
            LeagueSeason league;
            if (team == ClubTeamType.BTeam) _bTeamCompetitions.Leagues.TryGetValue(leagueId, out league);
            else _academyCompetitions.Leagues.TryGetValue(leagueId, out league);
            if (league == null || fixtureIndex < 0 || fixtureIndex >= league.Fixtures.Count)
                throw new ArgumentOutOfRangeException(nameof(fixtureIndex));
            LeagueFixture fixture = league.Fixtures[fixtureIndex];
            if (_playedWorldRounds.Contains(fixture.Round) || league.IsFixturePlayed(fixtureIndex) ||
                fixture.Round != GetNextWorldRound())
                throw new InvalidOperationException("Only an unplayed youth fixture in the current world-calendar week can be played manually.");
            Club home = GetClub(fixture.HomeClubId);
            Club away = GetClub(fixture.AwayClubId);
            if (string.IsNullOrWhiteSpace(managedClubId) ||
                (home.Id != managedClubId && away.Id != managedClubId))
                throw new InvalidOperationException("The selected optional fixture does not contain the managed club.");
            MatchFormation formation = MatchFormation.Create433();
            MatchLineup homeLineup = BuildOptionalLineup(home, team, formation, matchDate);
            MatchLineup awayLineup = BuildOptionalLineup(away, team, formation, matchDate);
            MatchTactics homeTactics = BuildOptionalTactics(home, team);
            MatchTactics awayTactics = BuildOptionalTactics(away, team);
            int matchSeed = seed ^ StableHash(leagueId) ^ (fixtureIndex * 7919);
            string matchId = leagueId + "_season_" + _seasonNumber + "_round_" +
                fixture.Round + "_fixture_" + fixtureIndex + "_team_" + (int)team;
            var settings = new MatchDaySettings(matchSeed, _seasonNumber, matchDate.Date, 60, matchId);
            _deferredManagedRound = new DeferredManagedRound
            {
                Round = fixture.Round, MatchDate = matchDate.Date,
                Results = new List<MatchDayResult>(), LeagueResults = new List<MatchDayResult>(),
                League = league, FixtureIndex = fixtureIndex, Home = home, Away = away,
                Settings = settings, WeatherFactor = 1.0, MatchImportance = 1.0,
                IsOptionalTeamMatch = true, OptionalTeamType = (int)team,
                MatchKind = team == ClubTeamType.BTeam ? 1 : 2,
                CompetitionId = leagueId, ManagedClubId = managedClubId, WorldRoundSeed = 0,
                HomeLineup = homeLineup, AwayLineup = awayLineup,
                HomeTactics = homeTactics, AwayTactics = awayTactics
            };
        }

        private static MatchLineup BuildOptionalLineup(Club club, ClubTeamType team,
            MatchFormation formation, DateTime matchDate)
        {
            if (team == ClubTeamType.BTeam)
            {
                MatchSquadRecommendation recommendation = MatchSquadAnalyzer.RecommendBTeam(
                    club, formation, 9, matchDate, maxFirstTeamPlayers: 0);
                return MatchSquadAnalyzer.CreateLineup(club, recommendation);
            }
            MatchSquadRecommendation academyRecommendation =
                MatchSquadAnalyzer.RecommendAcademyTeam(club, team, formation, 9);
            return MatchSquadAnalyzer.CreateLineup(club, academyRecommendation);
        }

        private static MatchTactics BuildOptionalTactics(Club club, ClubTeamType team)
        {
            IReadOnlyList<Player> players = club.Squads.GetPlayers(team)
                .Where(player => player.IsActive && player.Condition.IsMatchFit).ToList();
            double passing = players.Average(player => player.Attributes.Passing);
            double stamina = players.Average(player => player.Attributes.Stamina);
            double pace = players.Average(player => player.Attributes.Pace);
            return new MatchTactics(Clamp((int)Math.Round(38 + stamina * 0.25), 35, 70),
                Clamp((int)Math.Round(45 + passing * 0.18), 35, 72), 50,
                Clamp((int)Math.Round(40 + pace * 0.17), 35, 68), 50);
        }

        private static int Clamp(int value, int min, int max) =>
            value < min ? min : value > max ? max : value;

        public MatchDaySettings GetDeferredManagedMatchSettings()
        {
            if (_deferredManagedRound == null)
                throw new InvalidOperationException("There is no deferred managed match.");
            return _deferredManagedRound.Settings;
        }

        /// <summary>Completes the deferred world round from its restored live controller.</summary>
        public WorldCompetitionReport CompleteDeferredManagedMatch()
        {
            if (_deferredLiveController == null || !_deferredLiveController.IsComplete ||
                _deferredLiveController.Result == null)
                throw new InvalidOperationException("The attached managed live match has not reached full-time.");
            return CompleteDeferredManagedMatch(_deferredLiveController.Result);
        }

        /// <summary>Commits the user's authoritative live result and completes the world round.</summary>
        public WorldCompetitionReport CompleteDeferredManagedMatch(MatchDayResult result)
        {
            DeferredManagedRound pending = _deferredManagedRound;
            if (pending == null)
                throw new InvalidOperationException("There is no deferred managed match to complete.");
            if (result == null) throw new ArgumentNullException(nameof(result));
            if (result.HomeClubId != pending.Home.Id || result.AwayClubId != pending.Away.Id)
                throw new InvalidOperationException("The live result does not belong to the deferred fixture.");
            if (_deferredLiveController != null)
            {
                pending.HomeLineup = _deferredLiveController.HomeLineup;
                pending.AwayLineup = _deferredLiveController.AwayLineup;
                pending.HomeTactics = _deferredLiveController.HomeTactics;
                pending.AwayTactics = _deferredLiveController.AwayTactics;
            }
            _activeWorldRoundSeed = pending.WorldRoundSeed;

            if (pending.IsOptionalTeamMatch)
            {
                if (pending.League == null)
                    throw new InvalidOperationException("The optional managed fixture has no youth league.");
                MatchDayResult optionalResult = pending.League.RecordDetailedFixtureResult(
                    pending.FixtureIndex, pending.Home, pending.Away, result, pending.Settings,
                    recordClubHistory: false);
                var optionalReport = new WorldCompetitionReport(pending.Round, pending.MatchDate,
                    _leagues.Count, new List<MatchDayResult> { optionalResult });
                _deferredManagedRound = null;
                _deferredLiveController = null;
                return optionalReport;
            }

            MatchDayResult committed = result;
            if (pending.MatchKind == 0)
            {
                if (pending.League == null)
                    throw new InvalidOperationException("The deferred senior league fixture has no league.");
                committed = pending.League.RecordDetailedFixtureResult(
                    pending.FixtureIndex, pending.Home, pending.Away, result, pending.Settings);
                pending.Home.Commercial.ProcessHomeMatch(pending.Settings.MatchId,
                    pending.MatchDate, pending.Home.Finances,
                    pending.Away.Commercial.Reputation.Value, pending.MatchImportance,
                    pending.WeatherFactor, committed.HomeGoals, committed.AwayGoals);
                pending.Results.Add(committed);
                pending.LeagueResults.Add(committed);

                if (_academyCompetitions.Leagues.Values.Any(league =>
                    league.Fixtures.Any(fixture => fixture.Round == pending.Round)))
                {
                    IReadOnlyList<MatchDayResult> academyResults =
                        _academyCompetitions.PlayRound(pending.Round,
                            pending.WorldRoundSeed ^ StableHash("academy"),
                            _seasonNumber);
                    pending.Results.AddRange(academyResults);
                }
                pending.Results.AddRange(_bTeamCompetitions.PlayRound(pending.Round,
                    pending.MatchDate.AddDays(2),
                    pending.WorldRoundSeed ^ StableHash("b_teams")));

                _deferredManagedRound = null;
                _deferredLiveController = null;
                MatchLineup managedLineup = pending.Home.Id == pending.ManagedClubId
                    ? pending.HomeLineup : pending.AwayLineup;
                MatchTactics managedTactics = pending.Home.Id == pending.ManagedClubId
                    ? pending.HomeTactics : pending.AwayTactics;
                if (TryPrepareManagedCupMatch(pending.Round, pending.MatchDate,
                    pending.WorldRoundSeed, pending.ManagedClubId, managedLineup,
                    managedTactics, pending.Results, pending.LeagueResults))
                    return new WorldCompetitionReport(pending.Round, pending.MatchDate,
                        _leagues.Count, pending.LeagueResults);
                if (TryPrepareManagedChampionsLeagueMatch(pending.Round, pending.MatchDate,
                    pending.WorldRoundSeed, pending.ManagedClubId, managedLineup,
                    managedTactics, pending.Results, pending.LeagueResults))
                    return new WorldCompetitionReport(pending.Round, pending.MatchDate,
                        _leagues.Count, pending.LeagueResults);
                return FinishDeferredWorldRound(pending);
            }

            if (pending.MatchKind == 3)
            {
                _domesticCups.CompleteDeferredManagedFixture(committed);
                _deferredManagedRound = null;
                _deferredLiveController = null;
                MatchLineup managedLineup = pending.Home.Id == pending.ManagedClubId
                    ? pending.HomeLineup : pending.AwayLineup;
                MatchTactics managedTactics = pending.Home.Id == pending.ManagedClubId
                    ? pending.HomeTactics : pending.AwayTactics;
                DateTime worldMatchDate = pending.MatchDate.AddDays(-3);
                if (TryPrepareManagedChampionsLeagueMatch(pending.Round, worldMatchDate,
                    pending.WorldRoundSeed, pending.ManagedClubId, managedLineup,
                    managedTactics, pending.Results, pending.LeagueResults))
                    return new WorldCompetitionReport(pending.Round, worldMatchDate,
                        _leagues.Count, pending.LeagueResults);
                return FinishDeferredWorldRound(pending);
            }

            if (pending.MatchKind == 4)
            {
                _championsLeague.CompleteDeferredLeagueFixture(
                    pending.FixtureIndex, pending.MatchDate, committed);
                return FinishDeferredWorldRound(pending);
            }
            if (pending.MatchKind == 5)
            {
                _championsLeague.CompleteDeferredPlayoffFixture(committed);
                return FinishDeferredWorldRound(pending);
            }
            if (pending.MatchKind == 6)
            {
                _championsLeague.CompleteDeferredKnockoutFixture(committed);
                return FinishDeferredWorldRound(pending);
            }

            throw new InvalidOperationException("The deferred managed competition type is not supported.");
        }

        private WorldCompetitionReport FinishDeferredWorldRound(DeferredManagedRound pending)
        {
            _playedWorldRounds.Add(pending.Round);
            DateTime worldMatchDate = pending.MatchKind == 3
                ? pending.MatchDate.AddDays(-3)
                : pending.MatchKind >= 4 ? pending.MatchDate.AddDays(-4) : pending.MatchDate;
            var report = new WorldCompetitionReport(pending.Round, worldMatchDate,
                _leagues.Count, pending.LeagueResults ?? new List<MatchDayResult>());
            _deferredManagedRound = null;
            _deferredLiveController = null;
            return report;
        }

        private Club GetClub(string clubId)
        {
            if (!_world.TryGetClub(clubId, out Club club))
                throw new InvalidOperationException("A scheduled club is missing from the generated world: " + clubId);
            return club;
        }

        private static MatchLineup BuildAiLineup(Club club, int seed)
        {
            MatchFormation formation = (seed & int.MaxValue) % 3 == 0
                ? MatchFormation.Create433()
                : (seed & int.MaxValue) % 3 == 1
                    ? MatchFormation.Create4231()
                    : MatchFormation.Create442();
            MatchSquadRecommendation recommendation =
                MatchSquadAnalyzer.RecommendFirstTeam(club, formation);
            List<Player> starters = recommendation.StartingEleven.ToList();
            List<Player> bench = recommendation.Bench.ToList();
            var substitutions = new List<PlannedSubstitution>();
            int changes = Math.Min(3, bench.Count);
            for (int i = 0; i < changes; i++)
                substitutions.Add(new PlannedSubstitution(60 + i * 10,
                    starters[10 - i].Id, bench[i].Id));
            return new MatchLineup(club, ClubTeamType.FirstTeam,
                starters.Select(player => player.Id), bench.Select(player => player.Id),
                substitutions, formation);
        }

        private static MatchTactics BuildAiTactics(Club club, Club opponent)
        {
            double own = club.Squad.Average(player =>
                (player.Attributes.Passing + player.Attributes.Technique + player.Attributes.Stamina) / 3.0);
            double rival = opponent.Squad.Average(player =>
                (player.Attributes.Passing + player.Attributes.Technique + player.Attributes.Stamina) / 3.0);
            int mentality = own >= rival ? 57 : 46;
            int tempo = Clamp((int)Math.Round(48 + club.Dynamics.Chemistry * 0.18), 35, 72);
            int pressing = Clamp((int)Math.Round(42 + club.Squad.Average(player => player.Attributes.Stamina) * 0.22), 35, 70);
            int line = Clamp((int)Math.Round(42 + club.Squad.Average(player => player.Attributes.Pace) * 0.16), 35, 68);
            return new MatchTactics(pressing, tempo, 50, line, mentality);
        }

        private static IReadOnlyList<MatchTacticalChange> BuildAiTacticalChanges(MatchTactics initial)
        {
            return new[]
            {
                new MatchTacticalChange(55, new MatchTactics(
                    Clamp(initial.Pressing - 5, 1, 100),
                    Clamp(initial.Tempo + 4, 1, 100),
                    initial.Width, initial.DefensiveLine, initial.Mentality)),
                new MatchTacticalChange(75, new MatchTactics(
                    Clamp(initial.Pressing - 8, 1, 100),
                    Clamp(initial.Tempo + 7, 1, 100),
                    initial.Width, initial.DefensiveLine,
                    Clamp(initial.Mentality + 5, 1, 100)))
            };
        }

        private static int StableHash(string value)
        {
            unchecked { int hash = 17; foreach (char character in value) hash = hash * 31 + character; return hash; }
        }

    }
}