using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Players;

namespace Tactiqon.Application.Seasons
{
    public enum PlayerSquadRole { KeyPlayer, FirstTeamRegular, Rotation, Fringe }

    public sealed class PlayerSeasonSatisfactionResult
    {
        public string PlayerId { get; }
        public string PlayerName { get; }
        public ClubTeamType Team { get; }
        public PlayerSquadRole Role { get; }
        public int ExpectedAppearances { get; }
        public int ActualAppearances { get; }
        public int MoraleChange { get; }
        public string Assessment { get; }

        internal PlayerSeasonSatisfactionResult(Player player, ClubTeamType team,
            PlayerSquadRole role, int expected, int actual, int moraleChange, string assessment)
        {
            PlayerId = player.Id; PlayerName = player.FullName; Team = team; Role = role;
            ExpectedAppearances = expected; ActualAppearances = actual;
            MoraleChange = moraleChange; Assessment = assessment;
        }
    }

    /// <summary>Evaluates season-long playing time against each player's standing in the squad.</summary>
    public static class PlayerSeasonSatisfactionEngine
    {
        public static IReadOnlyList<PlayerSeasonSatisfactionResult> Evaluate(
            ClubSquadSystem squads, int seasonNumber)
        {
            if (squads == null) throw new ArgumentNullException(nameof(squads));
            if (seasonNumber < 1) throw new ArgumentOutOfRangeException(nameof(seasonNumber));
            var results = new List<PlayerSeasonSatisfactionResult>();
            EvaluateTeam(squads.GetPlayers(ClubTeamType.FirstTeam), ClubTeamType.FirstTeam, seasonNumber, results);
            if (squads.IsBTeamUnlocked)
                EvaluateTeam(squads.GetPlayers(ClubTeamType.BTeam), ClubTeamType.BTeam, seasonNumber, results);
            return results.AsReadOnly();
        }

        private static void EvaluateTeam(IReadOnlyList<Player> squad, ClubTeamType team,
            int seasonNumber, List<PlayerSeasonSatisfactionResult> results)
        {
            List<Player> ranked = squad.Where(player => player.IsActive)
                .OrderByDescending(player => player.OverallRating)
                .ThenBy(player => player.Id, StringComparer.Ordinal).ToList();
            int seasonMatches = ranked.Select(player =>
                player.CareerHistory.TryGetSeason(seasonNumber, out PlayerSeasonStatistics stats)
                    ? stats.MatchesPlayed : 0).DefaultIfEmpty(0).Max();
            if (seasonMatches == 0) return;

            for (int i = 0; i < ranked.Count; i++)
            {
                Player player = ranked[i];
                PlayerSeasonStatistics stats = player.CareerHistory.TryGetSeason(
                    seasonNumber, out PlayerSeasonStatistics recorded) ? recorded : null;
                int actual = stats == null ? 0 : stats.MatchesPlayed;
                PlayerSquadRole role = i == 0 ? PlayerSquadRole.KeyPlayer :
                    i < 11 ? PlayerSquadRole.FirstTeamRegular :
                    i < 18 ? PlayerSquadRole.Rotation : PlayerSquadRole.Fringe;
                double share = role == PlayerSquadRole.KeyPlayer ? 0.78 :
                    role == PlayerSquadRole.FirstTeamRegular ? 0.65 :
                    role == PlayerSquadRole.Rotation ? 0.38 : 0.16;
                int expected = Math.Max(1, (int)Math.Ceiling(seasonMatches * share));
                int change = CalculateMoraleChange(player, role, expected, actual,
                    stats == null ? 0m : stats.AverageRating);
                if (change != 0) player.Condition.AdjustMorale(change);
                string assessment = change > 0 ? "Playing time met or exceeded expectations." :
                    change < 0 ? "Playing time fell below the player's expected role." :
                    "Playing time was broadly in line with expectations.";
                results.Add(new PlayerSeasonSatisfactionResult(player, team, role,
                    expected, actual, change, assessment));
            }
        }

        private static int CalculateMoraleChange(Player player, PlayerSquadRole role,
            int expected, int actual, decimal averageRating)
        {
            double involvement = actual / (double)expected;
            int change = 0;
            if (role == PlayerSquadRole.KeyPlayer || role == PlayerSquadRole.FirstTeamRegular)
            {
                if (involvement < 0.45) change = -4;
                else if (involvement < 0.70) change = -2;
                else if (involvement >= 1.15) change = 1;
            }
            else if (role == PlayerSquadRole.Rotation)
            {
                if (involvement < 0.30) change = -2;
                else if (involvement >= 0.85) change = 2;
                else if (involvement >= 0.60) change = 1;
            }
            else if (involvement >= 0.85) change = 1;

            if (actual >= 5 && averageRating >= 7.5m) change++;
            else if (actual >= 5 && averageRating < 5.5m) change--;
            if (change < 0 && player.MentalAttributes.Ambition >= 80) change--;
            if (change < 0 && player.MentalAttributes.Loyalty >= 80) change++;
            return Math.Max(-5, Math.Min(3, change));
        }
    }
}