using System;

namespace Tactiqon.Domain.Players
{
    /// <summary>Individual long-term development tendencies. Potential is an estimate, not a hard cap.</summary>
    public sealed class PlayerDevelopmentProfile
    {
        public int PacePotential { get; }
        public int ShootingPotential { get; }
        public int PassingPotential { get; }
        public int TechniquePotential { get; }
        public int DefendingPotential { get; }
        public int PhysicalPotential { get; }
        public int StaminaPotential { get; }
        public int DevelopmentRate { get; }
        public int PeakAge { get; }
        public int DeclineResistance { get; }
        public int RetirementResistance { get; }

        private PlayerDevelopmentProfile(int pace, int shooting, int passing, int technique,
            int defending, int physical, int stamina, int developmentRate, int peakAge,
            int declineResistance, int retirementResistance)
        {
            PacePotential = pace; ShootingPotential = shooting; PassingPotential = passing;
            TechniquePotential = technique; DefendingPotential = defending; PhysicalPotential = physical;
            StaminaPotential = stamina; DevelopmentRate = developmentRate; PeakAge = peakAge;
            DeclineResistance = declineResistance; RetirementResistance = retirementResistance;
        }

        internal static PlayerDevelopmentProfile Restore(int pace, int shooting, int passing,
            int technique, int defending, int physical, int stamina, int developmentRate,
            int peakAge, int declineResistance, int retirementResistance)
        {
            int[] potentials = { pace, shooting, passing, technique, defending, physical, stamina };
            foreach (int value in potentials)
                if (value < 1 || value > 100) throw new ArgumentOutOfRangeException(nameof(pace));
            if (developmentRate < 1 || developmentRate > 200 ||
                peakAge < 16 || peakAge > 45 ||
                declineResistance < 1 || declineResistance > 200 ||
                retirementResistance < 1 || retirementResistance > 100)
                throw new ArgumentOutOfRangeException(nameof(developmentRate));

            return new PlayerDevelopmentProfile(pace, shooting, passing, technique,
                defending, physical, stamina, developmentRate, peakAge,
                declineResistance, retirementResistance);
        }

        public static PlayerDevelopmentProfile CreateFor(string playerId, PlayerAttributes attributes)
        {
            if (string.IsNullOrWhiteSpace(playerId)) throw new ArgumentException("Player id is required.", nameof(playerId));
            if (attributes == null) throw new ArgumentNullException(nameof(attributes));
            var random = new Random(StableHash(playerId));
            return new PlayerDevelopmentProfile(
                Potential(attributes.Pace, random), Potential(attributes.Shooting, random),
                Potential(attributes.Passing, random), Potential(attributes.Technique, random),
                Potential(attributes.Defending, random), Potential(attributes.Physical, random),
                Potential(attributes.Stamina, random), random.Next(65, 136),
                random.Next(24, 30), random.Next(65, 136), random.Next(10, 91));
        }

        private static int Potential(int current, Random random)
        {
            return Math.Min(100, Math.Max(current, current + random.Next(3, 26)));
        }

        private static int StableHash(string value)
        {
            unchecked
            {
                int hash = 23;
                for (int i = 0; i < value.Length; i++) hash = hash * 31 + value[i];
                return hash & 0x7fffffff;
            }
        }
    }
}