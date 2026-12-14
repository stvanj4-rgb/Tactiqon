using System;
using Tactiqon.Domain.Players;

namespace Tactiqon.Domain.Transfers
{
    /// <summary>
    /// A stable, player-specific representation profile. The profile is derived from
    /// the player's persistent ID, so it remains identical across saves and platforms
    /// without requiring a second mutable player identity record.
    /// </summary>
    public sealed class PlayerAgentProfile
    {
        public string PlayerId { get; }
        public int NegotiationSkill { get; }
        public int PlayerAdvocacy { get; }
        public int Loyalty { get; }
        public int WageDemandPressure { get; }

        private PlayerAgentProfile(string playerId, int negotiationSkill,
            int playerAdvocacy, int loyalty)
        {
            PlayerId = playerId;
            NegotiationSkill = negotiationSkill;
            PlayerAdvocacy = playerAdvocacy;
            Loyalty = loyalty;
            WageDemandPressure = Clamp(
                (PlayerAdvocacy - 50) / 3 +
                (NegotiationSkill - 50) / 5 +
                (50 - Loyalty) / 8, -20, 20);
        }

        public static PlayerAgentProfile CreateFor(Player player)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            int seed = StableHash(player.Id);
            int ambition = player.MentalAttributes.Ambition;
            int loyalty = player.MentalAttributes.Loyalty;
            int negotiation = 38 + (seed & 31) + player.MentalAttributes.Professionalism / 10;
            int advocacy = 38 + ((seed >> 5) & 31) + ambition / 10;
            int agentLoyalty = 35 + ((seed >> 10) & 31) + loyalty / 12;
            return new PlayerAgentProfile(player.Id,
                Clamp(negotiation, 35, 90),
                Clamp(advocacy, 35, 90),
                Clamp(agentLoyalty, 25, 90));
        }

        private static int StableHash(string value)
        {
            unchecked
            {
                int hash = 17;
                for (int i = 0; i < value.Length; i++)
                    hash = hash * 31 + value[i];
                return hash & 0x7fffffff;
            }
        }

        private static int Clamp(int value, int minimum, int maximum) =>
            Math.Max(minimum, Math.Min(maximum, value));
    }
}
