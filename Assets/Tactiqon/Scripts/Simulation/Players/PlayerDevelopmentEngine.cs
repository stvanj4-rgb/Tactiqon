using System;
using Tactiqon.Domain.Players;

namespace Tactiqon.Simulation.Players
{
    /// <summary>Applies one season of individual player growth or age-related decline.</summary>
    public static class PlayerDevelopmentEngine
    {
        public static PlayerDevelopmentReport AdvanceSeason(Player player, int minutesPlayed, int trainingQuality)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (!player.IsActive) throw new InvalidOperationException("A retired player cannot be developed.");
            if (minutesPlayed < 0) throw new ArgumentOutOfRangeException(nameof(minutesPlayed));
            if (trainingQuality < 1 || trainingQuality > 150) throw new ArgumentOutOfRangeException(nameof(trainingQuality));

            PlayerAttributes before = player.Attributes;
            PlayerDevelopmentProfile profile = player.DevelopmentProfile;
            int age = player.Age;
            int exposure = Math.Min(100, minutesPlayed / 18);
            int growthFactor = profile.DevelopmentRate * (35 + trainingQuality / 2 + exposure / 2) / 100;
            bool declining = age > profile.PeakAge;
            int declineFactor = declining
                ? Math.Max(1, (age - profile.PeakAge) * (140 - profile.DeclineResistance) / 14)
                : 0;

            PlayerAttributes after = new PlayerAttributes(
                Change(before.Pace, profile.PacePotential, growthFactor + TrainingFocusBonus(player.PrimaryPosition, "Pace"), declineFactor, declining),
                Change(before.Shooting, profile.ShootingPotential, growthFactor + TrainingFocusBonus(player.PrimaryPosition, "Shooting"), declineFactor, declining),
                Change(before.Passing, profile.PassingPotential, growthFactor + TrainingFocusBonus(player.PrimaryPosition, "Passing"), declineFactor, declining),
                Change(before.Technique, profile.TechniquePotential, growthFactor + TrainingFocusBonus(player.PrimaryPosition, "Technique"), declineFactor, declining),
                Change(before.Defending, profile.DefendingPotential, growthFactor + TrainingFocusBonus(player.PrimaryPosition, "Defending"), declineFactor, declining),
                Change(before.Physical, profile.PhysicalPotential, growthFactor + TrainingFocusBonus(player.PrimaryPosition, "Physical"), declineFactor, declining),
                Change(before.Stamina, profile.StaminaPotential, growthFactor + TrainingFocusBonus(player.PrimaryPosition, "Stamina"), declineFactor, declining));

            player.ApplySeasonDevelopment(after);
            return new PlayerDevelopmentReport(player.Id, age, player.Age, before, after, declining);
        }

        private static int TrainingFocusBonus(string position, string attribute)
        {
            // Positional coaching emphasis is deliberately modest: it creates a tendency,
            // not a hard restriction that prevents players improving outside their role.
            bool goalkeeper = string.Equals(position, "Goalkeeper", StringComparison.OrdinalIgnoreCase);
            bool centreBack = string.Equals(position, "Centre Back", StringComparison.OrdinalIgnoreCase);
            bool fullBack = string.Equals(position, "Full Back", StringComparison.OrdinalIgnoreCase);
            bool defensiveMidfielder = string.Equals(position, "Defensive Midfielder", StringComparison.OrdinalIgnoreCase);
            bool centralMidfielder = string.Equals(position, "Central Midfielder", StringComparison.OrdinalIgnoreCase);
            bool attackingMidfielder = string.Equals(position, "Attacking Midfielder", StringComparison.OrdinalIgnoreCase);
            bool winger = string.Equals(position, "Winger", StringComparison.OrdinalIgnoreCase);
            bool striker = string.Equals(position, "Striker", StringComparison.OrdinalIgnoreCase);

            if ((goalkeeper && (attribute == "Defending" || attribute == "Physical" || attribute == "Stamina")) ||
                ((centreBack || fullBack) && (attribute == "Defending" || attribute == "Physical")) ||
                (defensiveMidfielder && (attribute == "Defending" || attribute == "Passing")) ||
                (centralMidfielder && (attribute == "Passing" || attribute == "Technique")) ||
                (attackingMidfielder && (attribute == "Technique" || attribute == "Passing")) ||
                (winger && (attribute == "Pace" || attribute == "Technique")) ||
                (striker && (attribute == "Shooting" || attribute == "Pace")))
                return 24;

            if (((centreBack || fullBack) && attribute == "Pace") ||
                (defensiveMidfielder && (attribute == "Physical" || attribute == "Stamina")) ||
                ((centralMidfielder || attackingMidfielder) && attribute == "Stamina") ||
                (winger && attribute == "Shooting") ||
                (striker && attribute == "Technique") ||
                (goalkeeper && attribute == "Technique"))
                return 12;

            return 0;
        }

        private static int Change(int current, int estimatedPotential, int growthFactor, int declineFactor, bool declining)
        {
            if (declining)
            {
                // Attribute decline should be gradual: even a low-resistance veteran must not lose
                // double-digit points in every attribute in a single season.
                int annualLoss = Math.Min(2, declineFactor / 40);
                return Math.Max(1, current - annualLoss);
            }

            // Potential affects the pace of growth, but is deliberately not a hard ceiling.
            int distance = estimatedPotential - current;
            // Stronger coaching and meaningful match exposure create more growth opportunities.
            int increase = growthFactor >= 75 ? 1 : 0;
            if (distance > 12 && growthFactor >= 45) increase++;
            else if (distance <= 0 && growthFactor < 120) increase = 0;
            return Math.Min(100, current + increase);
        }
    }

    public sealed class PlayerDevelopmentReport
    {
        public string PlayerId { get; }
        public int PreviousAge { get; }
        public int NewAge { get; }
        public PlayerAttributes PreviousAttributes { get; }
        public PlayerAttributes NewAttributes { get; }
        public bool IsDeclining { get; }

        internal PlayerDevelopmentReport(string playerId, int previousAge, int newAge,
            PlayerAttributes previousAttributes, PlayerAttributes newAttributes, bool isDeclining)
        {
            PlayerId = playerId; PreviousAge = previousAge; NewAge = newAge;
            PreviousAttributes = previousAttributes; NewAttributes = newAttributes; IsDeclining = isDeclining;
        }
    }
}