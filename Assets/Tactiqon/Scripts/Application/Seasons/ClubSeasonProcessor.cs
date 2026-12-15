using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Players;
using Tactiqon.Simulation.Players;

namespace Tactiqon.Application.Seasons
{
    /// <summary>Runs development, retirement, age-group progression and annual youth intake for one club.</summary>
    public static class ClubSeasonProcessor
    {
        public static ClubSeasonReport Process(Club club, int seasonNumber, int seed,
            IReadOnlyDictionary<string, PlayerSeasonUsage> usageByPlayer = null,
            HashSet<string> usedPlayerNames = null)
        {
            if (club == null) throw new ArgumentNullException(nameof(club));
            if (seasonNumber < 1) throw new ArgumentOutOfRangeException(nameof(seasonNumber));

            var retired = new List<Player>();
            var releasedPlayers = new List<Player>();
            int developed = 0;
            int promoted = 0;
            int released = 0;
            var playerExpectations = new List<PlayerSquadExpectationAssessment>();
            List<Player> rosterSnapshot = club.Squads.GetAllPlayers().ToList();

            foreach (Player player in rosterSnapshot)
            {
                if (!player.IsActive) continue;
                ClubTeamType team;
                if (!club.Squads.TryGetTeam(player.Id, out team)) continue;

                // The exceptional upper career age is handled before attempting another age-up.
                if (player.Age >= 45)
                {
                    player.Retire();
                    club.Squads.RemovePlayer(player.Id);
                    retired.Add(player);
                    continue;
                }

                PlayerSeasonUsage usage;
                if (usageByPlayer != null && usageByPlayer.TryGetValue(player.Id, out usage))
                {
                    // Explicit user/competition usage overrides the AI baseline.
                }
                else
                {
                    usage = DefaultUsage(team, player, seasonNumber);
                }

                PlayerSquadExpectationAssessment expectation =
                    PlayerSquadExpectationEngine.Evaluate(club, player, team, seasonNumber);
                playerExpectations.Add(expectation);
                if (expectation.MoraleAdjustment != 0)
                    player.Condition.AdjustMorale(expectation.MoraleAdjustment);

                int previousAge = player.Age;
                int previousOverallRating = player.OverallRating;
                PlayerAttributes previousAttributes = player.Attributes;
                PlayerMentalAttributes previousMentalAttributes = player.MentalAttributes.Clone();
                PlayerTrainingFocus trainingFocus = player.DevelopmentProfile.TrainingFocus;
                int effectiveTrainingQuality = CalculateEffectiveTrainingQuality(
                    usage.TrainingQuality, club, player);
                decimal averageRating = 0m;
                int appearances = 0;
                if (player.CareerHistory.TryGetSeason(seasonNumber, out PlayerSeasonStatistics seasonStatistics))
                {
                    averageRating = seasonStatistics.AverageRating;
                    appearances = seasonStatistics.MatchesPlayed;
                }
                PlayerDevelopmentEngine.AdvanceSeason(player, usage.MinutesPlayed,
                    effectiveTrainingQuality, averageRating, appearances);
                player.RecordSeasonDevelopment(seasonNumber, previousAge, previousOverallRating,
                    trainingFocus, previousAttributes, previousMentalAttributes);
                developed++;

                if (PlayerRetirementEngine.ShouldRetire(player, seasonNumber))
                {
                    player.Retire();
                    club.Squads.RemovePlayer(player.Id);
                    retired.Add(player);
                    continue;
                }

                if (AcademyProgressionPolicy.Apply(club, player, team))
                {
                    if (club.Squads.TryGetTeam(player.Id, out _))
                        promoted++;
                    else
                    {
                        released++;
                        releasedPlayers.Add(player);
                    }
                }
            }

            int cohortSeed = StableSeed(seed, club.Id, seasonNumber);
            IReadOnlyList<Player> cohort = AcademySeasonGenerator.GenerateCohort(club.Id, club.CountryId,
                seasonNumber, 6, cohortSeed, usedPlayerNames);
            var added = new List<Player>();
            foreach (Player youth in cohort)
            {
                ClubTeamType destination = youth.Age <= 15 ? ClubTeamType.U15 : ClubTeamType.U19;
                if (club.Squads.GetPlayers(destination).Count >= 25) continue;
                club.Squads.AddPlayer(destination, youth);
                added.Add(youth);
            }

            club.Staff.AdvanceSeason();

            return new ClubSeasonReport(club.Id, developed, promoted, released, retired,
                releasedPlayers, added, playerExpectations.AsReadOnly());
        }

        /// <summary>Returns the seasonal training bonus supplied by the club's coaching staff.</summary>
        public static int CalculateTrainingBonus(Club club, Player player)
        {
            if (club == null) throw new ArgumentNullException(nameof(club));
            if (player == null) throw new ArgumentNullException(nameof(player));

            int bonus = 0;
            ClubStaffMember headCoach = club.Staff.Best(StaffRole.HeadCoach);
            ClubStaffMember assistant = club.Staff.Best(StaffRole.AssistantCoach);
            ClubStaffMember fitnessCoach = club.Staff.Best(StaffRole.FitnessCoach);
            if (headCoach != null) bonus += Math.Max(0, headCoach.Quality - 50) / 5 + Math.Min(8, headCoach.ExperienceYears / 4);
            if (assistant != null) bonus += Math.Max(0, assistant.Quality - 50) / 12 + Math.Min(4, assistant.ExperienceYears / 5);
            if (fitnessCoach != null) bonus += Math.Max(0, fitnessCoach.Quality - 50) / 10 + Math.Min(4, fitnessCoach.ExperienceYears / 5);

            if (player.PrimaryPosition == "Goalkeeper")
            {
                ClubStaffMember goalkeeperCoach = club.Staff.Best(StaffRole.GoalkeepingCoach);
                if (goalkeeperCoach != null)
                    bonus += Math.Max(0, goalkeeperCoach.Quality - 50) / 6 + Math.Min(5, goalkeeperCoach.ExperienceYears / 4);
            }

            bonus += CalculateYouthCoachBonus(club, player);
            return bonus;
        }

        /// <summary>Returns the dedicated seasonal training bonus from the youth coach.</summary>
        public static int CalculateYouthCoachBonus(Club club, Player player)
        {
            if (club == null) throw new ArgumentNullException(nameof(club));
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (!club.Squads.TryGetTeam(player.Id, out ClubTeamType team) ||
                (team != ClubTeamType.U15 && team != ClubTeamType.U19))
                return 0;

            ClubStaffMember youthCoach = club.Staff.Best(StaffRole.YouthCoach);
            return youthCoach == null ? 0 :
                Math.Max(0, youthCoach.Quality - 50) / 5 +
                Math.Min(8, youthCoach.ExperienceYears / 3);
        }

        /// <summary>
        /// Combines the supplied base training quality with the club's coaching staff.
        /// Staff bonuses may raise effective quality above the normal 100-point base
        /// scale; the development engine supports the full resulting 150-point range.
        /// </summary>
        public static int CalculateEffectiveTrainingQuality(int baseTrainingQuality, Club club, Player player)
        {
            if (baseTrainingQuality < 1 || baseTrainingQuality > 100)
                throw new ArgumentOutOfRangeException(nameof(baseTrainingQuality));
            return Math.Min(150, baseTrainingQuality + CalculateTrainingBonus(club, player));
        }

        private static PlayerSeasonUsage DefaultUsage(ClubTeamType team, Player player, int seasonNumber)
        {
            switch (team)
            {
                case ClubTeamType.FirstTeam: return RecordedUsage(player, seasonNumber, 68);
                case ClubTeamType.BTeam: return RecordedUsage(player, seasonNumber, 70);
                case ClubTeamType.U19: return RecordedUsage(player, seasonNumber, 74);
                case ClubTeamType.U15: return RecordedUsage(player, seasonNumber, 72);
                default: return RecordedUsage(player, seasonNumber, 72);
            }
        }

        private static PlayerSeasonUsage RecordedUsage(Player player, int seasonNumber,
            int trainingQuality)
        {
            // Match exposure must come from this season's recorded career statistics for
            // every squad level. Missing or empty records mean zero match minutes,
            // never a fabricated senior or youth appearance estimate.
            int recordedMinutes = player.CareerHistory.TryGetSeason(seasonNumber,
                out PlayerSeasonStatistics statistics) ? statistics.MinutesPlayed : 0;
            return new PlayerSeasonUsage(recordedMinutes, trainingQuality);
        }

        private static int StableSeed(int seed, string clubId, int seasonNumber)
        {
            unchecked
            {
                int hash = seed;
                for (int i = 0; i < clubId.Length; i++) hash = hash * 31 + clubId[i];
                hash = hash * 31 + seasonNumber;
                return hash & 0x7fffffff;
            }
        }
    }
}