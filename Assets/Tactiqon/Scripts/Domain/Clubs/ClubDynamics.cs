using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Players;

namespace Tactiqon.Domain.Clubs
{
    /// <summary>Club-wide cohesion, confidence and captaincy, separate from player attributes.</summary>
    public sealed class ClubDynamics
    {
        private readonly List<string> _leadershipGroupPlayerIds = new List<string>();
        private readonly Dictionary<string, PlayerRelationship> _relationships =
            new Dictionary<string, PlayerRelationship>(StringComparer.Ordinal);
        public IReadOnlyCollection<PlayerRelationship> PlayerRelationships =>
            _relationships.Values.OrderBy(item => item.FirstPlayerId, StringComparer.Ordinal)
                .ThenBy(item => item.SecondPlayerId, StringComparer.Ordinal).ToList().AsReadOnly();
        public int TeamMorale { get; private set; } = 60;
        public int Chemistry { get; private set; } = 50;
        public int ManagementTrust { get; private set; } = 50;
        public string CaptainPlayerId { get; private set; }
        public string ViceCaptainPlayerId { get; private set; }
        public IReadOnlyList<string> LeadershipGroupPlayerIds => _leadershipGroupPlayerIds.AsReadOnly();
        public int LeadershipStrength { get; private set; }

        public void SetCaptain(string playerId, IEnumerable<Player> squad)
        {
            if (string.IsNullOrWhiteSpace(playerId)) throw new ArgumentException("Captain player id is required.", nameof(playerId));
            if (squad == null || !squad.Any(player => player.Id == playerId && player.IsActive))
                throw new InvalidOperationException("The captain must be an active player in this club.");
            CaptainPlayerId = playerId;
            if (ViceCaptainPlayerId == playerId) ViceCaptainPlayerId = null;
            AddLeadershipMember(playerId, squad);
            RecalculateLeadershipStrength(squad);
        }

        public void SetViceCaptain(string playerId, IEnumerable<Player> squad)
        {
            if (string.IsNullOrWhiteSpace(playerId)) throw new ArgumentException("Vice-captain player id is required.", nameof(playerId));
            if (playerId == CaptainPlayerId)
                throw new InvalidOperationException("The captain cannot also be the vice-captain.");
            if (squad == null || !squad.Any(player => player.Id == playerId && player.IsActive))
                throw new InvalidOperationException("The vice-captain must be an active player in this club.");
            ViceCaptainPlayerId = playerId;
            AddLeadershipMember(playerId, squad);
            RecalculateLeadershipStrength(squad);
        }

        public void SetLeadershipGroup(IEnumerable<string> playerIds, IEnumerable<Player> squad)
        {
            if (playerIds == null) throw new ArgumentNullException(nameof(playerIds));
            if (squad == null) throw new ArgumentNullException(nameof(squad));
            List<Player> active = squad.Where(player => player != null && player.IsActive).ToList();
            List<string> selected = playerIds.Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.Ordinal).ToList();
            if (selected.Count > 5)
                throw new ArgumentOutOfRangeException(nameof(playerIds), "The leadership group can contain at most five players.");
            if (!string.IsNullOrWhiteSpace(CaptainPlayerId) && !selected.Contains(CaptainPlayerId, StringComparer.Ordinal))
                selected.Insert(0, CaptainPlayerId);
            if (!string.IsNullOrWhiteSpace(ViceCaptainPlayerId) && !selected.Contains(ViceCaptainPlayerId, StringComparer.Ordinal))
                selected.Add(ViceCaptainPlayerId);
            if (selected.Count > 5)
                throw new InvalidOperationException("The captain and vice-captain must fit within the five-player leadership group.");
            if (selected.Any(id => !active.Any(player => player.Id == id)))
                throw new InvalidOperationException("Every leadership-group member must be an active player in this club.");
            _leadershipGroupPlayerIds.Clear();
            _leadershipGroupPlayerIds.AddRange(selected);
            RecalculateLeadershipStrength(active);
        }

        public void RecordMatchResult(int goalsFor, int goalsAgainst)
        {
            if (goalsFor < 0 || goalsAgainst < 0) throw new ArgumentOutOfRangeException(nameof(goalsFor));
            int change = goalsFor > goalsAgainst ? 3 : goalsFor == goalsAgainst ? 1 : -3;
            TeamMorale = Clamp(TeamMorale + change, 0, 100);
        }

        public void RecalculateChemistry(IEnumerable<Player> players)
        {
            if (players == null) throw new ArgumentNullException(nameof(players));
            List<Player> active = players.Where(player => player != null && player.IsActive).ToList();
            ReconcileLeadership(active);
            RecalculateLeadershipStrength(active);
            if (active.Count == 0) { Chemistry = 0; return; }
            double averageMorale = active.Average(player => player.Condition.Morale);
            double spread = active.Max(player => player.Condition.Morale) - active.Min(player => player.Condition.Morale);
            double squadMentality = active.Average(player =>
                player.MentalAttributes.Teamwork * 0.70 + player.MentalAttributes.Leadership * 0.30);
            Player captain = active.FirstOrDefault(player => player.Id == CaptainPlayerId);
            double captainInfluence = captain == null ? 0 :
                (captain.MentalAttributes.Leadership - 50) * 0.12;
            double leadershipInfluence = _leadershipGroupPlayerIds.Count == 0
                ? 0 : (LeadershipStrength - 50) * 0.06;
            double managementInfluence = (ManagementTrust - 50) * 0.10;
            double relationshipInfluence = GetAverageRelationshipInfluence(active);
            int cohesion = (int)Math.Round(averageMorale * 0.55 +
                (100 - spread) * 0.20 + squadMentality * 0.25 + captainInfluence + leadershipInfluence +
                managementInfluence + relationshipInfluence);
            Chemistry = Clamp((cohesion + TeamMorale) / 2, 0, 100);
        }

        internal void RestoreState(int teamMorale, int chemistry,
            string captainPlayerId, IEnumerable<Player> squad, int managementTrust = 50,
            string viceCaptainPlayerId = null, IEnumerable<string> leadershipGroupPlayerIds = null)
        {
            if (teamMorale < 0 || teamMorale > 100 || chemistry < 0 || chemistry > 100 ||
                managementTrust < 0 || managementTrust > 100)
                throw new ArgumentOutOfRangeException(nameof(teamMorale));
            TeamMorale = teamMorale;
            Chemistry = chemistry;
            ManagementTrust = managementTrust;
            if (!string.IsNullOrWhiteSpace(captainPlayerId))
                SetCaptain(captainPlayerId, squad);
            else
                CaptainPlayerId = null;
            ViceCaptainPlayerId = null;
            _leadershipGroupPlayerIds.Clear();
            if (!string.IsNullOrWhiteSpace(viceCaptainPlayerId))
                SetViceCaptain(viceCaptainPlayerId, squad);
            if (leadershipGroupPlayerIds != null)
                SetLeadershipGroup(leadershipGroupPlayerIds, squad);
            RecalculateLeadershipStrength(squad);
        }

        public void RecordMatchResult(int goalsFor, int goalsAgainst, IEnumerable<Player> squad)
        {
            if (goalsFor < 0 || goalsAgainst < 0) throw new ArgumentOutOfRangeException(nameof(goalsFor));
            if (squad == null) throw new ArgumentNullException(nameof(squad));
            ReconcileLeadership(squad);
            RecalculateLeadershipStrength(squad);
            int change = goalsFor > goalsAgainst ? 3 : goalsFor == goalsAgainst ? 1 : -3;
            if (goalsFor > goalsAgainst && LeadershipStrength >= 75) change++;
            else if (goalsFor < goalsAgainst && LeadershipStrength >= 75) change++;
            TeamMorale = Clamp(TeamMorale + change, 0, 100);
        }

        /// <summary>Records a shared appearance and gradually develops bonds between teammates.</summary>
        public void RecordSharedMatch(IEnumerable<Player> participants)
        {
            if (participants == null) throw new ArgumentNullException(nameof(participants));
            List<Player> players = participants.Where(player => player != null && player.IsActive)
                .GroupBy(player => player.Id, StringComparer.Ordinal).Select(group => group.First())
                .OrderBy(player => player.Id, StringComparer.Ordinal).ToList();
            Player captain = players.FirstOrDefault(player => player.Id == CaptainPlayerId);
            for (int i = 0; i < players.Count; i++)
            for (int j = i + 1; j < players.Count; j++)
            {
                Player first = players[i], second = players[j];
                string key = RelationshipKey(first.Id, second.Id);
                PlayerRelationship relationship;
                if (!_relationships.TryGetValue(key, out relationship))
                {
                    relationship = new PlayerRelationship(first.Id, second.Id, 0, 0);
                    _relationships.Add(key, relationship);
                }
                int teamwork = (first.MentalAttributes.Teamwork + second.MentalAttributes.Teamwork) / 2;
                int temperamentGap = Math.Abs(first.MentalAttributes.Temperament -
                    second.MentalAttributes.Temperament);
                int change = 1 + (teamwork >= 70 ? 1 : 0) - (temperamentGap >= 40 ? 2 : 0);
                if (change < 0 && captain != null && captain.MentalAttributes.Leadership >= 65)
                    change = 0;
                relationship.RecordAppearance(change);
            }
        }

        public PlayerRelationship GetRelationship(string firstPlayerId, string secondPlayerId)
        {
            if (string.IsNullOrWhiteSpace(firstPlayerId) || string.IsNullOrWhiteSpace(secondPlayerId) ||
                string.Equals(firstPlayerId, secondPlayerId, StringComparison.Ordinal))
                return null;
            PlayerRelationship relationship;
            return _relationships.TryGetValue(RelationshipKey(firstPlayerId, secondPlayerId), out relationship)
                ? relationship : null;
        }

        public void RestoreRelationships(IEnumerable<PlayerRelationship> relationships,
            IEnumerable<Player> squad)
        {
            _relationships.Clear();
            if (relationships == null) return;
            var squadIds = new HashSet<string>((squad ?? Enumerable.Empty<Player>())
                .Select(player => player.Id), StringComparer.Ordinal);
            foreach (PlayerRelationship relationship in relationships)
            {
                if (relationship == null || !squadIds.Contains(relationship.FirstPlayerId) ||
                    !squadIds.Contains(relationship.SecondPlayerId))
                    throw new FormatException("Saved player relationship references an unknown squad member.");
                string key = RelationshipKey(relationship.FirstPlayerId, relationship.SecondPlayerId);
                if (_relationships.ContainsKey(key))
                    throw new FormatException("Saved player relationships contain duplicate pairs.");
                _relationships.Add(key, relationship);
            }
        }

        private void AddLeadershipMember(string playerId, IEnumerable<Player> squad)
        {
            if (_leadershipGroupPlayerIds.Contains(playerId, StringComparer.Ordinal)) return;
            if (_leadershipGroupPlayerIds.Count >= 5)
            {
                var playerLookup = squad.Where(player => player != null && player.IsActive)
                    .GroupBy(player => player.Id, StringComparer.Ordinal)
                    .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
                string removable = _leadershipGroupPlayerIds
                    .Where(id => id != CaptainPlayerId && id != ViceCaptainPlayerId && id != playerId &&
                        playerLookup.ContainsKey(id))
                    .OrderBy(id => playerLookup[id].MentalAttributes.Leadership)
                    .ThenBy(id => id, StringComparer.Ordinal)
                    .FirstOrDefault();
                if (removable == null)
                    throw new InvalidOperationException("The five-player leadership group is already full.");
                _leadershipGroupPlayerIds.Remove(removable);
            }
            _leadershipGroupPlayerIds.Add(playerId);
        }

        private void ReconcileLeadership(IEnumerable<Player> squad)
        {
            HashSet<string> ids = new HashSet<string>(squad.Where(player => player != null && player.IsActive)
                .Select(player => player.Id), StringComparer.Ordinal);
            if (!ids.Contains(CaptainPlayerId)) CaptainPlayerId = null;
            if (!ids.Contains(ViceCaptainPlayerId) || ViceCaptainPlayerId == CaptainPlayerId)
                ViceCaptainPlayerId = null;
            _leadershipGroupPlayerIds.RemoveAll(id => !ids.Contains(id));
        }

        private void RecalculateLeadershipStrength(IEnumerable<Player> squad)
        {
            if (squad == null) { LeadershipStrength = 0; return; }
            var players = squad.Where(player => player != null && player.IsActive)
                .GroupBy(player => player.Id, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
            var members = new HashSet<string>(_leadershipGroupPlayerIds, StringComparer.Ordinal);
            if (!string.IsNullOrWhiteSpace(CaptainPlayerId)) members.Add(CaptainPlayerId);
            if (!string.IsNullOrWhiteSpace(ViceCaptainPlayerId)) members.Add(ViceCaptainPlayerId);
            List<Player> leaders = members.Where(players.ContainsKey).Select(id => players[id]).ToList();
            LeadershipStrength = leaders.Count == 0 ? 0 :
                Clamp((int)Math.Round(leaders.Average(player => player.MentalAttributes.Leadership)), 0, 100);
        }

        private double GetAverageRelationshipInfluence(IReadOnlyList<Player> players)
        {
            if (players.Count < 2) return 0;
            double total = 0;
            int count = 0;
            for (int i = 0; i < players.Count; i++)
            for (int j = i + 1; j < players.Count; j++)
            {
                PlayerRelationship relationship = GetRelationship(players[i].Id, players[j].Id);
                if (relationship == null) continue;
                total += relationship.Affinity;
                count++;
            }
            return count == 0 ? 0 : Math.Max(-3.0, Math.Min(3.0, total / count * 0.03));
        }

        private static string RelationshipKey(string first, string second)
        {
            return string.CompareOrdinal(first, second) < 0 ? first + "|" + second : second + "|" + first;
        }

        public void AdjustManagementTrust(int amount)
        {
            ManagementTrust = Clamp(ManagementTrust + amount, 0, 100);
        }

        public void AdjustTeamMorale(int amount)
        {
            TeamMorale = Clamp(TeamMorale + amount, 0, 100);
        }

        private static int Clamp(int value, int min, int max)
        {
            return value < min ? min : value > max ? max : value;
        }
    }
}