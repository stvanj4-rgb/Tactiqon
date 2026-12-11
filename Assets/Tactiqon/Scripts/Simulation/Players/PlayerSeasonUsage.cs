namespace Tactiqon.Simulation.Players
{
    /// <summary>Season-specific playing time and training input for one player.</summary>
    public sealed class PlayerSeasonUsage
    {
        public int MinutesPlayed { get; }
        public int TrainingQuality { get; }

        public PlayerSeasonUsage(int minutesPlayed, int trainingQuality)
        {
            if (minutesPlayed < 0) throw new System.ArgumentOutOfRangeException(nameof(minutesPlayed));
            if (trainingQuality < 1 || trainingQuality > 100)
                throw new System.ArgumentOutOfRangeException(nameof(trainingQuality));
            MinutesPlayed = minutesPlayed;
            TrainingQuality = trainingQuality;
        }
    }
}