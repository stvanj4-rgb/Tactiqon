using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Players;

namespace Tactiqon.Simulation.Matches
{
    /// <summary>Manager-selected starting eleven, substitutes and planned substitutions.</summary>
    public sealed class MatchLineup
    {
        public IReadOnlyList<Player> StartingEleven { get; }
        public IReadOnlyList<Player> Bench { get; }
        public IReadOnlyList<PlannedSubstitution> PlannedSubstitutions { get; }
        public ClubTeamType Team { get; }
        public MatchFormation Formation { get; }
        public IReadOnlyList<MatchPlayerInstruction> Instructions { get; }

        public MatchLineup(Club club, ClubTeamType team, IEnumerable<string> startingIds,
            IEnumerable<string> benchIds = null, IEnumerable<PlannedSubstitution> substitutions = null,
            MatchFormation formation = null, IEnumerable<MatchPlayerInstruction> instructions = null)
        {
            if (club == null) throw new ArgumentNullException(nameof(club));
            Team = team;
            Formation = formation ?? MatchFormation.Create433();
            if (startingIds == null) throw new ArgumentNullException(nameof(startingIds));
            if (team == ClubTeamType.BTeam && !club.Squads.IsBTeamUnlocked)
                throw new InvalidOperationException("This club does not have a B-team.");
            List<string> starters = startingIds.ToList();
            List<string> bench = benchIds == null ? new List<string>() : benchIds.ToList();
            Dictionary<string, Player> registered;
            if (team == ClubTeamType.BTeam)
            {
                // B-team match squads may use up to three first-team players, as
                // enforced by ClubSquadSystem.SelectBTeamMatchSquad.
                registered = club.Squads.SelectBTeamMatchSquad(starters.Concat(bench))
                    .ToDictionary(player => player.Id, StringComparer.Ordinal);
            }
            else
            {
                registered = club.Squads.GetPlayers(team)
                    .ToDictionary(player => player.Id, StringComparer.Ordinal);
            }
            if (starters.Count != 11) throw new InvalidOperationException("A starting lineup must contain exactly 11 players.");
            if (bench.Count > 9) throw new InvalidOperationException("The match bench may contain at most 9 players.");
            if (starters.Concat(bench).Distinct(StringComparer.Ordinal).Count() != starters.Count + bench.Count)
                throw new InvalidOperationException("A player can only appear once in the match squad.");

            StartingEleven = Resolve(starters, registered);
            Bench = Resolve(bench, registered);
            ValidateCurrentAvailability();

            var plans = substitutions == null ? new List<PlannedSubstitution>() : substitutions.ToList();
            if (plans.Count > 5) throw new InvalidOperationException("No more than five substitutions may be planned.");
            if (plans.Any(plan => plan == null || plan.Minute < 1 || plan.Minute > 90))
                throw new InvalidOperationException("Substitution minutes must be between 1 and 90.");
            if (plans.Select(plan => plan.Minute).Distinct().Count() > 3)
                throw new InvalidOperationException("Substitutions may use no more than three separate stoppage windows.");
            if (plans.Select(plan => plan.PlayerOffId).Distinct(StringComparer.Ordinal).Count() != plans.Count ||
                plans.Select(plan => plan.PlayerOnId).Distinct(StringComparer.Ordinal).Count() != plans.Count)
                throw new InvalidOperationException("A player cannot be involved in multiple planned substitutions.");
            foreach (PlannedSubstitution plan in plans)
            {
                if (!starters.Contains(plan.PlayerOffId) || !bench.Contains(plan.PlayerOnId))
                    throw new InvalidOperationException("A planned substitution must replace a starter with a bench player.");
            }
            PlannedSubstitutions = plans.OrderBy(plan => plan.Minute).ToList().AsReadOnly();
            List<MatchPlayerInstruction> playerInstructions = instructions == null
                ? new List<MatchPlayerInstruction>() : instructions.ToList();
            if (playerInstructions.Any(item => item == null))
                throw new ArgumentException("Player instructions cannot contain null entries.", nameof(instructions));
            if (playerInstructions.Select(item => item.PlayerId).Distinct(StringComparer.Ordinal).Count() != playerInstructions.Count)
                throw new InvalidOperationException("A player can only have one individual match instruction.");
            if (playerInstructions.Any(item => !starters.Contains(item.PlayerId) && !bench.Contains(item.PlayerId)))
                throw new InvalidOperationException("Individual instructions can only target selected match-squad players.");
            Instructions = playerInstructions.AsReadOnly();
        }

        /// <summary>
        /// Rechecks the selected squad immediately before kickoff. A lineup can be
        /// created before a player becomes injured or enters return-to-play recovery.
        /// </summary>
        public void ValidateCurrentAvailability()
        {
            foreach (Player player in StartingEleven.Concat(Bench))
            {
                if (!player.IsActive)
                    throw new InvalidOperationException("Retired players cannot be selected.");
                if (!player.Condition.IsMatchFit)
                    throw new InvalidOperationException("Unavailable or unfit players cannot be selected: " + player.FullName);
            }
        }

        private static IReadOnlyList<Player> Resolve(List<string> ids, Dictionary<string, Player> registered)
        {
            var result = new List<Player>();
            foreach (string id in ids)
            {
                if (!registered.TryGetValue(id, out Player player))
                    throw new InvalidOperationException("Selected player is not registered in the chosen team: " + id);
                result.Add(player);
            }
            return result.AsReadOnly();
        }
    }

    public sealed class PlannedSubstitution
    {
        public int Minute { get; }
        public string PlayerOffId { get; }
        public string PlayerOnId { get; }

        public PlannedSubstitution(int minute, string playerOffId, string playerOnId)
        {
            if (minute < 1 || minute > 90) throw new ArgumentOutOfRangeException(nameof(minute));
            if (string.IsNullOrWhiteSpace(playerOffId)) throw new ArgumentException("Player off id is required.", nameof(playerOffId));
            if (string.IsNullOrWhiteSpace(playerOnId)) throw new ArgumentException("Player on id is required.", nameof(playerOnId));
            Minute = minute; PlayerOffId = playerOffId; PlayerOnId = playerOnId;
        }
    }
}