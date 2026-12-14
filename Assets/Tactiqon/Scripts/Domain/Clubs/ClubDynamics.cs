using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Players;

namespace Tactiqon.Domain.Clubs
{
    /// <summary>Club-wide cohesion, confidence and captaincy, separate from player attributes.</summary>
    public sealed class ClubDynamics
    {
        public int TeamMorale { get; private set; } = 60;
        public int Chemistry { get; private set; } = 50;
        public int ManagementTrust { get; private set; } = 50;
        public string CaptainPlayerId { get; private set; }

        public void SetCaptain(string playerId, IEnumerable<Player> squad)
        {
            if (string.IsNullOrWhiteSpace(playerId)) throw new ArgumentException("Captain player id is required.", nameof(playerId));
            if (squad == null || !squad.Any(player => player.Id == playerId && player.IsActive))
                throw new InvalidOperationException("The captain must be an active player in this club.");
            CaptainPlayerId = playerId;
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
            List<Player> active = players.Where(player => player.IsActive).ToList();
            if (active.Count == 0) { Chemistry = 0; return; }
            double averageMorale = active.Average(player => player.Condition.Morale);
            double spread = active.Max(player => player.Condition.Morale) - active.Min(player => player.Condition.Morale);
            double squadMentality = active.Average(player =>
                player.MentalAttributes.Teamwork * 0.70 + player.MentalAttributes.Leadership * 0.30);
            Player captain = active.FirstOrDefault(player => player.Id == CaptainPlayerId);
            double captainInfluence = captain == null ? 0 :
                (captain.MentalAttributes.Leadership - 50) * 0.12;
            double managementInfluence = (ManagementTrust - 50) * 0.10;
            int cohesion = (int)Math.Round(averageMorale * 0.55 +
                (100 - spread) * 0.20 + squadMentality * 0.25 + captainInfluence + managementInfluence);
            Chemistry = Clamp((cohesion + TeamMorale) / 2, 0, 100);
        }

        internal void RestoreState(int teamMorale, int chemistry,
            string captainPlayerId, IEnumerable<Player> squad, int managementTrust = 50)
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