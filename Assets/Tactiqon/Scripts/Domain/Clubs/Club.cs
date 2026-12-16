using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Players;

namespace Tactiqon.Domain.Clubs
{
    /// <summary>Club identity, registered squads and club-wide team dynamics.</summary>
    public sealed class Club
    {
        public string Id { get; }
        public string Name { get; }
        public string CountryId { get; }
        public string BTeamLeagueId { get; private set; }
        public ClubSquadSystem Squads { get; }

        internal void AssignBTeamLeague(string leagueId)
        {
            if (string.IsNullOrWhiteSpace(leagueId) ||
                !leagueId.StartsWith(CountryId + "_b", StringComparison.Ordinal))
                throw new ArgumentException("B-team league must belong to the club's country.", nameof(leagueId));
            if (!Squads.IsBTeamUnlocked)
                throw new InvalidOperationException("A club without an active B-team cannot join a reserve league.");
            BTeamLeagueId = leagueId;
        }
        public ClubDynamics Dynamics { get; }
        public ClubCompetitionHistory CompetitionHistory { get; }
        public ClubFinances Finances { get; }
        public ClubStaffDepartment Staff { get; }
        public ClubScoutingDepartment Scouting { get; }
        public ClubCommercialOperations Commercial { get; }
        public ClubMediaRelations Media { get; }
        public IReadOnlyList<Player> Squad => Squads.GetPlayers(ClubTeamType.FirstTeam);

        public Club(string id, string name, string countryId, IEnumerable<Player> squad, bool bTeamUnlocked = false, ClubFinances finances = null)
            : this(id, name, countryId, new ClubSquadSystem(squad, bTeamUnlocked), finances, true)
        {
        }

        internal Club(string id, string name, string countryId,
            IEnumerable<Player> firstTeam, IEnumerable<Player> bTeam,
            IEnumerable<Player> u19, IEnumerable<Player> u15,
            bool bTeamUnlocked, ClubFinances finances = null)
            : this(id, name, countryId,
                new ClubSquadSystem(firstTeam, bTeam, u19, u15, bTeamUnlocked), finances, false)
        {
        }

        private Club(string id, string name, string countryId,
            ClubSquadSystem squadSystem, ClubFinances finances, bool initializePlayerWages)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Club id is required.", nameof(id));
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Club name is required.", nameof(name));
            if (string.IsNullOrWhiteSpace(countryId)) throw new ArgumentException("Country id is required.", nameof(countryId));
            Id = id;
            Name = name;
            CountryId = countryId;
            Squads = squadSystem ?? throw new ArgumentNullException(nameof(squadSystem));
            Dynamics = new ClubDynamics();
            CompetitionHistory = new ClubCompetitionHistory();
            Finances = finances ?? new ClubFinances();
            Staff = new ClubStaffDepartment();
            Scouting = new ClubScoutingDepartment(Staff);
            Commercial = new ClubCommercialOperations(Name);
            Media = new ClubMediaRelations();
            if (initializePlayerWages)
                Finances.SetPlayerWages(Squads.GetAllPlayers().Sum(player => player.Contract.WeeklyWage));
        }
    }
}