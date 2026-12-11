using System;

namespace Tactiqon.Simulation.Matches
{
    /// <summary>In-match tactical sliders. Values are normalized from 1 to 100.</summary>
    public sealed class MatchTactics
    {
        public int Pressing { get; }
        public int Tempo { get; }
        public int Width { get; }
        public int DefensiveLine { get; }
        public int Mentality { get; }

        public MatchTactics(int pressing = 50, int tempo = 50, int width = 50,
            int defensiveLine = 50, int mentality = 50)
        {
            Pressing = Validate(pressing, nameof(pressing));
            Tempo = Validate(tempo, nameof(tempo));
            Width = Validate(width, nameof(width));
            DefensiveLine = Validate(defensiveLine, nameof(defensiveLine));
            Mentality = Validate(mentality, nameof(mentality));
        }

        private static int Validate(int value, string name)
        {
            if (value < 1 || value > 100) throw new ArgumentOutOfRangeException(name);
            return value;
        }
    }
}