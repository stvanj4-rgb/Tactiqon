using System;
using System.Linq;
using Tactiqon.Application.Seasons;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Players;

namespace Tactiqon.Application.Transfers
{
    /// <summary>
    /// Deterministic estimate of how strongly a contracted player may consider leaving.
    /// It informs AI recruitment interest but never forces a transfer or overrides user control.
    /// </summary>
    public sealed class PlayerTransferDesireAssessment
    {
        public string PlayerId { get; }
        public PlayerSquadRole SquadRole { get; }
        public int Morale { get; }
        public int ExpectedSeasonMinutes { get; }
        public int ActualSeasonMinutes { get; }
        public int InterestScore { get; }
        public bool IsOpenToMove => InterestScore >= 45;
        public bool IsLikelyToRequestTransfer => InterestScore >= 70;
        public string Reason { get; }

        private PlayerTransferDesireAssessment(Player player,
            PlayerSquadExpectationAssessment expectation, int interestScore, string reason)
        {
            PlayerId = player.Id;
            SquadRole = expectation.Role;
            Morale = player.Condition.Morale;
            ExpectedSeasonMinutes = expectation.ExpectedSeasonMinutes;
            ActualSeasonMinutes = expectation.ActualSeasonMinutes;
            InterestScore = interestScore;
            Reason = reason;
        }

        public static PlayerTransferDesireAssessment Evaluate(
            Club currentClub, Player player, DateTime assessmentDate)
        {
            if (currentClub == null) throw new ArgumentNullException(nameof(currentClub));
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (!player.IsActive) throw new InvalidOperationException("A retired player cannot seek a transfer.");
            if (!currentClub.Squads.TryGetTeam(player.Id, out ClubTeamType team))
                throw new InvalidOperationException("The player must belong to the supplied club.");

            int seasonNumber = player.CareerHistory.Seasons
                .OrderByDescending(item => item.SeasonNumber)
                .Select(item => item.SeasonNumber)
                .FirstOrDefault();
            if (seasonNumber < 1) seasonNumber = 1;

            PlayerSquadExpectationAssessment expectation =
                PlayerSquadExpectationEngine.Evaluate(currentClub, player, team, seasonNumber);

            int score = 18;
            score += Clamp((55 - player.Condition.Morale) * 7 / 10, -20, 35);

            if (expectation.ExpectedSeasonMinutes > 0)
            {
                int usage = expectation.ActualSeasonMinutes * 100 /
                    expectation.ExpectedSeasonMinutes;
                score += usage < 25 ? 25 : usage < 50 ? 18 :
                    usage < 75 ? 10 : usage < 90 ? 4 : 0;
            }

            if (expectation.Role == PlayerSquadRole.Prospect) score -= 15;
            score += (player.MentalAttributes.Ambition - 50) * 18 / 100;
            score += (50 - player.MentalAttributes.Loyalty) * 16 / 100;

            int remainingDays = player.Contract.RemainingDays(assessmentDate);
            if (remainingDays <= 180) score += 8;
            else if (remainingDays <= 365) score += 4;

            score = Clamp(score, 0, 100);
            string reason;
            if (score >= 70)
                reason = "Low morale and/or limited involvement may make the player consider requesting a move.";
            else if (score >= 45)
                reason = "The player may be receptive to a suitable move.";
            else if (expectation.ExpectedSeasonMinutes > 0 &&
                expectation.ActualSeasonMinutes * 100 / expectation.ExpectedSeasonMinutes < 50)
                reason = "The player is underused, but other factors currently reduce their desire to leave.";
            else
                reason = "The player's current situation gives them little reason to seek a move.";

            return new PlayerTransferDesireAssessment(player, expectation, score, reason);
        }

        private static int Clamp(int value, int minimum, int maximum)
        {
            return value < minimum ? minimum : value > maximum ? maximum : value;
        }
    }
}
