using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Competitions;

namespace Tactiqon.Domain
{
    [Serializable]
    public sealed class FootballCountry
    {
        public string Id;
        public string Name;
        public List<LeagueDefinition> Leagues = new List<LeagueDefinition>();
        public List<string> LastSeasonTopClubIds = new List<string>();

        /// <summary>
        /// Academy divisions are derived from the current first-team league membership.
        /// This keeps U15/U19 movement aligned with the club's senior division without
        /// maintaining a second, potentially stale promotion/relegation table.
        /// </summary>
        public IReadOnlyList<AcademyLeagueDefinition> GetAcademyLeagues()
        {
            var result = new List<AcademyLeagueDefinition>(10);
            for (int tier = 1; tier <= 5; tier++)
            {
                LeagueDefinition seniorLeague = Leagues.SingleOrDefault(item => item.Tier == tier);
                if (seniorLeague == null)
                    throw new InvalidOperationException("Every country must define all five senior league tiers.");

                foreach (AcademyAgeGroup ageGroup in new[] { AcademyAgeGroup.U15, AcademyAgeGroup.U19 })
                {
                    string label = ageGroup == AcademyAgeGroup.U15 ? "U15" : "U19";
                    var academyLeague = new AcademyLeagueDefinition(
                        Id + "_" + label.ToLowerInvariant() + "_t" + tier,
                        label + " " + seniorLeague.Name, Id, ageGroup, tier);
                    academyLeague.ClubIds.AddRange(seniorLeague.ClubIds);
                    result.Add(academyLeague);
                }
            }

            return result.AsReadOnly();
        }

        public FootballCountry(string id, string name)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Country id is required.", nameof(id));
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Country name is required.", nameof(name));
            Id = id;
            Name = name;
        }
    }

    [Serializable]
    public sealed class FootballWorld
    {
        public List<FootballCountry> Countries = new List<FootballCountry>();

        public static FootballWorld CreateInitialStructure()
        {
            var world = new FootballWorld();
            AddCountry(world, "valtorra", "Valtorra", "Alsvik Liga");
            AddCountry(world, "castelia", "Castelia", null);
            AddCountry(world, "germinie", "Germínie", null);
            AddCountry(world, "marevia", "Marevia", null);
            AddCountry(world, "lutavsko", "Lutavsko", null);
            return world;
        }

        private static void AddCountry(FootballWorld world, string id, string name, string topLeagueName)
        {
            var country = new FootballCountry(id, name);
            for (int tier = 1; tier <= 5; tier++)
            {
                string leagueName = tier == 1
                    ? (string.IsNullOrEmpty(topLeagueName) ? "1. Liga" : topLeagueName)
                    : tier + ". Liga";
                country.Leagues.Add(new LeagueDefinition(id + "_" + tier, leagueName, id, tier));
            }
            world.Countries.Add(country);
        }
    }
}