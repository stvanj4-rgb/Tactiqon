using System;
using Tactiqon.Domain.Players;

namespace Tactiqon.Domain.Transfers
{
    /// <summary>
    /// A deterministic assessment of whether a player is likely to accept a proposed
    /// contract, based on their wage expectations, ambition, professionalism and loyalty.
    /// </summary>
    public sealed class PlayerContractOfferAssessment
    {
        public long RequiredWeeklyWage { get; }
        public int MinimumContractYears { get; }
        public int InterestScore { get; }
        public bool IsAcceptable { get; }
        public string Reason { get; }
        public int TransferDesirePressure { get; }
        public bool HasApprovedTransferRequest { get; }
        public PlayerAgentProfile AgentProfile { get; }
        public int AgentWageDemandPressure { get; }

        private PlayerContractOfferAssessment(long requiredWeeklyWage,
            int minimumContractYears, int interestScore, bool isAcceptable, string reason,
            int transferDesirePressure, bool hasApprovedTransferRequest,
            PlayerAgentProfile agentProfile, int agentWageDemandPressure)
        {
            RequiredWeeklyWage = requiredWeeklyWage;
            MinimumContractYears = minimumContractYears;
            InterestScore = interestScore;
            IsAcceptable = isAcceptable;
            Reason = reason;
            TransferDesirePressure = transferDesirePressure;
            HasApprovedTransferRequest = hasApprovedTransferRequest;
            AgentProfile = agentProfile;
            AgentWageDemandPressure = agentWageDemandPressure;
        }

        public static PlayerContractOfferAssessment Evaluate(Player player,
            long offeredWeeklyWage, DateTime offerDate, DateTime offeredEndDate,
            bool offeredByCurrentClub, int transferDesirePressure = 0,
            bool hasApprovedTransferRequest = false)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (offeredWeeklyWage < 0) throw new ArgumentOutOfRangeException(nameof(offeredWeeklyWage));
            if (transferDesirePressure < 0 || transferDesirePressure > 100)
                throw new ArgumentOutOfRangeException(nameof(transferDesirePressure));
            if (offeredEndDate.Date <= offerDate.Date)
                throw new ArgumentException("The proposed contract must end after its start date.", nameof(offeredEndDate));

            int ambition = player.MentalAttributes.Ambition;
            int professionalism = player.MentalAttributes.Professionalism;
            int loyalty = player.MentalAttributes.Loyalty;
            PlayerAgentProfile agent = PlayerAgentProfile.CreateFor(player);
            int agentPressure = agent.WageDemandPressure;

            decimal wageFactor = 1m + (ambition - 50) * 0.003m;
            wageFactor -= (professionalism - 50) * 0.001m;
            if (offeredByCurrentClub)
            {
                wageFactor -= (loyalty - 50) * 0.0015m;
                // Players who feel underused are harder to retain; satisfied players
                // are more willing to stay on comparable terms.
                wageFactor += (50 - player.Condition.Morale) * 0.0015m;
                wageFactor += transferDesirePressure * 0.0008m;
                // The representative pushes for stronger terms, moderated by their
                // negotiation style and loyalty to the player. This remains a modest
                // influence rather than overriding the player's own preferences.
                wageFactor += agentPressure * 0.0015m;
                if (hasApprovedTransferRequest) wageFactor += 0.06m;
            }
            if (!offeredByCurrentClub)
                wageFactor += agentPressure * 0.0010m;
            if (player.Age >= 32) wageFactor *= 0.95m;
            wageFactor = Math.Max(0.75m, Math.Min(1.35m, wageFactor));

            long requiredWage = Math.Max(0L,
                (long)Math.Ceiling(player.Contract.WeeklyWage * wageFactor));
            int minimumYears = player.Age >= 33 ? 1 :
                player.Age <= 26 && ambition >= 75 ? 3 : 2;
            int offeredDays = (offeredEndDate.Date - offerDate.Date).Days;
            int requiredTermDays = (offerDate.Date.AddYears(minimumYears) - offerDate.Date).Days;

            decimal wageCoverage = requiredWage == 0 ? 1m :
                Math.Min(1m, offeredWeeklyWage / (decimal)requiredWage);
            decimal termCoverage = Math.Min(1m, offeredDays / (decimal)requiredTermDays);
            int loyaltyBonus = offeredByCurrentClub
                ? (int)Math.Round(loyalty * 0.10m, MidpointRounding.AwayFromZero) : 0;
            int moraleBonus = offeredByCurrentClub
                ? (int)Math.Round((player.Condition.Morale - 50) * 0.16m,
                    MidpointRounding.AwayFromZero) : 0;
            int score = Math.Max(0, Math.Min(100, (int)Math.Round(
                wageCoverage * 70m + termCoverage * 20m + loyaltyBonus + moraleBonus -
                transferDesirePressure * 0.20m - (hasApprovedTransferRequest ? 15m : 0m),
                MidpointRounding.AwayFromZero)));

            bool wageAccepted = offeredWeeklyWage >= requiredWage;
            bool termAccepted = offeredEndDate.Date >= offerDate.Date.AddYears(minimumYears);
            bool acceptable = wageAccepted && termAccepted && score >= 80;
            string reason = acceptable ? "The player is satisfied with the wage and contract length." :
                !wageAccepted ? "The offered weekly wage is below the player's expectations." :
                !termAccepted ? "The player wants a longer contract." :
                hasApprovedTransferRequest
                    ? "The player has formally asked to leave; a substantially stronger offer may be needed to retain them."
                    : transferDesirePressure >= 60
                        ? "The player is considering a move and may demand improved terms to stay."
                        : offeredByCurrentClub && player.Condition.Morale < 40
                    ? "The player is unhappy with their current situation at the club."
                    : "The overall offer does not provide enough appeal.";

            return new PlayerContractOfferAssessment(requiredWage, minimumYears,
                score, acceptable, reason, transferDesirePressure, hasApprovedTransferRequest,
                agent, agentPressure);
        }
    }
}
