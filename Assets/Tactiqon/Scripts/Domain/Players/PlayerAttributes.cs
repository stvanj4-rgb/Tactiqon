using System;

namespace Tactiqon.Domain.Players
{
    /// <summary>Detailed technical and physical football skills, grouped into seven familiar categories.</summary>
    public sealed class PlayerAttributes
    {
        public int Pace => Average(Acceleration, SprintSpeed, Agility, ReactionSpeed);
        public int Shooting => Average(Finishing, LongShots, Heading, Volleys, Penalties);
        public int Passing => Average(ShortPassing, LongPassing, Crossing, ThroughBalls);
        public int Technique => Average(Dribbling, FirstTouch, BallControl, SkillMoves);
        public int Defending => Average(Tackling, Marking, Interceptions, DefensiveDuels, ShotBlocking);
        public int Physical => Average(Strength, Jumping, Balance, AerialStrength);
        public int Stamina => Average(Endurance, Recovery, FatigueResistance, WorkCapacity);

        public int Acceleration { get; }
        public int SprintSpeed { get; }
        public int Agility { get; }
        public int ReactionSpeed { get; }
        public int Finishing { get; }
        public int LongShots { get; }
        public int Heading { get; }
        public int Volleys { get; }
        public int Penalties { get; }
        public int ShortPassing { get; }
        public int LongPassing { get; }
        public int Crossing { get; }
        public int ThroughBalls { get; }
        public int Dribbling { get; }
        public int FirstTouch { get; }
        public int BallControl { get; }
        public int SkillMoves { get; }
        public int Tackling { get; }
        public int Marking { get; }
        public int Interceptions { get; }
        public int DefensiveDuels { get; }
        public int ShotBlocking { get; }
        public int Strength { get; }
        public int Jumping { get; }
        public int Balance { get; }
        public int AerialStrength { get; }
        public int Endurance { get; }
        public int Recovery { get; }
        public int FatigueResistance { get; }
        public int WorkCapacity { get; }

        /// <summary>Legacy constructor. Existing saves and callers retain their original category values.</summary>
        public PlayerAttributes(int pace, int shooting, int passing, int technique,
            int defending, int physical, int stamina)
            : this(
                pace, pace, pace, pace,
                shooting, shooting, shooting, shooting, shooting,
                passing, passing, passing, passing,
                technique, technique, technique, technique,
                defending, defending, defending, defending, defending,
                physical, physical, physical, physical,
                stamina, stamina, stamina, stamina)
        {
        }

        public PlayerAttributes(
            int acceleration, int sprintSpeed, int agility, int reactionSpeed,
            int finishing, int longShots, int heading, int volleys, int penalties,
            int shortPassing, int longPassing, int crossing, int throughBalls,
            int dribbling, int firstTouch, int ballControl, int skillMoves,
            int tackling, int marking, int interceptions, int defensiveDuels, int shotBlocking,
            int strength, int jumping, int balance, int aerialStrength,
            int endurance, int recovery, int fatigueResistance, int workCapacity)
        {
            Acceleration = Clamp(acceleration); SprintSpeed = Clamp(sprintSpeed);
            Agility = Clamp(agility); ReactionSpeed = Clamp(reactionSpeed);
            Finishing = Clamp(finishing); LongShots = Clamp(longShots);
            Heading = Clamp(heading); Volleys = Clamp(volleys); Penalties = Clamp(penalties);
            ShortPassing = Clamp(shortPassing); LongPassing = Clamp(longPassing);
            Crossing = Clamp(crossing); ThroughBalls = Clamp(throughBalls);
            Dribbling = Clamp(dribbling); FirstTouch = Clamp(firstTouch);
            BallControl = Clamp(ballControl); SkillMoves = Clamp(skillMoves);
            Tackling = Clamp(tackling); Marking = Clamp(marking);
            Interceptions = Clamp(interceptions); DefensiveDuels = Clamp(defensiveDuels);
            ShotBlocking = Clamp(shotBlocking);
            Strength = Clamp(strength); Jumping = Clamp(jumping);
            Balance = Clamp(balance); AerialStrength = Clamp(aerialStrength);
            Endurance = Clamp(endurance); Recovery = Clamp(recovery);
            FatigueResistance = Clamp(fatigueResistance); WorkCapacity = Clamp(workCapacity);
        }

        /// <summary>Creates stable player-specific strengths while keeping the supplied category levels approximately intact.</summary>
        public static PlayerAttributes CreateForPlayer(string playerId, string position, PlayerAttributes baseValues)
        {
            if (string.IsNullOrWhiteSpace(playerId)) throw new ArgumentException("Player id is required.", nameof(playerId));
            if (baseValues == null) throw new ArgumentNullException(nameof(baseValues));
            var random = new Random(StableHash(playerId + "|" + (position ?? string.Empty)));
            int[] pace = CreateGroup(baseValues.Pace, 4, random);
            int[] shooting = CreateGroup(baseValues.Shooting, 5, random);
            int[] passing = CreateGroup(baseValues.Passing, 4, random);
            int[] technique = CreateGroup(baseValues.Technique, 4, random);
            int[] defending = CreateGroup(baseValues.Defending, 5, random);
            int[] physical = CreateGroup(baseValues.Physical, 4, random);
            int[] stamina = CreateGroup(baseValues.Stamina, 4, random);

            string role = (position ?? string.Empty).ToLowerInvariant();
            if (role.Contains("goalkeeper"))
            {
                Adjust(ref defending[0], 4); Adjust(ref defending[1], 3);
                Adjust(ref passing[1], 2); Adjust(ref pace[2], -2);
            }
            else if (role.Contains("centre back") || role.Contains("center back"))
            {
                Adjust(ref defending[1], 4); Adjust(ref defending[2], 3);
                Adjust(ref physical[0], 3); Adjust(ref shooting[0], -3);
            }
            else if (role.Contains("full back") || role.Contains("wing back"))
            {
                Adjust(ref pace[0], 3); Adjust(ref pace[1], 2);
                Adjust(ref passing[2], 3); Adjust(ref stamina[0], 3);
            }
            else if (role.Contains("defensive midfielder"))
            {
                Adjust(ref defending[2], 3); Adjust(ref passing[1], 3);
                Adjust(ref stamina[0], 2); Adjust(ref shooting[1], -2);
            }
            else if (role.Contains("central midfielder"))
            {
                Adjust(ref passing[0], 3); Adjust(ref passing[3], 3);
                Adjust(ref technique[1], 2); Adjust(ref stamina[0], 2);
            }
            else if (role.Contains("attacking midfielder"))
            {
                Adjust(ref passing[3], 4); Adjust(ref technique[0], 3);
                Adjust(ref shooting[1], 2); Adjust(ref defending[0], -3);
            }
            else if (role.Contains("winger"))
            {
                Adjust(ref pace[0], 4); Adjust(ref pace[1], 3);
                Adjust(ref technique[0], 3); Adjust(ref passing[2], 2);
            }
            else if (role.Contains("striker"))
            {
                Adjust(ref shooting[0], 4); Adjust(ref shooting[2], 3);
                Adjust(ref pace[1], 2); Adjust(ref defending[0], -4);
            }

            return new PlayerAttributes(
                pace[0], pace[1], pace[2], pace[3],
                shooting[0], shooting[1], shooting[2], shooting[3], shooting[4],
                passing[0], passing[1], passing[2], passing[3],
                technique[0], technique[1], technique[2], technique[3],
                defending[0], defending[1], defending[2], defending[3], defending[4],
                physical[0], physical[1], physical[2], physical[3],
                stamina[0], stamina[1], stamina[2], stamina[3]);
        }

        /// <summary>Shifts every subskill by its category's seasonal change, preserving individual strengths.</summary>
        public PlayerAttributes ApplyCategoryChanges(PlayerAttributes changedCategories)
        {
            if (changedCategories == null) throw new ArgumentNullException(nameof(changedCategories));
            return new PlayerAttributes(
                Shift(Acceleration, Pace, changedCategories.Pace), Shift(SprintSpeed, Pace, changedCategories.Pace),
                Shift(Agility, Pace, changedCategories.Pace), Shift(ReactionSpeed, Pace, changedCategories.Pace),
                Shift(Finishing, Shooting, changedCategories.Shooting), Shift(LongShots, Shooting, changedCategories.Shooting),
                Shift(Heading, Shooting, changedCategories.Shooting), Shift(Volleys, Shooting, changedCategories.Shooting),
                Shift(Penalties, Shooting, changedCategories.Shooting),
                Shift(ShortPassing, Passing, changedCategories.Passing), Shift(LongPassing, Passing, changedCategories.Passing),
                Shift(Crossing, Passing, changedCategories.Passing), Shift(ThroughBalls, Passing, changedCategories.Passing),
                Shift(Dribbling, Technique, changedCategories.Technique), Shift(FirstTouch, Technique, changedCategories.Technique),
                Shift(BallControl, Technique, changedCategories.Technique), Shift(SkillMoves, Technique, changedCategories.Technique),
                Shift(Tackling, Defending, changedCategories.Defending), Shift(Marking, Defending, changedCategories.Defending),
                Shift(Interceptions, Defending, changedCategories.Defending), Shift(DefensiveDuels, Defending, changedCategories.Defending),
                Shift(ShotBlocking, Defending, changedCategories.Defending),
                Shift(Strength, Physical, changedCategories.Physical), Shift(Jumping, Physical, changedCategories.Physical),
                Shift(Balance, Physical, changedCategories.Physical), Shift(AerialStrength, Physical, changedCategories.Physical),
                Shift(Endurance, Stamina, changedCategories.Stamina), Shift(Recovery, Stamina, changedCategories.Stamina),
                Shift(FatigueResistance, Stamina, changedCategories.Stamina), Shift(WorkCapacity, Stamina, changedCategories.Stamina));
        }

        public PlayerAttributes ApplyFocusedSkill(PlayerTrainingFocus focus,
            PlayerAttributes original, PlayerDevelopmentProfile potential)
        {
            if (original == null) throw new ArgumentNullException(nameof(original));
            if (potential == null) throw new ArgumentNullException(nameof(potential));
            int[] values = {
                Acceleration, SprintSpeed, Agility, ReactionSpeed,
                Finishing, LongShots, Heading, Volleys, Penalties,
                ShortPassing, LongPassing, Crossing, ThroughBalls,
                Dribbling, FirstTouch, BallControl, SkillMoves,
                Tackling, Marking, Interceptions, DefensiveDuels, ShotBlocking,
                Strength, Jumping, Balance, AerialStrength,
                Endurance, Recovery, FatigueResistance, WorkCapacity
            };
            int index = -1;
            int originalValue = 0;
            int potentialGap = 0;
            switch (focus)
            {
                case PlayerTrainingFocus.Acceleration: index = 0; originalValue = original.Acceleration; potentialGap = potential.PacePotential - original.Pace; break;
                case PlayerTrainingFocus.SprintSpeed: index = 1; originalValue = original.SprintSpeed; potentialGap = potential.PacePotential - original.Pace; break;
                case PlayerTrainingFocus.Agility: index = 2; originalValue = original.Agility; potentialGap = potential.PacePotential - original.Pace; break;
                case PlayerTrainingFocus.ReactionSpeed: index = 3; originalValue = original.ReactionSpeed; potentialGap = potential.PacePotential - original.Pace; break;
                case PlayerTrainingFocus.Finishing: index = 4; originalValue = original.Finishing; potentialGap = potential.ShootingPotential - original.Shooting; break;
                case PlayerTrainingFocus.LongShots: index = 5; originalValue = original.LongShots; potentialGap = potential.ShootingPotential - original.Shooting; break;
                case PlayerTrainingFocus.Heading: index = 6; originalValue = original.Heading; potentialGap = potential.ShootingPotential - original.Shooting; break;
                case PlayerTrainingFocus.Volleys: index = 7; originalValue = original.Volleys; potentialGap = potential.ShootingPotential - original.Shooting; break;
                case PlayerTrainingFocus.Penalties: index = 8; originalValue = original.Penalties; potentialGap = potential.ShootingPotential - original.Shooting; break;
                case PlayerTrainingFocus.ShortPassing: index = 9; originalValue = original.ShortPassing; potentialGap = potential.PassingPotential - original.Passing; break;
                case PlayerTrainingFocus.LongPassing: index = 10; originalValue = original.LongPassing; potentialGap = potential.PassingPotential - original.Passing; break;
                case PlayerTrainingFocus.Crossing: index = 11; originalValue = original.Crossing; potentialGap = potential.PassingPotential - original.Passing; break;
                case PlayerTrainingFocus.ThroughBalls: index = 12; originalValue = original.ThroughBalls; potentialGap = potential.PassingPotential - original.Passing; break;
                case PlayerTrainingFocus.Dribbling: index = 13; originalValue = original.Dribbling; potentialGap = potential.TechniquePotential - original.Technique; break;
                case PlayerTrainingFocus.FirstTouch: index = 14; originalValue = original.FirstTouch; potentialGap = potential.TechniquePotential - original.Technique; break;
                case PlayerTrainingFocus.BallControl: index = 15; originalValue = original.BallControl; potentialGap = potential.TechniquePotential - original.Technique; break;
                case PlayerTrainingFocus.SkillMoves: index = 16; originalValue = original.SkillMoves; potentialGap = potential.TechniquePotential - original.Technique; break;
                case PlayerTrainingFocus.Tackling: index = 17; originalValue = original.Tackling; potentialGap = potential.DefendingPotential - original.Defending; break;
                case PlayerTrainingFocus.Marking: index = 18; originalValue = original.Marking; potentialGap = potential.DefendingPotential - original.Defending; break;
                case PlayerTrainingFocus.Interceptions: index = 19; originalValue = original.Interceptions; potentialGap = potential.DefendingPotential - original.Defending; break;
                case PlayerTrainingFocus.DefensiveDuels: index = 20; originalValue = original.DefensiveDuels; potentialGap = potential.DefendingPotential - original.Defending; break;
                case PlayerTrainingFocus.ShotBlocking: index = 21; originalValue = original.ShotBlocking; potentialGap = potential.DefendingPotential - original.Defending; break;
                case PlayerTrainingFocus.Strength: index = 22; originalValue = original.Strength; potentialGap = potential.PhysicalPotential - original.Physical; break;
                case PlayerTrainingFocus.Jumping: index = 23; originalValue = original.Jumping; potentialGap = potential.PhysicalPotential - original.Physical; break;
                case PlayerTrainingFocus.Balance: index = 24; originalValue = original.Balance; potentialGap = potential.PhysicalPotential - original.Physical; break;
                case PlayerTrainingFocus.AerialStrength: index = 25; originalValue = original.AerialStrength; potentialGap = potential.PhysicalPotential - original.Physical; break;
                case PlayerTrainingFocus.Endurance: index = 26; originalValue = original.Endurance; potentialGap = potential.StaminaPotential - original.Stamina; break;
                case PlayerTrainingFocus.Recovery: index = 27; originalValue = original.Recovery; potentialGap = potential.StaminaPotential - original.Stamina; break;
                case PlayerTrainingFocus.FatigueResistance: index = 28; originalValue = original.FatigueResistance; potentialGap = potential.StaminaPotential - original.Stamina; break;
                case PlayerTrainingFocus.WorkCapacity: index = 29; originalValue = original.WorkCapacity; potentialGap = potential.StaminaPotential - original.Stamina; break;
            }
            if (index < 0) return this;
            int estimatedSkillPotential = Clamp(originalValue + Math.Max(0, potentialGap));
            if (values[index] < estimatedSkillPotential)
                values[index] = Clamp(values[index] + 1);
            return new PlayerAttributes(
                values[0], values[1], values[2], values[3],
                values[4], values[5], values[6], values[7], values[8],
                values[9], values[10], values[11], values[12],
                values[13], values[14], values[15], values[16],
                values[17], values[18], values[19], values[20], values[21],
                values[22], values[23], values[24], values[25],
                values[26], values[27], values[28], values[29]);
        }

        private static int Shift(int value, int oldAverage, int newAverage) => Clamp(value + newAverage - oldAverage);
        private static int Average(params int[] values)
        {
            int total = 0;
            foreach (int value in values) total += value;
            return (int)Math.Round((double)total / values.Length, MidpointRounding.AwayFromZero);
        }
        private static int[] CreateGroup(int target, int count, Random random)
        {
            var offsets = new int[count];
            int total = 0;
            for (int i = 0; i < count; i++) { offsets[i] = random.Next(-10, 11); total += offsets[i]; }
            double mean = (double)total / count;
            var result = new int[count];
            for (int i = 0; i < count; i++) result[i] = Clamp(target + (int)Math.Round(offsets[i] - mean, MidpointRounding.AwayFromZero));
            return result;
        }
        private static void Adjust(ref int value, int amount) { value = Clamp(value + amount); }
        private static int Clamp(int value) => value < 1 ? 1 : value > 100 ? 100 : value;
        private static int StableHash(string value)
        {
            unchecked { int hash = 23; for (int i = 0; i < value.Length; i++) hash = hash * 31 + value[i]; return hash & 0x7fffffff; }
        }
    }
}
