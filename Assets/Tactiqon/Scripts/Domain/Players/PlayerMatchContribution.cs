using System;

namespace Tactiqon.Domain.Players
{
    /// <summary>One player's contribution in one completed match.</summary>
    public sealed class PlayerMatchContribution
    {
        public int MinutesPlayed { get; }
        public int Goals { get; }
        public int Assists { get; }
        public int YellowCards { get; }
        public int RedCards { get; }
        public int Saves { get; }
        public int Shots { get; }
        public int KeyPasses { get; }
        public int Tackles { get; }
        public bool CleanSheet { get; }
        public decimal Rating { get; }

        public PlayerMatchContribution(int minutesPlayed, int goals, int assists,
            int yellowCards, int redCards, bool cleanSheet, decimal rating, int saves = 0,
            int shots = 0, int keyPasses = 0, int tackles = 0)
        {
            if (minutesPlayed < 0 || minutesPlayed > 130) throw new ArgumentOutOfRangeException(nameof(minutesPlayed));
            if (goals < 0 || assists < 0 || yellowCards < 0 || redCards < 0 || saves < 0 || shots < 0 || keyPasses < 0 || tackles < 0)
                throw new ArgumentOutOfRangeException("Match statistics cannot be negative.");
            if (yellowCards > 2 || redCards > 1)
                throw new ArgumentOutOfRangeException("A player cannot receive more than two yellow cards or one red card in a match.");
            if (rating < 1m || rating > 10m) throw new ArgumentOutOfRangeException(nameof(rating));

            MinutesPlayed = minutesPlayed;
            Goals = goals;
            Assists = assists;
            YellowCards = yellowCards;
            RedCards = redCards;
            Saves = saves;
            Shots = shots; KeyPasses = keyPasses; Tackles = tackles;
            CleanSheet = cleanSheet;
            Rating = decimal.Round(rating, 1, MidpointRounding.AwayFromZero);
        }
    }
}