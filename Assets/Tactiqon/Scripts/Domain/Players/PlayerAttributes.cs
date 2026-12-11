namespace Tactiqon.Domain.Players
{
    /// <summary>Core football attributes. Values are kept in the 1-100 range.</summary>
    public sealed class PlayerAttributes
    {
        public int Pace { get; }
        public int Shooting { get; }
        public int Passing { get; }
        public int Technique { get; }
        public int Defending { get; }
        public int Physical { get; }
        public int Stamina { get; }

        public PlayerAttributes(int pace, int shooting, int passing, int technique,
            int defending, int physical, int stamina)
        {
            Pace = Clamp(pace);
            Shooting = Clamp(shooting);
            Passing = Clamp(passing);
            Technique = Clamp(technique);
            Defending = Clamp(defending);
            Physical = Clamp(physical);
            Stamina = Clamp(stamina);
        }

        private static int Clamp(int value)
        {
            return value < 1 ? 1 : value > 100 ? 100 : value;
        }
    }
}
