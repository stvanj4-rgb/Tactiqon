using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Competitions;
using Tactiqon.Domain.Players;
using Tactiqon.Simulation.Players;

namespace Tactiqon.Domain
{
    /// <summary>
    /// Builds a complete, deterministic football world with senior and academy squads.
    /// All clubs and players are fictional and generated from a seed.
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class FootballWorldGenerator
    {
        private static readonly string[] ClubRoots =
        {
            "Alvik", "Brenford", "Caldora", "Dunhaven", "Eldwick", "Falken", "Glenford", "Haver", "Ironvale",
            "Jorvik", "Kingswell", "Luneburg", "Montara", "Norwick", "Oakheart", "Portvale", "Queensford",
            "Ravenna", "Silverton", "Thornfield", "Urbino", "Valmere", "Westhaven", "Yarwick", "Zelen",
            "Alderwick", "Ashbourne", "Bellford", "Blackmere", "Bracken", "Brightwell", "Brookhaven", "Caerwyn",
            "Carrow", "Casterley", "Cedarfield", "Clearwater", "Corbridge", "Crownhill", "Dalesford", "Eastborough",
            "Eastmere", "Fairhaven", "Fenwick", "Foxbridge", "Greystone", "Highcastle", "Highbury", "Kingsbridge",
            "Lakewood", "Langford", "Leighton", "Lindholm", "Marlow", "Millhaven", "Moorfield", "Newhaven",
            "Northgate", "Northwich", "Oakford", "Oldcastle", "Penrose", "Redbridge", "Ridgeway", "Roseford",
            "Sandhurst", "Seabrook", "Stonehaven", "Stormford", "Sutton", "Thornbury", "Westbridge", "Westmoor",
            "Whitehaven", "Wychwood", "Ashford", "Bellmere", "Brampton", "Calder", "Dunmore", "Elmstead",
            "Everford", "Fallow", "Hartwell", "Loxley", "Norchester", "Oakmere", "Penfield", "Queensbury",
            "Redmont", "Southport", "Telford", "Whitestone", "Winton", "Woodchester",
            "Aldermere", "Arkenford", "Bellacourt", "Blackthorn", "Bluehaven", "Brackenridge",
            "Calderwick", "Carinth", "Cinderford", "Coldharbour", "Corvalis", "Crestfall",
            "Dunwall", "Eastridge", "Emberton", "Fairmont", "Fellbridge", "Fernwick",
            "Goldhaven", "Greycastle", "Highmoor", "Kingsmere", "Larkspur", "Longford",
            "Moorhaven", "Newbridge", "Northmere", "Oakridge", "Ravenscar", "Redhaven",
            "Rivergate", "Stonebridge", "Sunford", "Thornmere", "Valebrook", "Vesperton",
            "Westridge", "Windermere", "Winterford", "Yorkhaven"
        };

        private static readonly string[] ClubSuffixes =
        {
            "United", "City", "Athletic", "Rovers", "FC", "Sporting", "Wanderers", "Town", "Olympic", "Dynamo",
            "Albion", "Borough", "County", "Racing", "Union", "Real", "Calcio", "Sport", "SC", "FK",
            "IF", "BK", "AC", "SV", "VfB", "AS", "Royal", "Stadium", "Lokomotiv", "Red Star",
            "Viktoria", "Sparta", "Bohemians", "Hansa", "Atletico", "Olympique", "Metropolitan",
            "Racing Club", "Sporting Club", "Inter", "Verde", "Fortuna", "Vanguard", "Harriers"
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

        /// <summary>Creates five countries, 25 leagues and 340 clubs with 25 first-team players and 24 initial academy players each.</summary>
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
                        double clubStandingFactor = GetClubStandingFactor(clubIndex, clubCount);
                        double countryFactor = 0.88 + CountryStrength[country.Id] / 500.0;
                        List<Player> squad = GenerateSquad(random, clubId, country.Id,
                            league.Tier, clubStandingFactor, usedPlayerNames);
                        long initialBalance = (long)(GetTierBalanceBase(league.Tier) *
                            clubStandingFactor * countryFactor);
                        long playerWages = squad.Sum(player => GetWeeklyPlayerWage(player, league.Tier, clubStandingFactor));
                        long weeklyWageBudget = Math.Max(1, (long)(playerWages * 1.35));
                        var finances = new ClubFinances(initialBalance,
                            Math.Max(1, (long)(initialBalance * 0.45)), weeklyWageBudget);
                        foreach (Player player in squad)
                        {
                            long wage = GetWeeklyPlayerWage(player, league.Tier, clubStandingFactor);
                            player.TransferContract(new DateTime(2026, 7, 1),
                                new DateTime(2029, 6, 30), wage);
                        }
                        var club = new Club(clubId, clubName, country.Id, squad, false, finances);
                        IReadOnlyList<Player> initialAcademy = AcademySeasonGenerator.GenerateInitialCohort(
                            clubId, country.Id, 24, random.Next(), usedPlayerNames);
                        foreach (Player youth in initialAcademy)
                            club.Squads.AddPlayer(youth.Age <= 15 ? ClubTeamType.U15 : ClubTeamType.U19, youth);
                        // Academy registrations and the staff department are initialized after the
                        // first-team payroll estimate. Recalculate both wage components from the final
                        // registered world state before deriving the club budget.
                        long completePlayerWages = club.Squads.GetAllPlayers()
                            .Sum(player => player.Contract.WeeklyWage);
                        long completeStaffWages = club.Staff.WeeklyWages;
                        club.Finances.SetPlayerWages(completePlayerWages);
                        club.Finances.SetStaffWages(completeStaffWages);
                        long completeWeeklyPayroll = club.Finances.WeeklyWageTotal;
                        long sustainableWageBudget = Math.Max(1,
                            (long)Math.Ceiling(completeWeeklyPayroll * 1.35d));
                        club.Finances.SetWeeklyWageBudget(sustainableWageBudget);
                        club.Commercial.ConfigureForLeagueTier(league.Tier, CountryStrength[country.Id]);
                        int sponsorIndex = (clubIndex + league.Tier * 3 + CountryStrength[country.Id]) % SponsorBrands.Length;
                        long sponsorValue = Math.Max(12000, initialBalance / 20);
                        club.Commercial.AddSponsor(new SponsorshipAgreement(
                            clubId + "_main_sponsor", SponsorBrands[sponsorIndex],
                            new DateTime(2026, 7, 1), new DateTime(2027, 6, 30),
                            sponsorValue, Math.Max(500, sponsorValue / 120),
                            Math.Max(250, sponsorValue / 240)));

                        clubs.Add(clubId, club);
                        league.ClubIds.Add(clubId);
                    }
                }
            }

            return new GeneratedFootballWorld(world, clubs, seed);
        }

        private static List<Player> GenerateSquad(Random random, string clubId, string countryId,
            int tier, double clubStandingFactor, HashSet<string> usedPlayerNames)
        {
            var squad = new List<Player>(25);
            int countryRating = CountryStrength[countryId];
            int tierAdjustment = (tier - 1) * 6;
            int clubVariation = random.Next(-2, 3) +
                (int)Math.Round((clubStandingFactor - 1.0) * 5.0);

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
                string name = PlayerNameDatabase.CreateUniqueName(random, countryId, usedPlayerNames);
                squad.Add(new Player(playerId, name, age, position, attributes));
            }

            return squad;
        }

        private static long GetTierBalanceBase(int tier)
        {
            switch (tier)
            {
                case 1: return 65000000;
                case 2: return 18000000;
                case 3: return 6000000;
                case 4: return 2000000;
                case 5: return 500000;
                default: throw new ArgumentOutOfRangeException(nameof(tier));
            }
        }

        private static double GetClubStandingFactor(int clubIndex, int clubCount)
        {
            if (clubCount <= 1) return 1.0;
            double progress = (double)clubIndex / (clubCount - 1);
            return 1.55 - progress * 0.85;
        }

        private static long GetWeeklyPlayerWage(Player player, int tier, double clubStandingFactor)
        {
            int overall = (player.Attributes.Pace + player.Attributes.Shooting +
                player.Attributes.Passing + player.Attributes.Technique +
                player.Attributes.Defending + player.Attributes.Physical +
                player.Attributes.Stamina) / 7;
            long tierBase;
            long ratingScale;
            switch (tier)
            {
                case 1: tierBase = 4500; ratingScale = 65; break;
                case 2: tierBase = 2300; ratingScale = 40; break;
                case 3: tierBase = 1100; ratingScale = 25; break;
                case 4: tierBase = 250; ratingScale = 12; break;
                case 5: tierBase = 80; ratingScale = 5; break;
                default: throw new ArgumentOutOfRangeException(nameof(tier));
            }
            return Math.Max(100, (long)((tierBase + overall * ratingScale) * clubStandingFactor));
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
            // Use a stable country hash and a coprime stride to spread clubs across
            // the complete root/suffix catalogue without runtime-randomized string hashes.
            int countryHash = 17;
            foreach (char character in countryId ?? string.Empty)
                countryHash = unchecked(countryHash * 31 + character);
            countryHash &= 0x7fffffff;

            int combinations = ClubRoots.Length * ClubSuffixes.Length;
            int start = (int)(((long)countryHash + tier * 97L + index * 53L) % combinations);
            for (int attempt = 0; attempt < combinations; attempt++)
            {
                int slot = (start + attempt * 37) % combinations;
                string candidate = ClubRoots[slot % ClubRoots.Length] + " " +
                    ClubSuffixes[slot / ClubRoots.Length];
                if (used.Add(candidate)) return candidate;
            }

            // This should only be reachable if the catalogue is exhausted.
            string fallback = ClubRoots[start % ClubRoots.Length] + " " +
                ClubSuffixes[start / ClubRoots.Length] + " " +
                countryId.Substring(0, 2).ToUpperInvariant() + tier + (index + 1);
            int suffix = 2;
            while (!used.Add(fallback + " " + suffix)) suffix++;
            return fallback + " " + suffix;
        }

        private static int Clamp(int value, int min, int max)
        {
            return value < min ? min : value > max ? max : value;
        }
    }

    /// <summary>Creates a deterministic, separate reserve squad when a career's managed club activates its B-team.</summary>
    public static class BTeamSquadGenerator
    {
        public const int TargetSquadSize = 18;

        public static int EnsureManagedSquad(GeneratedFootballWorld world, Club club, int seed,
            DateTime? contractStartDate = null)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (club == null) throw new ArgumentNullException(nameof(club));
            if (!world.Clubs.TryGetValue(club.Id, out Club registeredClub) ||
                !ReferenceEquals(registeredClub, club))
                throw new InvalidOperationException("The B-team club must belong to the supplied football world.");
            if (!club.Squads.IsBTeamUnlocked)
                throw new InvalidOperationException("The club must activate its B-team before generating its squad.");

            var existing = club.Squads.GetPlayers(ClubTeamType.BTeam);
            if (existing.Count > 25) throw new InvalidOperationException("The B-team exceeds its squad limit.");
            if (existing.Count >= TargetSquadSize) return 0;
            List<Player> firstTeam = club.Squad.ToList();
            if (firstTeam.Count < 11)
                throw new InvalidOperationException("At least eleven first-team players are required to generate a reserve squad.");

            var random = new Random(seed);
            DateTime contractStart = (contractStartDate ?? new DateTime(2026, 7, 1)).Date;
            DateTime contractEnd = contractStart.AddYears(3).AddDays(-1);
            List<Player> sourcePlayers = firstTeam.OrderBy(player => random.Next())
                .Take(TargetSquadSize - existing.Count).ToList();
            var generated = new List<Player>(TargetSquadSize - existing.Count);
            var usedNames = new HashSet<string>(world.Players.Values.Select(player => player.FullName),
                StringComparer.Ordinal);
            int nextIndex = 1;
            while (existing.Any(player => player.Id == club.Id + "_b" + nextIndex.ToString("D2")) ||
                   generated.Any(player => player.Id == club.Id + "_b" + nextIndex.ToString("D2")))
                nextIndex++;

            for (int i = existing.Count; i < TargetSquadSize; i++)
            {
                Player source = sourcePlayers[i - existing.Count];
                int reduction = random.Next(7, 16);
                var attributes = new PlayerAttributes(
                    Math.Max(1, source.Attributes.Pace - reduction),
                    Math.Max(1, source.Attributes.Shooting - reduction),
                    Math.Max(1, source.Attributes.Passing - reduction),
                    Math.Max(1, source.Attributes.Technique - reduction),
                    Math.Max(1, source.Attributes.Defending - reduction),
                    Math.Max(1, source.Attributes.Physical - reduction),
                    Math.Max(1, source.Attributes.Stamina - reduction));
                int age = random.Next(17, 24);
                string id = club.Id + "_b" + nextIndex.ToString("D2");
                nextIndex++;
                string fullName = source.FullName + " II";
                int nameSuffix = 2;
                while (!usedNames.Add(fullName))
                    fullName = source.FullName + " II " + nameSuffix++;
                var player = new Player(id, fullName, age,
                    source.PrimaryPosition, attributes);
                player.TransferContract(contractStart, contractEnd,
                    Math.Max(50, 50 + player.OverallRating * 2L));
                generated.Add(player);
            }

            foreach (Player player in generated)
            {
                world.RegisterAcademyPlayer(player);
                club.Squads.AddPlayer(ClubTeamType.BTeam, player);
            }
            club.Finances.SetPlayerWages(club.Squads.GetAllPlayers()
                .Sum(player => player.Contract.WeeklyWage));
            return generated.Count;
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
        internal IReadOnlyCollection<int> ProcessedSeasons => _processedSeasons;
        internal IReadOnlyCollection<DateTime> ProcessedDays => _processedDays;

        internal GeneratedFootballWorld(FootballWorld world, Dictionary<string, Club> clubs, int seed)
        {
            World = world ?? throw new ArgumentNullException(nameof(world));
            _clubs = clubs ?? throw new ArgumentNullException(nameof(clubs));
            Seed = seed;
            foreach (Club club in _clubs.Values)
                foreach (Player player in club.Squads.GetAllPlayers())
                    RegisterAcademyPlayer(player);
        }

        internal GeneratedFootballWorld(FootballWorld world, Dictionary<string, Club> clubs,
            int seed, IDictionary<string, Player> players,
            IDictionary<string, Player> freeAgents,
            IDictionary<string, Player> retiredPlayers,
            IEnumerable<int> processedSeasons, IEnumerable<DateTime> processedDays)
        {
            World = world ?? throw new ArgumentNullException(nameof(world));
            _clubs = clubs ?? throw new ArgumentNullException(nameof(clubs));
            if (players == null || freeAgents == null || retiredPlayers == null)
                throw new ArgumentNullException(nameof(players));
            Seed = seed;

            foreach (KeyValuePair<string, Player> entry in players)
            {
                if (entry.Value == null || entry.Key != entry.Value.Id || !entry.Value.IsActive)
                    throw new InvalidOperationException("Saved active-player registry is inconsistent.");
                _players.Add(entry.Key, entry.Value);
            }
            foreach (KeyValuePair<string, Player> entry in retiredPlayers)
            {
                if (entry.Value == null || entry.Key != entry.Value.Id || entry.Value.IsActive ||
                    _players.ContainsKey(entry.Key))
                    throw new InvalidOperationException("Saved retired-player registry is inconsistent.");
                _retiredPlayers.Add(entry.Key, entry.Value);
            }
            foreach (KeyValuePair<string, Player> entry in freeAgents)
            {
                if (!_players.TryGetValue(entry.Key, out Player registered) ||
                    !ReferenceEquals(registered, entry.Value))
                    throw new InvalidOperationException("Saved free-agent registry must reference the active player registry.");
                _freeAgents.Add(entry.Key, entry.Value);
            }

            var rosterIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (Club club in _clubs.Values)
            {
                if (club == null) throw new InvalidOperationException("Saved world contains a null club.");
                foreach (Player rosterPlayer in club.Squads.GetAllPlayers())
                {
                    if (!_players.TryGetValue(rosterPlayer.Id, out Player registered) ||
                        !ReferenceEquals(registered, rosterPlayer) || !rosterIds.Add(rosterPlayer.Id))
                        throw new InvalidOperationException("Saved club roster does not match the global player registry.");
                }
            }

            if (processedSeasons != null)
                foreach (int season in processedSeasons)
                {
                    if (season < 1 || !_processedSeasons.Add(season))
                        throw new InvalidOperationException("Saved processed-season data is invalid.");
                }
            if (processedDays != null)
                foreach (DateTime date in processedDays)
                    if (!_processedDays.Add(date.Date))
                        throw new InvalidOperationException("Saved processed-day data contains duplicates.");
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