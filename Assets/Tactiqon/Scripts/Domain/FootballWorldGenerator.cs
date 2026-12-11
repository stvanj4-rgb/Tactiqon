using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Competitions;
using Tactiqon.Domain.Players;

namespace Tactiqon.Domain
{
    /// <summary>
    /// Builds a complete, deterministic first-team football world.
    /// All clubs and players are fictional and generated from a seed.
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class FootballWorldGenerator
    {
        private static readonly string[] FirstNames =
        {
            "Adam", "Adrian", "Aleks", "Alex", "Andrej", "Anton", "Aron", "Ben", "Boris", "Daniel",
            "David", "Denis", "Dominik", "Erik", "Filip", "Gabriel", "Jakub", "Jan", "Jonas", "Josef",
            "Lukas", "Marek", "Martin", "Matej", "Matyas", "Max", "Michal", "Milan", "Niklas", "Oliver",
            "Pavel", "Petr", "Robin", "Samuel", "Simon", "Tomas", "Viktor", "William", "Jakub", "Nicolas"
        };

        private static readonly string[] LastNames =
        {
            "Anders", "Bauer", "Bennett", "Berg", "Berger", "Blazek", "Costa", "Dahl", "Dvorak", "Eriksen",
            "Fischer", "Garcia", "Hansen", "Horak", "Ivanov", "Jensen", "Keller", "Kovac", "Kowalski", "Kral",
            "Larsen", "Lind", "Lopez", "Marin", "Meyer", "Moretti", "Novak", "Ortega", "Petrov", "Rossi",
            "Santos", "Schmidt", "Silva", "Svensson", "Varga", "Weber", "Zeman", "Zimmer", "Marcek", "Nowak"
        };

        private static readonly string[] ClubRoots =
        {
            "Alvik", "Brenford", "Caldora", "Dunhaven", "Eldwick", "Falken", "Glenford", "Haver", "Ironvale",
            "Jorvik", "Kingswell", "Luneburg", "Montara", "Norwick", "Oakheart", "Portvale", "Queensford",
            "Ravenna", "Silverton", "Thornfield", "Urbino", "Valmere", "Westhaven", "Yarwick", "Zelen"
        };

        private static readonly string[] ClubSuffixes =
        {
            "United", "City", "Athletic", "Rovers", "FC", "Sporting", "Wanderers", "Town", "Olympic", "Dynamo"
        };

        private static readonly string[] Positions =
        {
            "Goalkeeper", "Goalkeeper", "Goalkeeper",
            "Centre Back", "Centre Back", "Centre Back", "Centre Back",
            "Full Back", "Full Back", "Full Back", "Full Back",
            "Defensive Midfielder", "Central Midfielder", "Central Midfielder", "Central Midfielder",
            "Attacking Midfielder", "Attacking Midfielder",
            "Winger", "Winger", "Winger", "Winger",
            "Striker", "Striker", "Striker", "Striker"
        };

        private static readonly Dictionary<string, int> CountryStrength =
            new Dictionary<string, int>
            {
                { "castelia", 74 },
                { "germinie", 74 },
                { "valtorra", 70 },
                { "marevia", 65 },
                { "lutavsko", 60 }
            };

        /// <summary>Creates five countries, 25 leagues and 340 clubs with 25 first-team players each.</summary>
        public static GeneratedFootballWorld Generate(int seed)
        {
            var random = new Random(seed);
            FootballWorld world = FootballWorld.CreateInitialStructure();
            var clubs = new Dictionary<string, Club>();
            var usedClubNames = new HashSet<string>(StringComparer.Ordinal);
            var usedPlayerNames = new HashSet<string>(StringComparer.Ordinal);

            foreach (FootballCountry country in world.Countries)
            {
                foreach (LeagueDefinition league in country.Leagues)
                {
                    int clubCount = LeagueFormat.GetClubCount(league.Tier);
                    for (int clubIndex = 0; clubIndex < clubCount; clubIndex++)
                    {
                        string clubId = country.Id + "_t" + league.Tier + "_c" + (clubIndex + 1).ToString("D2");
                        string clubName = CreateUniqueClubName(country.Id, league.Tier, clubIndex, usedClubNames);
                        List<Player> squad = GenerateSquad(random, clubId, country.Id, league.Tier, usedPlayerNames);
                        var club = new Club(clubId, clubName, country.Id, squad);

                        clubs.Add(clubId, club);
                        league.ClubIds.Add(clubId);
                    }
                }
            }

            return new GeneratedFootballWorld(world, clubs, seed);
        }

        private static List<Player> GenerateSquad(Random random, string clubId, string countryId,
            int tier, HashSet<string> usedPlayerNames)
        {
            var squad = new List<Player>(25);
            int countryRating = CountryStrength[countryId];
            int tierAdjustment = (tier - 1) * 6;
            int clubVariation = random.Next(-3, 4);

            for (int i = 0; i < 25; i++)
            {
                string playerId = clubId + "_p" + (i + 1).ToString("D2");
                string position = Positions[i];
                int age = GenerateAge(random);
                int developmentAdjustment = age < 21 ? random.Next(-5, 5) : age > 31 ? random.Next(-7, 2) : random.Next(-2, 5);
                int level = countryRating - tierAdjustment + clubVariation + developmentAdjustment;

                int pace = Attribute(random, level, position == "Winger" || position == "Full Back" ? 9 : 0);
                int shooting = Attribute(random, level, position == "Striker" ? 12 : position == "Winger" ? 5 : -5);
                int passing = Attribute(random, level, position.Contains("Midfielder") ? 10 : 0);
                int technique = Attribute(random, level, position.Contains("Midfielder") || position == "Winger" ? 8 : 0);
                int defending = Attribute(random, level, position == "Centre Back" || position == "Full Back" ? 12 : position == "Goalkeeper" ? 5 : -7);
                int physical = Attribute(random, level, position == "Centre Back" || position == "Striker" ? 8 : 0);
                int stamina = Attribute(random, level, position == "Full Back" || position.Contains("Midfielder") ? 7 : 0);

                var attributes = new PlayerAttributes(pace, shooting, passing, technique, defending, physical, stamina);
                string name = CreateUniquePlayerName(random, usedPlayerNames);
                squad.Add(new Player(playerId, name, age, position, attributes));
            }

            return squad;
        }

        private static int Attribute(Random random, int baseLevel, int positionalBonus)
        {
            return Clamp(baseLevel + positionalBonus + random.Next(-9, 10), 18, 94);
        }

        private static int GenerateAge(Random random)
        {
            int roll = random.Next(100);
            if (roll < 18) return random.Next(18, 22);
            if (roll < 70) return random.Next(22, 29);
            if (roll < 92) return random.Next(29, 33);
            return random.Next(33, 37);
        }

        private static string CreateUniqueClubName(string countryId, int tier, int index, HashSet<string> used)
        {
            int rootIndex = (index + (tier - 1) * 7) % ClubRoots.Length;
            int suffixIndex = (index / ClubRoots.Length + tier * 3) % ClubSuffixes.Length;
            string candidate = ClubRoots[rootIndex] + " " + ClubSuffixes[suffixIndex];
            if (used.Add(candidate)) return candidate;

            candidate = ClubRoots[rootIndex] + " " + ClubSuffixes[suffixIndex] + " " + countryId.Substring(0, 2).ToUpperInvariant() + tier + (index + 1);
            used.Add(candidate);
            return candidate;
        }

        private static string CreateUniquePlayerName(Random random, HashSet<string> used)
        {
            string first = FirstNames[random.Next(FirstNames.Length)];
            string last = LastNames[random.Next(LastNames.Length)];
            string candidate = first + " " + last;
            if (used.Add(candidate)) return candidate;

            int suffix = 2;
            while (!used.Add(candidate + " " + suffix)) suffix++;
            return candidate + " " + suffix;
        }

        private static int Clamp(int value, int min, int max)
        {
            return value < min ? min : value > max ? max : value;
        }
    }

    /// <summary>Generated football world and its complete club database.</summary>
    public sealed class GeneratedFootballWorld
    {
        private readonly Dictionary<string, Club> _clubs;

        public FootballWorld World { get; }
        public IReadOnlyDictionary<string, Club> Clubs => _clubs;
        public int Seed { get; }
        public int ClubCount => _clubs.Count;
        public int PlayerCount => _clubs.Values.Sum(club => club.Squad.Count);

        internal GeneratedFootballWorld(FootballWorld world, Dictionary<string, Club> clubs, int seed)
        {
            World = world ?? throw new ArgumentNullException(nameof(world));
            _clubs = clubs ?? throw new ArgumentNullException(nameof(clubs));
            Seed = seed;
        }

        public bool TryGetClub(string clubId, out Club club)
        {
            return _clubs.TryGetValue(clubId, out club);
        }
    }
}