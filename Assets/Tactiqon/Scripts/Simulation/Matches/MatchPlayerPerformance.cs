using Tactiqon.Domain.Players;

namespace Tactiqon.Simulation.Matches
{
    public sealed class MatchPlayerPerformance
    {
        public Player Player { get; }
        public int MinutesPlayed { get; }
        public int Goals { get; }
        public int Assists { get; }
        public int YellowCards { get; }
        public int RedCards { get; }
        public int Shots { get; }
        public int KeyPasses { get; }
        public int Tackles { get; }
        public decimal Rating { get; }

        internal MatchPlayerPerformance(Player player, int minutes, int goals, int assists,
            int yellow, int red, int shots, int keyPasses, int tackles, decimal rating)
        {
            Player = player; MinutesPlayed = minutes; Goals = goals; Assists = assists;
            YellowCards = yellow; RedCards = red; Shots = shots; KeyPasses = keyPasses;
            Tackles = tackles; Rating = rating;
        }
    }
}