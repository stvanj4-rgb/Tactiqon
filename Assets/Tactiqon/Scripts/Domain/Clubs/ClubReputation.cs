using System;

namespace Tactiqon.Domain.Clubs
{
    /// <summary>Long-term club standing, distinct from short-term supporter mood.</summary>
    public sealed class ClubReputation
    {
        public int Value { get; private set; }
        public int PeakValue { get; private set; }

        public ClubReputation(int initialValue = 35)
        {
            if (initialValue < 1 || initialValue > 100) throw new ArgumentOutOfRangeException(nameof(initialValue));
            Value = initialValue;
            PeakValue = initialValue;
        }

        public void RecordMatch(int goalsFor, int goalsAgainst, int opponentReputation, double importance = 1.0)
        {
            if (goalsFor < 0 || goalsAgainst < 0) throw new ArgumentOutOfRangeException(nameof(goalsFor));
            if (opponentReputation < 1 || opponentReputation > 100) throw new ArgumentOutOfRangeException(nameof(opponentReputation));
            if (importance < 0.5 || importance > 2.0) throw new ArgumentOutOfRangeException(nameof(importance));
            int change = goalsFor > goalsAgainst ? (opponentReputation >= Value ? 2 : 1) :
                goalsFor < goalsAgainst ? (opponentReputation < Value ? -2 : -1) : 0;
            change = (int)Math.Round(change * importance, MidpointRounding.AwayFromZero);
            Value = Clamp(Value + change, 1, 100);
            PeakValue = Math.Max(PeakValue, Value);
        }

        internal void SetInitialValue(int value)
        {
            if (value < 1 || value > 100) throw new ArgumentOutOfRangeException(nameof(value));
            Value = value;
            PeakValue = value;
        }

        internal void RestoreState(int value, int peakValue)
        {
            if (value < 1 || value > 100 || peakValue < value || peakValue > 100)
                throw new ArgumentOutOfRangeException(nameof(value));
            Value = value;
            PeakValue = peakValue;
        }

        public void RecordPromotion() { Value = Clamp(Value + 4, 1, 100); PeakValue = Math.Max(PeakValue, Value); }
        public void RecordRelegation() { Value = Clamp(Value - 4, 1, 100); }

        private static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;
    }
}