using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Players;
using Tactiqon.Domain.Transfers;

namespace Tactiqon.Application.Transfers
{
    public sealed class PlayerAgentClubRecommendation
    {
        public Club Club { get; }
        public AgentPreferredSquadRole ExpectedRole { get; }
        public int SuitabilityScore { get; }

        internal PlayerAgentClubRecommendation(Club club,
            AgentPreferredSquadRole expectedRole, int suitabilityScore)
        {
            Club = club ?? throw new ArgumentNullException(nameof(club));
            ExpectedRole = expectedRole;
            SuitabilityScore = Math.Max(0, Math.Min(100, suitabilityScore));
        }
    }

    public sealed class PlayerAgentNegotiationResult
    {
        public PlayerAgentNegotiationAssessment Assessment { get; }
        public bool WasCompleted { get; }
        public string Reason { get; }

        internal PlayerAgentNegotiationResult(PlayerAgentNegotiationAssessment assessment,
            bool wasCompleted, string reason)
        {
            Assessment = assessment ?? throw new ArgumentNullException(nameof(assessment));
            WasCompleted = wasCompleted;
            Reason = reason ?? string.Empty;
        }
    }

    public sealed partial class TransferMarket
    {
        /// <summary>
        /// Assesses the complete financial, contractual and sporting package
        /// proposed to a player. This method is advisory and never changes club state.
        /// </summary>
        public PlayerAgentNegotiationAssessment AssessPlayerAgentNegotiation(
            string playerId, long offeredWeeklyWage, int offeredContractYears,
            long offeredSigningBonus, long offeredAgentFee,
            AgentPreferredSquadRole offeredRole)
        {
            Player player = GetPlayer(playerId);
            return PlayerAgentNegotiationAssessment.Evaluate(player,
                offeredWeeklyWage, offeredContractYears, offeredSigningBonus,
                offeredAgentFee, offeredRole);
        }

        /// <summary>
        /// Completes a free-agent signing only when both the player's contract
        /// assessment and the representative's complete package assessment pass.
        /// Signing bonus and agent commission are recorded as one-off club expenses.
        /// </summary>
        public PlayerAgentNegotiationResult NegotiateFreeAgentPackage(
            string playerId, string clubId, ClubTeamType team, DateTime date,
            int offeredContractYears, long offeredWeeklyWage,
            long offeredSigningBonus, long offeredAgentFee,
            AgentPreferredSquadRole offeredRole)
        {
            if (!_world.FreeAgents.ContainsKey(playerId))
                throw new InvalidOperationException("Player is not a free agent.");
            Club club = GetClub(clubId);
            Player player = GetPlayer(playerId);
            DateTime endDate = date.Date.AddYears(offeredContractYears);
            PlayerContractOfferAssessment contractAssessment =
                PlayerContractOfferAssessment.Evaluate(player, offeredWeeklyWage,
                    date, endDate, false);
            PlayerAgentNegotiationAssessment package = AssessPlayerAgentNegotiation(
                playerId, offeredWeeklyWage, offeredContractYears,
                offeredSigningBonus, offeredAgentFee, offeredRole);
            long oneOffCost = checked(offeredSigningBonus + offeredAgentFee);
            if (!contractAssessment.IsAcceptable || !package.IsAcceptable ||
                !club.Finances.CanAffordWeeklyWage(offeredWeeklyWage) ||
                oneOffCost > club.Finances.Balance)
                return new PlayerAgentNegotiationResult(package, false,
                    !contractAssessment.IsAcceptable ? contractAssessment.Reason :
                    !package.IsAcceptable ? package.Reason :
                    !club.Finances.CanAffordWeeklyWage(offeredWeeklyWage)
                        ? "The club cannot afford the proposed weekly wage."
                        : "The club cannot afford the signing bonus and agent commission.");

            SignFreeAgent(playerId, clubId, team, date, endDate, offeredWeeklyWage);
            if (oneOffCost > 0)
                club.Finances.Record(new FinancialTransaction(
                    "agent_package_" + playerId + "_" + date.ToString("yyyyMMdd"),
                    date, FinancialTransactionType.OtherExpense, oneOffCost,
                    "Player signing bonus and representative commission: " + player.FullName));
            return new PlayerAgentNegotiationResult(package, true,
                "The player signed and the one-off bonus and agent commission were recorded.");
        }

        /// <summary>
        /// Renews an existing contract when the complete agent package is accepted.
        /// The one-off bonus and commission are recorded separately from weekly wages.
        /// </summary>
        public PlayerAgentNegotiationResult NegotiateRenewalPackage(
            string clubId, string playerId, DateTime date, DateTime newEndDate,
            long offeredWeeklyWage, long offeredSigningBonus, long offeredAgentFee,
            AgentPreferredSquadRole offeredRole)
        {
            Club club = GetClub(clubId);
            Player player = GetPlayer(playerId);
            int offeredYears = Math.Max(1, Math.Min(5,
                (int)Math.Ceiling((newEndDate.Date - date.Date).Days / 365.0)));
            PlayerTransferDesireAssessment desire = PlayerTransferDesireAssessment.Evaluate(
                club, player, date);
            PlayerContractOfferAssessment contractAssessment =
                PlayerContractOfferAssessment.Evaluate(player, offeredWeeklyWage,
                    date, newEndDate, true, desire.InterestScore,
                    HasApprovedTransferRequest(playerId, date));
            PlayerAgentNegotiationAssessment package = AssessPlayerAgentNegotiation(
                playerId, offeredWeeklyWage, offeredYears, offeredSigningBonus,
                offeredAgentFee, offeredRole);
            long oneOffCost = checked(offeredSigningBonus + offeredAgentFee);
            long wageIncrease = Math.Max(0, offeredWeeklyWage - player.Contract.WeeklyWage);
            if (!contractAssessment.IsAcceptable || !package.IsAcceptable ||
                !club.Finances.CanAffordWeeklyWage(wageIncrease) ||
                oneOffCost > club.Finances.Balance)
                return new PlayerAgentNegotiationResult(package, false,
                    !contractAssessment.IsAcceptable ? contractAssessment.Reason :
                    !package.IsAcceptable ? package.Reason :
                    !club.Finances.CanAffordWeeklyWage(wageIncrease)
                        ? "The club cannot afford the proposed wage increase."
                        : "The club cannot afford the signing bonus and agent commission.");

            RenewContract(clubId, playerId, date, newEndDate, offeredWeeklyWage);
            if (oneOffCost > 0)
                club.Finances.Record(new FinancialTransaction(
                    "agent_renewal_" + playerId + "_" + date.ToString("yyyyMMdd") +
                    "_" + newEndDate.ToString("yyyyMMdd"),
                    date, FinancialTransactionType.OtherExpense, oneOffCost,
                    "Contract renewal bonus and representative commission: " + player.FullName));
            return new PlayerAgentNegotiationResult(package, true,
                "The contract was renewed and the one-off bonus and agent commission were recorded.");
        }

        /// <summary>
        /// Finds clubs where the player could plausibly receive the squad role
        /// their representative is seeking. Recommendations never trigger a move.
        /// </summary>
        public IReadOnlyList<PlayerAgentClubRecommendation> RecommendAlternativeClubs(
            string playerId, string currentClubId, int maximumResults = 3)
        {
            if (maximumResults < 1 || maximumResults > 10)
                throw new ArgumentOutOfRangeException(nameof(maximumResults));
            Player player = GetPlayer(playerId);
            if (string.IsNullOrWhiteSpace(currentClubId) || !_world.Clubs.ContainsKey(currentClubId))
                throw new ArgumentException("A valid current club is required.", nameof(currentClubId));

            PlayerAgentProfile agent = PlayerAgentProfile.CreateFor(player);
            AgentPreferredSquadRole preferredRole =
                player.MentalAttributes.Ambition >= 82 && player.Age <= 25
                    ? AgentPreferredSquadRole.FirstTeam
                    : player.MentalAttributes.Ambition >= 65 && player.Age <= 28
                        ? AgentPreferredSquadRole.Rotation
                        : player.Age <= 21 ? AgentPreferredSquadRole.Prospect
                        : AgentPreferredSquadRole.Backup;

            var recommendations = new List<PlayerAgentClubRecommendation>();
            foreach (Club club in _world.Clubs.Values.Where(item => item.Id != currentClubId))
            {
                List<Player> squad = club.Squads.GetPlayers(ClubTeamType.FirstTeam)
                    .OrderByDescending(item => item.OverallRating)
                    .ThenBy(item => item.Id, StringComparer.Ordinal).ToList();
                if (squad.Count >= 28) continue;

                int rank = squad.Count(item => item.OverallRating > player.OverallRating) + 1;
                AgentPreferredSquadRole expectedRole = rank <= 2
                    ? AgentPreferredSquadRole.KeyPlayer
                    : rank <= 8 ? AgentPreferredSquadRole.FirstTeam
                    : rank <= 16 ? AgentPreferredSquadRole.Rotation
                    : AgentPreferredSquadRole.Backup;
                if (player.Age <= 21 && rank > 16)
                    expectedRole = AgentPreferredSquadRole.Prospect;

                if ((int)expectedRole < (int)preferredRole) continue;
                int averageQuality = squad.Count == 0 ? 35 :
                    (int)Math.Round(squad.Average(item => item.OverallRating));
                int qualityGap = Math.Abs(averageQuality - player.OverallRating);
                int roleFit = expectedRole == preferredRole ? 30 :
                    (int)expectedRole > (int)preferredRole ? 22 : 10;
                int ambitionFit = player.MentalAttributes.Ambition >= 75
                    ? Math.Max(0, 20 - Math.Max(0, player.OverallRating - averageQuality) / 2)
                    : 12;
                int agentFit = agent.PlayerAdvocacy / 10;
                int score = Math.Max(0, Math.Min(100,
                    35 + roleFit + ambitionFit + agentFit - qualityGap / 3));
                recommendations.Add(new PlayerAgentClubRecommendation(club, expectedRole, score));
            }

            return recommendations.OrderByDescending(item => item.SuitabilityScore)
                .ThenBy(item => item.Club.Name, StringComparer.Ordinal)
                .Take(maximumResults).ToList().AsReadOnly();
        }
    }
}