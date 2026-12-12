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
            "Pavel", "Petr", "Robin", "Samuel", "Simon", "Tomas", "Viktor", "William", "Nicolas", "Aaron",
            "Albert", "Andreas", "Artur", "Bruno", "Damian", "Dario", "Edgar", "Emil", "Fabian", "Felix",
            "Frederik", "Henrik", "Hugo", "Ivan", "Leon", "Leopold", "Linus", "Loris", "Marcel", "Matteo",
            "Mikael", "Nathan", "Oskar", "Patrik", "Rafael", "Rene", "Sebastian", "Stefan", "Theo", "Tim",
            "Valentin", "Vincent", "Alexis", "Bastian", "Cristian", "Dylan", "Elias", "Florian", "Joel", "Roman"
        };

        private static readonly string[] LastNames =
        {
            "Anders", "Bauer", "Bennett", "Berg", "Berger", "Blazek", "Costa", "Dahl", "Dvorak", "Eriksen",
            "Fischer", "Garcia", "Hansen", "Horak", "Ivanov", "Jensen", "Keller", "Kovac", "Kowalski", "Kral",
            "Larsen", "Lind", "Lopez", "Marin", "Meyer", "Moretti", "Novak", "Ortega", "Petrov", "Rossi",
            "Santos", "Schmidt", "Silva", "Svensson", "Varga", "Weber", "Zeman", "Zimmer", "Marcek", "Nowak",
            "Andric", "Baran", "Bartos", "Bianchi", "Borkowski", "Carlsen", "Cerny", "Christensen", "Conti", "Dahlberg",
            "De Luca", "Dubois", "Farkas", "Fernandez", "Fontana", "Friedrich", "Gallo", "Gomes", "Gruber", "Hajek",
            "Hoffmann", "Ilic", "Jankovic", "Karlsson", "Kovacik", "Kraus", "Lazic", "Lindberg", "Marques", "Matic",
            "Muller", "Nagy", "Nielsen", "Pavlovic", "Popov", "Rasmussen", "Ricci", "Sanchez", "Schneider", "Svoboda",
            "Todorov", "Vasquez", "Vukovic", "Wagner", "Walter", "Yilmaz", "Zoric", "Zupan", "Petrescu", "Kostic"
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

        private static readonly string[] SponsorBrands =
        {
            "Northline Group", "Aster Finance", "Volt Systems", "Meridian Telecom",
            "Summit Mobility", "BluePeak Energy", "Crown Logistics", "Evergreen Holdings"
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
                        double financialStrength = Math.Max(0.18, (CountryStrength[country.Id] - (league.Tier - 1) * 6) / 74.0);
                        var finances = new ClubFinances(
                            (long)(22000000 * financialStrength),
                            (long)(8000000 * financialStrength),
                            (long)(350000 * financialStrength));
                        var club = new Club(clubId, clubName, country.Id, squad, false, finances);
                        club.Commercial.ConfigureForLeagueTier(league.Tier, CountryStrength[country.Id]);
                        int sponsorIndex = (clubIndex + league.Tier * 3 + CountryStrength[country.Id]) % SponsorBrands.Length;
                        long sponsorValue = 250000 + (long)(financialStrength * 1500000);
                        club.Commercial.AddSponsor(new SponsorshipAgreement(
                            clubId + "_main_sponsor", SponsorBrands[sponsorIndex],
                            new DateTime(2026, 7, 1), new DateTime(2027, 6, 30),
                            sponsorValue, 10000 + (long)(financialStrength * 25000),
                            5000 + (long)(financialStrength * 12000)));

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

    /// <summary>Generated football world plus active-player, free-agent and retired-player registries.</summary>
    public sealed class GeneratedFootballWorld
    {
        private readonly Dictionary<string, Club> _clubs;
        private readonly Dictionary<string, Player> _players = new Dictionary<string, Player>(StringComparer.Ordinal);
        private readonly Dictionary<string, Player> _freeAgents = new Dictionary<string, Player>(StringComparer.Ordinal);
        private readonly Dictionary<string, Player> _retiredPlayers = new Dictionary<string, Player>(StringComparer.Ordinal);
        private readonly HashSet<int> _processedSeasons = new HashSet<int>();
        private readonly HashSet<DateTime> _processedDays = new HashSet<DateTime>();

        public FootballWorld World { get; }
        public IReadOnlyDictionary<string, Club> Clubs => _clubs;
        public IReadOnlyDictionary<string, Player> Players => _players;
        public IReadOnlyDictionary<string, Player> FreeAgents => _freeAgents;
        public IReadOnlyDictionary<string, Player> RetiredPlayers => _retiredPlayers;
        public int Seed { get; }
        public int ClubCount => _clubs.Count;
        public int PlayerCount => _players.Count + _retiredPlayers.Count;
        public int ActivePlayerCount => _players.Count;
        public int RetiredPlayerCount => _retiredPlayers.Count;

        internal GeneratedFootballWorld(FootballWorld world, Dictionary<string, Club> clubs, int seed)
        {
            World = world ?? throw new ArgumentNullException(nameof(world));
            _clubs = clubs ?? throw new ArgumentNullException(nameof(clubs));
            Seed = seed;
            foreach (Club club in _clubs.Values)
                foreach (Player player in club.Squads.GetAllPlayers())
                    RegisterAcademyPlayer(player);
        }

        public bool TryGetClub(string clubId, out Club club)
        {
            return _clubs.TryGetValue(clubId, out club);
        }

        public bool IsDayProcessed(DateTime date)
        {
            return _processedDays.Contains(date.Date);
        }

        internal void MarkDayProcessed(DateTime date)
        {
            if (!_processedDays.Add(date.Date))
                throw new InvalidOperationException("This world date has already been processed.");
        }

        public bool IsSeasonProcessed(int seasonNumber)
        {
            return _processedSeasons.Contains(seasonNumber);
        }

        internal void MarkSeasonProcessed(int seasonNumber)
        {
            if (!_processedSeasons.Add(seasonNumber))
                throw new InvalidOperationException("This world season has already been processed.");
        }

        internal void RegisterAcademyPlayer(Player player)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (!player.IsActive) throw new InvalidOperationException("A retired player cannot enter the active player registry.");
            if (_players.ContainsKey(player.Id) || _retiredPlayers.ContainsKey(player.Id))
                throw new InvalidOperationException("Player ID is already registered in this world: " + player.Id);
            _players.Add(player.Id, player);
        }

        internal void RegisterFreeAgent(Player player)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (!player.IsActive) throw new InvalidOperationException("A retired player cannot become a free agent.");
            if (!_players.ContainsKey(player.Id))
                throw new InvalidOperationException("Released player is missing from the world registry: " + player.Id);
            _freeAgents[player.Id] = player;
        }

        internal void RegisterSignedPlayer(string playerId)
        {
            if (!_freeAgents.Remove(playerId))
                throw new InvalidOperationException("Player is not registered as a free agent: " + playerId);
        }

        internal void ArchiveRetiredPlayer(Player player)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (player.IsActive) throw new InvalidOperationException("Only retired players can enter the career archive.");
            _players.Remove(player.Id);
            _freeAgents.Remove(player.Id);
            _retiredPlayers[player.Id] = player;
        }
    }
}