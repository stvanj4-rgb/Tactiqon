using System;
using System.Collections.Generic;
using Tactiqon.Domain.Competitions;

namespace Tactiqon.Domain
{
    [Serializable]
    public sealed class FootballCountry
    {
        public string Id;
        public string Name;
        public List<LeagueDefinition> Leagues = new List<LeagueDefinition>();

        public FootballCountry(string id, string name)
        {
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