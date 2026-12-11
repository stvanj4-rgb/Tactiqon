namespace Tactiqon.Simulation.Matches
{
    /// <summary>Normalized top-down pitch coordinate. X and Y are always in the 0-1 range.</summary>
    public readonly struct MatchPitchPoint
    {
        public float X { get; }
        public float Y { get; }
        public MatchPitchPoint(float x, float y)
        { X = Clamp(x); Y = Clamp(y); }
        public static MatchPitchPoint Lerp(MatchPitchPoint a, MatchPitchPoint b, float t)
        { t = Clamp(t); return new MatchPitchPoint(a.X + (b.X-a.X)*t, a.Y + (b.Y-a.Y)*t); }
        private static float Clamp(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}