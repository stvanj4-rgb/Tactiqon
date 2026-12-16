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

        internal void RestoreState(int supporterBase, int loyalty, int mood, int expectations)
        {
            if (supporterBase < 100 || loyalty < 1 || loyalty > 100 ||
                mood < 1 || mood > 100 || expectations < 1 || expectations > 100)
                throw new ArgumentOutOfRangeException(nameof(supporterBase));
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

            double reputationFactor = 0.45 + clubReputation / 250.0;
            double opponentFactor = 0.75 + opponentReputation / 1000.0;
            double atmosphereFactor = 0.55 + Loyalty / 250.0 + Mood / 600.0;
            double importanceFactor = 0.80 + matchImportance * 0.20;
            double conditionFactor = 0.80 + stadium.Condition / 500.0;
            double averageTicketPrice = stadium.GeneralTicketPrice * 0.7 +
                stadium.PremiumTicketPrice * 0.1 + stadium.FamilyTicketPrice * 0.2;
            double priceFactor = Math.Max(0.65, Math.Min(1.1, 1.15 - averageTicketPrice / 100.0));
            int demand = (int)Math.Round(SupporterBase * reputationFactor * opponentFactor *
                atmosphereFactor * importanceFactor * weatherFactor * conditionFactor * priceFactor);
            return Math.Max(100, Math.Min(stadium.Capacity, demand));
        }

        public void RecordMatch(int goalsFor, int goalsAgainst)
        {
            RecordMatch(goalsFor, goalsAgainst, 50, 50, 1.0);
        }

        /// <summary>
        /// Updates supporter sentiment using the result relative to the clubs' reputations.
        /// Beating a stronger opponent lifts expectations more than a routine win; losing to
        /// a weaker opponent causes a sharper drop in mood and future expectations.
        /// </summary>
        public void RecordMatch(int goalsFor, int goalsAgainst, int clubReputation,
            int opponentReputation, double matchImportance)
        {
            if (goalsFor < 0 || goalsAgainst < 0) throw new ArgumentOutOfRangeException(nameof(goalsFor));
            if (clubReputation < 1 || clubReputation > 100)
                throw new ArgumentOutOfRangeException(nameof(clubReputation));
            if (opponentReputation < 1 || opponentReputation > 100)
                throw new ArgumentOutOfRangeException(nameof(opponentReputation));
            if (matchImportance < 0.5 || matchImportance > 2.0)
                throw new ArgumentOutOfRangeException(nameof(matchImportance));

            int actualPoints = goalsFor > goalsAgainst ? 3 : goalsFor == goalsAgainst ? 1 : 0;
            double expectedPoints = Math.Max(0, Math.Min(3,
                1.0 + (clubReputation - opponentReputation) / 35.0));
            double overperformance = actualPoints - expectedPoints;
            int resultChange = goalsFor > goalsAgainst ? 4 : goalsFor == goalsAgainst ? 1 : -4;
            int moodChange = resultChange + (int)Math.Round(overperformance * 1.5 * matchImportance,
                MidpointRounding.AwayFromZero);
            Mood = Clamp(Mood + moodChange, 1, 100);

            if (goalsFor > goalsAgainst) Loyalty = Clamp(Loyalty + 1, 1, 100);
            else if (goalsFor < goalsAgainst && Expectations >= 70) Loyalty = Clamp(Loyalty - 1, 1, 100);

            int expectationChange = (int)Math.Round(overperformance * 0.6 * matchImportance,
                MidpointRounding.AwayFromZero);
            Expectations = Clamp(Expectations + expectationChange, 1, 100);
        }

        public void AdjustMood(int amount)
        {
            Mood = Clamp(Mood + amount, 1, 100);
        }

        public void SetSupporterBase(int count)
        {
            if (count < 100) throw new ArgumentOutOfRangeException(nameof(count));
            SupporterBase = count;
        }

        private static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;
    }
}