using System;
using Tactiqon.Domain.Players;

namespace Tactiqon.Simulation.Players
{
    /// <summary>Deterministic, seedable match load, injury and recovery calculations.</summary>
    public static class PlayerConditionEngine
    {
        public static PlayerMatchLoadReport ApplyMatch(Player player, DateTime matchDate,
            int minutesPlayed, int matchIntensity, int seed)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (!player.IsActive) throw new InvalidOperationException("A retired player cannot play.");
            if (minutesPlayed < 0 || minutesPlayed > 130) throw new ArgumentOutOfRangeException(nameof(minutesPlayed));
            if (matchIntensity < 1 || matchIntensity > 100) throw new ArgumentOutOfRangeException(nameof(matchIntensity));
            if (matchDate.Date <= player.Condition.LastMatchDate)
                throw new InvalidOperationException("A player's match condition cannot be applied twice or out of chronological order.");
            if (minutesPlayed > 0 && player.Condition.IsInjured)
                throw new InvalidOperationException("An injured player cannot be assigned match minutes.");
            if (minutesPlayed > 0 && player.Condition.IsInRehabilitation)
                throw new InvalidOperationException("A player in rehabilitation cannot be assigned match minutes until return-to-play is complete.");

            int before = player.Condition.Fitness;
            int fitnessCost = CalculateMatchFitnessCost(player, minutesPlayed, matchIntensity);
            int daysSinceLastAppearance = player.Condition.LastAppearanceDate == DateTime.MinValue
                ? int.MaxValue : Math.Max(0, (matchDate.Date - player.Condition.LastAppearanceDate.Date).Days);
            int injuryRisk = CalculateInjuryRiskPercent(player, minutesPlayed, matchIntensity,
                daysSinceLastAppearance);
            var random = new Random(StableSeed(seed, player.Id, matchDate));
            bool injured = injuryRisk > 0 && random.Next(1000) < injuryRisk * 10;
            int injuryDays = injured ? random.Next(3, 29) : 0;
            player.Condition.ApplyMatch(matchDate, minutesPlayed, matchIntensity, fitnessCost, injured, injuryDays);
            return new PlayerMatchLoadReport(player.Id, before, player.Condition.Fitness,
                injuryRisk, injured, injuryDays);
        }

        /// <summary>
        /// Calculates the fitness cost of match minutes. The scale is deliberately
        /// balanced for professional fixture congestion: a fit senior player should
        /// normally recover most or all of a 90-minute match across two intervening days.
        /// </summary>
        public static int CalculateMatchFitnessCost(Player player, int minutesPlayed,
            int matchIntensity)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (minutesPlayed < 0 || minutesPlayed > 130)
                throw new ArgumentOutOfRangeException(nameof(minutesPlayed));
            if (matchIntensity < 1 || matchIntensity > 100)
                throw new ArgumentOutOfRangeException(nameof(matchIntensity));
            if (minutesPlayed == 0) return 0;

            int staminaProtection = player.Attributes.Stamina / 12;
            int agePenalty = Math.Max(0, player.Age - 29) / 2;
            return Math.Max(1, minutesPlayed * matchIntensity / 360 -
                staminaProtection + agePenalty);
        }

        /// <summary>
        /// Estimates match injury probability as a percentage from exposure and the
        /// player's current physical readiness. Kept deterministic for balancing and tests.
        /// </summary>
        public static int CalculateInjuryRiskPercent(Player player, int minutesPlayed, int matchIntensity)
        {
            return CalculateInjuryRiskPercent(player, minutesPlayed, matchIntensity, int.MaxValue);
        }

        /// <summary>Includes recovery time since the player's previous actual appearance.</summary>
        public static int CalculateInjuryRiskPercent(Player player, int minutesPlayed,
            int matchIntensity, int daysSinceLastAppearance)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (minutesPlayed < 0 || minutesPlayed > 130)
                throw new ArgumentOutOfRangeException(nameof(minutesPlayed));
            if (matchIntensity < 1 || matchIntensity > 100)
                throw new ArgumentOutOfRangeException(nameof(matchIntensity));
            if (daysSinceLastAppearance < 0)
                throw new ArgumentOutOfRangeException(nameof(daysSinceLastAppearance));
            if (minutesPlayed == 0) return 0;

            int fitness = player.Condition.Fitness;
            // Injury susceptibility rises progressively as a player moves below full readiness;
            // severe fatigue still receives the additional low-fitness penalty below.
            int fatigueExposure = fitness < 85 ? (85 - fitness) / 5 : 0;
            int lowFitnessPenalty = fitness < 35 ? 5 : fitness < 50 ? 3 : fitness < 65 ? 1 : 0;
            int agePenalty = player.Age >= 34 ? 4 : player.Age >= 30 ? 2 : 0;
            int minutesExposure = minutesPlayed >= 100 ? 4 : minutesPlayed >= 80 ? 2 :
                minutesPlayed >= 60 ? 1 : 0;
            int intensityExposure = Math.Max(0, (matchIntensity - 55) / 8);
            int shortRestExposure = daysSinceLastAppearance <= 2 ? 5 :
                daysSinceLastAppearance == 3 ? 3 : daysSinceLastAppearance == 4 ? 1 : 0;
            int workRateExposure = Math.Max(0, player.MentalAttributes.WorkRate - 65) / 20;
            int staminaProtection = Math.Max(0, player.Attributes.Stamina - 45) / 12;
            int physicalProtection = Math.Max(0, player.Attributes.Physical - 50) / 15;

            int risk = intensityExposure + fatigueExposure + lowFitnessPenalty +
                agePenalty + minutesExposure + shortRestExposure + workRateExposure -
                staminaProtection - physicalProtection;
            return Math.Max(0, Math.Min(20, risk));
        }

        public static void RecoverDay(Player player, int trainingLoad, int medicalQuality,
            int fitnessRecoveryBonus = 0, int injuryRecoveryBonus = 0,
            DateTime? recoveryDate = null)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (trainingLoad < 0 || trainingLoad > 100) throw new ArgumentOutOfRangeException(nameof(trainingLoad));
            if (medicalQuality < 1 || medicalQuality > 100) throw new ArgumentOutOfRangeException(nameof(medicalQuality));
            if (fitnessRecoveryBonus < 0 || injuryRecoveryBonus < 0)
                throw new ArgumentOutOfRangeException(nameof(fitnessRecoveryBonus));
            if (!player.IsActive) return;

            int ageRecoveryPenalty = Math.Max(0, player.Age - 30) / 10;
            int staminaRecoveryBonus = player.Attributes.Stamina / 50;
            int daysSinceLastAppearance = int.MaxValue;
            if (recoveryDate.HasValue &&
                player.Condition.LastAppearanceDate != DateTime.MinValue)
            {
                if (recoveryDate.Value.Date < player.Condition.LastAppearanceDate.Date)
                    throw new ArgumentOutOfRangeException(nameof(recoveryDate),
                        "Recovery cannot be processed before the player's last appearance.");
                daysSinceLastAppearance = (recoveryDate.Value.Date -
                    player.Condition.LastAppearanceDate.Date).Days;
            }
            // Two full recovery days between professional fixtures should offset
            // the fatigue from a standard 90-minute appearance. Keep a smaller
            // benefit on the third and fourth days so recovery tapers naturally.
            int matchRecoveryBonus = daysSinceLastAppearance <= 2 ? 6 :
                daysSinceLastAppearance == 3 ? 3 :
                daysSinceLastAppearance == 4 ? 1 : 0;
            int recovery = Math.Max(1, (100 - trainingLoad) / 12 + medicalQuality / 25 +
                fitnessRecoveryBonus + staminaRecoveryBonus + matchRecoveryBonus - ageRecoveryPenalty);
            int sharpnessLoss = trainingLoad < 20 ? 2 : 1;
            int rehabilitationDiscipline = Math.Max(0, player.MentalAttributes.Discipline - 50) / 25;
            int injuryRecovery = Math.Max(1, (medicalQuality >= 75 ? 2 : 1) +
                injuryRecoveryBonus + staminaRecoveryBonus + rehabilitationDiscipline - ageRecoveryPenalty);
            int moraleChange = trainingLoad >= 35 && trainingLoad <= 75
                ? (player.MentalAttributes.Professionalism >= 75 ? 2 : 1) : 0;
            if (trainingLoad > 85 && player.MentalAttributes.Professionalism < 40)
                moraleChange = -1;
            if (player.MentalAttributes.Discipline < 35 && trainingLoad >= 75)
                moraleChange--;
            if (player.Condition.IsInjured) recovery = Math.Max(1, recovery / 2);
            int returnToPlayRecovery = injuryRecoveryBonus > 0 ? 2 : 1;
            player.Condition.RecoverDay(recovery, sharpnessLoss, injuryRecovery,
                returnToPlayRecovery, moraleChange);
        }

        private static int StableSeed(int seed, string playerId, DateTime date)
        {
            unchecked
            {
                int hash = seed;
                for (int i = 0; i < playerId.Length; i++) hash = hash * 31 + playerId[i];
                hash = hash * 31 + date.Year;
                hash = hash * 31 + date.DayOfYear;
                return hash & 0x7fffffff;
            }
        }
    }

    public sealed class PlayerMatchLoadReport
    {
        public string PlayerId { get; }
        public int FitnessBefore { get; }
        public int FitnessAfter { get; }
        public int InjuryRiskPercent { get; }
        public bool WasInjured { get; }
        public int InjuryDays { get; }

        internal PlayerMatchLoadReport(string playerId, int before, int after, int risk, bool injured, int injuryDays)
        {
            PlayerId = playerId; FitnessBefore = before; FitnessAfter = after;
            InjuryRiskPercent = risk; WasInjured = injured; InjuryDays = injuryDays;
        }
    }
}