using System;

namespace Tactiqon.Domain.Players
{
    /// <summary>Position-aware overall rating used consistently by squad and transfer systems.</summary>
    public static class PlayerRatingCalculator
    {
        public static int GetOverall(Player player)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            return GetPositionRating(player, player.PrimaryPosition);
        }

        public static int GetPositionRating(Player player, string position)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            return GetPositionRating(player.Attributes, player.MentalAttributes, position);
        }

        /// <summary>
        /// Estimates a player's positional rating if their current technical attributes
        /// reach their individually generated development estimates. This is not a guaranteed cap.
        /// </summary>
        public static int GetEstimatedPotential(Player player)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            PlayerDevelopmentProfile potential = player.DevelopmentProfile;
            var attributes = new PlayerAttributes(
                potential.PacePotential, potential.ShootingPotential, potential.PassingPotential,
                potential.TechniquePotential, potential.DefendingPotential,
                potential.PhysicalPotential, potential.StaminaPotential);
            return GetPositionRating(attributes, player.MentalAttributes, player.PrimaryPosition);
        }

        private static int GetPositionRating(PlayerAttributes a, PlayerMentalAttributes m, string position)
        {
            if (a == null) throw new ArgumentNullException(nameof(a));
            if (m == null) throw new ArgumentNullException(nameof(m));
            if (string.IsNullOrWhiteSpace(position)) throw new ArgumentException("Position is required.", nameof(position));
            double pace = a.Pace, shooting = a.Shooting, passing = a.Passing;
            double technique = a.Technique, defending = a.Defending, physical = a.Physical, stamina = a.Stamina;
            string role = position.Trim().ToLowerInvariant();
            double core;
            double mental;

            if (role.Contains("goalkeeper"))
            {
                core = a.ReactionSpeed * .22 + a.FirstTouch * .18 + a.Marking * .18 +
                    a.AerialStrength * .12 + a.ShortPassing * .10 + a.LongPassing * .10 +
                    physical * .06 + stamina * .04;
                mental = m.Anticipation * .30 + m.Concentration * .25 +
                    m.Composure * .20 + m.Decisions * .15 + m.Teamwork * .10;
            }
            else if (role.Contains("centre back") || role.Contains("center back"))
            {
                core = a.Marking * .18 + a.Tackling * .17 + a.Interceptions * .15 +
                    a.DefensiveDuels * .13 + a.AerialStrength * .12 + a.Strength * .10 +
                    a.SprintSpeed * .06 + a.LongPassing * .05 + a.ShotBlocking * .04;
                mental = m.Anticipation * .20 + m.Concentration * .20 +
                    m.Decisions * .20 + m.Teamwork * .15 + m.Discipline * .15 + m.Composure * .10;
            }
            else if (role.Contains("full back") || role.Contains("wing back"))
            {
                core = a.Acceleration * .13 + a.SprintSpeed * .12 + a.Tackling * .12 +
                    a.Marking * .10 + a.Crossing * .14 + a.Endurance * .12 +
                    a.Dribbling * .09 + a.ShortPassing * .08 + a.Balance * .05 +
                    a.Interceptions * .05;
                mental = m.WorkRate * .20 + m.Teamwork * .18 + m.Decisions * .16 +
                    m.Anticipation * .16 + m.Concentration * .12 + m.Vision * .10 + m.Discipline * .08;
            }
            else if (role.Contains("defensive midfielder"))
            {
                core = a.ShortPassing * .15 + a.LongPassing * .10 + a.Interceptions * .15 +
                    a.Tackling * .12 + a.FirstTouch * .10 + a.Endurance * .12 +
                    a.Strength * .08 + a.ThroughBalls * .07 + a.Marking * .06 +
                    a.BallControl * .05;
                mental = m.Decisions * .20 + m.Anticipation * .18 + m.Teamwork * .18 +
                    m.Vision * .16 + m.Concentration * .12 + m.WorkRate * .10 + m.Discipline * .06;
            }
            else if (role.Contains("central midfielder") || role == "midfielder")
            {
                core = a.ShortPassing * .15 + a.ThroughBalls * .12 + a.LongPassing * .08 +
                    a.FirstTouch * .12 + a.BallControl * .10 + a.Endurance * .12 +
                    a.Interceptions * .08 + a.Dribbling * .08 + a.LongShots * .08 +
                    a.Recovery * .07;
                mental = m.Vision * .22 + m.Decisions * .18 + m.Teamwork * .18 +
                    m.WorkRate * .14 + m.Anticipation * .12 + m.Composure * .08 + m.Concentration * .08;
            }
            else if (role.Contains("attacking midfielder"))
            {
                core = a.ThroughBalls * .16 + a.FirstTouch * .13 + a.BallControl * .12 +
                    a.Dribbling * .12 + a.Finishing * .10 + a.LongShots * .09 +
                    a.ShortPassing * .10 + a.SkillMoves * .08 + a.Agility * .06 +
                    a.Crossing * .04;
                mental = m.Vision * .25 + m.Decisions * .18 + m.Composure * .16 +
                    m.Teamwork * .14 + m.Anticipation * .12 + m.Adaptability * .08 + m.Determination * .07;
            }
            else if (role.Contains("winger"))
            {
                core = a.Acceleration * .15 + a.SprintSpeed * .13 + a.Dribbling * .14 +
                    a.SkillMoves * .10 + a.Crossing * .10 + a.Finishing * .10 +
                    a.FirstTouch * .08 + a.Agility * .08 + a.Endurance * .07 +
                    a.BallControl * .05;
                mental = m.Decisions * .18 + m.Vision * .16 + m.Composure * .14 +
                    m.Teamwork * .14 + m.WorkRate * .12 + m.Anticipation * .10 +
                    m.Determination * .08 + m.Adaptability * .08;
            }
            else
            {
                core = a.Finishing * .19 + a.ReactionSpeed * .15 + a.SprintSpeed * .12 +
                    a.Acceleration * .10 + a.Heading * .10 + a.FirstTouch * .09 +
                    a.Strength * .08 + a.Volleys * .06 + a.Dribbling * .05 +
                    a.Penalties * .03 + a.Balance * .03;
                mental = m.Composure * .22 + m.Decisions * .18 + m.Anticipation * .16 +
                    m.Determination * .14 + m.Teamwork * .10 + m.Concentration * .10 +
                    m.Adaptability * .10;
            }

            return Clamp((int)Math.Round(core * .84 + mental * .16,
                MidpointRounding.AwayFromZero), 1, 100);
        }

        // Goalkeeper-specific values are represented by the closest shared technical skills
        // until a dedicated goalkeeper attribute family is introduced.

        private static int Clamp(int value, int min, int max) =>
            value < min ? min : value > max ? max : value;
    }
}
