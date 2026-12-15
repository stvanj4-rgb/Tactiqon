using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain;
using Tactiqon.Domain.Competitions;

namespace Tactiqon.Application.Competitions
{
    /// <summary>Applies an atomic three-up/three-down movement between adjacent senior tiers.</summary>
    public static class LeagueMovementProcessor
    {
        public const int AutomaticPlacesPerTier = 3;

        public static void ValidateCanApply(GeneratedFootballWorld world,
            IReadOnlyDictionary<string, LeagueSeason> completedLeagues)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (completedLeagues == null) throw new ArgumentNullException(nameof(completedLeagues));
            if (world.World.Countries.Count != 5)
                throw new InvalidOperationException("Tactiqon must contain exactly five countries.");
            if (completedLeagues.Count != 25)
                throw new InvalidOperationException("Promotion and relegation requires all 25 senior league seasons.");

            var leagueIds = new HashSet<string>(StringComparer.Ordinal);
            var allClubIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (FootballCountry country in world.World.Countries)
            {
                if (country.Leagues.Count != 5)
                    throw new InvalidOperationException("Every country must contain exactly five senior tiers.");
                foreach (LeagueDefinition definition in country.Leagues)
                {
                    if (definition.Tier < 1 || definition.Tier > 5 ||
                        country.Leagues.Count(item => item.Tier == definition.Tier) != 1 ||
                        !leagueIds.Add(definition.Id) ||
                        !completedLeagues.TryGetValue(definition.Id, out LeagueSeason season) ||
                        season.LeagueId != definition.Id || !season.IsComplete ||
                        season.Table.Standings.Count != definition.ClubIds.Count ||
                        !new HashSet<string>(definition.ClubIds, StringComparer.Ordinal)
                            .SetEquals(season.Table.Standings.Select(item => item.ClubId)))
                        throw new InvalidOperationException("A senior league is missing, incomplete or inconsistent: " + definition.Id);
                    if (definition.ClubIds.Count != LeagueFormat.GetClubCount(definition.Tier) ||
                        AutomaticPlacesPerTier >= definition.ClubIds.Count)
                        throw new InvalidOperationException("A senior league has an invalid capacity for automatic movement.");
                    foreach (string clubId in definition.ClubIds)
                        if (!world.Clubs.TryGetValue(clubId, out var club) ||
                            club.CountryId != country.Id || !allClubIds.Add(clubId))
                            throw new InvalidOperationException("Senior league membership contains a duplicate, foreign or unknown club.");
                }
            }

            if (leagueIds.Count != 25 || allClubIds.Count != world.Clubs.Count)
                throw new InvalidOperationException("Promotion and relegation must retain every senior club in all 25 leagues.");
        }

        public static LeagueMovementReport Apply(GeneratedFootballWorld world,
            IReadOnlyDictionary<string, LeagueSeason> completedLeagues)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (completedLeagues == null) throw new ArgumentNullException(nameof(completedLeagues));
            if (world.World.Countries.Count != 5)
                throw new InvalidOperationException("Tactiqon must contain exactly five countries.");
            if (completedLeagues.Count != 25)
                throw new InvalidOperationException("Promotion and relegation requires all 25 senior league seasons.");

            var movements = new List<ClubLeagueMovement>();
            var replacementMembership = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            var leagueDefinitions = new Dictionary<string, LeagueDefinition>(StringComparer.Ordinal);

            foreach (FootballCountry country in world.World.Countries)
            {
                if (country.Leagues.Count != 5)
                    throw new InvalidOperationException("Every country must contain exactly five senior tiers.");
                foreach (LeagueDefinition definition in country.Leagues)
                {
                    if (definition.Tier < 1 || definition.Tier > 5 ||
                        country.Leagues.Count(item => item.Tier == definition.Tier) != 1 ||
                        !completedLeagues.TryGetValue(definition.Id, out LeagueSeason season) ||
                        season.LeagueId != definition.Id || !season.IsComplete ||
                        season.Table.Standings.Count != definition.ClubIds.Count ||
                        !new HashSet<string>(definition.ClubIds, StringComparer.Ordinal)
                            .SetEquals(season.Table.Standings.Select(item => item.ClubId)))
                        throw new InvalidOperationException("A senior league is missing, incomplete or inconsistent: " + definition.Id);
                    if (definition.ClubIds.Count != LeagueFormat.GetClubCount(definition.Tier) ||
                        AutomaticPlacesPerTier >= definition.ClubIds.Count)
                        throw new InvalidOperationException("A senior league has an invalid capacity for automatic movement.");
                    replacementMembership.Add(definition.Id, definition.ClubIds.ToList());
                    leagueDefinitions.Add(definition.Id, definition);
                }
            }

            // Build every movement against the old tables first. Nothing is mutated until
            // all country/tier boundaries have passed validation.
            foreach (FootballCountry country in world.World.Countries)
            {
                for (int tier = 1; tier < 5; tier++)
                {
                    LeagueDefinition upper = country.Leagues.Single(item => item.Tier == tier);
                    LeagueDefinition lower = country.Leagues.Single(item => item.Tier == tier + 1);
                    IReadOnlyList<LeagueTableEntry> upperTable = completedLeagues[upper.Id].Table.Standings;
                    IReadOnlyList<LeagueTableEntry> lowerTable = completedLeagues[lower.Id].Table.Standings;

                    string[] relegated = upperTable.Skip(upperTable.Count - AutomaticPlacesPerTier)
                        .Select(item => item.ClubId).ToArray();
                    string[] promoted = lowerTable.Take(AutomaticPlacesPerTier)
                        .Select(item => item.ClubId).ToArray();

                    foreach (string clubId in relegated)
                    {
                        replacementMembership[upper.Id].Remove(clubId);
                        replacementMembership[lower.Id].Add(clubId);
                        movements.Add(new ClubLeagueMovement(clubId, country.Id, upper.Id, lower.Id,
                            tier, tier + 1, LeagueMovementDirection.Relegated));
                    }
                    foreach (string clubId in promoted)
                    {
                        replacementMembership[lower.Id].Remove(clubId);
                        replacementMembership[upper.Id].Add(clubId);
                        movements.Add(new ClubLeagueMovement(clubId, country.Id, lower.Id, upper.Id,
                            tier + 1, tier, LeagueMovementDirection.Promoted));
                    }
                }
            }

            var allClubIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, List<string>> pair in replacementMembership)
            {
                LeagueDefinition definition = leagueDefinitions[pair.Key];
                if (pair.Value.Count != LeagueFormat.GetClubCount(definition.Tier))
                    throw new InvalidOperationException("League movement would change the approved division capacity.");
                foreach (string clubId in pair.Value)
                    if (!world.Clubs.TryGetValue(clubId, out var club) ||
                        club.CountryId != definition.CountryId || !allClubIds.Add(clubId))
                        throw new InvalidOperationException("League movement produced a duplicate, foreign or unknown club.");
            }
            if (allClubIds.Count != world.Clubs.Count)
                throw new InvalidOperationException("League movement must retain every senior club in the world.");

            foreach (KeyValuePair<string, List<string>> pair in replacementMembership)
            {
                LeagueDefinition definition = leagueDefinitions[pair.Key];
                definition.ClubIds.Clear();
                definition.ClubIds.AddRange(pair.Value);
            }

            // Preserve the actual top-flight finishers for next season's continental
            // qualification. The six highest places remain in the top tier after movement.
            foreach (FootballCountry country in world.World.Countries)
            {
                LeagueDefinition topTier = country.Leagues.Single(item => item.Tier == 1);
                country.LastSeasonTopClubIds.Clear();
                country.LastSeasonTopClubIds.AddRange(completedLeagues[topTier.Id].Table.Standings
                    .Take(6).Select(item => item.ClubId));
            }

            return new LeagueMovementReport(movements);
        }
    }

    public enum LeagueMovementDirection { Promoted, Relegated }

    public sealed class ClubLeagueMovement
    {
        public string ClubId { get; }
        public string CountryId { get; }
        public string FromLeagueId { get; }
        public string ToLeagueId { get; }
        public int FromTier { get; }
        public int ToTier { get; }
        public LeagueMovementDirection Direction { get; }

        internal ClubLeagueMovement(string clubId, string countryId, string fromLeagueId,
            string toLeagueId, int fromTier, int toTier, LeagueMovementDirection direction)
        {
            ClubId = clubId;
            CountryId = countryId;
            FromLeagueId = fromLeagueId;
            ToLeagueId = toLeagueId;
            FromTier = fromTier;
            ToTier = toTier;
            Direction = direction;
        }
    }

    public sealed class LeagueMovementReport
    {
        public IReadOnlyList<ClubLeagueMovement> Movements { get; }

        internal LeagueMovementReport(IEnumerable<ClubLeagueMovement> movements)
        {
            Movements = movements.ToList().AsReadOnly();
        }

        public IReadOnlyList<ClubLeagueMovement> GetMovementsForClub(string clubId)
        {
            if (string.IsNullOrWhiteSpace(clubId))
                throw new ArgumentException("Club id is required.", nameof(clubId));
            return Movements.Where(item => item.ClubId == clubId).ToList().AsReadOnly();
        }
    }
}
