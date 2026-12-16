using System;

namespace Tactiqon.Domain.Players
{
    /// <summary>Short-term physical and mental state carried between training days and matches.</summary>
    public sealed class PlayerCondition
    {
        public int Fitness { get; private set; } = 100;
        public int Morale { get; private set; } = 60;
        public int MatchSharpness { get; private set; } = 35;
        public int InjuryDaysRemaining { get; private set; }
        public int ReturnToPlayDaysRemaining { get; private set; }
        public int MatchesPlayed { get; private set; }
        public int MinutesPlayed { get; private set; }
        public DateTime LastMatchDate { get; private set; } = DateTime.MinValue;
        public DateTime LastAppearanceDate { get; private set; } = DateTime.MinValue;
        public bool IsInjured => InjuryDaysRemaining > 0;
        public bool IsInRehabilitation => !IsInjured && ReturnToPlayDaysRemaining > 0;
        public bool IsMatchFit => !IsInjured && !IsInRehabilitation && Fitness >= 35;

        public void ApplyMatch(DateTime matchDate, int minutes, int intensity, int fitnessCost, bool injured, int injuryDays)
        {
            Fitness = Clamp(Fitness - fitnessCost, 0, 100);
            // A matchday record is not an appearance: unused substitutes must not
            // gain sharpness or inflate their personal appearances counter.
            if (minutes > 0)
            {
                MatchSharpness = Clamp(MatchSharpness + Math.Max(2, minutes / 12), 0, 100);
                MatchesPlayed++;
                MinutesPlayed += minutes;
                LastAppearanceDate = matchDate.Date;
            }
            LastMatchDate = matchDate.Date;
            if (injured)
            {
                InjuryDaysRemaining = Math.Max(InjuryDaysRemaining, injuryDays);
                ReturnToPlayDaysRemaining = 0;
            }
            if (intensity >= 80 && minutes >= 75) Morale = Clamp(Morale - 1, 0, 100);
        }

        internal void RecoverDay(int recovery, int sharpnessLoss, int injuryRecovery,
            int returnToPlayRecovery, int trainingMorale)
        {
            Fitness = Clamp(Fitness + recovery, 0, 100);
            MatchSharpness = Clamp(MatchSharpness - sharpnessLoss, 0, 100);
            Morale = Clamp(Morale + trainingMorale, 0, 100);
            if (InjuryDaysRemaining > 0)
            {
                InjuryDaysRemaining = Math.Max(0, InjuryDaysRemaining - injuryRecovery);
                if (InjuryDaysRemaining == 0)
                    ReturnToPlayDaysRemaining = 4;
            }
            else if (ReturnToPlayDaysRemaining > 0)
            {
                ReturnToPlayDaysRemaining = Math.Max(0, ReturnToPlayDaysRemaining -
                    Math.Max(1, Math.Min(2, returnToPlayRecovery)));
            }
        }

        /// <summary>
        /// Updates morale from a player's matchday experience: involvement, performance
        /// and the team result. Unused substitutes can become frustrated by limited minutes.
        /// </summary>
        internal void ApplyMatchdayMorale(int minutesPlayed, decimal rating, bool teamWon, bool teamDrew)
        {
            if (minutesPlayed < 0 || minutesPlayed > 130)
                throw new ArgumentOutOfRangeException(nameof(minutesPlayed));
            if (rating < 0m || rating > 10m)
                throw new ArgumentOutOfRangeException(nameof(rating));
            if (teamWon && teamDrew)
                throw new ArgumentException("A team cannot win and draw the same match.");

            int change;
            if (minutesPlayed == 0)
            {
                change = -2;
            }
            else
            {
                change = minutesPlayed >= 60 ? 1 : minutesPlayed <= 20 ? -1 : 0;
                if (rating >= 7.5m) change++;
                else if (rating < 5.5m) change--;
                if (teamWon) change++;
                else if (!teamDrew && rating > 0m) change--;
            }

            Morale = Clamp(Morale + change, 0, 100);
        }

        public void AdjustMorale(int amount)
        {
            Morale = Clamp(Morale + amount, 0, 100);
        }

        internal static PlayerCondition Restore(int fitness, int morale, int matchSharpness,
            int injuryDaysRemaining, int matchesPlayed, int minutesPlayed, DateTime lastMatchDate,
            int returnToPlayDaysRemaining = 0, DateTime? lastAppearanceDate = null)
        {
            if (fitness < 0 || fitness > 100 || morale < 0 || morale > 100 ||
                matchSharpness < 0 || matchSharpness > 100 || injuryDaysRemaining < 0 ||
                returnToPlayDaysRemaining < 0 || returnToPlayDaysRemaining > 4 ||
                (injuryDaysRemaining > 0 && returnToPlayDaysRemaining > 0) || matchesPlayed < 0 || minutesPlayed < 0)
                throw new ArgumentOutOfRangeException(nameof(fitness));

            return new PlayerCondition
            {
                Fitness = fitness,
                Morale = morale,
                MatchSharpness = matchSharpness,
                InjuryDaysRemaining = injuryDaysRemaining,
                ReturnToPlayDaysRemaining = returnToPlayDaysRemaining,
                MatchesPlayed = matchesPlayed,
                MinutesPlayed = minutesPlayed,
                LastMatchDate = lastMatchDate.Date,
                LastAppearanceDate = (lastAppearanceDate ?? DateTime.MinValue).Date
            };
        }

        private static int Clamp(int value, int min, int max)
        {
            return value < min ? min : value > max ? max : value;
        }
    }
}