using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Players;
using Tactiqon.Simulation.Players;

namespace Tactiqon.Application.Seasons
{
    /// <summary>Runs one club's daily recovery, training and chemistry update.</summary>
    public static class ClubDailyProcessor
    {
        public static ClubDailyReport ProcessDay(Club club, DateTime date, int trainingLoad, int medicalQuality,
            bool recalculateChemistry = true)
        {
            if (club == null) throw new ArgumentNullException(nameof(club));
            if (trainingLoad < 0 || trainingLoad > 100) throw new ArgumentOutOfRangeException(nameof(trainingLoad));
            if (medicalQuality < 1 || medicalQuality > 100) throw new ArgumentOutOfRangeException(nameof(medicalQuality));

            IReadOnlyList<Player> squadPlayers = club.Squads.GetAllPlayers();
            int processed = 0;
            int injured = 0;
            int recovered = 0;
            ClubStaffMember physio = club.Staff.Best(StaffRole.Physio);
            ClubStaffMember fitnessCoach = club.Staff.Best(StaffRole.FitnessCoach);
            int injuryRecoveryBonus = physio == null ? 0 : Math.Max(0, physio.Quality - 50) / 25;
            int fitnessRecoveryBonus = fitnessCoach == null ? 0 : Math.Max(0, fitnessCoach.Quality - 50) / 25;
            int skippedFutureAppearance = 0;
            foreach (Player player in squadPlayers)
            {
                // A restored or deferred fixture can leave a player's recorded appearance
                // ahead of the current world-calendar cursor. Never apply recovery or
                // training retroactively; wait until the calendar reaches that appearance.
                if (player.Condition.LastAppearanceDate != DateTime.MinValue &&
                    date.Date < player.Condition.LastAppearanceDate.Date)
                {
                    skippedFutureAppearance++;
                    continue;
                }

                bool wasInjured = player.Condition.IsInjured;
                int individualLoad = CalculateIndividualTrainingLoad(player, trainingLoad, date);
                if (wasInjured || player.Condition.IsInRehabilitation)
                    individualLoad = Math.Min(individualLoad, 20);
                PlayerConditionEngine.RecoverDay(player, individualLoad,
                    medicalQuality, fitnessRecoveryBonus, injuryRecoveryBonus, date);
                processed++;
                if (player.Condition.IsInjured) injured++;
                else if (wasInjured) recovered++;
            }

            // Chemistry only needs to be refreshed after the complete calendar batch.
            // Recomputing it after every day in a seven-day advance repeats the same
            // relationship/leadership scans seven times before any match can use it.
            if (recalculateChemistry)
                club.Dynamics.RecalculateChemistry(squadPlayers);
            if (skippedFutureAppearance > 0)
                UnityEngine.Debug.LogWarning("[Tactiqon] Skipped daily training/recovery for " +
                    skippedFutureAppearance + " players at " + club.Name +
                    " because their last appearance is later than " + date.ToString("yyyy-MM-dd") + ".");
            return new ClubDailyReport(club.Id, date.Date, processed, injured, recovered,
                club.Dynamics.TeamMorale, club.Dynamics.Chemistry);
        }

        /// <summary>
        /// Adjusts the club's daily training load to the player's current physical
        /// readiness. Depleted players receive a lighter session; fit, high-stamina
        /// players can tolerate a slightly heavier one. Injured players are capped
        /// to rehabilitation load by the daily processor.
        /// </summary>
        public static int CalculateIndividualTrainingLoad(Player player, int baseTrainingLoad)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (baseTrainingLoad < 0 || baseTrainingLoad > 100)
                throw new ArgumentOutOfRangeException(nameof(baseTrainingLoad));
            return CalculateReadinessAdjustedTrainingLoad(player, baseTrainingLoad, 0);
        }

        /// <summary>
        /// Adjusts training load for physical readiness and the time elapsed since the
        /// player's last real appearance. Recent match exposure automatically shifts
        /// the next sessions toward recovery, even when current fitness has partly recovered.
        /// </summary>
        public static int CalculateIndividualTrainingLoad(Player player, int baseTrainingLoad,
            DateTime date)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (baseTrainingLoad < 0 || baseTrainingLoad > 100)
                throw new ArgumentOutOfRangeException(nameof(baseTrainingLoad));
            // A delayed calendar cursor or a restored match snapshot can leave an
            // appearance timestamp ahead of the day currently being processed.
            // Treat that day as a protected rest day instead of throwing and aborting
            // the entire world-calendar update.
            if (player.Condition.LastAppearanceDate != DateTime.MinValue &&
                date.Date < player.Condition.LastAppearanceDate.Date)
                return 0;

            int daysSinceAppearance = player.Condition.LastAppearanceDate == DateTime.MinValue
                ? int.MaxValue
                : (date.Date - player.Condition.LastAppearanceDate.Date).Days;
            // Professional teams still train between frequent fixtures. Keep these
            // as modest recovery-session reductions rather than full rest days.
            int congestionAdjustment = daysSinceAppearance <= 1 ? -8 :
                daysSinceAppearance == 2 ? -4 :
                daysSinceAppearance == 3 ? -2 :
                daysSinceAppearance == 4 ? -1 : 0;
            return CalculateReadinessAdjustedTrainingLoad(player, baseTrainingLoad,
                congestionAdjustment);
        }

        private static int CalculateReadinessAdjustedTrainingLoad(Player player,
            int baseTrainingLoad, int congestionAdjustment)
        {
            int adjustment = congestionAdjustment;
            int fitness = player.Condition.Fitness;
            if (fitness < 35) adjustment -= 25;
            else if (fitness < 55) adjustment -= 15;
            else if (fitness < 75) adjustment -= 5;
            else if (fitness < 85) adjustment -= 5;

            if (player.Attributes.Stamina >= 80) adjustment += 5;
            else if (player.Attributes.Stamina <= 40) adjustment -= 5;
            if (player.Age >= 34) adjustment -= 5;

            return Math.Max(0, Math.Min(100, baseTrainingLoad + adjustment));
        }

        /// <summary>Ranks eligible players for an AI-selected match squad; it never changes registrations.</summary>
        public static IReadOnlyList<Player> SelectBestAvailable(Club club, ClubTeamType team, int squadSize)
        {
            if (club == null) throw new ArgumentNullException(nameof(club));
            if (squadSize < 1 || squadSize > 25) throw new ArgumentOutOfRangeException(nameof(squadSize));
            if (team == ClubTeamType.BTeam && !club.Squads.IsBTeamUnlocked)
                throw new InvalidOperationException("The club does not have an active B-team.");

            return club.Squads.GetPlayers(team)
                .Where(player => player.IsActive && player.Condition.IsMatchFit)
                .OrderByDescending(SelectionScore)
                .ThenBy(player => player.Id, StringComparer.Ordinal)
                .Take(squadSize)
                .ToList()
                .AsReadOnly();
        }

        private static double SelectionScore(Player player)
        {
            PlayerAttributes a = player.Attributes;
            double ability = (a.Pace + a.Shooting + a.Passing + a.Technique +
                a.Defending + a.Physical + a.Stamina) / 7.0;
            return ability * 0.62 + player.Condition.Fitness * 0.18 +
                player.Condition.MatchSharpness * 0.12 + player.Condition.Morale * 0.08;
        }
    }
}