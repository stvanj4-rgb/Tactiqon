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
            if (round < 1) throw new ArgumentOutOfRangeException(nameof(round));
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
                    league.PlayFixture(index, settings);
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
