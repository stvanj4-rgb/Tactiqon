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
        public static ClubDailyReport ProcessDay(Club club, DateTime date, int trainingLoad, int medicalQuality)
        {
            if (club == null) throw new ArgumentNullException(nameof(club));
            if (trainingLoad < 0 || trainingLoad > 100) throw new ArgumentOutOfRangeException(nameof(trainingLoad));
            if (medicalQuality < 1 || medicalQuality > 100) throw new ArgumentOutOfRangeException(nameof(medicalQuality));

            int processed = 0;
            int injured = 0;
            int recovered = 0;
            ClubStaffMember physio = club.Staff.Best(StaffRole.Physio);
            ClubStaffMember fitnessCoach = club.Staff.Best(StaffRole.FitnessCoach);
            int staffMedicalBonus = physio == null ? 0 : Math.Max(0, physio.Quality - 50) / 5;
            int fitnessRecoveryBonus = fitnessCoach == null ? 0 : Math.Max(0, fitnessCoach.Quality - 50) / 10;
            int effectiveMedicalQuality = Math.Min(100, medicalQuality + staffMedicalBonus + fitnessRecoveryBonus);
            foreach (Player player in club.Squads.GetAllPlayers())
            {
                bool wasInjured = player.Condition.IsInjured;
                PlayerConditionEngine.RecoverDay(player, wasInjured ? Math.Min(trainingLoad, 20) : trainingLoad, effectiveMedicalQuality);
                processed++;
                if (player.Condition.IsInjured) injured++;
                else if (wasInjured) recovered++;
            }

            club.Dynamics.RecalculateChemistry(club.Squads.GetAllPlayers());
            return new ClubDailyReport(club.Id, date.Date, processed, injured, recovered,
                club.Dynamics.TeamMorale, club.Dynamics.Chemistry);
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