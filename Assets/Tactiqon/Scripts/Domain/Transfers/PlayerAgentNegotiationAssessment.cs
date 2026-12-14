using System;
using Tactiqon.Domain.Players;

namespace Tactiqon.Domain.Transfers
{
    public enum AgentPreferredSquadRole
    {
        Prospect,
        Backup,
        Rotation,
        FirstTeam,
        KeyPlayer
    }

    /// <summary>
    /// Evaluates the complete package negotiated by a player's representative.
    /// The agent can advocate for stronger terms, but the player's own attributes
    /// remain the primary influence and no offer is accepted automatically.
    /// </summary>
    public sealed class PlayerAgentNegotiationAssessment
    {
        public PlayerAgentProfile Agent { get; }
        public int RequiredContractYears { get; }
        public long RequiredSigningBonus { get; }
        public long RequiredAgentFee { get; }
        public AgentPreferredSquadRole PreferredRole { get; }
        public int OfferScore { get; }
        public bool IsAcceptable { get; }
        public string Reason { get; }

        private PlayerAgentNegotiationAssessment(PlayerAgentProfile agent,
            int requiredContractYears, long requiredSigningBonus, long requiredAgentFee,
            AgentPreferredSquadRole preferredRole, int offerScore, bool acceptable, string reason)
        {
            Agent = agent;
            RequiredContractYears = requiredContractYears;
            RequiredSigningBonus = requiredSigningBonus;
            RequiredAgentFee = requiredAgentFee;
            PreferredRole = preferredRole;
            OfferScore = offerScore;
            IsAcceptable = acceptable;
            Reason = reason;
        }

        public static PlayerAgentNegotiationAssessment Evaluate(Player player,
            long offeredWeeklyWage, int offeredContractYears, long offeredSigningBonus,
            long offeredAgentFee, AgentPreferredSquadRole offeredRole)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (offeredWeeklyWage < 0 || offeredSigningBonus < 0 || offeredAgentFee < 0)
                throw new ArgumentOutOfRangeException(nameof(offeredWeeklyWage));
            if (offeredContractYears < 1 || offeredContractYears > 5)
                throw new ArgumentOutOfRangeException(nameof(offeredContractYears));
            if (!Enum.IsDefined(typeof(AgentPreferredSquadRole), offeredRole))
                throw new ArgumentOutOfRangeException(nameof(offeredRole));

            PlayerAgentProfile agent = PlayerAgentProfile.CreateFor(player);
            int ambition = player.MentalAttributes.Ambition;
            int requiredYears = player.Age >= 33 ? 1 :
                player.Age <= 25 && ambition >= 70 ? 3 : 2;
            if (agent.NegotiationSkill >= 75 && player.Age <= 29)
                requiredYears = Math.Min(4, requiredYears + 1);

            decimal bonusMultiplier = 0.35m + agent.PlayerAdvocacy / 100m;
            long requiredBonus = checked((long)Math.Ceiling(offeredWeeklyWage * bonusMultiplier));
            int feeRate = 5 + agent.NegotiationSkill / 10;
            long requiredFee = checked((long)Math.Ceiling(requiredBonus * feeRate / 100m));

            AgentPreferredSquadRole preferredRole =
                ambition >= 82 && player.Age <= 25 ? AgentPreferredSquadRole.FirstTeam :
                ambition >= 65 && player.Age <= 28 ? AgentPreferredSquadRole.Rotation :
                player.Age <= 21 ? AgentPreferredSquadRole.Prospect :
                AgentPreferredSquadRole.Backup;

            decimal wageScore = offeredWeeklyWage <= 0 ? 0m :
                Math.Min(1m, offeredWeeklyWage /
                    (decimal)Math.Max(1L, (long)Math.Ceiling(player.Contract.WeeklyWage *
                        (1m + agent.WageDemandPressure * 0.001m))));
            decimal termScore = Math.Min(1m, offeredContractYears / (decimal)requiredYears);
            decimal bonusScore = requiredBonus == 0 ? 1m :
                Math.Min(1m, offeredSigningBonus / (decimal)requiredBonus);
            decimal feeScore = requiredFee == 0 ? 1m :
                Math.Min(1m, offeredAgentFee / (decimal)requiredFee);
            decimal roleScore = (int)offeredRole >= (int)preferredRole ? 1m :
                Math.Max(0m, 1m - ((int)preferredRole - (int)offeredRole) * 0.25m);

            int score = Math.Max(0, Math.Min(100, (int)Math.Round(
                wageScore * 35m + termScore * 20m + bonusScore * 15m +
                feeScore * 10m + roleScore * 20m, MidpointRounding.AwayFromZero)));
            bool acceptable = offeredWeeklyWage >= player.Contract.WeeklyWage *
                (1m + agent.WageDemandPressure * 0.001m) &&
                offeredContractYears >= requiredYears &&
                offeredSigningBonus >= requiredBonus &&
                offeredAgentFee >= requiredFee &&
                (int)offeredRole >= (int)preferredRole && score >= 80;

            string reason = acceptable
                ? "The representative considers the complete contract package satisfactory."
                : (offeredContractYears < requiredYears
                    ? "The representative wants a longer contract."
                    : offeredSigningBonus < requiredBonus
                        ? "The signing bonus is below the representative's request."
                        : offeredAgentFee < requiredFee
                            ? "The representative's commission has not been met."
                            : (int)offeredRole < (int)preferredRole
                                ? "The player wants a stronger squad role."
                                : "The overall package does not meet the player's and representative's expectations.");

            return new PlayerAgentNegotiationAssessment(agent, requiredYears,
                requiredBonus, requiredFee, preferredRole, score, acceptable, reason);
        }
    }
}