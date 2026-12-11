using System;

namespace Tactiqon.Domain.Clubs
{
    /// <summary>Supporter base, loyalty and match-to-match sentiment.</summary>
    public sealed class ClubSupporters
    {
        public int SupporterBase { get; private set; }
        public int Loyalty { get; private set; }
        public int Mood { get; private set; }
        public int Expectations { get; private set; }

        public ClubSupporters(int supporterBase = 15000, int loyalty = 65, int mood = 60, int expectations = 50)
        {
            if (supporterBase < 100 || loyalty < 1 || loyalty > 100 || mood < 1 || mood > 100 ||
                expectations < 1 || expectations > 100) throw new ArgumentOutOfRangeException(nameof(supporterBase));
            SupporterBase = supporterBase;
            Loyalty = loyalty;
            Mood = mood;
            Expectations = expectations;
        }

        public int EstimateAttendance(ClubStadium stadium, int clubReputation, int opponentReputation,
            double matchImportance, double weatherFactor)
        {
            if (stadium == null) throw new ArgumentNullException(nameof(stadium));
            if (clubReputation < 1 || clubReputation > 100 || opponentReputation < 1 || opponentReputation > 100)
                throw new ArgumentOutOfRangeException(nameof(clubReputation));
            if (matchImportance < 0.5 || matchImportance > 2.0) throw new ArgumentOutOfRangeException(nameof(matchImportance));
            if (weatherFactor < 0.4 || weatherFactor > 1.1) throw new ArgumentOutOfRangeException(nameof(weatherFactor));

            double reputationFactor = 0.68 + clubReputation / 180.0;
            double opponentFactor = 0.88 + opponentReputation / 500.0;
            double atmosphereFactor = 0.72 + Loyalty / 220.0 + Mood / 500.0;
            double importanceFactor = 0.78 + matchImportance * 0.22;
            double conditionFactor = 0.75 + stadium.Condition / 400.0;
            int demand = (int)Math.Round(SupporterBase * reputationFactor * opponentFactor *
                atmosphereFactor * importanceFactor * weatherFactor * conditionFactor);
            return Math.Max(100, Math.Min(stadium.Capacity, demand));
        }

        public void RecordMatch(int goalsFor, int goalsAgainst)
        {
            if (goalsFor < 0 || goalsAgainst < 0) throw new ArgumentOutOfRangeException(nameof(goalsFor));
            int resultChange = goalsFor > goalsAgainst ? 4 : goalsFor == goalsAgainst ? 1 : -4;
            Mood = Clamp(Mood + resultChange, 1, 100);
            if (goalsFor > goalsAgainst) Loyalty = Clamp(Loyalty + 1, 1, 100);
            else if (goalsFor < goalsAgainst && Expectations >= 70) Loyalty = Clamp(Loyalty - 1, 1, 100);
        }

        public void SetSupporterBase(int count)
        {
            if (count < 100) throw new ArgumentOutOfRangeException(nameof(count));
            SupporterBase = count;
        }

        private static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;
    }
}