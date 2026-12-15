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

        public static PlayerMentalAttributes CreateFor(string playerId) =>
            CreateFor(playerId, null);

        public static PlayerMentalAttributes CreateFor(string playerId, string position)
        {
            if (string.IsNullOrWhiteSpace(playerId))
                throw new ArgumentException("Player id is required.", nameof(playerId));
            var random = new Random(StableHash(playerId, 7919));
            var profile = new PlayerMentalAttributes(
                Next(random), Next(random), Next(random), Next(random), Next(random),
                Next(random), Next(random), Next(random), Next(random), Next(random),
                Next(random), Next(random), Next(random), Next(random), Next(random));
            profile.Decisions = Adjust(profile.Decisions, PositionBonus(position, "Decisions"));
            profile.Anticipation = Adjust(profile.Anticipation, PositionBonus(position, "Anticipation"));
            profile.Composure = Adjust(profile.Composure, PositionBonus(position, "Composure"));
            profile.Concentration = Adjust(profile.Concentration, PositionBonus(position, "Concentration"));
            profile.Vision = Adjust(profile.Vision, PositionBonus(position, "Vision"));
            profile.Teamwork = Adjust(profile.Teamwork, PositionBonus(position, "Teamwork"));
            profile.WorkRate = Adjust(profile.WorkRate, PositionBonus(position, "WorkRate"));
            profile.Leadership = Adjust(profile.Leadership, PositionBonus(position, "Leadership"));
            profile.Determination = Adjust(profile.Determination, PositionBonus(position, "Determination"));
            profile.Discipline = Adjust(profile.Discipline, PositionBonus(position, "Discipline"));
            profile.Adaptability = Adjust(profile.Adaptability, PositionBonus(position, "Adaptability"));
            return profile;
        }

        private static int PositionBonus(string position, string attribute)
        {
            string role = position ?? string.Empty;
            bool goalkeeper = role.Equals("Goalkeeper", StringComparison.OrdinalIgnoreCase);
            bool centreBack = role.Equals("Centre Back", StringComparison.OrdinalIgnoreCase);
            bool fullBack = role.Equals("Full Back", StringComparison.OrdinalIgnoreCase);
            bool defensiveMidfielder = role.Equals("Defensive Midfielder", StringComparison.OrdinalIgnoreCase);
            bool centralMidfielder = role.Equals("Central Midfielder", StringComparison.OrdinalIgnoreCase);
            bool attackingMidfielder = role.Equals("Attacking Midfielder", StringComparison.OrdinalIgnoreCase);
            bool winger = role.Equals("Winger", StringComparison.OrdinalIgnoreCase);
            bool striker = role.Equals("Striker", StringComparison.OrdinalIgnoreCase);
            if (goalkeeper)
            {
                if (attribute == "Anticipation" || attribute == "Concentration") return 7;
                if (attribute == "Composure" || attribute == "Decisions") return 4;
            }
            if (centreBack)
            {
                if (attribute == "Anticipation" || attribute == "Concentration") return 5;
                if (attribute == "Discipline" || attribute == "Teamwork") return 3;
            }
            if (fullBack)
            {
                if (attribute == "WorkRate") return 7;
                if (attribute == "Teamwork" || attribute == "Adaptability") return 4;
            }
            if (defensiveMidfielder)
            {
                if (attribute == "Decisions" || attribute == "Anticipation") return 5;
                if (attribute == "Teamwork" || attribute == "Vision") return 4;
                if (attribute == "Discipline") return 3;
            }
            if (centralMidfielder)
            {
                if (attribute == "Vision" || attribute == "Teamwork") return 5;
                if (attribute == "Decisions" || attribute == "WorkRate") return 3;
            }
            if (attackingMidfielder)
            {
                if (attribute == "Vision") return 7;
                if (attribute == "Decisions" || attribute == "Adaptability") return 4;
            }
            if (winger)
            {
                if (attribute == "Determination" || attribute == "Adaptability") return 3;
                if (attribute == "WorkRate") return 2;
            }
            if (striker)
            {
                if (attribute == "Composure" || attribute == "Anticipation") return 5;
                if (attribute == "Determination") return 3;
            }
            return 0;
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
        public void Develop(int trainingQuality, int appearances, decimal averageRating,
            PlayerTrainingFocus focus = PlayerTrainingFocus.Balanced, int minutesPlayed = -1)
        {
            if (trainingQuality < 1 || trainingQuality > 150)
                throw new ArgumentOutOfRangeException(nameof(trainingQuality));
            if (appearances < 0) throw new ArgumentOutOfRangeException(nameof(appearances));
            if (averageRating < 0m || averageRating > 10m)
                throw new ArgumentOutOfRangeException(nameof(averageRating));
            if (!Enum.IsDefined(typeof(PlayerTrainingFocus), focus))
                throw new ArgumentOutOfRangeException(nameof(focus));
            if (minutesPlayed < -1) throw new ArgumentOutOfRangeException(nameof(minutesPlayed));
            // Older callers that do not provide minutes retain the previous appearance-based
            // estimate. The season engine supplies actual minutes for accurate exposure.
            int effectiveMinutes = minutesPlayed < 0 ? appearances * 90 : minutesPlayed;
            int exposure = Math.Min(100, effectiveMinutes / 22);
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
            // Mental training targets football intelligence and leadership, not fixed
            // personality traits such as professionalism, ambition, loyalty or temperament.
            if (trainingQuality >= 80)
            {
                int focusedGain = trainingQuality >= 125 && appearances >= 15 ? 2 : 1;
                switch (focus)
                {
                    case PlayerTrainingFocus.Decisions: Decisions = Improve(Decisions, focusedGain); break;
                    case PlayerTrainingFocus.Anticipation: Anticipation = Improve(Anticipation, focusedGain); break;
                    case PlayerTrainingFocus.Composure: Composure = Improve(Composure, focusedGain); break;
                    case PlayerTrainingFocus.Concentration: Concentration = Improve(Concentration, focusedGain); break;
                    case PlayerTrainingFocus.Vision: Vision = Improve(Vision, focusedGain); break;
                    case PlayerTrainingFocus.Teamwork: Teamwork = Improve(Teamwork, focusedGain); break;
                    case PlayerTrainingFocus.WorkRate: WorkRate = Improve(WorkRate, focusedGain); break;
                    case PlayerTrainingFocus.Leadership: Leadership = Improve(Leadership, focusedGain); break;
                    case PlayerTrainingFocus.Determination: Determination = Improve(Determination, focusedGain); break;
                    case PlayerTrainingFocus.Discipline: Discipline = Improve(Discipline, focusedGain); break;
                    case PlayerTrainingFocus.Adaptability: Adaptability = Improve(Adaptability, focusedGain); break;
                }
            }
        }

        public PlayerMentalAttributes Clone() => Restore(Decisions, Anticipation,
            Composure, Concentration, Vision, Teamwork, WorkRate, Leadership,
            Determination, Discipline, Professionalism, Ambition, Loyalty,
            Temperament, Adaptability);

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
        private static int Adjust(int value, int amount) => Math.Max(1, Math.Min(100, value + amount));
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

        public static PlayerBehaviorProfile CreateFor(string playerId) =>
            CreateFor(playerId, null);

        public static PlayerBehaviorProfile CreateFor(string playerId, string position)
        {
            if (string.IsNullOrWhiteSpace(playerId))
                throw new ArgumentException("Player id is required.", nameof(playerId));
            var random = new Random(PlayerMentalAttributes.StableHash(playerId, 104729));
            var profile = new PlayerBehaviorProfile(Next(random), Next(random), Next(random),
                Next(random), Next(random), Next(random), Next(random), Next(random),
                Next(random), Next(random));
            string role = position ?? string.Empty;
            if (role.Equals("Goalkeeper", StringComparison.OrdinalIgnoreCase))
            {
                profile.PositionalDiscipline = Adjust(profile.PositionalDiscipline, 8);
                profile.PressingIntensity = Adjust(profile.PressingIntensity, -12);
                profile.RunsInBehind = Adjust(profile.RunsInBehind, -20);
            }
            else if (role.Equals("Centre Back", StringComparison.OrdinalIgnoreCase))
            {
                profile.PositionalDiscipline = Adjust(profile.PositionalDiscipline, 9);
                profile.DefensiveAggression = Adjust(profile.DefensiveAggression, 5);
                profile.RunsInBehind = Adjust(profile.RunsInBehind, -12);
                profile.DribblingTendency = Adjust(profile.DribblingTendency, -5);
            }
            else if (role.Equals("Full Back", StringComparison.OrdinalIgnoreCase))
            {
                profile.PressingIntensity = Adjust(profile.PressingIntensity, 5);
                profile.OffBallMovement = Adjust(profile.OffBallMovement, 4);
                profile.PositionalDiscipline = Adjust(profile.PositionalDiscipline, 3);
            }
            else if (role.Equals("Defensive Midfielder", StringComparison.OrdinalIgnoreCase))
            {
                profile.PositionalDiscipline = Adjust(profile.PositionalDiscipline, 7);
                profile.DefensiveAggression = Adjust(profile.DefensiveAggression, 4);
                profile.PressingIntensity = Adjust(profile.PressingIntensity, 4);
                profile.LongShotTendency = Adjust(profile.LongShotTendency, -3);
            }
            else if (role.Equals("Central Midfielder", StringComparison.OrdinalIgnoreCase))
            {
                profile.OffBallMovement = Adjust(profile.OffBallMovement, 4);
                profile.PressingIntensity = Adjust(profile.PressingIntensity, 3);
                profile.HoldsUpPlay = Adjust(profile.HoldsUpPlay, 3);
            }
            else if (role.Equals("Attacking Midfielder", StringComparison.OrdinalIgnoreCase))
            {
                profile.Flair = Adjust(profile.Flair, 7);
                profile.RiskTaking = Adjust(profile.RiskTaking, 5);
                profile.DribblingTendency = Adjust(profile.DribblingTendency, 5);
                profile.OffBallMovement = Adjust(profile.OffBallMovement, 4);
            }
            else if (role.Equals("Winger", StringComparison.OrdinalIgnoreCase))
            {
                profile.Flair = Adjust(profile.Flair, 5);
                profile.DribblingTendency = Adjust(profile.DribblingTendency, 7);
                profile.RunsInBehind = Adjust(profile.RunsInBehind, 6);
                profile.LongShotTendency = Adjust(profile.LongShotTendency, 3);
            }
            else if (role.Equals("Striker", StringComparison.OrdinalIgnoreCase))
            {
                profile.OffBallMovement = Adjust(profile.OffBallMovement, 7);
                profile.RunsInBehind = Adjust(profile.RunsInBehind, 8);
                profile.LongShotTendency = Adjust(profile.LongShotTendency, 3);
                profile.HoldsUpPlay = Adjust(profile.HoldsUpPlay, 3);
            }
            return profile;
        }

        private static int Adjust(int value, int amount) => Math.Max(1, Math.Min(100, value + amount));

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
            if (role.IndexOf("Goalkeeper", StringComparison.OrdinalIgnoreCase) >= 0)
                return RiskTaking >= 75 && OffBallMovement >= 60
                    ? "Sweeper keeper" : "Line goalkeeper";
            if (role.IndexOf("Centre Back", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (DefensiveAggression >= 75) return "Front-foot defender";
                if (PositionalDiscipline >= 75) return "Cover defender";
            }
            if (role.IndexOf("Full Back", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (OffBallMovement >= 72 && PressingIntensity >= 65) return "Attacking full-back";
                if (PositionalDiscipline >= 75) return "Defensive full-back";
            }
            if (role.IndexOf("Defensive Midfielder", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (DefensiveAggression >= 72 && PositionalDiscipline >= 65) return "Ball-winning midfielder";
                if (RiskTaking <= 40 && PositionalDiscipline >= 65) return "Holding midfielder";
            }
            if (role.IndexOf("Central Midfielder", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (PressingIntensity >= 72 && OffBallMovement >= 68) return "Box-to-box midfielder";
                if (RiskTaking >= 72 && Flair >= 65) return "Progressive midfielder";
            }
            if (role.IndexOf("Attacking Midfielder", StringComparison.OrdinalIgnoreCase) >= 0 &&
                Flair >= 72 && DribblingTendency >= 68) return "Creative playmaker";
            if (role.IndexOf("Winger", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (Flair >= 72 && DribblingTendency >= 70) return "Inverted winger";
                if (RunsInBehind >= 76 && attributes.Pace >= 68) return "Direct winger";
            }
            if (role.IndexOf("Striker", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (PressingIntensity >= 76 && RunsInBehind >= 65) return "Pressing forward";
                if (HoldsUpPlay >= 76 && attributes.Physical >= 65) return "Target forward";
                if (RunsInBehind >= 78 && attributes.Pace >= 68) return "Advanced runner";
                if (LongShotTendency >= 76 && RiskTaking >= 65) return "Long-shot forward";
            }
            if (Flair >= 76 && DribblingTendency >= 72) return "Creative dribbler";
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
