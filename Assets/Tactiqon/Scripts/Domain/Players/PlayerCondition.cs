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
        public int MatchesPlayed { get; private set; }
        public int MinutesPlayed { get; private set; }
        public DateTime LastMatchDate { get; private set; } = DateTime.MinValue;
        public bool IsInjured => InjuryDaysRemaining > 0;
        public bool IsMatchFit => !IsInjured && Fitness >= 35;

        internal void ApplyMatch(DateTime matchDate, int minutes, int intensity, int fitnessCost, bool injured, int injuryDays)
        {
            Fitness = Clamp(Fitness - fitnessCost, 0, 100);
            MatchSharpness = Clamp(MatchSharpness + Math.Max(2, minutes / 12), 0, 100);
            MatchesPlayed++;
            MinutesPlayed += minutes;
            LastMatchDate = matchDate.Date;
            if (injured) InjuryDaysRemaining = Math.Max(InjuryDaysRemaining, injuryDays);
            if (intensity >= 80 && minutes >= 75) Morale = Clamp(Morale - 1, 0, 100);
        }

        internal void RecoverDay(int recovery, int sharpnessLoss, int injuryRecovery, int trainingMorale)
        {
            Fitness = Clamp(Fitness + recovery, 0, 100);
            MatchSharpness = Clamp(MatchSharpness - sharpnessLoss, 0, 100);
            Morale = Clamp(Morale + trainingMorale, 0, 100);
            if (InjuryDaysRemaining > 0)
                InjuryDaysRemaining = Math.Max(0, InjuryDaysRemaining - injuryRecovery);
        }

        public void AdjustMorale(int amount)
        {
            Morale = Clamp(Morale + amount, 0, 100);
        }

        internal static PlayerCondition Restore(int fitness, int morale, int matchSharpness,
            int injuryDaysRemaining, int matchesPlayed, int minutesPlayed, DateTime lastMatchDate)
        {
            if (fitness < 0 || fitness > 100 || morale < 0 || morale > 100 ||
                matchSharpness < 0 || matchSharpness > 100 || injuryDaysRemaining < 0 ||
                matchesPlayed < 0 || minutesPlayed < 0)
                throw new ArgumentOutOfRangeException(nameof(fitness));

            return new PlayerCondition
            {
                Fitness = fitness,
                Morale = morale,
                MatchSharpness = matchSharpness,
                InjuryDaysRemaining = injuryDaysRemaining,
                MatchesPlayed = matchesPlayed,
                MinutesPlayed = minutesPlayed,
                LastMatchDate = lastMatchDate.Date
            };
        }

        private static int Clamp(int value, int min, int max)
        {
            return value < min ? min : value > max ? max : value;
        }
    }
}