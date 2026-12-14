using System;

namespace Tactiqon.Domain.Players
{
    /// <summary>Technical mental skills and relatively stable personality characteristics.</summary>
    public sealed class PlayerMentalAttributes
    {
        public int Decisions { get; private set; }
        public int Anticipation { get; private set; }
        public int Composure { get; private set; }
        public int Concentration { get; private set; }
        public int Vision { get; private set; }
        public int Teamwork { get; private set; }
        public int WorkRate { get; private set; }
        public int Leadership { get; private set; }
        public int Determination { get; private set; }
        public int Discipline { get; private set; }
        public int Professionalism { get; private set; }
        public int Ambition { get; private set; }
        public int Loyalty { get; private set; }
        public int Temperament { get; private set; }
        public int Adaptability { get; private set; }

        private PlayerMentalAttributes(int decisions, int anticipation, int composure,
            int concentration, int vision, int teamwork, int workRate, int leadership,
            int determination, int discipline, int professionalism, int ambition,
            int loyalty, int temperament, int adaptability)
        {
            Decisions = Clamp(decisions); Anticipation = Clamp(anticipation);
            Composure = Clamp(composure); Concentration = Clamp(concentration);
            Vision = Clamp(vision); Teamwork = Clamp(teamwork); WorkRate = Clamp(workRate);
            Leadership = Clamp(leadership); Determination = Clamp(determination);
            Discipline = Clamp(discipline); Professionalism = Clamp(professionalism);
            Ambition = Clamp(ambition); Loyalty = Clamp(loyalty);
            Temperament = Clamp(temperament); Adaptability = Clamp(adaptability);
        }

        public static PlayerMentalAttributes CreateFor(string playerId)
        {
            if (string.IsNullOrWhiteSpace(playerId))
                throw new ArgumentException("Player id is required.", nameof(playerId));
            var random = new Random(StableHash(playerId, 7919));
            return new PlayerMentalAttributes(
                Next(random), Next(random), Next(random), Next(random), Next(random),
                Next(random), Next(random), Next(random), Next(random), Next(random),
                Next(random), Next(random), Next(random), Next(random), Next(random));
        }

        public static PlayerMentalAttributes Restore(int decisions, int anticipation, int composure,
            int concentration, int vision, int teamwork, int workRate, int leadership,
            int determination, int discipline, int professionalism, int ambition,
            int loyalty, int temperament, int adaptability)
        {
            return new PlayerMentalAttributes(decisions, anticipation, composure,
                concentration, vision, teamwork, workRate, leadership, determination,
                discipline, professionalism, ambition, loyalty, temperament, adaptability);
        }

        /// <summary>
        /// Gradual growth of football intelligence and leadership. Core personality
        /// (professionalism, ambition, loyalty and temperament) remains stable.
        /// </summary>
        public void Develop(int trainingQuality, int appearances, decimal averageRating)
        {
            int exposure = Math.Min(100, appearances * 5);
            int learning = trainingQuality >= 90 ? 1 : 0;
            if (trainingQuality >= 120 && Adaptability >= 60) learning++;
            if (appearances >= 20 && averageRating >= 7.0m) learning++;
            if (appearances >= 20 && averageRating > 0m && averageRating < 5.5m)
                learning = Math.Max(0, learning - 1);
            learning = Math.Min(2, learning);
            if (learning == 0 && exposure < 25) return;

            int matchLearning = exposure >= 75 ? 1 : 0;
            Decisions = Improve(Decisions, learning + matchLearning);
            Anticipation = Improve(Anticipation, learning + matchLearning);
            Composure = Improve(Composure, learning);
            Concentration = Improve(Concentration, learning);
            Vision = Improve(Vision, learning + matchLearning);
            Teamwork = Improve(Teamwork, learning);
            WorkRate = Improve(WorkRate, trainingQuality >= 90 ? 1 : 0);
            Leadership = Improve(Leadership, appearances >= 25 ? 1 : 0);
            Determination = Improve(Determination, appearances >= 20 && averageRating >= 7.0m ? 1 : 0);
            Discipline = Improve(Discipline, trainingQuality >= 100 ? 1 : 0);
            Adaptability = Improve(Adaptability, trainingQuality >= 110 ? 1 : 0);
        }

        public string PersonalityLabel
        {
            get
            {
                if (Professionalism >= 75 && Discipline >= 70) return "Model professional";
                if (Determination >= 80 && WorkRate >= 75) return "Relentless competitor";
                if (Ambition >= 78 && Loyalty <= 45) return "Career-driven";
                if (Loyalty >= 78 && Teamwork >= 70) return "Loyal team player";
                if (Temperament >= 78 && Composure >= 70) return "Calm presence";
                if (Leadership >= 78 && Teamwork >= 70) return "Natural leader";
                return "Balanced personality";
            }
        }

        // Higher temperament means a calmer, less reactive player under pressure.
        private static int Improve(int value, int amount) => Math.Min(100, value + Math.Max(0, amount));
        private static int Next(Random random) => random.Next(25, 96);
        private static int Clamp(int value) => Math.Max(1, Math.Min(100, value));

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

    /// <summary>Natural on-pitch tendencies, distinct from a player's technical ability.</summary>
    public sealed class PlayerBehaviorProfile
    {
        public int RiskTaking { get; private set; }
        public int Flair { get; private set; }
        public int OffBallMovement { get; private set; }
        public int PositionalDiscipline { get; private set; }
        public int PressingIntensity { get; private set; }
        public int DefensiveAggression { get; private set; }
        public int DribblingTendency { get; private set; }
        public int LongShotTendency { get; private set; }
        public int RunsInBehind { get; private set; }
        public int HoldsUpPlay { get; private set; }

        private PlayerBehaviorProfile(int riskTaking, int flair, int offBallMovement,
            int positionalDiscipline, int pressingIntensity, int defensiveAggression,
            int dribblingTendency, int longShotTendency, int runsInBehind, int holdsUpPlay)
        {
            RiskTaking = Clamp(riskTaking); Flair = Clamp(flair);
            OffBallMovement = Clamp(offBallMovement); PositionalDiscipline = Clamp(positionalDiscipline);
            PressingIntensity = Clamp(pressingIntensity); DefensiveAggression = Clamp(defensiveAggression);
            DribblingTendency = Clamp(dribblingTendency); LongShotTendency = Clamp(longShotTendency);
            RunsInBehind = Clamp(runsInBehind); HoldsUpPlay = Clamp(holdsUpPlay);
        }

        public static PlayerBehaviorProfile CreateFor(string playerId)
        {
            if (string.IsNullOrWhiteSpace(playerId))
                throw new ArgumentException("Player id is required.", nameof(playerId));
            var random = new Random(PlayerMentalAttributes.StableHash(playerId, 104729));
            return new PlayerBehaviorProfile(Next(random), Next(random), Next(random),
                Next(random), Next(random), Next(random), Next(random), Next(random),
                Next(random), Next(random));
        }

        public static PlayerBehaviorProfile Restore(int riskTaking, int flair, int offBallMovement,
            int positionalDiscipline, int pressingIntensity, int defensiveAggression,
            int dribblingTendency, int longShotTendency, int runsInBehind, int holdsUpPlay)
        {
            return new PlayerBehaviorProfile(riskTaking, flair, offBallMovement,
                positionalDiscipline, pressingIntensity, defensiveAggression,
                dribblingTendency, longShotTendency, runsInBehind, holdsUpPlay);
        }

        public string PlayingStyle(string position, PlayerAttributes attributes)
        {
            string role = position ?? string.Empty;
            if (PressingIntensity >= 76 && RunsInBehind >= 65 &&
                (role.IndexOf("Striker", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 role.IndexOf("Winger", StringComparison.OrdinalIgnoreCase) >= 0))
                return "Pressing forward";
            if (HoldsUpPlay >= 76 && attributes.Physical >= 65) return "Target player";
            if (Flair >= 76 && DribblingTendency >= 72) return "Creative dribbler";
            if (RunsInBehind >= 78 && attributes.Pace >= 68) return "Direct runner";
            if (DefensiveAggression >= 76 && PositionalDiscipline >= 65) return "Ball winner";
            if (RiskTaking >= 76 && LongShotTendency >= 70) return "High-risk attacker";
            if (PositionalDiscipline >= 78 && PressingIntensity <= 55) return "Positional specialist";
            if (DribblingTendency <= 35 && HoldsUpPlay >= 65) return "Link-up player";
            return "Balanced style";
        }

        private static int Next(Random random) => random.Next(20, 96);
        private static int Clamp(int value) => Math.Max(1, Math.Min(100, value));
    }
}
