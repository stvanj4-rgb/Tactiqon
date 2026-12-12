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

        public static IReadOnlyList<Player> GenerateCohort(string clubId, string countryId, int seasonNumber, int count, int seed)
        {
            if (string.IsNullOrWhiteSpace(clubId)) throw new ArgumentException("Club id is required.", nameof(clubId));
            if (seasonNumber < 1) throw new ArgumentOutOfRangeException(nameof(seasonNumber));
            if (count < 1 || count > 25) throw new ArgumentOutOfRangeException(nameof(count));
            var random = new Random(seed);
            var players = new List<Player>(count);
            var usedNames = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < count; i++)
            {
                int age = random.Next(12, 19);
                int baseLevel = random.Next(18, 46);
                var attributes = new PlayerAttributes(
                    Attribute(random, baseLevel), Attribute(random, baseLevel), Attribute(random, baseLevel),
                    Attribute(random, baseLevel), Attribute(random, baseLevel), Attribute(random, baseLevel),
                    Attribute(random, baseLevel));
                string id = clubId + "_academy_s" + seasonNumber + "_p" + (i + 1).ToString("D2");
                string name = Tactiqon.Domain.PlayerNameDatabase.CreateUniqueName(random, countryId, usedNames);
                players.Add(new Player(id, name, age, Positions[random.Next(Positions.Length)], attributes));
            }
            return players.AsReadOnly();
        }

        private static int Attribute(Random random, int level)
        {
            return Math.Max(10, Math.Min(70, level + random.Next(-8, 9)));
        }
    }
}