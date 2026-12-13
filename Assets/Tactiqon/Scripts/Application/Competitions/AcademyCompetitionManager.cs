using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain;
using Tactiqon.Domain.Competitions;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Players;
using Tactiqon.Simulation.Matches;

namespace Tactiqon.Application.Competitions
{
    /// <summary>
    /// Runs the U15 and U19 domestic academy divisions independently from senior fixtures.
    /// Academy clubs follow the senior tier structure, while each age-group table has its
    /// own results and standings for the active season.
    /// </summary>
    public sealed class AcademyCompetitionManager
    {
        private readonly GeneratedFootballWorld _world;
        private readonly Dictionary<string, LeagueSeason> _leagues =
            new Dictionary<string, LeagueSeason>(StringComparer.Ordinal);

        public int LeagueCount => _leagues.Count;
        public IReadOnlyDictionary<string, LeagueSeason> Leagues => _leagues;

        public AcademyCompetitionManager(GeneratedFootballWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));

            foreach (FootballCountry country in world.World.Countries)
            foreach (AcademyLeagueDefinition definition in country.GetAcademyLeagues())
            {
                if (_leagues.ContainsKey(definition.Id))
                    throw new InvalidOperationException("Duplicate academy league id: " + definition.Id);
                _leagues.Add(definition.Id, new LeagueSeason(definition.Id, definition.ClubIds));
            }

            if (_leagues.Count != world.World.Countries.Count * 10)
                throw new InvalidOperationException("Every country must provide five U15 and five U19 divisions.");
        }

        public LeagueSeason GetLeague(string leagueId)
        {
            if (string.IsNullOrWhiteSpace(leagueId))
                throw new ArgumentException("Academy league id is required.", nameof(leagueId));
            if (!_leagues.TryGetValue(leagueId, out LeagueSeason season))
                throw new KeyNotFoundException("Academy league does not exist: " + leagueId);
            return season;
        }

        /// <summary>
        /// Simulates every academy fixture assigned to a round. A fixed seed makes
        /// results reproducible; academy fixtures never alter senior league tables.
        /// </summary>
        public int PlayRound(int round, int seed)
        {
            return PlayRound(round, seed, 1);
        }

        public int PlayRound(int round, int seed, int seasonNumber)
        {
            if (round < 1) throw new ArgumentOutOfRangeException(nameof(round));
            if (seasonNumber < 1) throw new ArgumentOutOfRangeException(nameof(seasonNumber));
            int played = 0;
            foreach (KeyValuePair<string, LeagueSeason> pair in _leagues.OrderBy(item => item.Key, StringComparer.Ordinal))
            {
                LeagueSeason league = pair.Value;
                for (int index = 0; index < league.Fixtures.Count; index++)
                {
                    LeagueFixture fixture = league.Fixtures[index];
                    if (fixture.Round != round) continue;
                    if (league.IsFixturePlayed(index))
                        throw new InvalidOperationException("An academy fixture in this round has already been played.");

                    int matchSeed = seed ^ StableHash(pair.Key) ^ (index * 7919);
                    ClubTeamType ageGroup = pair.Key.IndexOf("_u15_", StringComparison.Ordinal) >= 0
                        ? ClubTeamType.U15 : ClubTeamType.U19;
                    double homeRating = GetAverageRating(_world.Clubs[fixture.HomeClubId].Squads.GetPlayers(ageGroup));
                    double awayRating = GetAverageRating(_world.Clubs[fixture.AwayClubId].Squads.GetPlayers(ageGroup));
                    double ratingDifference = (homeRating - awayRating) / 100.0;
                    var settings = new MatchSimulationSettings(matchSeed,
                        ClampStrength(1.04 + ratingDifference),
                        ClampStrength(0.96 - ratingDifference));
                    MatchResult result = league.PlayFixture(index, settings);
                    RecordPlayerPerformances(
                        _world.Clubs[fixture.HomeClubId].Squads.GetPlayers(ageGroup),
                        result.HomeGoals, result.AwayGoals, seasonNumber, matchSeed, true);
                    RecordPlayerPerformances(
                        _world.Clubs[fixture.AwayClubId].Squads.GetPlayers(ageGroup),
                        result.AwayGoals, result.HomeGoals, seasonNumber, matchSeed, false);
                    played++;
                }
            }

            if (played == 0)
                throw new ArgumentException("No academy fixture exists for the requested round.", nameof(round));
            return played;
        }

        internal void RestoreLeague(LeagueSeason league)
        {
            if (league == null || !_leagues.ContainsKey(league.LeagueId))
                throw new FormatException("Saved competition references an unknown academy league.");
            _leagues[league.LeagueId] = league;
        }


        private static void RecordPlayerPerformances(IReadOnlyList<Player> squad,
            int goalsFor, int goalsAgainst, int seasonNumber, int seed, bool home)
        {
            if (squad == null || squad.Count == 0) return;

            // Academy rosters are smaller than senior squads. Everyone registered for
            // this age group is treated as a match participant, up to the normal XI limit.
            List<Player> participants = squad.Take(11).ToList();
            var random = new Random(seed ^ (home ? 0x2A51 : 0x51A2) ^ 0x4D415443);
            var goals = new int[participants.Count];
            var assists = new int[participants.Count];
            var yellowCards = new int[participants.Count];
            var saves = new int[participants.Count];

            for (int goal = 0; goal < goalsFor; goal++)
            {
                int scorer = SelectWeightedPlayer(participants, random, null, true);
                goals[scorer]++;
                if (participants.Count > 1 && random.NextDouble() < 0.68)
                {
                    int assister = SelectWeightedPlayer(participants, random, scorer, false);
                    if (assister >= 0) assists[assister]++;
                }
            }

            for (int i = 0; i < participants.Count; i++)
            {
                if (random.NextDouble() < 0.035) yellowCards[i] = 1;
                if (IsGoalkeeper(participants[i]))
                    saves[i] = random.Next(1, 5) + Math.Max(0, goalsAgainst - 1);
            }

            bool won = goalsFor > goalsAgainst;
            bool drew = goalsFor == goalsAgainst;
            for (int i = 0; i < participants.Count; i++)
            {
                Player player = participants[i];
                bool cleanSheet = goalsAgainst == 0 &&
                    (IsGoalkeeper(player) || IsDefender(player));
                double playerQuality = (player.Attributes.Pace + player.Attributes.Shooting +
                    player.Attributes.Passing + player.Attributes.Technique +
                    player.Attributes.Defending + player.Attributes.Physical +
                    player.Attributes.Stamina) / 7.0;
                double rating = 6.0 + (playerQuality - 50.0) * 0.012 +
                    (won ? 0.45 : drew ? 0.15 : -0.25) +
                    goals[i] * 0.75 + assists[i] * 0.4 +
                    Math.Min(5, saves[i]) * 0.12 + (cleanSheet ? 0.25 : 0.0) -
                    yellowCards[i] * 0.4 + (random.NextDouble() - 0.5) * 0.8;
                rating = Math.Max(4.0, Math.Min(10.0, rating));
                player.CareerHistory.RecordMatch(seasonNumber,
                    new PlayerMatchContribution(90, goals[i], assists[i],
                        yellowCards[i], 0, cleanSheet,
                        decimal.Round((decimal)rating, 1, MidpointRounding.AwayFromZero),
                        saves[i]));
            }
        }

        private static int SelectWeightedPlayer(IReadOnlyList<Player> players,
            Random random, int? excludedIndex, bool scorer)
        {
            double totalWeight = 0;
            var weights = new double[players.Count];
            for (int i = 0; i < players.Count; i++)
            {
                if (excludedIndex.HasValue && excludedIndex.Value == i) continue;
                string position = players[i].PrimaryPosition ?? string.Empty;
                double weight = scorer
                    ? (Contains(position, "striker") ? 5.0 :
                       Contains(position, "wing") ? 4.0 :
                       Contains(position, "attacking") ? 3.0 :
                       Contains(position, "mid") ? 2.0 : 0.8)
                    : (Contains(position, "mid") ? 3.0 :
                       Contains(position, "wing") ? 2.5 :
                       Contains(position, "striker") ? 1.5 : 1.0);
                weights[i] = weight;
                totalWeight += weight;
            }

            if (totalWeight <= 0) return -1;
            double selection = random.NextDouble() * totalWeight;
            for (int i = 0; i < weights.Length; i++)
            {
                selection -= weights[i];
                if (weights[i] > 0 && selection < 0) return i;
            }
            for (int i = weights.Length - 1; i >= 0; i--)
                if (weights[i] > 0) return i;
            return -1;
        }

        private static bool IsGoalkeeper(Player player)
        {
            return Contains(player.PrimaryPosition, "goalkeeper");
        }

        private static bool IsDefender(Player player)
        {
            string position = player.PrimaryPosition ?? string.Empty;
            return Contains(position, "back") || Contains(position, "defender") ||
                Contains(position, "centre back") || Contains(position, "defensive");
        }

        private static bool Contains(string value, string fragment)
        {
            return value.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static double GetAverageRating(IReadOnlyList<Player> players)
        {
            if (players == null || players.Count == 0) return 30.0;
            return players.Average(player =>
                (player.Attributes.Pace + player.Attributes.Shooting +
                 player.Attributes.Passing + player.Attributes.Technique +
                 player.Attributes.Defending + player.Attributes.Physical +
                 player.Attributes.Stamina) / 7.0);
        }

        private static double ClampStrength(double value)
        {
            return value < 0.25 ? 0.25 : value > 2.0 ? 2.0 : value;
        }

        private static int StableHash(string value)
        {
            unchecked
            {
                int hash = 17;
                foreach (char character in value) hash = hash * 31 + character;
                return hash;
            }
        }
    }
}
