using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Players;
using Tactiqon.Simulation.Matches;

namespace Tactiqon.Application.Competitions
{
    public sealed class KnockoutFixture
    {
        public int Round { get; }
        public int Index { get; }
        public string HomeClubId { get; }
        public string AwayClubId { get; }
        public MatchDayResult Result { get; internal set; }
        public string WinnerClubId { get; internal set; }
        public bool DecidedByPenalties { get; internal set; }

        internal KnockoutFixture(int round, int index, string homeClubId, string awayClubId)
        {
            Round = round;
            Index = index;
            HomeClubId = homeClubId;
            AwayClubId = awayClubId;
        }
    }

    /// <summary>
    /// Single-match knockout tournament with deterministic draws, byes and penalty
    /// resolution. AI fixtures use the event-focused quick simulator and retain player
    /// performances, career records and club matchday consequences.
    /// </summary>
    public sealed class KnockoutCompetitionSeason
    {
        private readonly GeneratedFootballWorld _world;
        private readonly List<string> _initialParticipants;
        private readonly List<string> _byes = new List<string>();
        private readonly List<KnockoutFixture> _currentFixtures = new List<KnockoutFixture>();
        private readonly List<KnockoutFixture> _completedFixtures = new List<KnockoutFixture>();
        private readonly QuickMatchSimulator _simulator = new QuickMatchSimulator();
        private int _currentRound;
        private bool _complete;
        private KnockoutFixture _pendingManagedFixture;
        private DateTime _pendingMatchDate;
        private int _pendingMatchSeed;

        public string CompetitionId { get; }
        public int SeasonNumber { get; }
        public int CurrentRound => _currentRound;
        public bool IsComplete => _complete;
        internal int DeferredMatchSeed => _pendingMatchSeed;
        public string WinnerClubId { get; private set; }
        public IReadOnlyList<string> InitialParticipants => _initialParticipants.AsReadOnly();
        public IReadOnlyList<KnockoutFixture> CurrentFixtures => _currentFixtures.AsReadOnly();
        public IReadOnlyList<KnockoutFixture> CompletedFixtures => _completedFixtures.AsReadOnly();
        internal IReadOnlyList<string> SavedByes => _byes.AsReadOnly();

        internal void RestoreState(int currentRound, bool complete, string winnerClubId,
            IEnumerable<string> byes, IEnumerable<KnockoutFixture> currentFixtures,
            IEnumerable<KnockoutFixture> completedFixtures)
        {
            if (currentRound < 1 || byes == null || currentFixtures == null || completedFixtures == null)
                throw new FormatException("Saved knockout competition state is incomplete.");
            _currentRound = currentRound;
            _complete = complete;
            WinnerClubId = winnerClubId;
            _byes.Clear(); _byes.AddRange(byes);
            _currentFixtures.Clear(); _currentFixtures.AddRange(currentFixtures);
            _completedFixtures.Clear(); _completedFixtures.AddRange(completedFixtures);
        }

        public KnockoutCompetitionSeason(string competitionId, GeneratedFootballWorld world,
            int seasonNumber, IEnumerable<string> participantIds, int seed)
        {
            if (string.IsNullOrWhiteSpace(competitionId))
                throw new ArgumentException("Competition id is required.", nameof(competitionId));
            _world = world ?? throw new ArgumentNullException(nameof(world));
            if (seasonNumber < 1) throw new ArgumentOutOfRangeException(nameof(seasonNumber));
            if (participantIds == null) throw new ArgumentNullException(nameof(participantIds));
            CompetitionId = competitionId;
            SeasonNumber = seasonNumber;
            _initialParticipants = participantIds.ToList();
            if (_initialParticipants.Count < 2 ||
                _initialParticipants.Any(string.IsNullOrWhiteSpace) ||
                _initialParticipants.Distinct(StringComparer.Ordinal).Count() != _initialParticipants.Count ||
                _initialParticipants.Any(id => !_world.Clubs.ContainsKey(id)))
                throw new ArgumentException("A knockout competition requires at least two unique clubs from the world.", nameof(participantIds));

            List<string> seeded = _initialParticipants
                .OrderByDescending(id => _world.Clubs[id].Commercial.Reputation.Value)
                .ThenByDescending(id => _world.Clubs[id].Squad.Average(player => player.OverallRating))
                .ThenBy(id => id, StringComparer.Ordinal).ToList();
            int bracketSize = 1;
            while (bracketSize * 2 <= seeded.Count) bracketSize *= 2;
            int preliminaryCount = seeded.Count - bracketSize;
            int preliminaryParticipants = preliminaryCount * 2;
            _byes.AddRange(seeded.Take(seeded.Count - preliminaryParticipants));
            List<string> preliminary = seeded.Skip(seeded.Count - preliminaryParticipants).ToList();
            _currentRound = 1;
            CreateFixtures(preliminary, seed);
            if (_currentFixtures.Count == 0)
            {
                CreateFixtures(_byes, seed);
                _byes.Clear();
            }
        }

        public IReadOnlyList<KnockoutFixture> PlayRound(DateTime matchDate, int seed)
        {
            if (_pendingManagedFixture != null)
                throw new InvalidOperationException("Complete the deferred managed knockout fixture before advancing the round.");
            EnsureRoundCanPlay();
            foreach (KnockoutFixture fixture in _currentFixtures)
                SimulateFixture(fixture, matchDate, seed);
            return FinalizeRound(seed);
        }

        /// <summary>
        /// Simulates every AI fixture in the current round but leaves the managed
        /// club's fixture pending for the full live match controller.
        /// </summary>
        public KnockoutFixture PlayRoundWithDeferredManagedFixture(DateTime matchDate,
            int seed, string managedClubId)
        {
            if (string.IsNullOrWhiteSpace(managedClubId))
                throw new ArgumentException("Managed club id is required.", nameof(managedClubId));
            if (_pendingManagedFixture != null)
                throw new InvalidOperationException("A managed knockout fixture is already pending.");
            EnsureRoundCanPlay();

            foreach (KnockoutFixture fixture in _currentFixtures)
            {
                if (fixture.HomeClubId == managedClubId || fixture.AwayClubId == managedClubId)
                {
                    if (_pendingManagedFixture != null)
                        throw new InvalidOperationException("A club cannot have two fixtures in one knockout round.");
                    _pendingManagedFixture = fixture;
                    _pendingMatchDate = matchDate.Date;
                    _pendingMatchSeed = seed ^ StableHash(CompetitionId) ^
                        (_currentRound * 7919) ^ (fixture.Index * 104729);
                    continue;
                }
                SimulateFixture(fixture, matchDate, seed);
            }

            if (_pendingManagedFixture == null)
                FinalizeRound(seed);
            return _pendingManagedFixture;
        }

        internal void RestoreDeferredManagedFixture(int fixtureIndex, DateTime matchDate, int seed)
        {
            if (_pendingManagedFixture != null || _complete)
                throw new FormatException("Saved knockout deferred fixture cannot be restored into this competition state.");
            KnockoutFixture fixture = _currentFixtures.FirstOrDefault(item => item.Index == fixtureIndex);
            if (fixture == null || fixture.Result != null ||
                _currentFixtures.Any(item => item.Result == null && item.Index != fixtureIndex &&
                    (item.HomeClubId == fixture.HomeClubId || item.AwayClubId == fixture.HomeClubId ||
                     item.HomeClubId == fixture.AwayClubId || item.AwayClubId == fixture.AwayClubId)))
                throw new FormatException("Saved knockout deferred fixture is invalid.");
            _pendingManagedFixture = fixture;
            _pendingMatchDate = matchDate.Date;
            _pendingMatchSeed = seed;
        }

        public IReadOnlyList<KnockoutFixture> CompleteDeferredManagedFixture(MatchDayResult result)
        {
            if (_pendingManagedFixture == null)
                throw new InvalidOperationException("There is no deferred managed knockout fixture.");
            if (result == null) throw new ArgumentNullException(nameof(result));
            KnockoutFixture fixture = _pendingManagedFixture;
            if (result.HomeClubId != fixture.HomeClubId || result.AwayClubId != fixture.AwayClubId)
                throw new InvalidOperationException("The live result does not belong to the pending knockout fixture.");

            int matchSeed = _pendingMatchSeed;
            ApplyResult(fixture, result, _pendingMatchDate, matchSeed);
            _pendingManagedFixture = null;
            int roundSeed = matchSeed ^ StableHash(CompetitionId) ^
                (_currentRound * 7919) ^ (fixture.Index * 104729);
            return FinalizeRound(roundSeed);
        }

        public KnockoutFixture GetCurrentFixture(int fixtureIndex)
        {
            return _currentFixtures.FirstOrDefault(item => item.Index == fixtureIndex);
        }

        private void EnsureRoundCanPlay()
        {
            if (_complete) throw new InvalidOperationException("The knockout competition is already complete.");
            if (_currentFixtures.Count == 0)
                throw new InvalidOperationException("The current knockout round has no fixtures.");
        }

        private void SimulateFixture(KnockoutFixture fixture, DateTime matchDate, int seed)
        {
            Club home = _world.Clubs[fixture.HomeClubId];
            Club away = _world.Clubs[fixture.AwayClubId];
            int matchSeed = seed ^ StableHash(CompetitionId) ^
                (_currentRound * 7919) ^ (fixture.Index * 104729);
            MatchLineup homeLineup = BuildLineup(home, matchSeed);
            MatchLineup awayLineup = BuildLineup(away, ~matchSeed);
            MatchTactics homeTactics = BuildTactics(home);
            MatchTactics awayTactics = BuildTactics(away);
            string matchId = CompetitionId + "_season_" + SeasonNumber +
                "_round_" + _currentRound + "_fixture_" + fixture.Index;
            var settings = new MatchDaySettings(matchSeed, SeasonNumber, matchDate, 65, matchId);
            MatchDayResult result = _simulator.Simulate(home, away, homeLineup, awayLineup,
                homeTactics, awayTactics, settings);
            ApplyResult(fixture, result, matchDate, matchSeed);
        }

        private void ApplyResult(KnockoutFixture fixture, MatchDayResult result,
            DateTime matchDate, int matchSeed)
        {
            Club home = _world.Clubs[fixture.HomeClubId];
            Club away = _world.Clubs[fixture.AwayClubId];
            fixture.Result = result;
            fixture.WinnerClubId = ResolveWinner(home, away, result, matchSeed, out bool penalties);
            fixture.DecidedByPenalties = penalties;
            string matchId = CompetitionId + "_season_" + SeasonNumber +
                "_round_" + _currentRound + "_fixture_" + fixture.Index;
            home.CompetitionHistory.RecordMatch(SeasonNumber, matchId, result.HomeGoals, result.AwayGoals);
            away.CompetitionHistory.RecordMatch(SeasonNumber, matchId, result.AwayGoals, result.HomeGoals);
            double importance = 1.0 + Math.Min(0.25, _currentRound * 0.035);
            home.Commercial.ProcessHomeMatch(matchId, matchDate, home.Finances,
                away.Commercial.Reputation.Value, importance, 1.0,
                result.HomeGoals, result.AwayGoals);
        }

        private IReadOnlyList<KnockoutFixture> FinalizeRound(int seed)
        {
            if (_currentFixtures.Any(item => item.Result == null || string.IsNullOrWhiteSpace(item.WinnerClubId)))
                throw new InvalidOperationException("The knockout round cannot advance until every fixture has a winner.");
            _completedFixtures.AddRange(_currentFixtures);
            List<string> winners = _currentFixtures.Select(item => item.WinnerClubId).ToList();
            winners.AddRange(_byes);
            _byes.Clear();

            // The Champions League playoff is a qualifying round, not a complete
            // knockout tournament: its eight winners advance alongside four byes.
            // Mark this stage complete after its first round so the parent season
            // can build the round-of-16 bracket from all eight completed ties.
            if (string.Equals(CompetitionId, "champions_league_playoff", StringComparison.Ordinal) &&
                _currentRound == 1)
            {
                _complete = true;
                WinnerClubId = null;
                _currentFixtures.Clear();
                return _completedFixtures.Where(item => item.Round == _currentRound)
                    .ToList().AsReadOnly();
            }

            if (winners.Count == 1)
            {
                WinnerClubId = winners[0];
                _complete = true;
                _currentFixtures.Clear();
                return _completedFixtures.Where(item => item.Round == _currentRound).ToList().AsReadOnly();
            }

            _currentRound++;
            CreateFixtures(winners, seed ^ StableHash(CompetitionId) ^ (_currentRound * 65537));
            return _completedFixtures.Where(item => item.Round == _currentRound - 1).ToList().AsReadOnly();
        }

        private void CreateFixtures(IReadOnlyList<string> participants, int seed)
        {
            var draw = participants.ToList();
            var random = new Random(seed);
            for (int i = draw.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                string value = draw[i]; draw[i] = draw[j]; draw[j] = value;
            }
            _currentFixtures.Clear();
            for (int i = 0; i + 1 < draw.Count; i += 2)
                _currentFixtures.Add(new KnockoutFixture(_currentRound, i / 2, draw[i], draw[i + 1]));
            if (draw.Count % 2 != 0) _byes.Add(draw[draw.Count - 1]);
        }

        private static string ResolveWinner(Club home, Club away, MatchDayResult result,
            int seed, out bool penalties)
        {
            penalties = false;
            if (result.HomeGoals > result.AwayGoals) return home.Id;
            if (result.AwayGoals > result.HomeGoals) return away.Id;
            penalties = true;
            double homeSkill = home.Squad.Average(player =>
                player.Attributes.Shooting + player.Attributes.Technique + player.Attributes.Passing);
            double awaySkill = away.Squad.Average(player =>
                player.Attributes.Shooting + player.Attributes.Technique + player.Attributes.Passing);
            var random = new Random(seed ^ StableHash(home.Id) ^ StableHash(away.Id));
            double homeShootout = homeSkill + random.Next(0, 101);
            double awayShootout = awaySkill + random.Next(0, 101);
            if (homeShootout == awayShootout) return random.Next(2) == 0 ? home.Id : away.Id;
            return homeShootout > awayShootout ? home.Id : away.Id;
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
