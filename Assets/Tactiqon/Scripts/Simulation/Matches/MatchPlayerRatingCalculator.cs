using System;
using Tactiqon.Domain.Players;

namespace Tactiqon.Simulation.Matches
{
    /// <summary>
    /// Produces a position-aware 1–10 match rating from a player's actual match contribution.
    /// Ratings reward useful actions without treating every position as a goalscorer.
    /// </summary>
    public static class MatchPlayerRatingCalculator
    {
        public static decimal Calculate(Player player, int minutes, int goals, int assists,
            int yellowCards, int redCards, int shots, int keyPasses, int tackles, int saves,
            int teamGoals, int opponentGoals)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (minutes < 0 || minutes > 130) throw new ArgumentOutOfRangeException(nameof(minutes));
            if (goals < 0 || assists < 0 || yellowCards < 0 || redCards < 0 ||
                shots < 0 || keyPasses < 0 || tackles < 0 || saves < 0 ||
                teamGoals < 0 || opponentGoals < 0)
                throw new ArgumentOutOfRangeException(nameof(goals), "Match contribution values cannot be negative.");
            if (yellowCards > 2 || redCards > 1)
                throw new ArgumentOutOfRangeException(nameof(yellowCards));

            if (minutes == 0) return 6.0m;

            string position = player.PrimaryPosition ?? string.Empty;
            bool goalkeeper = position.IndexOf("goalkeeper", StringComparison.OrdinalIgnoreCase) >= 0 ||
                              position.Equals("GK", StringComparison.OrdinalIgnoreCase);
            bool defender = !goalkeeper &&
                (position.IndexOf("back", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 position.IndexOf("def", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 position.IndexOf("centre", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 position.IndexOf("center", StringComparison.OrdinalIgnoreCase) >= 0);

            decimal rating = 6.0m;
            // Small minutes adjustment prevents a short substitute cameo being judged
            // as if the player had a full match, while preserving meaningful contributions.
            if (minutes < 30) rating -= 0.15m;
            else if (minutes >= 75) rating += 0.05m;

            rating += goals * (goalkeeper || defender ? 0.85m : 1.05m);
            rating += assists * (goalkeeper ? 0.45m : 0.70m);
            rating += keyPasses * (goalkeeper ? 0.04m : defender ? 0.075m : 0.12m);
            rating += tackles * (goalkeeper ? 0.035m : defender ? 0.105m : 0.065m);

            if (goalkeeper)
            {
                rating += Math.Min(8, saves) * 0.20m;
                if (opponentGoals == 0 && minutes >= 60) rating += 0.55m;
                rating -= Math.Min(5, opponentGoals) * 0.28m;
            }
            else if (defender)
            {
                if (opponentGoals == 0 && minutes >= 60) rating += 0.35m;
                rating -= Math.Min(5, opponentGoals) * 0.12m;
            }
            else
            {
                // Shot volume alone is not a positive contribution; repeated wasteful
                // attempts slightly reduce the rating unless balanced by scoring.
                rating -= Math.Max(0, shots - goals - 3) * 0.055m;
            }

            rating -= yellowCards * 0.35m;
            rating -= redCards * 1.50m;
            if (teamGoals > opponentGoals) rating += 0.20m;
            else if (teamGoals < opponentGoals) rating -= 0.20m;

            rating = Math.Max(1.0m, Math.Min(10.0m, rating));
            return decimal.Round(rating, 1, MidpointRounding.AwayFromZero);
        }
    }
}