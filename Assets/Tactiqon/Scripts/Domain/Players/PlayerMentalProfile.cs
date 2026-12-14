using System;

namespace Tactiqon.Domain.Players
{
    /// <summary>
    /// Deterministic mental, personality and on-pitch tendency profile.
    /// Values are generated from the permanent player id, so restored saves retain
    /// the same identity without requiring duplicate serialized state.
    /// </summary>
    public sealed class PlayerMentalAttributes
    {
        public int Decisions { get; }
        public int Anticipation { get; }
        public int Composure { get; }
        public int Concentration { get; }
        public int Vision { get; }
        public int Teamwork { get; }
        public int WorkRate { get; }
        public int Leadership { get; }
        public int Determination { get; }
        public int Discipline { get; }
        public int Professionalism { get; }
        public int Ambition { get; }
        public int Loyalty { get; }
        public int Temperament { get; }
        public int Adaptability { get; }

        private PlayerMentalAttributes(Random random)
        {
            Decisions = Next(random); Anticipation = Next(random);
            Composure = Next(random); Concentration = Next(random);
            Vision = Next(random); Teamwork = Next(random);
            WorkRate = Next(random); Leadership = Next(random);
            Determination = Next(random); Discipline = Next(random);
            Professionalism = Next(random); Ambition = Next(random);
            Loyalty = Next(random); Temperament = Next(random);
            Adaptability = Next(random);
        }

        public static PlayerMentalAttributes CreateFor(string playerId)
        {
            if (string.IsNullOrWhiteSpace(playerId))
                throw new ArgumentException("Player id is required.", nameof(playerId));
            return new PlayerMentalAttributes(new Random(StableHash(playerId, 7919)));
        }

        private static int Next(Random random) => random.Next(25, 96);

        internal static int StableHash(string value, int salt)
        {
            unchecked
            {
                int hash = salt;
                for (int i = 0; i < value.Length; i++) hash = hash * 31 + value[i];
                return hash & 0x7fffffff;
            }
        }
    }

    /// <summary>How a player naturally behaves when attacking and defending.</summary>
    public sealed class PlayerBehaviorProfile
    {
        public int RiskTaking { get; }
        public int Flair { get; }
        public int OffBallMovement { get; }
        public int PositionalDiscipline { get; }
        public int PressingIntensity { get; }
        public int DefensiveAggression { get; }
        public int DribblingTendency { get; }
        public int LongShotTendency { get; }
        public int RunsInBehind { get; }
        public int HoldsUpPlay { get; }

        private PlayerBehaviorProfile(Random random)
        {
            RiskTaking = Next(random); Flair = Next(random);
            OffBallMovement = Next(random); PositionalDiscipline = Next(random);
            PressingIntensity = Next(random); DefensiveAggression = Next(random);
            DribblingTendency = Next(random); LongShotTendency = Next(random);
            RunsInBehind = Next(random); HoldsUpPlay = Next(random);
        }

        public static PlayerBehaviorProfile CreateFor(string playerId)
        {
            if (string.IsNullOrWhiteSpace(playerId))
                throw new ArgumentException("Player id is required.", nameof(playerId));
            return new PlayerBehaviorProfile(new Random(
                PlayerMentalAttributes.StableHash(playerId, 104729)));
        }

        private static int Next(Random random) => random.Next(20, 96);
    }
}
