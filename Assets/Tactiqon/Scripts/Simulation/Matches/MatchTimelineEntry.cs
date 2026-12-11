namespace Tactiqon.Simulation.Matches
{
    public sealed class MatchTimelineEntry
    {
        public int Minute { get; }
        public MatchEventType Type { get; }
        public string TeamId { get; }
        public string Description { get; }
        public bool IsMajor { get; }
        public MatchTimelineEntry(MatchEvent e)
        {
            Minute=e.Minute; Type=e.Type; TeamId=e.TeamId; Description=e.Description;
            IsMajor=e.Type==MatchEventType.Goal || e.Type==MatchEventType.RedCard ||
                e.Type==MatchEventType.HalfTime || e.Type==MatchEventType.FullTime ||
                e.Type==MatchEventType.Substitution || e.Type==MatchEventType.InstructionChange;
        }
    }
}