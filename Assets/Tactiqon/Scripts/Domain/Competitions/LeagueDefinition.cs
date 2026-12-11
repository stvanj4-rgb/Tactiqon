using System;
using System.Collections.Generic;

namespace Tactiqon.Domain.Competitions
{
    /// <summary>Static definition of a league before a season is generated.</summary>
    [Serializable]
    public sealed class LeagueDefinition
    {
        public string Id;
        public string Name;
        public string CountryId;
        public int Tier;
        public List<string> ClubIds = new List<string>();

        public LeagueDefinition(string id, string name, string countryId, int tier)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("League id is required.", nameof(id));
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("League name is required.", nameof(name));
            if (string.IsNullOrWhiteSpace(countryId)) throw new ArgumentException("Country id is required.", nameof(countryId));
            if (tier < 1 || tier > 5) throw new ArgumentOutOfRangeException(nameof(tier));
            Id = id;
            Name = name;
            CountryId = countryId;
            Tier = tier;
        }
    }
}