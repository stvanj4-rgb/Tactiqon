using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Players;

namespace Tactiqon.Domain.Clubs
{
    public enum ClubTeamType { FirstTeam, BTeam, U19, U15 }

    /// <summary>Manages club squads, age progression and match-day registration rules.</summary>
    public sealed class ClubSquadSystem
    {
        private readonly Dictionary<ClubTeamType, List<Player>> _teams =
            new Dictionary<ClubTeamType, List<Player>>();

        public bool IsBTeamUnlocked { get; private set; }

        public ClubSquadSystem(IEnumerable<Player> firstTeamPlayers, bool bTeamUnlocked = false)
        {
            _teams.Add(ClubTeamType.FirstTeam, firstTeamPlayers == null
                ? new List<Player>() : new List<Player>(firstTeamPlayers));
            _teams.Add(ClubTeamType.BTeam, new List<Player>());
            _teams.Add(ClubTeamType.U19, new List<Player>());
            _teams.Add(ClubTeamType.U15, new List<Player>());
            IsBTeamUnlocked = bTeamUnlocked;
            EnsureUniquePlayers();
            foreach (Player player in _teams[ClubTeamType.FirstTeam])
            {
                if (player == null) throw new ArgumentException("A squad cannot contain a null player.");
                if (player.Age < 15) throw new InvalidOperationException("First-team players must be at least 15.");
            }
        }

        internal ClubSquadSystem(IEnumerable<Player> firstTeamPlayers,
            IEnumerable<Player> bTeamPlayers, IEnumerable<Player> u19Players,
            IEnumerable<Player> u15Players, bool bTeamUnlocked)
        {
            _teams.Add(ClubTeamType.FirstTeam, firstTeamPlayers == null ? new List<Player>() : new List<Player>(firstTeamPlayers));
            _teams.Add(ClubTeamType.BTeam, bTeamPlayers == null ? new List<Player>() : new List<Player>(bTeamPlayers));
            _teams.Add(ClubTeamType.U19, u19Players == null ? new List<Player>() : new List<Player>(u19Players));
            _teams.Add(ClubTeamType.U15, u15Players == null ? new List<Player>() : new List<Player>(u15Players));
            if (_teams[ClubTeamType.BTeam].Count > 0 && !bTeamUnlocked)
                throw new InvalidOperationException("A saved B-team must be unlocked.");
            IsBTeamUnlocked = bTeamUnlocked;
            EnsureUniquePlayers();
            foreach (KeyValuePair<ClubTeamType, List<Player>> team in _teams)
            {
                foreach (Player player in team.Value)
                {
                    if (player == null) throw new ArgumentException("A saved squad cannot contain null players.");
                    if (!player.IsActive) throw new InvalidOperationException("Retired players cannot be registered in a squad.");
                    ValidateAge(team.Key, player.Age);
                    if (team.Key == ClubTeamType.FirstTeam && player.Age < 15)
                        throw new InvalidOperationException("First-team players must be at least 15.");
                    if (team.Value.Count > MaximumSize(team.Key))
                        throw new InvalidOperationException("A saved squad exceeds its maximum size.");
                }
            }
        }

        public void CreateBTeam()
        {
            if (IsBTeamUnlocked) throw new InvalidOperationException("The club already has a B-team.");
            IsBTeamUnlocked = true;
        }

        public IReadOnlyList<Player> GetPlayers(ClubTeamType team)
        {
            return _teams[team].AsReadOnly();
        }

        public IReadOnlyList<Player> GetAllPlayers()
        {
            return _teams.Values.SelectMany(team => team).ToList().AsReadOnly();
        }

        public bool TryGetTeam(string playerId, out ClubTeamType team)
        {
            ClubTeamType? found = FindTeam(playerId);
            team = found.GetValueOrDefault();
            return found.HasValue;
        }

        public void AddPlayer(ClubTeamType team, Player player)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (!player.IsActive) throw new InvalidOperationException("A retired player cannot be registered.");
            if (team == ClubTeamType.BTeam && !IsBTeamUnlocked)
                throw new InvalidOperationException("The club must unlock its B-team before registering players.");
            if (FindTeam(player.Id).HasValue) throw new InvalidOperationException("Player is already registered at this club.");
            ValidateAge(team, player.Age);
            int maximum = MaximumSize(team);
            if (_teams[team].Count >= maximum) throw new InvalidOperationException("The selected squad is full.");
            _teams[team].Add(player);
        }

        public void MovePlayer(string playerId, ClubTeamType destination)
        {
            ClubTeamType? source = FindTeam(playerId);
            if (!source.HasValue) throw new KeyNotFoundException("Player is not registered at this club.");
            if (source.Value == destination) return;
            if (destination == ClubTeamType.BTeam && !IsBTeamUnlocked)
                throw new InvalidOperationException("The club must unlock its B-team before moving players into it.");
            Player player = _teams[source.Value].Single(item => item.Id == playerId);
            ValidateAge(destination, player.Age);
            if (_teams[destination].Count >= MaximumSize(destination))
                throw new InvalidOperationException("The destination squad is full.");
            _teams[source.Value].Remove(player);
            _teams[destination].Add(player);
        }

        public Player RemovePlayer(string playerId)
        {
            ClubTeamType? source = FindTeam(playerId);
            if (!source.HasValue) throw new KeyNotFoundException("Player is not registered at this club.");
            Player player = _teams[source.Value].Single(item => item.Id == playerId);
            _teams[source.Value].Remove(player);
            return player;
        }

        public IReadOnlyList<Player> SelectBTeamMatchSquad(IEnumerable<string> selectedPlayerIds)
        {
            if (!IsBTeamUnlocked) throw new InvalidOperationException("The club does not have an active B-team.");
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
                if (!player.IsActive) throw new InvalidOperationException("Retired players cannot be selected.");
                if (player.Age < 15) throw new InvalidOperationException("B-team players must be at least 15.");
                if (_teams[ClubTeamType.U15].Any(item => item.Id == id) ||
                    _teams[ClubTeamType.U19].Any(item => item.Id == id))
                    throw new InvalidOperationException("Academy players cannot be selected for B-team matches.");
                selected.Add(player);
            }
            return selected.AsReadOnly();
        }

        private int MaximumSize(ClubTeamType team)
        {
            return team == ClubTeamType.FirstTeam ? 28 : 25;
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
            if (_teams.Values.SelectMany(team => team).Any(player => player == null))
                throw new ArgumentException("A squad cannot contain a null player.");
            List<string> ids = _teams.Values.SelectMany(team => team).Select(player => player.Id).ToList();
            if (ids.Count != ids.Distinct(StringComparer.Ordinal).Count())
                throw new InvalidOperationException("A player cannot appear in multiple squads.");
        }
    }
}