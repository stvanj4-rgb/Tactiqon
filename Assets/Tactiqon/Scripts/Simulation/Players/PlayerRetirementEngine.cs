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

            int adjustedChance = Clamp(baseChance + (50 - player.DevelopmentProfile.RetirementResistance) / 2, 1, 99);
            int roll = StableHash(player.Id + "|retirement|" + seasonNumber) % 100;
            return roll < adjustedChance;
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