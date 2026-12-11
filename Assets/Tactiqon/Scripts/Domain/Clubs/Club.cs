using System;
using System.Collections.Generic;
using Tactiqon.Domain.Players;

namespace Tactiqon.Domain.Clubs
{
    /// <summary>Club identity and its current first-team squad.</summary>
    public sealed class Club
    {
        private readonly List<Player> _squad;

        public string Id { get; }
        public string Name { get; }
        public string CountryId { get; }
        public IReadOnlyList<Player> Squad => _squad;

        public Club(string id, string name, string countryId, IEnumerable<Player> squad)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Club id is required.", nameof(id));
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Club name is required.", nameof(name));
            if (string.IsNullOrWhiteSpace(countryId)) throw new ArgumentException("Country id is required.", nameof(countryId));
            Id = id;
            Name = name;
            CountryId = countryId;
            _squad = squad == null ? new List<Player>() : new List<Player>(squad);
        }
    }
}
