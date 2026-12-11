namespace Tactiqon.Simulation.Matches
{
    /// <summary>Ready-made tactical starting points that remain fully customizable.</summary>
    public static class MatchTacticsPresets
    {
        public static MatchTactics Balanced() => new MatchTactics(50, 50, 50, 50, 50);
        public static MatchTactics HighPress() => new MatchTactics(82, 72, 58, 72, 66);
        public static MatchTactics Possession() => new MatchTactics(48, 62, 72, 48, 58);
        public static MatchTactics CounterAttack() => new MatchTactics(42, 78, 42, 34, 43);
        public static MatchTactics Defensive() => new MatchTactics(38, 38, 45, 38, 30);
        public static MatchTactics AllOutAttack() => new MatchTactics(68, 86, 72, 74, 88);
    }
}