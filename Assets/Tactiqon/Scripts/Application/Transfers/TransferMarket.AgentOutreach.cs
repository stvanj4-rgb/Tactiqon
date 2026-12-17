using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Players;
using Tactiqon.Domain.Transfers;

namespace Tactiqon.Application.Transfers
{
    public sealed partial class TransferMarket
    {
        /// <summary>
        /// Lets representatives proactively raise suitable contracted players with
        /// AI recruitment departments during an open transfer window. Agent advocacy,
        /// loyalty and the player's transfer desire influence the shortlist. The method
        /// creates normal pending offers only; it never accepts or completes a transfer.
        /// Existing offer history provides a persistent per-player/per-day cooldown.
        /// </summary>
        public IReadOnlyList<TransferOffer> GenerateAgentMarketOutreach(
            string managedClubId, DateTime date, int seed,
            int targetCount = 2, int offersPerTarget = 2)
        {
            if (string.IsNullOrWhiteSpace(managedClubId))
                throw new ArgumentException("Managed club id is required.", nameof(managedClubId));
            GetClub(managedClubId);
            if (targetCount < 1 || targetCount > 5)
                throw new ArgumentOutOfRangeException(nameof(targetCount));
            if (offersPerTarget < 1 || offersPerTarget > 3)
                throw new ArgumentOutOfRangeException(nameof(offersPerTarget));
            if (!TransferWindow.Summer(date.Year).IsOpen(date) &&
                !TransferWindow.Winter(date.Year).IsOpen(date))
                return Array.Empty<TransferOffer>();

            // The marker is an ordinary saved transfer offer, so this cooldown also
            // survives a save/load and prevents a second outreach sweep on the same day.
            if (_offers.Values.Any(offer => offer.OfferDate == date.Date &&
                offer.Id.StartsWith("agent_outreach_", StringComparison.Ordinal)))
                return Array.Empty<TransferOffer>();

            var candidates = new List<Tuple<Player, int>>();
            Dictionary<string, Club> owners = BuildPlayerOwnerIndex();
            foreach (Player player in GetRotatingAiCandidatePool(date, seed ^ 0x5A17, 1600))
            {
                if (player.Age < 15 || player.Age > 32 ||
                    !owners.TryGetValue(player.Id, out Club seller)) continue;

                PlayerAgentProfile agent = PlayerAgentProfile.CreateFor(player);
                PlayerTransferDesireAssessment desire =
                    PlayerTransferDesireAssessment.Evaluate(seller, player, date);

                // Representatives with stronger advocacy and lower loyalty are more
                // willing to explore alternatives, especially when the player is unsettled.
                int score = desire.InterestScore +
                    (agent.PlayerAdvocacy - 50) / 2 +
                    (50 - agent.Loyalty) / 5 +
                    (HasApprovedTransferRequest(player.Id, date) ? 12 : 0);
                if (score >= 35)
                    candidates.Add(Tuple.Create(player, score));
            }

            var generated = new List<TransferOffer>();
            int successfulTargets = 0;
            foreach (Tuple<Player, int> candidate in candidates
                .OrderByDescending(item => item.Item2)
                .ThenBy(item => StableHash(item.Item1.Id + "|" + date.ToString("yyyyMMdd")))
                .Take(Math.Min(candidates.Count, targetCount * 5)))
            {
                IReadOnlyList<TransferOffer> offers = GenerateAiInterestOffers(
                    candidate.Item1.Id, managedClubId,
                    date, seed ^ StableHash(candidate.Item1.Id), offersPerTarget,
                    "agent_outreach_");
                if (offers.Count == 0) continue;
                generated.AddRange(offers);
                successfulTargets++;
                if (successfulTargets >= targetCount) break;
            }

            return generated.AsReadOnly();
        }
    }
}