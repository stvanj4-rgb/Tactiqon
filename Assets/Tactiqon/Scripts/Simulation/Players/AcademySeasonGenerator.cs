using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using Tactiqon.Domain.Players;

namespace Tactiqon.Simulation.Players
{
    /// <summary>Creates a club's new annual academy cohort, with every new player entering youth football.</summary>
    [NoAutoStaticsCleanup]
    public static class AcademySeasonGenerator
    {
        private static readonly string[] Positions =
            { "Goalkeeper", "Centre Back", "Full Back", "Defensive Midfielder", "Central Midfielder",
              "Attacking Midfielder", "Winger", "Striker" };

        public static IReadOnlyList<Player> GenerateCohort(string clubId, string countryId, int seasonNumber,
            int count, int seed, HashSet<string> usedNames = null)
        {
            if (seasonNumber < 1) throw new ArgumentOutOfRangeException(nameof(seasonNumber));
            return Generate(clubId, countryId, "s" + seasonNumber, count, seed, false, usedNames);
        }

        public static IReadOnlyList<Player> GenerateInitialCohort(string clubId, string countryId,
            int count, int seed, HashSet<string> usedNames = null)
        {
            return Generate(clubId, countryId, "initial", count, seed, true, usedNames);
        }

        private static IReadOnlyList<Player> Generate(string clubId, string countryId,
            string cohortKey, int count, int seed, bool ensureBothAgeGroups,
            HashSet<string> sharedUsedNames = null)
        {
            if (string.IsNullOrWhiteSpace(clubId)) throw new ArgumentException("Club id is required.", nameof(clubId));
            if (string.IsNullOrWhiteSpace(countryId)) throw new ArgumentException("Country id is required.", nameof(countryId));
            if (count < (ensureBothAgeGroups ? 2 : 1) || count > 25)
                throw new ArgumentOutOfRangeException(nameof(count));
            var random = new Random(seed);
            var players = new List<Player>(count);
            var usedNames = sharedUsedNames ?? new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < count; i++)
            {
                // Split every cohort between U15 and U19 so both age groups
                // are replenished consistently instead of relying on random age rolls.
                // The first player in each group is always a goalkeeper, guaranteeing
                // that either academy side can field a valid starting eleven.
                int ageGroupSize = count / 2;
                bool youngerGroup = i < ageGroupSize;
                int age = youngerGroup ? random.Next(12, 16) : random.Next(16, 19);
                bool designatedGoalkeeper = ensureBothAgeGroups
                    ? i < 2 || i == ageGroupSize || i == ageGroupSize + 1
                    : i == 0 || i == ageGroupSize;
                string position = designatedGoalkeeper
                    ? "Goalkeeper"
                    : Positions[random.Next(1, Positions.Length)];
                int baseLevel = random.Next(18, 46);
                var attributes = new PlayerAttributes(
                    Attribute(random, baseLevel), Attribute(random, baseLevel), Attribute(random, baseLevel),
                    Attribute(random, baseLevel), Attribute(random, baseLevel), Attribute(random, baseLevel),
                    Attribute(random, baseLevel));
                string id = clubId + "_academy_" + cohortKey + "_p" + (i + 1).ToString("D2");
                string name = Tactiqon.Domain.PlayerNameDatabase.CreateUniqueName(random, countryId, usedNames);
                players.Add(new Player(id, name, age, position, attributes));
            }
            return players.AsReadOnly();
        }

        private static int Attribute(Random random, int level)
        {
            return Math.Max(10, Math.Min(70, level + random.Next(-8, 9)));
        }
    }
}