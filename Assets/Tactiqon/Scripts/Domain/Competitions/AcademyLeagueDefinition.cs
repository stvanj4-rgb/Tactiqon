using System;
using System.Collections.Generic;

namespace Tactiqon.Domain.Competitions
{
    public enum AcademyAgeGroup
    {
        U15 = 1,
        U19 = 2
    }

    /// <summary>
    /// An academy division whose club membership mirrors the corresponding senior tier.
    /// Membership is derived from the current first-team league, not independently promoted.
    /// </summary>
    [Serializable]
    public sealed class AcademyLeagueDefinition
    {
        public string Id;
        public string Name;
        public string CountryId;
        public AcademyAgeGroup AgeGroup;
        public int Tier;
        public List<string> ClubIds = new List<string>();

        public AcademyLeagueDefinition(string id, string name, string countryId,
            AcademyAgeGroup ageGroup, int tier)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Academy league id is required.", nameof(id));
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Academy league name is required.", nameof(name));
            if (string.IsNullOrWhiteSpace(countryId)) throw new ArgumentException("Country id is required.", nameof(countryId));
            if (ageGroup != AcademyAgeGroup.U15 && ageGroup != AcademyAgeGroup.U19)
                throw new ArgumentOutOfRangeException(nameof(ageGroup));
            if (tier < 1 || tier > 5) throw new ArgumentOutOfRangeException(nameof(tier));
            Id = id;
            Name = name;
            CountryId = countryId;
            AgeGroup = ageGroup;
            Tier = tier;
        }
    }
}
