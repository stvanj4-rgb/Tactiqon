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
                core = physical * .24 + defending * .22 + technique * .18 + passing * .12 +
                    stamina * .12 + pace * .08 + shooting * .04;
                mental = m.Anticipation * .30 + m.Concentration * .25 +
                    m.Composure * .20 + m.Decisions * .15 + m.Teamwork * .10;
            }
            else if (role.Contains("centre back") || role.Contains("center back"))
            {
                core = defending * .26 + physical * .18 + stamina * .14 + pace * .12 +
                    passing * .10 + technique * .10 + shooting * .10;
                mental = m.Anticipation * .20 + m.Concentration * .20 +
                    m.Decisions * .20 + m.Teamwork * .15 + m.Discipline * .15 + m.Composure * .10;
            }
            else if (role.Contains("full back") || role.Contains("wing back"))
            {
                core = pace * .20 + defending * .18 + stamina * .16 + passing * .14 +
                    technique * .12 + physical * .12 + shooting * .08;
                mental = m.WorkRate * .20 + m.Teamwork * .18 + m.Decisions * .16 +
                    m.Anticipation * .16 + m.Concentration * .12 + m.Vision * .10 + m.Discipline * .08;
            }
            else if (role.Contains("defensive midfielder"))
            {
                core = passing * .19 + defending * .18 + stamina * .15 + technique * .14 +
                    physical * .12 + pace * .10 + shooting * .12;
                mental = m.Decisions * .20 + m.Anticipation * .18 + m.Teamwork * .18 +
                    m.Vision * .16 + m.Concentration * .12 + m.WorkRate * .10 + m.Discipline * .06;
            }
            else if (role.Contains("central midfielder") || role == "midfielder")
            {
                core = passing * .20 + technique * .18 + stamina * .15 + defending * .12 +
                    physical * .10 + pace * .10 + shooting * .15;
                mental = m.Vision * .22 + m.Decisions * .18 + m.Teamwork * .18 +
                    m.WorkRate * .14 + m.Anticipation * .12 + m.Composure * .08 + m.Concentration * .08;
            }
            else if (role.Contains("attacking midfielder"))
            {
                core = technique * .20 + passing * .20 + shooting * .18 + pace * .14 +
                    stamina * .10 + physical * .08 + defending * .10;
                mental = m.Vision * .25 + m.Decisions * .18 + m.Composure * .16 +
                    m.Teamwork * .14 + m.Anticipation * .12 + m.Adaptability * .08 + m.Determination * .07;
            }
            else if (role.Contains("winger"))
            {
                core = pace * .22 + technique * .20 + shooting * .18 + passing * .12 +
                    stamina * .12 + physical * .08 + defending * .08;
                mental = m.Decisions * .18 + m.Vision * .16 + m.Composure * .14 +
                    m.Teamwork * .14 + m.WorkRate * .12 + m.Anticipation * .10 +
                    m.Determination * .08 + m.Adaptability * .08;
            }
            else
            {
                core = shooting * .25 + pace * .18 + technique * .18 + physical * .15 +
                    stamina * .10 + passing * .08 + defending * .06;
                mental = m.Composure * .22 + m.Decisions * .18 + m.Anticipation * .16 +
                    m.Determination * .14 + m.Teamwork * .10 + m.Concentration * .10 +
                    m.Adaptability * .10;
            }

            return Clamp((int)Math.Round(core * .84 + mental * .16,
                MidpointRounding.AwayFromZero), 1, 100);
        }

        private static int Clamp(int value, int min, int max) =>
            value < min ? min : value > max ? max : value;
    }
}
