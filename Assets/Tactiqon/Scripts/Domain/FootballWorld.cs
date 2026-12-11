using System;
using System.Collections.Generic;

namespace Tactiqon.Domain
{
    [Serializable]
    public sealed class FootballCountry
    {
        public string Id;
        public string Name;
        public List<League> Leagues = new List<League>();

        public FootballCountry(string id, string name) { Id = id; Name = name; }
    }

    [Serializable]
    public sealed class FootballWorld
    {
        public List<FootballCountry> Countries = new List<FootballCountry>();

        public static FootballWorld CreateInitialStructure()
        {
            var world = new FootballWorld();
            AddCountry(world, "valt orra", "Valtorra", "Alsvik Liga");
            AddCountry(world, "castelia", "Castelia", "Primera Castelia");
            AddCountry(world, "germinie", "Germínie", "Bundesliga Germinie");
            AddCountry(world, "marevia", "Marevia", "Lega Marevia");
            AddCountry(world, "lutavsko", "Lutavsko", "Lutavská Liga");
            return world;
        }

        private static void AddCountry(FootballWorld world, string id, string name, string topLeagueName)
        {
            var country = new FootballCountry(id, name);
            country.Leagues.Add(new League(id + "_1", topLeagueName, 1));
            for (int tier = 2; tier <= 5; tier++)
                country.Leagues.Add(new League(id + "_" + tier, tier + ". Liga", tier));
            world.Countries.Add(country);
        }
    }
}