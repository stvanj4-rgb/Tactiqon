using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Players;
using Tactiqon.Domain.Transfers;
using Tactiqon.Application.Seasons;

namespace Tactiqon.Application.Transfers
{
    public sealed partial class TransferMarket
    {
        /// <summary>
        /// Lets AI clubs independently identify a contracted player and submit competing
        /// transfer offers. The managed club is excluded from the buyer pool, but may be
        /// the selling club. Repeated processing on the same date is idempotent.
        /// </summary>
        public IReadOnlyList<TransferOffer> GenerateAiInterestOffers(
            string playerId, string managedClubId, DateTime date, int seed, int maximumOffers = 3,
            string offerIdPrefix = "ai_interest_")
        {
            if (string.IsNullOrWhiteSpace(playerId))
                throw new ArgumentException("Player id is required.", nameof(playerId));
            if (string.IsNullOrWhiteSpace(managedClubId))
                throw new ArgumentException("Managed club id is required.", nameof(managedClubId));
            if (maximumOffers < 1 || maximumOffers > 5)
                throw new ArgumentOutOfRangeException(nameof(maximumOffers));
            if (string.IsNullOrWhiteSpace(offerIdPrefix) || offerIdPrefix.Contains(" ") || offerIdPrefix.Contains("/"))
                throw new ArgumentException("A simple offer ID prefix is required.", nameof(offerIdPrefix));

            Club managedClub = GetClub(managedClubId);
            Player player = GetPlayer(playerId);
            Club seller = FindOwner(playerId);
            if (seller == null || player.Contract.IsExpired(date) || player.Age < 15)
                return Array.Empty<TransferOffer>();
            if (!TransferWindow.Summer(date.Year).IsOpen(date) &&
                !TransferWindow.Winter(date.Year).IsOpen(date))
                return Array.Empty<TransferOffer>();

            // Treat a player's AI-interest run as a once-per-calendar-day operation.
            // Include rejected/cancelled offers: retrying the same date must not reopen
            // the same market decision or generate replacement bids after a response.
            if (_offers.Values.Any(offer => offer.PlayerId == player.Id &&
                offer.OfferDate == date.Date && offer.Id.StartsWith(offerIdPrefix, StringComparison.Ordinal)))
                return Array.Empty<TransferOffer>();

            long marketValue = EstimateMarketValue(player, date);
            int overall = GetOverall(player);
            PlayerTransferDesireAssessment desire =
                PlayerTransferDesireAssessment.Evaluate(seller, player, date);
            var candidates = new List<Tuple<Club, double>>();
            foreach (Club buyer in _world.Clubs.Values)
            {
                int incomingCommitments = _offers.Values.Count(offer =>
                    offer.BuyingClubId == buyer.Id &&
                    (offer.Status == TransferOfferStatus.Pending ||
                     offer.Status == TransferOfferStatus.Accepted));
                if (buyer.Id == seller.Id || buyer.Id == managedClub.Id ||
                    buyer.Squads.GetPlayers(ClubTeamType.FirstTeam).Count + incomingCommitments >= 28)
                    continue;

                bool alreadyInterested = _offers.Values.Any(offer =>
                    offer.PlayerId == player.Id && offer.BuyingClubId == buyer.Id);
                if (alreadyInterested) continue;

                long indicativeFee = Math.Max(1000, (long)(marketValue * 0.82));
                if (!CanAffordTransferCommitment(buyer, indicativeFee,
                    player.Contract.WeeklyWage, date)) continue;

                double recruitmentFit = CalculateAiRecruitmentFit(buyer, player, overall);
                double performanceFit = CalculateAiPerformanceFit(player);
                // Recent form and proven role-specific production help AI clubs distinguish
                // reliable performers from players with similar raw ability.
                // Unhappy, underused players are more realistic targets, while ability
                // and positional need remain the main drivers of recruitment decisions.
                double releaseApprovalBonus = HasApprovedTransferRequest(player.Id, date) ? 12.0 : 0.0;
                // A proactive representative can increase a player's visibility to recruiters.
                PlayerAgentProfile agent = PlayerAgentProfile.CreateFor(player);
                double agentExposure = (agent.PlayerAdvocacy - 50) * 0.08;
                double score = recruitmentFit + performanceFit + desire.InterestScore * 0.12 +
                    releaseApprovalBonus + agentExposure;
                if (score >= 10.0) candidates.Add(Tuple.Create(buyer, score));
            }

            var generated = new List<TransferOffer>();
            foreach (Tuple<Club, double> candidate in candidates
                .OrderByDescending(item => item.Item2)
                .ThenBy(item => StableHash(item.Item1.Id + player.Id + date.ToString("yyyyMMdd")))
                .Take(maximumOffers))
            {
                Club buyer = candidate.Item1;
                int offerSeed = StableHash(seed + "|" + player.Id + "|" + buyer.Id + "|" + date.ToString("yyyyMMdd"));
                var random = new Random(offerSeed);
                double bidFactor = 0.82 + random.NextDouble() * 0.30;
                long fee = Math.Max(1000, (long)(marketValue * bidFactor));
                if (!CanAffordTransferCommitment(buyer, fee,
                    player.Contract.WeeklyWage, date)) continue;

                string offerId = offerIdPrefix + StableHash(player.Id + "|" + buyer.Id + "|" +
                    date.ToString("yyyyMMdd")).ToString("X8");
                if (_offers.ContainsKey(offerId)) continue;

                try
                {
                    generated.Add(MakeOffer(offerId, player.Id, buyer.Id, fee, date));
                }
                catch (InvalidOperationException)
                {
                    // A budget or contract state may have changed since candidate evaluation.
                }
            }

            return generated.AsReadOnly();
        }

        /// <summary>
        /// Selects a small rotating shortlist of notable contracted players and lets AI clubs
        /// compete for them during an open transfer window. The rotation avoids repeatedly
        /// scanning only the same stars while keeping daily processing deterministic.
        /// </summary>
        public IReadOnlyList<TransferOffer> GenerateAiMarketInterest(
            string managedClubId, DateTime date, int seed, int targetCount = 3, int offersPerTarget = 2)
        {
            if (string.IsNullOrWhiteSpace(managedClubId))
                throw new ArgumentException("Managed club id is required.", nameof(managedClubId));
            GetClub(managedClubId);
            if (targetCount < 1 || targetCount > 10)
                throw new ArgumentOutOfRangeException(nameof(targetCount));
            if (offersPerTarget < 1 || offersPerTarget > 3)
                throw new ArgumentOutOfRangeException(nameof(offersPerTarget));
            if (!TransferWindow.Summer(date.Year).IsOpen(date) &&
                !TransferWindow.Winter(date.Year).IsOpen(date))
                return Array.Empty<TransferOffer>();

            List<Player> candidates = GetContractedPlayersAvailable(date)
                .Where(player => player.Age <= 31)
                .OrderByDescending(player =>
                {
                    Club currentClub = FindOwner(player.Id);
                    return currentClub == null ? 0 :
                        PlayerTransferDesireAssessment.Evaluate(currentClub, player, date).InterestScore +
                        (HasApprovedTransferRequest(player.Id, date) ? 20 : 0);
                })
                .ThenByDescending(player => EstimateMarketValue(player, date))
                .ThenBy(player => player.Id, StringComparer.Ordinal)
                .ToList();
            if (candidates.Count == 0) return Array.Empty<TransferOffer>();

            int start = (int)(((long)date.DayOfYear * targetCount + (seed & 0x7fffffff)) %
                candidates.Count);
            var generated = new List<TransferOffer>();
            int scanLimit = Math.Min(candidates.Count, targetCount * 4);
            int successfulTargets = 0;
            for (int i = 0; i < scanLimit && successfulTargets < targetCount; i++)
            {
                Player target = candidates[(start + i) % candidates.Count];
                IReadOnlyList<TransferOffer> offers = GenerateAiInterestOffers(
                    target.Id, managedClubId, date, seed ^ StableHash(target.Id), offersPerTarget);
                if (offers.Count == 0) continue;
                generated.AddRange(offers);
                successfulTargets++;
            }
            return generated.AsReadOnly();
        }

        public static double CalculateAiRecruitmentFit(Club buyer, Player player, int playerOverall)
        {
            IReadOnlyList<Player> squad = buyer.Squads.GetPlayers(ClubTeamType.FirstTeam);
            string position = player.PrimaryPosition ?? string.Empty;
            int samePosition = squad.Count(item =>
                string.Equals(item.PrimaryPosition, position, StringComparison.OrdinalIgnoreCase));
            int positionalLimit = string.Equals(position, "Goalkeeper", StringComparison.OrdinalIgnoreCase) ? 2 :
                string.Equals(position, "Centre Back", StringComparison.OrdinalIgnoreCase) ? 5 :
                string.Equals(position, "Full Back", StringComparison.OrdinalIgnoreCase) ? 4 :
                string.Equals(position, "Striker", StringComparison.OrdinalIgnoreCase) ? 4 :
                string.Equals(position, "Winger", StringComparison.OrdinalIgnoreCase) ? 4 : 5;
            double squadNeed = Math.Max(0.0, positionalLimit - samePosition) / positionalLimit;
            // Recruitment quality is position-specific: compare a target with existing options
            // in that role, not with unrelated defenders or forwards. A vacant position
            // is treated as a clear quality opportunity.
            List<Player> positionalPlayers = squad.Where(item =>
                string.Equals(item.PrimaryPosition, position, StringComparison.OrdinalIgnoreCase)).ToList();
            double qualityFit = positionalPlayers.Count == 0 ? 15.0 :
                positionalPlayers.Select(GetOverall)
                    .Average(ability => Math.Max(-15, Math.Min(15, playerOverall - ability)));
            double ageFit = player.Age <= 23 ? 1.0 : player.Age <= 27 ? 0.75 :
                player.Age <= 31 ? 0.45 : 0.2;
            double depthFit = squad.Count < 20 ? 1.0 : squad.Count < 25 ? 0.7 : 0.3;
            double ambitionFit = (player.MentalAttributes.Ambition - 50) * 0.06;
            double loyaltyPenalty = (player.MentalAttributes.Loyalty - 50) * 0.04;
            double professionalismFit = (player.MentalAttributes.Professionalism - 50) * 0.025;
            double adaptabilityFit = (player.MentalAttributes.Adaptability - 50) * 0.02;
            return squadNeed * 55.0 + (qualityFit + 15.0) / 30.0 * 25.0 +
                ageFit * 12.0 + depthFit * 8.0 + ambitionFit - loyaltyPenalty +
                professionalismFit + adaptabilityFit;
        }

        /// <summary>
        /// Scores a player's proven performance for AI recruitment. Career output is
        /// interpreted by position, while recent form can influence every role.
        /// The bounded result is deliberately secondary to squad need and ability.
        /// </summary>
        public static double CalculateAiPerformanceFit(Player player)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            PlayerCareerHistory history = player.CareerHistory;
            double score = 0.0;
            if (history.MatchesPlayed >= 10)
                score += ClampPerformance((double)(history.AverageRating - 7m) * 2.0, -4.0, 4.0);
            if (history.RecentFormMatchCount >= 3)
                score += ClampPerformance((double)(history.RecentFormRating - 7m) * 1.5, -4.0, 4.0);

            if (history.MatchesPlayed >= 5)
            {
                double appearances = history.MatchesPlayed;
                string position = (player.PrimaryPosition ?? string.Empty)
                    .Replace(" ", string.Empty).Replace("_", string.Empty)
                    .Replace("-", string.Empty).ToLowerInvariant();
                if (position.Contains("goalkeeper") || position == "gk")
                {
                    double savesPerAppearance = history.Saves / appearances;
                    double cleanSheetRate = history.CleanSheets / appearances;
                    score += ClampPerformance((savesPerAppearance - 2.0) * 0.7, -2.0, 2.0);
                    score += ClampPerformance((cleanSheetRate - 0.25) * 6.0, -1.5, 1.5);
                }
                else if (position.Contains("striker") || position.Contains("forward") ||
                    position.Contains("winger"))
                {
                    double contributionsPerAppearance =
                        (history.Goals + history.Assists) / appearances;
                    score += ClampPerformance((contributionsPerAppearance - 0.25) * 6.0,
                        -2.0, 3.0);
                }
                else if (position.Contains("midfielder"))
                {
                    double keyPassesPerAppearance = history.KeyPasses / appearances;
                    score += ClampPerformance((keyPassesPerAppearance - 0.35) * 4.0,
                        -2.0, 3.0);
                }
                else if (position.Contains("defender") || position.Contains("back"))
                {
                    double tacklesPerAppearance = history.Tackles / appearances;
                    score += ClampPerformance((tacklesPerAppearance - 1.5) * 1.2,
                        -2.0, 2.5);
                }
            }

            return ClampPerformance(score, -8.0, 8.0);
        }

        private static double ClampPerformance(double value, double minimum, double maximum) =>
            Math.Max(minimum, Math.Min(maximum, value));

        private static int StableHash(string value)
        {
            unchecked
            {
                int hash = 23;
                for (int i = 0; i < value.Length; i++) hash = hash * 31 + value[i];
                return hash & 0x7fffffff;
            }
        }
    }
}
