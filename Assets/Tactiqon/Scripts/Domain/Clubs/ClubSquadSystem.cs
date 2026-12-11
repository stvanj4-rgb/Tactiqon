using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Players;

namespace Tactiqon.Domain.Clubs
{
    public enum ClubTeamType { FirstTeam, BTeam, U19, U15 }

    /// <summary>Manages distinct club squads and enforces age and match-day registration rules.</summary>
    public sealed class ClubSquadSystem
    {
        private readonly Dictionary<ClubTeamType, List<Player>> _teams =
            new Dictionary<ClubTeamType, List<Player>>();

        public ClubSquadSystem(IEnumerable<Player> firstTeamPlayers)
        {
            _teams.Add(ClubTeamType.FirstTeam, firstTeamPlayers == null
                ? new List<Player>() : new List<Player>(firstTeamPlayers));
            _teams.Add(ClubTeamType.BTeam, new List<Player>());
            _teams.Add(ClubTeamType.U19, new List<Player>());
            _teams.Add(ClubTeamType.U15, new List<Player>());
            EnsureUniquePlayers();
            foreach (Player player in _teams[ClubTeamType.FirstTeam])
                if (player.Age < 15) throw new InvalidOperationException("First-team players must be at least 15.");
        }

        public IReadOnlyList<Player> GetPlayers(ClubTeamType team)
        {
            return _teams[team].AsReadOnly();
        }

        public void AddPlayer(ClubTeamType team, Player player)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (FindTeam(player.Id).HasValue) throw new InvalidOperationException("Player is already registered at this club.");
            ValidateAge(team, player.Age);
            int maximum = team == ClubTeamType.FirstTeam ? 28 : 25;
            if (_teams[team].Count >= maximum) throw new InvalidOperationException("The selected squad is full.");
            _teams[team].Add(player);
        }

        public void MovePlayer(string playerId, ClubTeamType destination)
        {
            ClubTeamType? source = FindTeam(playerId);
            if (!source.HasValue) throw new KeyNotFoundException("Player is not registered at this club.");
            Player player = _teams[source.Value].Single(item => item.Id == playerId);
            ValidateAge(destination, player.Age);
            int maximum = destination == ClubTeamType.FirstTeam ? 28 : 25;
            if (_teams[destination].Count >= maximum) throw new InvalidOperationException("The destination squad is full.");
            _teams[source.Value].Remove(player);
            _teams[destination].Add(player);
        }

        public IReadOnlyList<Player> SelectBTeamMatchSquad(IEnumerable<string> selectedPlayerIds)
        {
            if (selectedPlayerIds == null) throw new ArgumentNullException(nameof(selectedPlayerIds));
            List<string> ids = selectedPlayerIds.ToList();
            if (ids.Distinct(StringComparer.Ordinal).Count() != ids.Count)
                throw new InvalidOperationException("A player can only be selected once.");
            int firstTeamPlayers = ids.Count(id => _teams[ClubTeamType.FirstTeam].Any(player => player.Id == id));
            if (firstTeamPlayers > 3) throw new InvalidOperationException("A B-team match may include at most three first-team players.");

            var selected = new List<Player>();
            foreach (string id in ids)
            {
                Player player = _teams.Values.SelectMany(team => team).FirstOrDefault(item => item.Id == id);
                if (player == null) throw new InvalidOperationException("Selected player is not registered at this club: " + id);
                if (player.Age < 15) throw new InvalidOperationException("B-team players must be at least 15.");
                if (_teams[ClubTeamType.U15].Any(item => item.Id == id) ||
                    _teams[ClubTeamType.U19].Any(item => item.Id == id))
                    throw new InvalidOperationException("Academy players cannot be selected for a B-team match.");
                selected.Add(player);
            }
            return selected.AsReadOnly();
        }

        private ClubTeamType? FindTeam(string playerId)
        {
            foreach (KeyValuePair<ClubTeamType, List<Player>> team in _teams)
                if (team.Value.Any(player => player.Id == playerId)) return team.Key;
            return null;
        }

        private static void ValidateAge(ClubTeamType team, int age)
        {
            if ((team == ClubTeamType.FirstTeam || team == ClubTeamType.BTeam) && age < 15)
                throw new InvalidOperationException("A-team and B-team players must be at least 15.");
            if (team == ClubTeamType.U15 && (age < 12 || age >= 16))
                throw new InvalidOperationException("U15 players must be aged 12-15.");
            if (team == ClubTeamType.U19 && (age < 14 || age >= 20))
                throw new InvalidOperationException("U19 players must be aged 14-19.");
        }

        private void EnsureUniquePlayers()
        {
            List<string> ids = _teams.Values.SelectMany(team => team).Select(player => player.Id).ToList();
            if (ids.Count != ids.Distinct(StringComparer.Ordinal).Count())
                throw new InvalidOperationException("A player cannot appear in multiple squads.");
        }
    }
}