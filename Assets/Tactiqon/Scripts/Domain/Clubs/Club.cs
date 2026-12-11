using System;
using System.Collections.Generic;
using Tactiqon.Domain.Players;

namespace Tactiqon.Domain.Clubs
{
    /// <summary>Club identity, registered squads and club-wide team dynamics.</summary>
    public sealed class Club
    {
        public string Id { get; }
        public string Name { get; }
        public string CountryId { get; }
        public ClubSquadSystem Squads { get; }
        public ClubDynamics Dynamics { get; }
        public ClubCompetitionHistory CompetitionHistory { get; }
        public IReadOnlyList<Player> Squad => Squads.GetPlayers(ClubTeamType.FirstTeam);

        public Club(string id, string name, string countryId, IEnumerable<Player> squad, bool bTeamUnlocked = false)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Club id is required.", nameof(id));
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Club name is required.", nameof(name));
            if (string.IsNullOrWhiteSpace(countryId)) throw new ArgumentException("Country id is required.", nameof(countryId));
            Id = id;
            Name = name;
            CountryId = countryId;
            Squads = new ClubSquadSystem(squad, bTeamUnlocked);
            Dynamics = new ClubDynamics();
            CompetitionHistory = new ClubCompetitionHistory();
        }
    }
}