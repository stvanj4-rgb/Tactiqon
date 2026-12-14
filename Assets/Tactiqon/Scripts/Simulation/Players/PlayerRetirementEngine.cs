using System;
using Tactiqon.Domain.Players;

namespace Tactiqon.Simulation.Players
{
    /// <summary>Deterministic, individual end-of-career decision. Retirement is not tied to one fixed age.</summary>
    public static class PlayerRetirementEngine
    {
        public static bool ShouldRetire(Player player, int seasonNumber)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (seasonNumber < 1) throw new ArgumentOutOfRangeException(nameof(seasonNumber));
            if (!player.IsActive) return true;
            if (player.Age < 33) return false;
            if (player.Age >= 45) return true;

            int baseChance;
            switch (player.Age)
            {
                case 33: baseChance = 2; break;
                case 34: baseChance = 4; break;
                case 35: baseChance = 7; break;
                case 36: baseChance = 12; break;
                case 37: baseChance = 19; break;
                case 38: baseChance = 27; break;
                case 39: baseChance = 36; break;
                case 40: baseChance = 47; break;
                case 41: baseChance = 59; break;
                case 42: baseChance = 72; break;
                case 43: baseChance = 84; break;
                default: baseChance = 94; break;
            }

            int adjustedChance = CalculateRetirementChance(player, seasonNumber);
            int roll = StableHash(player.Id + "|retirement|" + seasonNumber) % 100;
            return roll < adjustedChance;
        }

        /// <summary>
        /// Estimates retirement likelihood from age, individual resistance and the player's
        /// most recent completed season. A player still performing regularly is less likely
        /// to walk away than one who has become a fringe option.
        /// </summary>
        public static int CalculateRetirementChance(Player player, int seasonNumber)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (seasonNumber < 1) throw new ArgumentOutOfRangeException(nameof(seasonNumber));
            if (!player.IsActive) return 100;
            if (player.Age < 33) return 0;
            if (player.Age >= 45) return 100;

            int baseChance;
            switch (player.Age)
            {
                case 33: baseChance = 2; break;
                case 34: baseChance = 4; break;
                case 35: baseChance = 7; break;
                case 36: baseChance = 12; break;
                case 37: baseChance = 19; break;
                case 38: baseChance = 27; break;
                case 39: baseChance = 36; break;
                case 40: baseChance = 47; break;
                case 41: baseChance = 59; break;
                case 42: baseChance = 72; break;
                case 43: baseChance = 84; break;
                default: baseChance = 94; break;
            }

            int adjustedChance = baseChance +
                (50 - player.DevelopmentProfile.RetirementResistance) / 2;
            if (player.CareerHistory.TryGetSeason(seasonNumber, out PlayerSeasonStatistics recentSeason) &&
                recentSeason.MatchesPlayed > 0)
            {
                if (recentSeason.MinutesPlayed >= 2200) adjustedChance -= 8;
                else if (recentSeason.MinutesPlayed <= 450) adjustedChance += 8;

                if (recentSeason.AverageRating >= 7.5m) adjustedChance -= 5;
                else if (recentSeason.AverageRating < 6.2m) adjustedChance += 5;
            }

            return Clamp(adjustedChance, 1, 99);
        }

        private static int StableHash(string value)
        {
            unchecked
            {
                int hash = 17;
                for (int i = 0; i < value.Length; i++) hash = hash * 31 + value[i];
                return hash & 0x7fffffff;
            }
        }

        private static int Clamp(int value, int min, int max)
        {
            return value < min ? min : value > max ? max : value;
        }
    }
}