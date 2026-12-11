namespace Tactiqon.Simulation.Matches
{
    /// <summary>A simulation fact. Presentation can animate it, but cannot change it.</summary>
    public sealed class MatchEvent
    {
        public int Minute { get; }
        public MatchEventType Type { get; }
        public string TeamId { get; }
        public string Description { get; }

        public MatchEvent(int minute, MatchEventType type, string teamId, string description)
        {
            Minute = minute;
            Type = type;
            TeamId = teamId;
            Description = description;
        }
    }
}
