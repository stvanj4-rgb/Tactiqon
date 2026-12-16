using System;
using System.Collections.Generic;
using System.Globalization;
using Tactiqon.Domain.Players;
using UnityEngine;

namespace Tactiqon.Application.Career
{
    /// <summary>
    /// Versioned-independent DTO for preserving one player's complete persistent state.
    /// References between players and clubs are deliberately stored as IDs elsewhere.
    /// </summary>
    [Serializable]
    public sealed class PlayerSaveSnapshot
    {
        public string Id;
        public string FullName;
        public int Age;
        public string PrimaryPosition;
        public int CareerStatus;
        public AttributeData Attributes;
        public MentalData Mental;
        public BehaviourData Behaviour;
        public DevelopmentData Development;
        public ConditionData Condition;
        public ContractData Contract;
        public SeasonData[] Seasons;
        public MatchData[] MatchRecords;
        public TransferData[] Transfers;
        public DevelopmentHistoryData[] DevelopmentHistory;

        public static PlayerSaveSnapshot Capture(Player player)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));

            var snapshot = new PlayerSaveSnapshot
            {
                Id = player.Id,
                FullName = player.FullName,
                Age = player.Age,
                PrimaryPosition = player.PrimaryPosition,
                CareerStatus = (int)player.CareerStatus,
                Attributes = AttributeData.Capture(player.Attributes),
                Mental = MentalData.Capture(player.MentalAttributes),
                Behaviour = BehaviourData.Capture(player.Behavior),
                Development = DevelopmentData.Capture(player.DevelopmentProfile),
                Condition = ConditionData.Capture(player.Condition),
                Contract = ContractData.Capture(player.Contract),
                Seasons = new SeasonData[player.CareerHistory.Seasons.Count],
                MatchRecords = new MatchData[player.CareerHistory.MatchRecords.Count],
                Transfers = new TransferData[player.TransferHistory.Count],
                DevelopmentHistory = new DevelopmentHistoryData[player.DevelopmentHistory.Count]
            };

            int index = 0;
            foreach (PlayerSeasonStatistics season in player.CareerHistory.Seasons)
                snapshot.Seasons[index++] = SeasonData.Capture(season);

            index = 0;
            foreach (PlayerCareerMatchRecord match in player.CareerHistory.MatchRecords)
                snapshot.MatchRecords[index++] = MatchData.Capture(match);

            index = 0;
            foreach (PlayerTransferRecord transfer in player.TransferHistory)
                snapshot.Transfers[index++] = TransferData.Capture(transfer);

            index = 0;
            foreach (PlayerDevelopmentRecord record in player.DevelopmentHistory)
                snapshot.DevelopmentHistory[index++] = DevelopmentHistoryData.Capture(record);

            snapshot.Validate();
            return snapshot;
        }

        public string ToJson()
        {
            Validate();
            return JsonUtility.ToJson(this, false);
        }

        public static PlayerSaveSnapshot FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException("Player snapshot JSON is empty.", nameof(json));

            PlayerSaveSnapshot snapshot;
            try
            {
                snapshot = JsonUtility.FromJson<PlayerSaveSnapshot>(json);
            }
            catch (Exception exception)
            {
                throw new FormatException("Player snapshot JSON is invalid.", exception);
            }

            if (snapshot == null) throw new FormatException("Player snapshot is empty.");

            // Unity JsonUtility can materialize a null nested serializable object as
            // an empty instance whose integer fields are all zero. Treat that exact
            // shape as an omitted legacy section; partially populated/corrupt data
            // still goes through strict range validation below.
            if (snapshot.Mental != null && snapshot.Mental.IsUninitialized())
                snapshot.Mental = null;
            if (snapshot.Behaviour != null && snapshot.Behaviour.IsUninitialized())
                snapshot.Behaviour = null;
            // Legacy career files predate the player development timeline.
            if (snapshot.DevelopmentHistory == null)
                snapshot.DevelopmentHistory = Array.Empty<DevelopmentHistoryData>();

            // JsonUtility can turn null nested reference fields inside array elements
            // into empty serializable objects. Older development-history entries
            // legitimately omit both mental snapshots, so normalize that exact
            // all-zero pair back to null before strict validation. A partially
            // populated pair is deliberately left untouched and will still fail.
            foreach (DevelopmentHistoryData record in snapshot.DevelopmentHistory)
            {
                if (record == null) continue;
                if (record.PreviousMentalAttributes != null &&
                    record.NewMentalAttributes != null &&
                    record.PreviousMentalAttributes.IsUninitialized() &&
                    record.NewMentalAttributes.IsUninitialized())
                {
                    record.PreviousMentalAttributes = null;
                    record.NewMentalAttributes = null;
                }
            }

            snapshot.Validate();
            return snapshot;
        }

        public Player RestorePlayer()
        {
            Validate();

            var history = new PlayerCareerHistory();
            foreach (SeasonData season in Seasons)
                history.RestoreSeason(season.SeasonNumber, season.MatchesPlayed,
                    season.MinutesPlayed, season.Goals, season.Assists, season.YellowCards,
                    season.RedCards, season.Saves, season.CleanSheets,
                    decimal.Parse(season.TotalRating, CultureInfo.InvariantCulture),
                    season.Shots, season.KeyPasses, season.Tackles);

            if (MatchRecords != null)
            {
                foreach (MatchData match in MatchRecords)
                    history.RestoreMatchRecord(match.SeasonNumber, match.Restore());
            }

            var transfers = new List<PlayerTransferRecord>(Transfers.Length);
            foreach (TransferData transfer in Transfers)
                transfers.Add(transfer.Restore());

            // Older career files predate explicit personality sections. Recreate their
            // original deterministic identity profile once, then persist it on next save.
            PlayerMentalAttributes mental = Mental == null
                ? PlayerMentalAttributes.CreateFor(Id, PrimaryPosition) : Mental.Restore();
            PlayerBehaviorProfile behaviour = Behaviour == null
                ? PlayerBehaviorProfile.CreateFor(Id, PrimaryPosition) : Behaviour.Restore();
            var restoredPlayer = new Player(Id, FullName, Age, PrimaryPosition, Attributes.Restore(),
                history, Development.Restore(), Condition.Restore(), mental, behaviour,
                Contract.Restore(), transfers, (PlayerCareerStatus)CareerStatus);
            foreach (DevelopmentHistoryData record in DevelopmentHistory)
                restoredPlayer.RestoreDevelopmentRecord(record.Restore());
            return restoredPlayer;
        }

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(FullName) ||
                string.IsNullOrWhiteSpace(PrimaryPosition))
                throw new FormatException("Player snapshot is missing required identity data.");
            if (Age < 12 || Age > 45) throw new FormatException("Player snapshot has an invalid age.");
            if (CareerStatus != (int)PlayerCareerStatus.Active &&
                CareerStatus != (int)PlayerCareerStatus.Retired)
                throw new FormatException("Player snapshot has an invalid career status.");
            if (Attributes == null || Development == null || Condition == null || Contract == null)
                throw new FormatException("Player snapshot is missing a required data section.");
            if (Seasons == null || Transfers == null || DevelopmentHistory == null)
                throw new FormatException("Player snapshot is missing history collections.");

            var developmentSeasonIds = new HashSet<int>();
            int previousDevelopmentSeason = 0;
            foreach (DevelopmentHistoryData record in DevelopmentHistory)
            {
                if (record == null) throw new FormatException("Player development history contains an empty record.");
                record.Validate();
                if (!developmentSeasonIds.Add(record.SeasonNumber) || record.SeasonNumber <= previousDevelopmentSeason)
                    throw new FormatException("Player development history contains duplicate or unordered seasons.");
                previousDevelopmentSeason = record.SeasonNumber;
            }

            var seasonIds = new HashSet<int>();
            foreach (SeasonData season in Seasons)
            {
                if (season == null || season.SeasonNumber < 1 || !seasonIds.Add(season.SeasonNumber))
                    throw new FormatException("Player snapshot contains an invalid or duplicate season.");
                decimal rating;
                if (!decimal.TryParse(season.TotalRating, NumberStyles.Number,
                    CultureInfo.InvariantCulture, out rating) || rating < 0m ||
                    rating > season.MatchesPlayed * 10m)
                    throw new FormatException("Player snapshot contains invalid season rating data.");
                if (season.MatchesPlayed < 0 || season.MinutesPlayed < 0 || season.Goals < 0 ||
                    season.Assists < 0 || season.YellowCards < 0 || season.RedCards < 0 ||
                    season.Saves < 0 || season.Shots < 0 || season.KeyPasses < 0 || season.Tackles < 0 || season.CleanSheets < 0 ||
                    season.CleanSheets > season.MatchesPlayed)
                    throw new FormatException("Player snapshot contains invalid season statistics.");
            }

            if (MatchRecords != null)
            {
                foreach (MatchData match in MatchRecords)
                {
                    if (match == null || match.SeasonNumber < 1 ||
                        !seasonIds.Contains(match.SeasonNumber))
                        throw new FormatException("Player snapshot contains an invalid match record season.");
                    match.Validate();
                }
            }

            foreach (TransferData transfer in Transfers)
            {
                if (transfer == null) throw new FormatException("Player snapshot contains an empty transfer record.");
                transfer.Validate();
            }

            Attributes.Validate();
            if (Mental != null) Mental.Validate();
            if (Behaviour != null) Behaviour.Validate();
            Development.Validate();
            Condition.Validate();
            Contract.Validate();
        }

        [Serializable]
        public sealed class MentalData
        {
            public int Decisions, Anticipation, Composure, Concentration, Vision, Teamwork;
            public int WorkRate, Leadership, Determination, Discipline, Professionalism;
            public int Ambition, Loyalty, Temperament, Adaptability;

            public static MentalData Capture(PlayerMentalAttributes value) => new MentalData
            {
                Decisions = value.Decisions, Anticipation = value.Anticipation,
                Composure = value.Composure, Concentration = value.Concentration,
                Vision = value.Vision, Teamwork = value.Teamwork, WorkRate = value.WorkRate,
                Leadership = value.Leadership, Determination = value.Determination,
                Discipline = value.Discipline, Professionalism = value.Professionalism,
                Ambition = value.Ambition, Loyalty = value.Loyalty,
                Temperament = value.Temperament, Adaptability = value.Adaptability
            };

            public PlayerMentalAttributes Restore()
            {
                Validate();
                return PlayerMentalAttributes.Restore(Decisions, Anticipation, Composure,
                    Concentration, Vision, Teamwork, WorkRate, Leadership, Determination,
                    Discipline, Professionalism, Ambition, Loyalty, Temperament, Adaptability);
            }

            public bool IsUninitialized() =>
                Decisions == 0 && Anticipation == 0 && Composure == 0 &&
                Concentration == 0 && Vision == 0 && Teamwork == 0 && WorkRate == 0 &&
                Leadership == 0 && Determination == 0 && Discipline == 0 &&
                Professionalism == 0 && Ambition == 0 && Loyalty == 0 &&
                Temperament == 0 && Adaptability == 0;

            public void Validate()
            {
                int[] values = { Decisions, Anticipation, Composure, Concentration, Vision,
                    Teamwork, WorkRate, Leadership, Determination, Discipline, Professionalism,
                    Ambition, Loyalty, Temperament, Adaptability };
                foreach (int value in values)
                    if (value < 1 || value > 100)
                        throw new FormatException("Player mental attributes are outside the valid range.");
            }
        }

        [Serializable]
        public sealed class BehaviourData
        {
            public int RiskTaking, Flair, OffBallMovement, PositionalDiscipline, PressingIntensity;
            public int DefensiveAggression, DribblingTendency, LongShotTendency, RunsInBehind, HoldsUpPlay;

            public static BehaviourData Capture(PlayerBehaviorProfile value) => new BehaviourData
            {
                RiskTaking = value.RiskTaking, Flair = value.Flair,
                OffBallMovement = value.OffBallMovement,
                PositionalDiscipline = value.PositionalDiscipline,
                PressingIntensity = value.PressingIntensity,
                DefensiveAggression = value.DefensiveAggression,
                DribblingTendency = value.DribblingTendency,
                LongShotTendency = value.LongShotTendency,
                RunsInBehind = value.RunsInBehind, HoldsUpPlay = value.HoldsUpPlay
            };

            public PlayerBehaviorProfile Restore()
            {
                Validate();
                return PlayerBehaviorProfile.Restore(RiskTaking, Flair, OffBallMovement,
                    PositionalDiscipline, PressingIntensity, DefensiveAggression,
                    DribblingTendency, LongShotTendency, RunsInBehind, HoldsUpPlay);
            }

            public bool IsUninitialized() =>
                RiskTaking == 0 && Flair == 0 && OffBallMovement == 0 &&
                PositionalDiscipline == 0 && PressingIntensity == 0 &&
                DefensiveAggression == 0 && DribblingTendency == 0 &&
                LongShotTendency == 0 && RunsInBehind == 0 && HoldsUpPlay == 0;

            public void Validate()
            {
                int[] values = { RiskTaking, Flair, OffBallMovement, PositionalDiscipline,
                    PressingIntensity, DefensiveAggression, DribblingTendency,
                    LongShotTendency, RunsInBehind, HoldsUpPlay };
                foreach (int value in values)
                    if (value < 1 || value > 100)
                        throw new FormatException("Player behaviour values are outside the valid range.");
            }
        }

        [Serializable]
        public sealed class AttributeData
        {
            public int Pace, Shooting, Passing, Technique, Defending, Physical, Stamina;
            public int Acceleration, SprintSpeed, Agility, ReactionSpeed;
            public int Finishing, LongShots, Heading, Volleys, Penalties;
            public int ShortPassing, LongPassing, Crossing, ThroughBalls;
            public int Dribbling, FirstTouch, BallControl, SkillMoves;
            public int Tackling, Marking, Interceptions, DefensiveDuels, ShotBlocking;
            public int Strength, Jumping, Balance, AerialStrength;
            public int Endurance, Recovery, FatigueResistance, WorkCapacity;

            public static AttributeData Capture(PlayerAttributes value) => new AttributeData
            {
                Pace = value.Pace, Shooting = value.Shooting, Passing = value.Passing,
                Technique = value.Technique, Defending = value.Defending,
                Physical = value.Physical, Stamina = value.Stamina,
                Acceleration = value.Acceleration, SprintSpeed = value.SprintSpeed,
                Agility = value.Agility, ReactionSpeed = value.ReactionSpeed,
                Finishing = value.Finishing, LongShots = value.LongShots, Heading = value.Heading,
                Volleys = value.Volleys, Penalties = value.Penalties,
                ShortPassing = value.ShortPassing, LongPassing = value.LongPassing,
                Crossing = value.Crossing, ThroughBalls = value.ThroughBalls,
                Dribbling = value.Dribbling, FirstTouch = value.FirstTouch,
                BallControl = value.BallControl, SkillMoves = value.SkillMoves,
                Tackling = value.Tackling, Marking = value.Marking,
                Interceptions = value.Interceptions, DefensiveDuels = value.DefensiveDuels,
                ShotBlocking = value.ShotBlocking, Strength = value.Strength,
                Jumping = value.Jumping, Balance = value.Balance, AerialStrength = value.AerialStrength,
                Endurance = value.Endurance, Recovery = value.Recovery,
                FatigueResistance = value.FatigueResistance, WorkCapacity = value.WorkCapacity
            };

            private bool HasDetailedValues() =>
                Acceleration != 0 || SprintSpeed != 0 || Agility != 0 || ReactionSpeed != 0 ||
                Finishing != 0 || LongShots != 0 || Heading != 0 || Volleys != 0 || Penalties != 0 ||
                ShortPassing != 0 || LongPassing != 0 || Crossing != 0 || ThroughBalls != 0 ||
                Dribbling != 0 || FirstTouch != 0 || BallControl != 0 || SkillMoves != 0 ||
                Tackling != 0 || Marking != 0 || Interceptions != 0 || DefensiveDuels != 0 ||
                ShotBlocking != 0 || Strength != 0 || Jumping != 0 || Balance != 0 ||
                AerialStrength != 0 || Endurance != 0 || Recovery != 0 ||
                FatigueResistance != 0 || WorkCapacity != 0;

            public PlayerAttributes Restore()
            {
                Validate();
                if (!HasDetailedValues())
                    return new PlayerAttributes(Pace, Shooting, Passing, Technique, Defending, Physical, Stamina);
                return new PlayerAttributes(
                    Acceleration, SprintSpeed, Agility, ReactionSpeed,
                    Finishing, LongShots, Heading, Volleys, Penalties,
                    ShortPassing, LongPassing, Crossing, ThroughBalls,
                    Dribbling, FirstTouch, BallControl, SkillMoves,
                    Tackling, Marking, Interceptions, DefensiveDuels, ShotBlocking,
                    Strength, Jumping, Balance, AerialStrength,
                    Endurance, Recovery, FatigueResistance, WorkCapacity);
            }

            public void Validate()
            {
                int[] categories = { Pace, Shooting, Passing, Technique, Defending, Physical, Stamina };
                foreach (int value in categories)
                    if (value < 1 || value > 100)
                        throw new FormatException("Player attributes are outside the valid range.");
                if (!HasDetailedValues()) return; // Backward-compatible legacy snapshot.
                int[] detailed = {
                    Acceleration, SprintSpeed, Agility, ReactionSpeed,
                    Finishing, LongShots, Heading, Volleys, Penalties,
                    ShortPassing, LongPassing, Crossing, ThroughBalls,
                    Dribbling, FirstTouch, BallControl, SkillMoves,
                    Tackling, Marking, Interceptions, DefensiveDuels, ShotBlocking,
                    Strength, Jumping, Balance, AerialStrength,
                    Endurance, Recovery, FatigueResistance, WorkCapacity
                };
                foreach (int value in detailed)
                    if (value < 1 || value > 100)
                        throw new FormatException("Player sub-attributes are outside the valid range.");
            }
        }

        [Serializable]
        public sealed class DevelopmentData
        {
            public int Pace, Shooting, Passing, Technique, Defending, Physical, Stamina;
            public int DevelopmentRate, PeakAge, DeclineResistance, RetirementResistance;
            // Zero is Balanced, preserving compatibility with snapshots written before this field existed.
            public int TrainingFocus;
            public static DevelopmentData Capture(PlayerDevelopmentProfile value) => new DevelopmentData
            {
                Pace = value.PacePotential, Shooting = value.ShootingPotential,
                Passing = value.PassingPotential, Technique = value.TechniquePotential,
                Defending = value.DefendingPotential, Physical = value.PhysicalPotential,
                Stamina = value.StaminaPotential, DevelopmentRate = value.DevelopmentRate,
                PeakAge = value.PeakAge, DeclineResistance = value.DeclineResistance,
                RetirementResistance = value.RetirementResistance,
                TrainingFocus = (int)value.TrainingFocus
            };
            public PlayerDevelopmentProfile Restore()
            {
                Validate();
                return PlayerDevelopmentProfile.Restore(Pace, Shooting, Passing, Technique,
                    Defending, Physical, Stamina, DevelopmentRate, PeakAge,
                    DeclineResistance, RetirementResistance, (PlayerTrainingFocus)TrainingFocus);
            }
            public void Validate() { RestoreValidationOnly(); }
            private void RestoreValidationOnly()
            {
                int[] values = { Pace, Shooting, Passing, Technique, Defending, Physical, Stamina };
                foreach (int value in values)
                    if (value < 1 || value > 100) throw new FormatException("Player potential is outside the valid range.");
                if (DevelopmentRate < 1 || DevelopmentRate > 200 || PeakAge < 16 || PeakAge > 45 ||
                    DeclineResistance < 1 || DeclineResistance > 200 ||
                    RetirementResistance < 1 || RetirementResistance > 100 || TrainingFocus < 0 || TrainingFocus > 48)
                    throw new FormatException("Player development profile is invalid.");
            }
        }

        [Serializable]
        public sealed class DevelopmentHistoryData
        {
            public int SeasonNumber, PreviousAge, NewAge, PreviousOverallRating, NewOverallRating, TrainingFocus;
            public AttributeData PreviousAttributes, NewAttributes;
            public MentalData PreviousMentalAttributes, NewMentalAttributes;

            public static DevelopmentHistoryData Capture(PlayerDevelopmentRecord value) => new DevelopmentHistoryData
            {
                SeasonNumber = value.SeasonNumber,
                PreviousAge = value.PreviousAge,
                NewAge = value.NewAge,
                PreviousOverallRating = value.PreviousOverallRating,
                NewOverallRating = value.NewOverallRating,
                TrainingFocus = (int)value.TrainingFocus,
                PreviousAttributes = AttributeData.Capture(value.PreviousAttributes),
                NewAttributes = AttributeData.Capture(value.NewAttributes),
                PreviousMentalAttributes = value.PreviousMentalAttributes == null ? null : MentalData.Capture(value.PreviousMentalAttributes),
                NewMentalAttributes = value.NewMentalAttributes == null ? null : MentalData.Capture(value.NewMentalAttributes)
            };

            public void Validate()
            {
                if (SeasonNumber < 1 || PreviousAge < 12 || PreviousAge > 44 ||
                    NewAge != PreviousAge + 1 || PreviousOverallRating < 1 ||
                    PreviousOverallRating > 100 || NewOverallRating < 1 ||
                    NewOverallRating > 100 || TrainingFocus < 0 || TrainingFocus > 48 ||
                    PreviousAttributes == null || NewAttributes == null ||
                    ((PreviousMentalAttributes == null) != (NewMentalAttributes == null)))
                    throw new FormatException("Player development history record is invalid.");
                PreviousAttributes.Validate();
                NewAttributes.Validate();
                PreviousMentalAttributes?.Validate();
                NewMentalAttributes?.Validate();
            }

            public PlayerDevelopmentRecord Restore()
            {
                Validate();
                return new PlayerDevelopmentRecord(SeasonNumber, PreviousAge, NewAge,
                    PreviousOverallRating, NewOverallRating, (PlayerTrainingFocus)TrainingFocus,
                    PreviousAttributes.Restore(), NewAttributes.Restore(),
                    PreviousMentalAttributes?.Restore(), NewMentalAttributes?.Restore());
            }
        }

        [Serializable]
        public sealed class ConditionData
        {
            public int Fitness, Morale, MatchSharpness, InjuryDaysRemaining, ReturnToPlayDaysRemaining, MatchesPlayed, MinutesPlayed;
            public string LastMatchDate;
            // Optional for compatibility with career saves created before appearance tracking.
            public string LastAppearanceDate;
            public static ConditionData Capture(PlayerCondition value) => new ConditionData
            {
                Fitness = value.Fitness, Morale = value.Morale,
                MatchSharpness = value.MatchSharpness, InjuryDaysRemaining = value.InjuryDaysRemaining,
                ReturnToPlayDaysRemaining = value.ReturnToPlayDaysRemaining,
                MatchesPlayed = value.MatchesPlayed, MinutesPlayed = value.MinutesPlayed,
                LastMatchDate = value.LastMatchDate.ToString("O", CultureInfo.InvariantCulture),
                LastAppearanceDate = value.LastAppearanceDate.ToString("O", CultureInfo.InvariantCulture)
            };
            public PlayerCondition Restore()
            {
                Validate();
                DateTime date = DateTime.Parse(LastMatchDate, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
                DateTime? appearanceDate = string.IsNullOrWhiteSpace(LastAppearanceDate)
                    ? (DateTime?)null
                    : DateTime.Parse(LastAppearanceDate, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
                return PlayerCondition.Restore(Fitness, Morale, MatchSharpness,
                    InjuryDaysRemaining, MatchesPlayed, MinutesPlayed, date,
                    ReturnToPlayDaysRemaining, appearanceDate);
            }
            public void Validate()
            {
                if (Fitness < 0 || Fitness > 100 || Morale < 0 || Morale > 100 ||
                    MatchSharpness < 0 || MatchSharpness > 100 || InjuryDaysRemaining < 0 ||
                    ReturnToPlayDaysRemaining < 0 || ReturnToPlayDaysRemaining > 4 ||
                    (InjuryDaysRemaining > 0 && ReturnToPlayDaysRemaining > 0) || MatchesPlayed < 0 || MinutesPlayed < 0)
                    throw new FormatException("Player condition values are invalid.");
                DateTime parsed;
                if (!DateTime.TryParse(LastMatchDate, CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out parsed))
                    throw new FormatException("Player condition date is invalid.");
                if (!string.IsNullOrWhiteSpace(LastAppearanceDate))
                {
                    DateTime appearance;
                    if (!DateTime.TryParse(LastAppearanceDate, CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind, out appearance) || appearance.Date > parsed.Date)
                        throw new FormatException("Player last appearance date is invalid.");
                }
            }
        }

        [Serializable]
        public sealed class ContractData
        {
            public string StartDate, EndDate;
            public long WeeklyWage;
            public static ContractData Capture(PlayerContract value) => new ContractData
            {
                StartDate = value.StartDate.ToString("O", CultureInfo.InvariantCulture),
                EndDate = value.EndDate.ToString("O", CultureInfo.InvariantCulture),
                WeeklyWage = value.WeeklyWage
            };
            public PlayerContract Restore()
            {
                Validate();
                return new PlayerContract(
                    DateTime.Parse(StartDate, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                    DateTime.Parse(EndDate, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                    WeeklyWage);
            }
            public void Validate()
            {
                DateTime start, end;
                if (WeeklyWage < 0 ||
                    !DateTime.TryParse(StartDate, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out start) ||
                    !DateTime.TryParse(EndDate, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out end) ||
                    end.Date <= start.Date)
                    throw new FormatException("Player contract data is invalid.");
            }
        }

        [Serializable]
        public sealed class SeasonData
        {
            public int SeasonNumber, MatchesPlayed, MinutesPlayed, Goals, Assists;
            public int YellowCards, RedCards, Saves, CleanSheets, Shots, KeyPasses, Tackles;
            public string TotalRating;
            public static SeasonData Capture(PlayerSeasonStatistics value) => new SeasonData
            {
                SeasonNumber = value.SeasonNumber, MatchesPlayed = value.MatchesPlayed,
                MinutesPlayed = value.MinutesPlayed, Goals = value.Goals, Assists = value.Assists,
                YellowCards = value.YellowCards, RedCards = value.RedCards, Saves = value.Saves,
                CleanSheets = value.CleanSheets, Shots = value.Shots,
                KeyPasses = value.KeyPasses, Tackles = value.Tackles,
                TotalRating = value.TotalRating.ToString(CultureInfo.InvariantCulture)
            };
        }


        [Serializable]
        public sealed class MatchData
        {
            public int SeasonNumber, MinutesPlayed, Goals, Assists;
            public int YellowCards, RedCards, Saves, Shots, KeyPasses, Tackles;
            public bool CleanSheet;
            public string Rating;

            public static MatchData Capture(PlayerCareerMatchRecord value)
            {
                PlayerMatchContribution contribution = value.Contribution;
                return new MatchData
                {
                    SeasonNumber = value.SeasonNumber,
                    MinutesPlayed = contribution.MinutesPlayed,
                    Goals = contribution.Goals,
                    Assists = contribution.Assists,
                    YellowCards = contribution.YellowCards,
                    RedCards = contribution.RedCards,
                    Saves = contribution.Saves, Shots = contribution.Shots,
                    KeyPasses = contribution.KeyPasses, Tackles = contribution.Tackles,
                    CleanSheet = contribution.CleanSheet,
                    Rating = contribution.Rating.ToString(CultureInfo.InvariantCulture)
                };
            }

            public void Validate()
            {
                decimal rating;
                if (MinutesPlayed < 1 || MinutesPlayed > 130 || Goals < 0 || Assists < 0 ||
                    YellowCards < 0 || YellowCards > 2 || RedCards < 0 || RedCards > 1 ||
                    Saves < 0 || Shots < 0 || KeyPasses < 0 || Tackles < 0 || !decimal.TryParse(Rating, NumberStyles.Number,
                        CultureInfo.InvariantCulture, out rating) || rating < 1m || rating > 10m)
                    throw new FormatException("Player snapshot contains an invalid match record.");
            }

            public PlayerMatchContribution Restore()
            {
                Validate();
                return new PlayerMatchContribution(MinutesPlayed, Goals, Assists,
                    YellowCards, RedCards, CleanSheet,
                    decimal.Parse(Rating, CultureInfo.InvariantCulture), Saves, Shots, KeyPasses, Tackles);
            }
        }

        [Serializable]
        public sealed class TransferData
        {
            public string Date, FromClubId, ToClubId;
            public long Fee, WeeklyWage, AddOnBonus;
            public int SellOnPercentage;
            public static TransferData Capture(PlayerTransferRecord value) => new TransferData
            {
                Date = value.Date.ToString("O", CultureInfo.InvariantCulture),
                FromClubId = value.FromClubId, ToClubId = value.ToClubId,
                Fee = value.Fee, WeeklyWage = value.WeeklyWage,
                SellOnPercentage = value.SellOnPercentage, AddOnBonus = value.AddOnBonus
            };
            public void Validate()
            {
                DateTime parsedDate;
                if (!DateTime.TryParse(Date, CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out parsedDate) ||
                    (string.IsNullOrWhiteSpace(FromClubId) && string.IsNullOrWhiteSpace(ToClubId)) ||
                    Fee < 0 || WeeklyWage < 0 || SellOnPercentage < 0 ||
                    SellOnPercentage > 100 || AddOnBonus < 0)
                    throw new FormatException("Player transfer record is invalid.");
            }
            public PlayerTransferRecord Restore()
            {
                Validate();
                DateTime date = DateTime.Parse(Date, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
                return new PlayerTransferRecord(date, FromClubId, ToClubId, Fee,
                    WeeklyWage, SellOnPercentage, AddOnBonus);
            }
        }
    }
}
