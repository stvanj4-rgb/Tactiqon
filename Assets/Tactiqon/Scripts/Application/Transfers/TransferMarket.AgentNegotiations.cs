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