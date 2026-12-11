namespace Tactiqon.Simulation.Matches
{
    public sealed class MatchSimulationSettings
    {
        public int DurationMinutes { get; }
        public int Seed { get; }
        public double HomeAttackStrength { get; }
        public double AwayAttackStrength { get; }

        public MatchSimulationSettings(int seed, double homeAttackStrength, double awayAttackStrength,
            int durationMinutes = 90)
        {
            Seed = seed;
            DurationMinutes = durationMinutes < 1 ? 90 : durationMinutes;
            HomeAttackStrength = ClampStrength(homeAttackStrength);
            AwayAttackStrength = ClampStrength(awayAttackStrength);
        }

        private static double ClampStrength(double value)
        {
            return value < 0.25 ? 0.25 : value > 2.0 ? 2.0 : value;
        }
    }
}
