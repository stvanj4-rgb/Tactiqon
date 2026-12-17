using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Competitions;
using Tactiqon.Domain.Players;
using Tactiqon.Simulation.Matches;

namespace Tactiqon.Application.Competitions
{
    /// <summary>
    /// Twenty-four-club continental competition: eight-round league phase, a playoff
    /// that produces twelve additional round-of-16 places, then a sixteen-club knockout.
    /// </summary>
    public sealed class ChampionsLeagueSeason
    {
        public const int LeaguePhaseRounds = 8;
        private readonly Dictionary<string, int> _countryQuotas =
            new Dictionary<string, int>(StringComparer.Ordinal)
            {
                { "castelia", 6 }, { "germinie", 6 }, { "valtorra", 5 },
                { "marevia", 4 }, { "lutavsko", 3 }
            };

        private readonly GeneratedFootballWorld _world;
        private readonly List<string> _participants;
        private readonly List<LeagueFixture> _leagueFixtures;
        private readonly Dictionary<int, MatchDayResult> _leagueResults = new Dictionary<int, MatchDayResult>();
        private readonly HashSet<int> _playedLeagueRounds = new HashSet<int>();
        private readonly LeagueTable _table = new LeagueTable();
        private readonly QuickMatchSimulator _simulator = new QuickMatchSimulator();
        private KnockoutCompetitionSeason _playoff;
        private KnockoutCompetitionSeason _knockout;
        private List<string> _playoffQualifiers = new List<string>();
        private int _playoffSeed;

        public int SeasonNumber { get; }
        public IReadOnlyList<string> Participants => _participants.AsReadOnly();
        public IReadOnlyList<LeagueFixture> LeagueFixtures => _leagueFixtures.AsReadOnly();
        public IReadOnlyDictionary<int, MatchDayResult> LeagueResults => _leagueResults;
        public IReadOnlyCollection<int> PlayedLeagueRounds => _playedLeagueRounds;
        public IReadOnlyList<LeagueTableEntry> Standings => _table.Standings;
        public bool IsLeaguePhaseComplete => _playedLeagueRounds.Count == LeaguePhaseRounds;
        public bool IsPlayoffComplete => _playoff != null && _playoff.CompletedFixtures.Count == 8;
        public bool IsComplete => _knockout != null && _knockout.IsComplete;
        public string WinnerClubId => IsComplete ? _knockout.WinnerClubId : null;
        public IReadOnlyList<string> PlayoffQualifiers => _playoffQualifiers.AsReadOnly();
        public KnockoutCompetitionSeason Playoff => _playoff;
        public KnockoutCompetitionSeason Knockout => _knockout;

        public ChampionsLeagueSeason(GeneratedFootballWorld world, int seasonNumber, int seed)
            : this(world, seasonNumber, SelectParticipantsForRestore(world), true)
        {
        }

        internal ChampionsLeagueSeason(GeneratedFootballWorld world, int seasonNumber,
            IEnumerable<string> savedParticipants)
            : this(world, seasonNumber, savedParticipants, false)
        {
        }

        private ChampionsLeagueSeason(GeneratedFootballWorld world, int seasonNumber,
            IEnumerable<string> participants, bool validateCurrentQualificationOrder)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            if (seasonNumber < 1) throw new ArgumentOutOfRangeException(nameof(seasonNumber));
            if (participants == null) throw new ArgumentNullException(nameof(participants));
            SeasonNumber = seasonNumber;
            _participants = participants.ToList();
            if (_participants.Count != 24 ||
                _participants.Distinct(StringComparer.Ordinal).Count() != 24 ||
                _participants.Any(id => string.IsNullOrWhiteSpace(id) || !world.Clubs.ContainsKey(id)))
                throw new InvalidOperationException("Champions League must contain exactly 24 unique known clubs.");
            if (validateCurrentQualificationOrder)
            {
                List<string> current = SelectParticipants(world);
                if (!_participants.SequenceEqual(current, StringComparer.Ordinal))
                    throw new InvalidOperationException("Champions League qualifiers do not match the current world qualification order.");
            }
            else
            {
                ValidateSavedParticipantsBelongToQualifiedCountries(world, _participants);
            }

            foreach (string clubId in _participants) _table.AddClub(clubId);
            _leagueFixtures = LeagueScheduleGenerator.CreateDoubleRoundRobin(_participants)
                .Where(fixture => fixture.Round <= LeaguePhaseRounds).ToList();
            if (_leagueFixtures.Count != 96)
                throw new InvalidOperationException("The Champions League league phase must schedule 96 fixtures.");
        }

        private static IEnumerable<string> SelectParticipantsForRestore(GeneratedFootballWorld world)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            var quotas = new Dictionary<string, int>(StringComparer.Ordinal)
            {
                { "castelia", 6 }, { "germinie", 6 }, { "valtorra", 5 },
                { "marevia", 4 }, { "lutavsko", 3 }
            };
            var selected = new List<string>();
            foreach (FootballCountry country in world.World.Countries)
            {
                if (!quotas.TryGetValue(country.Id, out int quota))
                    throw new InvalidOperationException("Champions League country quota is missing: " + country.Id);
                LeagueDefinition topTier = country.Leagues.Single(item => item.Tier == 1);
                List<string> ranked = country.LastSeasonTopClubIds != null &&
                    country.LastSeasonTopClubIds.Count >= quota
                    ? country.LastSeasonTopClubIds.Take(quota).ToList()
                    : topTier.ClubIds.OrderByDescending(id => world.Clubs[id].Commercial.Reputation.Value)
                        .ThenByDescending(id => world.Clubs[id].Squad.Average(player => player.OverallRating))
                        .ThenBy(id => id, StringComparer.Ordinal).Take(quota).ToList();
                selected.AddRange(ranked);
            }
            return selected;
        }

        private static void ValidateSavedParticipantsBelongToQualifiedCountries(
            GeneratedFootballWorld world, IReadOnlyList<string> participants)
        {
            var quotas = new Dictionary<string, int>(StringComparer.Ordinal)
            {
                { "castelia", 6 }, { "germinie", 6 }, { "valtorra", 5 },
                { "marevia", 4 }, { "lutavsko", 3 }
            };
            foreach (FootballCountry country in world.World.Countries)
            {
                if (!quotas.TryGetValue(country.Id, out int quota))
                    throw new FormatException("Champions League country quota is missing: " + country.Id);
                HashSet<string> topTier = new HashSet<string>(
                    country.Leagues.Single(item => item.Tier == 1).ClubIds, StringComparer.Ordinal);
                int count = participants.Count(id => topTier.Contains(id));
                if (count != quota)
                    throw new FormatException("Saved Champions League participants do not match the country's qualification quota.");
            }
        }

        private List<string> SelectParticipants(GeneratedFootballWorld world)
        {
            var selected = new List<string>();
            foreach (FootballCountry country in world.World.Countries)
            {
                if (!_countryQuotas.TryGetValue(country.Id, out int quota))
                    throw new InvalidOperationException("Champions League country quota is missing: " + country.Id);
                LeagueDefinition topTier = country.Leagues.Single(item => item.Tier == 1);
                List<string> ranked = country.LastSeasonTopClubIds != null &&
                    country.LastSeasonTopClubIds.Count >= quota
                    ? country.LastSeasonTopClubIds.Take(quota).ToList()
                    : topTier.ClubIds.OrderByDescending(id => world.Clubs[id].Commercial.Reputation.Value)
                        .ThenByDescending(id => world.Clubs[id].Squad.Average(player => player.OverallRating))
                        .ThenBy(id => id, StringComparer.Ordinal).Take(quota).ToList();
                if (ranked.Count != quota || ranked.Any(id => !topTier.ClubIds.Contains(id)))
                    throw new InvalidOperationException("Champions League qualifiers must be retained top-flight clubs.");
                selected.AddRange(ranked);
            }
            return selected;
        }

        internal void RestoreState(IEnumerable<int> playedRounds,
            IEnumerable<KeyValuePair<int, MatchDayResult>> savedResults,
            KnockoutCompetitionSeason playoff, KnockoutCompetitionSeason knockout,
            IEnumerable<string> playoffQualifiers)
        {
            if (playedRounds == null || savedResults == null || playoffQualifiers == null)
                throw new FormatException("Saved Champions League state is incomplete.");
            var resultIndexes = new HashSet<int>();
            foreach (KeyValuePair<int, MatchDayResult> pair in savedResults)
            {
                if (pair.Key < 0 || pair.Key >= _leagueFixtures.Count || pair.Value == null ||
                    !resultIndexes.Add(pair.Key))
                    throw new FormatException("Saved Champions League league-phase result is invalid or duplicated.");
                LeagueFixture fixture = _leagueFixtures[pair.Key];
                if (pair.Value.HomeClubId != fixture.HomeClubId || pair.Value.AwayClubId != fixture.AwayClubId)
                    throw new FormatException("Saved Champions League result does not match its fixture.");
                _table.RecordMatch(fixture.HomeClubId, fixture.AwayClubId,
                    pair.Value.HomeGoals, pair.Value.AwayGoals);
                _leagueResults.Add(pair.Key, pair.Value);
            }

            foreach (int round in playedRounds)
            {
                if (round < 1 || round > LeaguePhaseRounds || !_playedLeagueRounds.Add(round) ||
                    _leagueFixtures.Select((fixture, index) => new { fixture, index })
                        .Count(item => item.fixture.Round == round && resultIndexes.Contains(item.index)) != 12)
                    throw new FormatException("Saved Champions League played rounds are invalid or incomplete.");
            }
            if (_leagueResults.Count != _playedLeagueRounds.Count * 12)
                throw new FormatException("Saved Champions League results do not match its completed rounds.");

            _playoff = playoff;
            _knockout = knockout;
            _playoffQualifiers = playoffQualifiers.ToList();
            if (_playoff == null)
            {
                if (_knockout != null || _playoffQualifiers.Count != 0)
                    throw new FormatException("Champions League knockout state exists before its playoff.");
            }
            else
            {
                if (!IsLeaguePhaseComplete || _playoff.CompletedFixtures.Count != 8 ||
                    _playoff.InitialParticipants.Count != 16 || _playoffQualifiers.Count != 12 ||
                    _playoffQualifiers.Distinct(StringComparer.Ordinal).Count() != 12)
                    throw new FormatException("Saved Champions League playoff state is invalid.");
                List<string> expectedByes = _table.Standings.Skip(4).Take(4).Select(item => item.ClubId).ToList();
                List<string> expectedPlayoffTeams = _table.Standings.Skip(8).Take(16).Select(item => item.ClubId).ToList();
                if (!new HashSet<string>(_playoff.InitialParticipants, StringComparer.Ordinal)
                    .SetEquals(expectedPlayoffTeams))
                    throw new FormatException("Saved Champions League playoff participants do not match league standings.");
                List<string> expectedQualifiers = expectedByes.Concat(_playoff.CompletedFixtures
                    .Select(item => item.WinnerClubId)).ToList();
                if (!new HashSet<string>(_playoffQualifiers, StringComparer.Ordinal)
                    .SetEquals(expectedQualifiers))
                    throw new FormatException("Saved Champions League playoff qualifiers are inconsistent.");
                List<string> expectedRoundOf16 = _table.Standings.Take(4).Select(item => item.ClubId)
                    .Concat(_playoffQualifiers).ToList();
                if (_knockout == null || _knockout.InitialParticipants.Count != 16 ||
                    !new HashSet<string>(_knockout.InitialParticipants, StringComparer.Ordinal)
                        .SetEquals(expectedRoundOf16))
                    throw new FormatException("Saved Champions League round-of-16 participants are invalid.");
            }
        }

        public IReadOnlyList<MatchDayResult> PlayLeagueRound(int round, DateTime matchDate, int seed)
        {
            return PlayLeagueRoundCore(round, matchDate, seed, null, out _);
        }

        public IReadOnlyList<MatchDayResult> PlayLeagueRoundWithDeferredManagedFixture(
            int round, DateTime matchDate, int seed, string managedClubId,
            out int deferredFixtureIndex)
        {
            if (string.IsNullOrWhiteSpace(managedClubId))
                throw new ArgumentException("Managed club id is required.", nameof(managedClubId));
            return PlayLeagueRoundCore(round, matchDate, seed, managedClubId,
                out deferredFixtureIndex);
        }

        private IReadOnlyList<MatchDayResult> PlayLeagueRoundCore(int round,
            DateTime matchDate, int seed, string managedClubId,
            out int deferredFixtureIndex)
        {
            if (round < 1 || round > LeaguePhaseRounds)
                throw new ArgumentOutOfRangeException(nameof(round));
            if (_playoff != null)
                throw new InvalidOperationException("The Champions League league phase is already closed.");
            if (_playedLeagueRounds.Contains(round))
                throw new InvalidOperationException("This Champions League league round has already been played.");

            deferredFixtureIndex = -1;
            var results = new List<MatchDayResult>();
            for (int index = 0; index < _leagueFixtures.Count; index++)
            {
                LeagueFixture fixture = _leagueFixtures[index];
                if (fixture.Round != round) continue;
                if (_leagueResults.ContainsKey(index)) continue;
                if (fixture.HomeClubId == managedClubId || fixture.AwayClubId == managedClubId)
                {
                    if (deferredFixtureIndex >= 0)
                        throw new InvalidOperationException("A club cannot have two Champions League fixtures in one round.");
                    deferredFixtureIndex = index;
                    continue;
                }

                Club home = _world.Clubs[fixture.HomeClubId];
                Club away = _world.Clubs[fixture.AwayClubId];
                int matchSeed = seed ^ StableHash("champions_league") ^
                    (round * 7919) ^ (index * 104729);
                MatchLineup homeLineup = BuildLineup(home, matchSeed);
                MatchLineup awayLineup = BuildLineup(away, ~matchSeed);
                MatchTactics homeTactics = BuildTactics(home);
                MatchTactics awayTactics = BuildTactics(away);
                string matchId = "champions_league_season_" + SeasonNumber +
                    "_round_" + round + "_fixture_" + index;
                var settings = new MatchDaySettings(matchSeed, SeasonNumber, matchDate, 70, matchId);
                MatchDayResult result = _simulator.Simulate(home, away, homeLineup, awayLineup,
                    homeTactics, awayTactics, settings);
                RecordLeagueResult(index, matchDate, result);
                results.Add(result);
            }

            int completedCount = _leagueFixtures.Count(fixture => fixture.Round == round &&
                _leagueResults.ContainsKey(_leagueFixtures.IndexOf(fixture)));
            if (deferredFixtureIndex >= 0)
            {
                if (completedCount != 11)
                    throw new InvalidOperationException("A managed Champions League round must simulate its other eleven fixtures first.");
            }
            else
            {
                if (completedCount != 12)
                    throw new InvalidOperationException("Every Champions League round must contain twelve fixtures.");
                _playedLeagueRounds.Add(round);
            }
            return results.AsReadOnly();
        }

        public void CompleteDeferredLeagueFixture(int fixtureIndex, DateTime matchDate,
            MatchDayResult result)
        {
            if (fixtureIndex < 0 || fixtureIndex >= _leagueFixtures.Count)
                throw new ArgumentOutOfRangeException(nameof(fixtureIndex));
            if (result == null) throw new ArgumentNullException(nameof(result));
            LeagueFixture fixture = _leagueFixtures[fixtureIndex];
            if (_playedLeagueRounds.Contains(fixture.Round) ||
                _leagueResults.ContainsKey(fixtureIndex))
                throw new InvalidOperationException("The deferred Champions League fixture is already recorded.");
            if (result.HomeClubId != fixture.HomeClubId || result.AwayClubId != fixture.AwayClubId)
                throw new InvalidOperationException("The live result does not belong to the deferred Champions League fixture.");

            RecordLeagueResult(fixtureIndex, matchDate, result);
            int completedCount = _leagueFixtures.Count(item => item.Round == fixture.Round &&
                _leagueResults.ContainsKey(_leagueFixtures.IndexOf(item)));
            if (completedCount == 12) _playedLeagueRounds.Add(fixture.Round);
        }

        private void RecordLeagueResult(int fixtureIndex, DateTime matchDate, MatchDayResult result)
        {
            LeagueFixture fixture = _leagueFixtures[fixtureIndex];
            Club home = _world.Clubs[fixture.HomeClubId];
            Club away = _world.Clubs[fixture.AwayClubId];
            string matchId = "champions_league_season_" + SeasonNumber +
                "_round_" + fixture.Round + "_fixture_" + fixtureIndex;
            _table.RecordMatch(home.Id, away.Id, result.HomeGoals, result.AwayGoals);
            home.CompetitionHistory.RecordMatch(SeasonNumber, matchId, result.HomeGoals, result.AwayGoals);
            away.CompetitionHistory.RecordMatch(SeasonNumber, matchId, result.AwayGoals, result.HomeGoals);
            home.Commercial.ProcessHomeMatch(matchId, matchDate, home.Finances,
                away.Commercial.Reputation.Value, 1.2, 1.0, result.HomeGoals, result.AwayGoals);
            _leagueResults.Add(fixtureIndex, result);
        }

        public IReadOnlyList<MatchDayResult> PlayPlayoff(DateTime matchDate, int seed)
        {
            if (!IsLeaguePhaseComplete)
                throw new InvalidOperationException("All eight Champions League league rounds must finish before the playoff.");
            if (_playoff != null) throw new InvalidOperationException("The Champions League playoff has already been played.");

            CreatePlayoff(seed);
            IReadOnlyList<KnockoutFixture> results = _playoff.PlayRound(matchDate, seed);
            FinalizePlayoff(seed);
            return results.Where(item => item.Result != null).Select(item => item.Result).ToList().AsReadOnly();
        }

        public KnockoutFixture PlayPlayoffWithDeferredManagedFixture(DateTime matchDate,
            int seed, string managedClubId)
        {
            if (!IsLeaguePhaseComplete)
                throw new InvalidOperationException("All eight Champions League league rounds must finish before the playoff.");
            if (_playoff != null) throw new InvalidOperationException("The Champions League playoff has already been played.");
            CreatePlayoff(seed);
            KnockoutFixture deferred = _playoff.PlayRoundWithDeferredManagedFixture(
                matchDate, seed, managedClubId);
            if (deferred == null) FinalizePlayoff(seed);
            return deferred;
        }

        public void CompleteDeferredPlayoffFixture(MatchDayResult result)
        {
            if (_playoff == null)
                throw new InvalidOperationException("The Champions League playoff has not started.");
            _playoff.CompleteDeferredManagedFixture(result);
            FinalizePlayoff(_playoffSeed);
        }

        private void CreatePlayoff(int seed)
        {
            _playoffSeed = seed;
            List<string> ranked = _table.Standings.Select(item => item.ClubId).ToList();
            List<string> playoffTeams = ranked.Skip(8).Take(16).ToList();
            _playoff = new KnockoutCompetitionSeason("champions_league_playoff", _world,
                SeasonNumber, playoffTeams, seed);
        }

        private void FinalizePlayoff(int seed)
        {
            List<string> ranked = _table.Standings.Select(item => item.ClubId).ToList();
            List<string> directByes = ranked.Skip(4).Take(4).ToList();
            _playoffQualifiers = directByes.Concat(_playoff.CompletedFixtures
                    .Select(item => item.WinnerClubId))
                .Distinct(StringComparer.Ordinal).ToList();
            if (_playoffQualifiers.Count != 12)
                throw new InvalidOperationException("Champions League playoff must produce twelve round-of-16 qualifiers.");
            List<string> roundOf16 = ranked.Take(4).Concat(_playoffQualifiers).ToList();
            if (roundOf16.Count != 16 || roundOf16.Distinct(StringComparer.Ordinal).Count() != 16)
                throw new InvalidOperationException("Champions League round of 16 must contain sixteen unique clubs.");
            _knockout = new KnockoutCompetitionSeason("champions_league_knockout",
                _world, SeasonNumber, roundOf16, seed ^ StableHash("round_of_16"));
        }

        public IReadOnlyList<MatchDayResult> PlayKnockoutRound(DateTime matchDate, int seed)
        {
            if (_knockout == null)
                throw new InvalidOperationException("Champions League playoff must finish before the round of 16.");
            if (_knockout.IsComplete)
                throw new InvalidOperationException("Champions League season is already complete.");
            return _knockout.PlayRound(matchDate, seed).Select(item => item.Result).ToList().AsReadOnly();
        }

        public KnockoutFixture PlayKnockoutRoundWithDeferredManagedFixture(DateTime matchDate,
            int seed, string managedClubId)
        {
            if (_knockout == null)
                throw new InvalidOperationException("Champions League playoff must finish before the round of 16.");
            if (_knockout.IsComplete)
                throw new InvalidOperationException("Champions League season is already complete.");
            return _knockout.PlayRoundWithDeferredManagedFixture(matchDate, seed, managedClubId);
        }

        public void CompleteDeferredKnockoutFixture(MatchDayResult result)
        {
            if (_knockout == null)
                throw new InvalidOperationException("Champions League knockout phase has not started.");
            _knockout.CompleteDeferredManagedFixture(result);
        }

        public void RestoreDeferredPlayoffFixture(int fixtureIndex, DateTime matchDate, int seed)
        {
            if (_playoff == null) throw new FormatException("Saved Champions League playoff is missing.");
            _playoff.RestoreDeferredManagedFixture(fixtureIndex, matchDate, seed);
            _playoffSeed = seed ^ StableHash("champions_league_playoff") ^
                (_playoff.CurrentRound * 7919) ^ (fixtureIndex * 104729);
        }

        public void RestoreDeferredKnockoutFixture(int fixtureIndex, DateTime matchDate, int seed)
        {
            if (_knockout == null) throw new FormatException("Saved Champions League knockout phase is missing.");
            _knockout.RestoreDeferredManagedFixture(fixtureIndex, matchDate, seed);
        }

        private static MatchLineup BuildLineup(Club club, int seed)
        {
            MatchFormation formation = (seed & int.MaxValue) % 3 == 0
                ? MatchFormation.Create433()
                : (seed & int.MaxValue) % 3 == 1
                    ? MatchFormation.Create4231() : MatchFormation.Create442();
            MatchSquadRecommendation recommendation = MatchSquadAnalyzer.RecommendFirstTeam(club, formation);
            List<Player> starters = recommendation.StartingEleven.ToList();
            List<Player> bench = recommendation.Bench.ToList();
            var substitutions = new List<PlannedSubstitution>();
            int changes = Math.Min(3, bench.Count);
            for (int i = 0; i < changes; i++)
                substitutions.Add(new PlannedSubstitution(60 + i * 10, starters[10 - i].Id, bench[i].Id));
            return new MatchLineup(club, ClubTeamType.FirstTeam,
                starters.Select(player => player.Id), bench.Select(player => player.Id),
                substitutions, formation);
        }

        private static MatchTactics BuildTactics(Club club)
        {
            double passing = club.Squad.Average(player => player.Attributes.Passing);
            double stamina = club.Squad.Average(player => player.Attributes.Stamina);
            double pace = club.Squad.Average(player => player.Attributes.Pace);
            return new MatchTactics(Clamp((int)Math.Round(38 + stamina * 0.25), 35, 70),
                Clamp((int)Math.Round(45 + passing * 0.18), 35, 72), 50,
                Clamp((int)Math.Round(40 + pace * 0.17), 35, 68), 50);
        }

        private static int StableHash(string value)
        {
            unchecked { int hash = 17; foreach (char character in value) hash = hash * 31 + character; return hash; }
        }

        private static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;
    }
}
