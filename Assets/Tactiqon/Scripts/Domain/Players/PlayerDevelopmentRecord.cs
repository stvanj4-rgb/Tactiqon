using System;

namespace Tactiqon.Domain.Players
{
    /// <summary>Immutable record of one player's attribute and OVR change during a completed season.</summary>
    public sealed class PlayerDevelopmentRecord
    {
        public int SeasonNumber { get; }
        public int PreviousAge { get; }
        public int NewAge { get; }
        public int PreviousOverallRating { get; }
        public int NewOverallRating { get; }
        public PlayerTrainingFocus TrainingFocus { get; }
        public PlayerAttributes PreviousAttributes { get; }
        public PlayerAttributes NewAttributes { get; }
        public PlayerMentalAttributes PreviousMentalAttributes { get; }
        public PlayerMentalAttributes NewMentalAttributes { get; }

        internal PlayerDevelopmentRecord(int seasonNumber, int previousAge, int newAge,
            int previousOverallRating, int newOverallRating, PlayerTrainingFocus trainingFocus,
            PlayerAttributes previousAttributes, PlayerAttributes newAttributes,
            PlayerMentalAttributes previousMentalAttributes = null,
            PlayerMentalAttributes newMentalAttributes = null)
        {
            if (seasonNumber < 1) throw new ArgumentOutOfRangeException(nameof(seasonNumber));
            if (previousAge < 12 || previousAge > 44 || newAge != previousAge + 1)
                throw new ArgumentOutOfRangeException(nameof(previousAge));
            if (previousOverallRating < 1 || previousOverallRating > 100 ||
                newOverallRating < 1 || newOverallRating > 100)
                throw new ArgumentOutOfRangeException(nameof(previousOverallRating));
            if (!Enum.IsDefined(typeof(PlayerTrainingFocus), trainingFocus))
                throw new ArgumentOutOfRangeException(nameof(trainingFocus));
            SeasonNumber = seasonNumber;
            PreviousAge = previousAge;
            NewAge = newAge;
            PreviousOverallRating = previousOverallRating;
            NewOverallRating = newOverallRating;
            TrainingFocus = trainingFocus;
            PreviousAttributes = previousAttributes ?? throw new ArgumentNullException(nameof(previousAttributes));
            NewAttributes = newAttributes ?? throw new ArgumentNullException(nameof(newAttributes));
            PreviousMentalAttributes = previousMentalAttributes?.Clone();
            NewMentalAttributes = newMentalAttributes?.Clone();
        }
    }
}