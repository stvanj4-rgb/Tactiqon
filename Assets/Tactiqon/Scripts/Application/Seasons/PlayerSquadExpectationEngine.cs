using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Players;

namespace Tactiqon.Application.Seasons
{
    public enum PlayerSquadRole
    {
        KeyPlayer,
        FirstTeam,
        Rotation,
        Backup,
        Prospect
    }

    /// <summary>A season-end comparison between a player's squad standing and actual use.</summary>
    public sealed class PlayerSquadExpectationAssessment
    {
        public PlayerSquadRole Role { get; }
        public int ExpectedSeasonMinutes { get; }
        public int ActualSeasonMinutes { get; }
        public int MoraleAdjustment { get; }
        public string Reason { get; }

        internal PlayerSquadExpectationAssessment(PlayerSquadRole role,
            int expectedSeasonMinutes, int actualSeasonMinutes,
            int moraleAdjustment, string reason)
        {
            Role = role;
            ExpectedSeasonMinutes = expectedSeasonMinutes;
            ActualSeasonMinutes = actualSeasonMinutes;
            MoraleAdjustment = moraleAdjustment;
            Reason = reason;
        }
    }

    /// <summary>
    /// Derives squad standing from team membership and first-team quality ranking,
    /// then reviews recorded season minutes. Roles are derived rather than stored,
    /// so transfers, promotions and squad changes cannot leave stale role data behind.
    /// </summary>
    public static class PlayerSquadExpectationEngine
    {
        public static PlayerSquadExpectationAssessment Evaluate(Club club,
            Player player, ClubTeamType team, int seasonNumber)
        {
            if (club == null) throw new ArgumentNullException(nameof(club));
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (seasonNumber < 1) throw new ArgumentOutOfRangeException(nameof(seasonNumber));
            if (!club.Squads.TryGetTeam(player.Id, out ClubTeamType registeredTeam) ||
                registeredTeam != team)
                throw new InvalidOperationException("The player must belong to the supplied club squad.");

            PlayerSquadRole role = DetermineRole(club, player, team);
            int expected = ExpectedMinutes(role);
            int actual = player.CareerHistory.TryGetSeason(seasonNumber,
                out PlayerSeasonStatistics statistics) ? statistics.MinutesPlayed : 0;

            if (expected == 0)
                return new PlayerSquadExpectationAssessment(role, 0, actual, 0,
                    "Development players are assessed by their development pathway, not senior minutes.");

            int percentage = actual * 100 / expected;
            int adjustment;
            string reason;
            if (percentage < 25)
            {
                adjustment = -5;
                reason = "Season involvement was far below the player's squad standing.";
            }
            else if (percentage < 50)
            {
                adjustment = -3;
                reason = "Season involvement did not meet the player's squad expectations.";
            }
            else if (percentage < 75)
            {
                adjustment = -1;
                reason = "The player received fewer minutes than expected.";
            }
            else if (percentage <= 125)
            {
                adjustment = 1;
                reason = "The player's season involvement broadly matched expectations.";
            }
            else
            {
                adjustment = 2;
                reason = "The player received strong involvement relative to squad standing.";
            }

            return new PlayerSquadExpectationAssessment(role, expected, actual,
                adjustment, reason);
        }

        private static PlayerSquadRole DetermineRole(Club club, Player player, ClubTeamType team)
        {
            if (team != ClubTeamType.FirstTeam)
                return player.Age <= 21 || team == ClubTeamType.U19 || team == ClubTeamType.U15
                    ? PlayerSquadRole.Prospect : PlayerSquadRole.Rotation;

            List<Player> ranked = club.Squads.GetPlayers(ClubTeamType.FirstTeam)
                .OrderByDescending(item => item.OverallRating)
                .ThenBy(item => item.Id, StringComparer.Ordinal).ToList();
            int rank = ranked.FindIndex(item => item.Id == player.Id);
            if (rank < 2) return PlayerSquadRole.KeyPlayer;
            if (rank < 8) return PlayerSquadRole.FirstTeam;
            if (rank < 16) return PlayerSquadRole.Rotation;
            return PlayerSquadRole.Backup;
        }

        private static int ExpectedMinutes(PlayerSquadRole role)
        {
            switch (role)
            {
                case PlayerSquadRole.KeyPlayer: return 2400;
                case PlayerSquadRole.FirstTeam: return 1650;
                case PlayerSquadRole.Rotation: return 900;
                case PlayerSquadRole.Backup: return 360;
                default: return 0;
            }
        }
    }
}
