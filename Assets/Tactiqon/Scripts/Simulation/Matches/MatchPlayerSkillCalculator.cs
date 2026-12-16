using System;
using Tactiqon.Domain.Players;

namespace Tactiqon.Simulation.Matches
{
    /// <summary>
    /// Converts the 30 detailed football subskills into match-specific ratings.
    /// The seven parent categories remain useful summaries, but modern match
    /// actions are driven by the individual skills that actually perform them.
    /// </summary>
    public static class MatchPlayerSkillCalculator
    {
        public static double GetPace(PlayerAttributes a)
        {
            Require(a);
            return a.Acceleration * 0.35 + a.SprintSpeed * 0.40 +
                a.Agility * 0.15 + a.ReactionSpeed * 0.10;
        }

        public static double GetStamina(PlayerAttributes a)
        {
            Require(a);
            return a.Endurance * 0.30 + a.Recovery * 0.25 +
                a.FatigueResistance * 0.30 + a.WorkCapacity * 0.15;
        }

        public static double GetBallControl(PlayerAttributes a)
        {
            Require(a);
            return a.FirstTouch * 0.30 + a.BallControl * 0.30 +
                a.Dribbling * 0.25 + a.SkillMoves * 0.15;
        }

        public static double GetPassing(PlayerAttributes a, string position)
        {
            Require(a);
            string role = NormalizePosition(position);
            if (role.Contains("winger") || role.Contains("fullback") || role.Contains("wingback"))
                return a.Crossing * 0.35 + a.ShortPassing * 0.20 +
                    a.ThroughBalls * 0.15 + a.LongPassing * 0.10 +
                    a.FirstTouch * 0.10 + a.BallControl * 0.10;
            if (role.Contains("defensivemidfielder") || role.Contains("centre back") ||
                role.Contains("center back"))
                return a.ShortPassing * 0.30 + a.LongPassing * 0.25 +
                    a.FirstTouch * 0.15 + a.BallControl * 0.10 +
                    a.ThroughBalls * 0.15 + a.Crossing * 0.05;
            if (role.Contains("attackingmidfielder") || role.Contains("centralmidfielder") ||
                role == "midfielder")
                return a.ShortPassing * 0.25 + a.ThroughBalls * 0.25 +
                    a.LongPassing * 0.15 + a.FirstTouch * 0.15 +
                    a.BallControl * 0.15 + a.Crossing * 0.05;
            return a.ShortPassing * 0.25 + a.ThroughBalls * 0.20 +
                a.Crossing * 0.15 + a.FirstTouch * 0.15 +
                a.BallControl * 0.15 + a.LongPassing * 0.10;
        }

        public static double GetAttacking(PlayerAttributes a, string position)
        {
            Require(a);
            string role = (position ?? string.Empty).ToLowerInvariant();
            if (role.Contains("striker"))
                return a.Finishing * 0.24 + a.Heading * 0.12 + a.Volleys * 0.08 +
                    a.FirstTouch * 0.12 + a.BallControl * 0.10 + a.SprintSpeed * 0.08 +
                    a.Acceleration * 0.08 + a.Strength * 0.08 + a.Dribbling * 0.06 +
                    a.LongShots * 0.04;
            if (role.Contains("winger"))
                return a.Acceleration * 0.14 + a.SprintSpeed * 0.12 +
                    a.Dribbling * 0.15 + a.SkillMoves * 0.10 + a.Crossing * 0.10 +
                    a.Finishing * 0.10 + a.FirstTouch * 0.10 + a.Agility * 0.08 +
                    a.BallControl * 0.07 + a.LongShots * 0.04;
            if (role.Contains("attacking midfielder"))
                return a.ThroughBalls * 0.14 + a.FirstTouch * 0.13 +
                    a.BallControl * 0.12 + a.Dribbling * 0.10 + a.Finishing * 0.09 +
                    a.LongShots * 0.10 + a.ShortPassing * 0.12 +
                    a.SkillMoves * 0.06 + a.Agility * 0.06 + a.Volleys * 0.02 +
                    a.Crossing * 0.06;
            return a.Finishing * 0.16 + a.Dribbling * 0.12 +
                a.FirstTouch * 0.12 + a.BallControl * 0.12 +
                a.Acceleration * 0.10 + a.SprintSpeed * 0.10 +
                a.ShortPassing * 0.10 + a.LongShots * 0.08 +
                a.Heading * 0.05 + a.Volleys * 0.05;
        }

        public static double GetShooting(PlayerAttributes a, string position)
        {
            Require(a);
            string role = (position ?? string.Empty).ToLowerInvariant();
            if (role.Contains("striker"))
                return a.Finishing * 0.48 + a.Heading * 0.15 + a.Volleys * 0.12 +
                    a.LongShots * 0.10 + a.FirstTouch * 0.08 +
                    a.BallControl * 0.04 + a.Strength * 0.03;
            if (role.Contains("winger") || role.Contains("attacking midfielder"))
                return a.Finishing * 0.38 + a.LongShots * 0.20 +
                    a.FirstTouch * 0.12 + a.BallControl * 0.10 +
                    a.Volleys * 0.08 + a.Dribbling * 0.07 +
                    a.Acceleration * 0.05;
            return a.Finishing * 0.42 + a.LongShots * 0.18 +
                a.Heading * 0.12 + a.Volleys * 0.10 +
                a.FirstTouch * 0.08 + a.BallControl * 0.06 +
                a.Penalties * 0.04;
        }

        public static double GetDefending(PlayerAttributes a, string position)
        {
            Require(a);
            string role = (position ?? string.Empty).ToLowerInvariant();
            if (role.Contains("centreback") || role.Contains("centerback"))
                return a.Marking * 0.20 + a.Tackling * 0.18 +
                    a.Interceptions * 0.16 + a.DefensiveDuels * 0.15 +
                    a.ShotBlocking * 0.10 + a.AerialStrength * 0.10 +
                    a.Strength * 0.07 + a.Jumping * 0.04;
            if (role.Contains("full back") || role.Contains("wing back"))
                return a.Tackling * 0.18 + a.Marking * 0.15 +
                    a.Interceptions * 0.14 + a.DefensiveDuels * 0.12 +
                    a.SprintSpeed * 0.12 + a.Endurance * 0.10 +
                    a.Agility * 0.09 + a.ShotBlocking * 0.05 +
                    a.Balance * 0.04 + a.Strength * 0.01;
            if (role.Contains("defensive midfielder"))
                return a.Interceptions * 0.20 + a.Tackling * 0.18 +
                    a.DefensiveDuels * 0.16 + a.Marking * 0.14 +
                    a.FirstTouch * 0.08 + a.Endurance * 0.08 +
                    a.Strength * 0.07 + a.ShotBlocking * 0.05 +
                    a.Balance * 0.04;
            return a.Tackling * 0.18 + a.Interceptions * 0.17 +
                a.Marking * 0.16 + a.DefensiveDuels * 0.16 +
                a.ShotBlocking * 0.10 + a.Strength * 0.08 +
                a.Endurance * 0.07 + a.AerialStrength * 0.08;
        }

        public static double GetGoalkeeper(PlayerAttributes a)
        {
            Require(a);
            // The seven-category model has no separate goalkeeper family. Use
            // reaction, agility, aerial and physical subskills as keeper proxies.
            return a.ReactionSpeed * 0.24 + a.Agility * 0.16 +
                a.Jumping * 0.16 + a.AerialStrength * 0.14 +
                a.Strength * 0.12 + a.Marking * 0.08 +
                a.FirstTouch * 0.05 + a.Balance * 0.05;
        }

        private static string NormalizePosition(string position) =>
            (position ?? string.Empty).Replace(" ", string.Empty)
                .Replace("-", string.Empty).Replace("_", string.Empty).ToLowerInvariant();

        private static void Require(PlayerAttributes attributes)
        {
            if (attributes == null) throw new ArgumentNullException(nameof(attributes));
        }
    }
}
