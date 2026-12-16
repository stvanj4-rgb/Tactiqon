using System;
using Tactiqon.Domain.Players;

namespace Tactiqon.Simulation.Players
{
    /// <summary>Applies one season of individual player growth or age-related decline.</summary>
    public static class PlayerDevelopmentEngine
    {
        public static PlayerDevelopmentReport AdvanceSeason(Player player, int minutesPlayed, int trainingQuality)
        {
            return AdvanceSeason(player, minutesPlayed, trainingQuality, 0m, 0);
        }

        public static PlayerDevelopmentReport AdvanceSeason(Player player, int minutesPlayed,
            int trainingQuality, decimal averageRating, int appearances)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (!player.IsActive) throw new InvalidOperationException("A retired player cannot be developed.");
            if (minutesPlayed < 0) throw new ArgumentOutOfRangeException(nameof(minutesPlayed));
            if (trainingQuality < 1 || trainingQuality > 150) throw new ArgumentOutOfRangeException(nameof(trainingQuality));
            if (averageRating < 0m || averageRating > 10m) throw new ArgumentOutOfRangeException(nameof(averageRating));
            if (appearances < 0) throw new ArgumentOutOfRangeException(nameof(appearances));

            PlayerAttributes before = player.Attributes;
            PlayerMentalAttributes mentalBefore = player.MentalAttributes.Clone();
            PlayerDevelopmentProfile profile = player.DevelopmentProfile;
            int age = player.Age;
            int exposure = Math.Min(100, minutesPlayed / 18);
            int growthFactor = profile.DevelopmentRate * (35 + trainingQuality / 2 + exposure / 2) / 100;
            // Form is applied as a small, direct adjustment to seasonal attribute
            // progress. This avoids integer growth thresholds swallowing the effect.
            // Five appearances are required before a rating can influence development.
            int formDevelopmentModifier = appearances >= 5
                ? (averageRating >= 7.5m ? 1 :
                    averageRating > 0m && averageRating < 5.5m ? -1 : 0)
                : 0;
            int personalityGrowth = (player.MentalAttributes.Professionalism - 50) / 10 +
                (player.MentalAttributes.Determination - 50) / 20 +
                (player.MentalAttributes.Discipline - 50) / 25;
            // Confidence and satisfaction affect how consistently a player benefits
            // from training. The effect is deliberately modest and never overrides ability.
            int moraleGrowth = (player.Condition.Morale - 50) / 10;
            growthFactor = Math.Max(1, growthFactor + personalityGrowth + moraleGrowth);
            // Players mature at different rates: the late-teen years are the strongest
            // development window, while players approaching their peak progress more slowly.
            if (age < 21) growthFactor += 12;
            else if (age < 25) growthFactor += 6;
            else if (age >= profile.PeakAge - 2) growthFactor = Math.Max(1, growthFactor - 10);
            bool declining = age > profile.PeakAge;
            int declineFactor = declining
                ? Math.Max(1, (age - profile.PeakAge) * (140 - profile.DeclineResistance) / 14)
                : 0;

            PlayerAttributes after = new PlayerAttributes(
                Change(before.Pace, profile.PacePotential, growthFactor + PositionalTrainingBonus(player.PrimaryPosition, "Pace"), declineFactor, declining, age, "Pace", formDevelopmentModifier, profile.TrainingFocus == PlayerTrainingFocus.Pace),
                Change(before.Shooting, profile.ShootingPotential, growthFactor + PositionalTrainingBonus(player.PrimaryPosition, "Shooting"), declineFactor, declining, age, "Shooting", formDevelopmentModifier, profile.TrainingFocus == PlayerTrainingFocus.Shooting),
                Change(before.Passing, profile.PassingPotential, growthFactor + PositionalTrainingBonus(player.PrimaryPosition, "Passing"), declineFactor, declining, age, "Passing", formDevelopmentModifier, profile.TrainingFocus == PlayerTrainingFocus.Passing),
                Change(before.Technique, profile.TechniquePotential, growthFactor + PositionalTrainingBonus(player.PrimaryPosition, "Technique"), declineFactor, declining, age, "Technique", formDevelopmentModifier, profile.TrainingFocus == PlayerTrainingFocus.Technique),
                Change(before.Defending, profile.DefendingPotential, growthFactor + PositionalTrainingBonus(player.PrimaryPosition, "Defending"), declineFactor, declining, age, "Defending", formDevelopmentModifier, profile.TrainingFocus == PlayerTrainingFocus.Defending),
                Change(before.Physical, profile.PhysicalPotential, growthFactor + PositionalTrainingBonus(player.PrimaryPosition, "Physical"), declineFactor, declining, age, "Physical", formDevelopmentModifier, profile.TrainingFocus == PlayerTrainingFocus.Physical),
                Change(before.Stamina, profile.StaminaPotential, growthFactor + PositionalTrainingBonus(player.PrimaryPosition, "Stamina"), declineFactor, declining, age, "Stamina", formDevelopmentModifier, profile.TrainingFocus == PlayerTrainingFocus.Stamina));

            // Keep each player's individual subskill strengths while applying the
            // seasonal movement of its parent category.
            after = before.ApplyCategoryChanges(after);
            after = after.ApplyFocusedSkill(profile.TrainingFocus, before, profile);
            player.ApplySeasonDevelopment(after, trainingQuality, appearances, averageRating,
                profile.TrainingFocus, minutesPlayed);
            return new PlayerDevelopmentReport(player.Id, age, player.Age, before, after,
                mentalBefore, player.MentalAttributes.Clone(), declining);
        }

        private static int PositionalTrainingBonus(string position, string attribute)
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
                return 30;

            if (((centreBack || fullBack) && attribute == "Pace") ||
                (defensiveMidfielder && (attribute == "Physical" || attribute == "Stamina")) ||
                ((centralMidfielder || attackingMidfielder) && attribute == "Stamina") ||
                (winger && attribute == "Shooting") ||
                (striker && attribute == "Technique") ||
                (goalkeeper && attribute == "Technique"))
                return 12;

            return 0;
        }

        private static int Change(int current, int estimatedPotential, int growthFactor,
            int declineFactor, bool declining, int age, string attribute, int formDevelopmentModifier,
            bool individualFocus)
        {
            if (declining)
            {
                // Physical qualities are more exposed to ageing than technical and mental
                // qualities. Individual resistance still controls the overall decline rate.
                int annualLoss = Math.Min(2, declineFactor / 40);
                if ((attribute == "Pace" || attribute == "Physical") && declineFactor >= 55)
                    annualLoss = Math.Min(2, annualLoss + 1);
                else if (attribute == "Shooting" || attribute == "Passing" ||
                    attribute == "Technique" || attribute == "Defending")
                    annualLoss /= 2;
                return Math.Max(1, current - annualLoss);
            }

            // Potential influences growth without acting as a hard cap. High-quality
            // coaching can still unlock late development beyond the initial estimate.
            int distance = estimatedPotential - current;
            int increase = growthFactor >= 75 ? 1 : 0;
            if (distance > 12 && growthFactor >= 45) increase++;
            else if (distance <= 0 && growthFactor < 120) increase = 0;
            increase = Math.Max(0, increase + formDevelopmentModifier);

            // Late-peak players retain a chance to improve, but it takes more sustained
            // training and match exposure than it does for a younger prospect.
            if (age >= 25 && age < 30 && growthFactor < 90)
                increase = Math.Max(0, increase - 1);

            // A selected individual focus must create a visible priority, not merely
            // add points to a threshold that may already have been crossed by every
            // attribute. Grant one additional growth point to the focused skill when
            // the player has a realistic development opportunity; all other skills
            // keep their normal growth calculation unchanged.
            if (individualFocus && distance > 0 && growthFactor >= 45 && age < 30)
                increase++;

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
        public PlayerMentalAttributes PreviousMentalAttributes { get; }
        public PlayerMentalAttributes NewMentalAttributes { get; }
        public bool IsDeclining { get; }

        internal PlayerDevelopmentReport(string playerId, int previousAge, int newAge,
            PlayerAttributes previousAttributes, PlayerAttributes newAttributes,
            PlayerMentalAttributes previousMentalAttributes,
            PlayerMentalAttributes newMentalAttributes, bool isDeclining)
        {
            PlayerId = playerId; PreviousAge = previousAge; NewAge = newAge;
            PreviousAttributes = previousAttributes; NewAttributes = newAttributes;
            PreviousMentalAttributes = previousMentalAttributes;
            NewMentalAttributes = newMentalAttributes;
            IsDeclining = isDeclining;
        }
    }
}