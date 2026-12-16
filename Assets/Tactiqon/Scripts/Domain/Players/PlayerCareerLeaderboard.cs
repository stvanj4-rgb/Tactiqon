using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain;

namespace Tactiqon.Domain.Players
{
    /// <summary>
    /// Builds all-time player rankings from season records. Active players, free agents
    /// and retired players share one historical ranking pool.
    /// </summary>
    public static class PlayerCareerLeaderboard
    {
        public static IReadOnlyList<PlayerCareerRankingEntry> GetTopScorers(
            GeneratedFootballWorld world, int limit = 10) =>
            GetTopScorers(GetWorldPlayers(world), limit);

        public static IReadOnlyList<PlayerCareerRankingEntry> GetTopScorers(
            IEnumerable<Player> players, int limit = 10) =>
            Rank(players, player => player.CareerHistory.Goals, limit);

        public static IReadOnlyList<PlayerCareerRankingEntry> GetTopAssists(
            GeneratedFootballWorld world, int limit = 10) =>
            GetTopAssists(GetWorldPlayers(world), limit);

        public static IReadOnlyList<PlayerCareerRankingEntry> GetTopAssists(
            IEnumerable<Player> players, int limit = 10) =>
            Rank(players, player => player.CareerHistory.Assists, limit);

        public static IReadOnlyList<PlayerCareerRankingEntry> GetTopAppearances(
            GeneratedFootballWorld world, int limit = 10) =>
            GetTopAppearances(GetWorldPlayers(world), limit);

        public static IReadOnlyList<PlayerCareerRankingEntry> GetTopAppearances(
            IEnumerable<Player> players, int limit = 10) =>
            Rank(players, player => player.CareerHistory.MatchesPlayed, limit);

        public static IReadOnlyList<PlayerCareerRankingEntry> GetTopGoalkeepersBySaves(
            GeneratedFootballWorld world, int limit = 10) =>
            GetTopGoalkeepersBySaves(GetWorldPlayers(world), limit);

        public static IReadOnlyList<PlayerCareerRankingEntry> GetTopGoalkeepersBySaves(
            IEnumerable<Player> players, int limit = 10) =>
            Rank(players, player => player.CareerHistory.Saves, limit, IsGoalkeeper);

        public static IReadOnlyList<PlayerCareerRankingEntry> GetTopGoalkeepersByCleanSheets(
            GeneratedFootballWorld world, int limit = 10) =>
            GetTopGoalkeepersByCleanSheets(GetWorldPlayers(world), limit);

        public static IReadOnlyList<PlayerCareerRankingEntry> GetTopGoalkeepersByCleanSheets(
            IEnumerable<Player> players, int limit = 10) =>
            Rank(players, player => player.CareerHistory.CleanSheets, limit, IsGoalkeeper);

        public static IReadOnlyList<PlayerCareerRankingEntry> GetTopShots(
            GeneratedFootballWorld world, int limit = 10) =>
            GetTopShots(GetWorldPlayers(world), limit);

        public static IReadOnlyList<PlayerCareerRankingEntry> GetTopShots(
            IEnumerable<Player> players, int limit = 10) =>
            Rank(players, player => player.CareerHistory.Shots, limit);

        public static IReadOnlyList<PlayerCareerRankingEntry> GetTopKeyPasses(
            GeneratedFootballWorld world, int limit = 10) =>
            GetTopKeyPasses(GetWorldPlayers(world), limit);

        public static IReadOnlyList<PlayerCareerRankingEntry> GetTopKeyPasses(
            IEnumerable<Player> players, int limit = 10) =>
            Rank(players, player => player.CareerHistory.KeyPasses, limit);

        public static IReadOnlyList<PlayerCareerRankingEntry> GetTopTackles(
            GeneratedFootballWorld world, int limit = 10) =>
            GetTopTackles(GetWorldPlayers(world), limit);

        public static IReadOnlyList<PlayerCareerRankingEntry> GetTopTackles(
            IEnumerable<Player> players, int limit = 10) =>
            Rank(players, player => player.CareerHistory.Tackles, limit, IsOutfieldPlayer);

        public static IReadOnlyList<PlayerCareerRankingEntry> GetTopRatedPlayers(
            GeneratedFootballWorld world, int limit = 10, int minimumAppearances = 10) =>
            GetTopRatedPlayers(GetWorldPlayers(world), limit, minimumAppearances);

        public static IReadOnlyList<PlayerCareerRankingEntry> GetTopRatedPlayers(
            IEnumerable<Player> players, int limit = 10, int minimumAppearances = 10)
        {
            ValidateLimit(limit);
            if (minimumAppearances < 1)
                throw new ArgumentOutOfRangeException(nameof(minimumAppearances));
            return GetPlayers(players)
                .Where(player => player.CareerHistory.MatchesPlayed >= minimumAppearances)
                .OrderByDescending(player => player.CareerHistory.AverageRating)
                .ThenByDescending(player => player.CareerHistory.MatchesPlayed)
                .ThenBy(player => player.FullName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(player => player.Id, StringComparer.Ordinal)
                .Take(limit)
                .Select(player => new PlayerCareerRankingEntry(player,
                    player.CareerHistory.AverageRating, player.CareerHistory.MatchesPlayed))
                .ToList().AsReadOnly();
        }

        private static IReadOnlyList<PlayerCareerRankingEntry> Rank(
            IEnumerable<Player> players, Func<Player, decimal> metric, int limit,
            Func<Player, bool> filter = null)
        {
            ValidateLimit(limit);
            IEnumerable<Player> eligible = GetPlayers(players);
            if (filter != null) eligible = eligible.Where(filter);
            return eligible
                .Select(player => new { Player = player, Value = metric(player) })
                .Where(item => item.Value > 0)
                .OrderByDescending(item => item.Value)
                .ThenByDescending(item => item.Player.CareerHistory.AverageRating)
                .ThenBy(item => item.Player.FullName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(item => item.Player.Id, StringComparer.Ordinal)
                .Take(limit)
                .Select(item => new PlayerCareerRankingEntry(item.Player,
                    item.Value, item.Player.CareerHistory.AverageRating))
                .ToList().AsReadOnly();
        }

        private static IEnumerable<Player> GetWorldPlayers(GeneratedFootballWorld world)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            return world.Players.Values.Concat(world.RetiredPlayers.Values);
        }

        private static List<Player> GetPlayers(IEnumerable<Player> players)
        {
            if (players == null) throw new ArgumentNullException(nameof(players));
            var result = new List<Player>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (Player player in players)
            {
                if (player == null) throw new ArgumentException("Career ranking input cannot contain null players.", nameof(players));
                if (!ids.Add(player.Id))
                    throw new ArgumentException("Career ranking input contains duplicate player IDs.", nameof(players));
                result.Add(player);
            }
            return result;
        }

        private static bool IsGoalkeeper(Player player) =>
            string.Equals(player.PrimaryPosition, "Goalkeeper", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(player.PrimaryPosition, "GK", StringComparison.OrdinalIgnoreCase);

        private static bool IsOutfieldPlayer(Player player) => !IsGoalkeeper(player);

        private static void ValidateLimit(int limit)
        {
            if (limit < 1 || limit > 100)
                throw new ArgumentOutOfRangeException(nameof(limit));
        }
    }

    /// <summary>One player's position in an all-time career ranking.</summary>
    public sealed class PlayerCareerRankingEntry
    {
        public Player Player { get; }
        public string PlayerId => Player.Id;
        public string PlayerName => Player.FullName;
        public decimal Value { get; }
        public decimal AverageRating { get; }

        internal PlayerCareerRankingEntry(Player player, decimal value, decimal averageRating)
        {
            Player = player ?? throw new ArgumentNullException(nameof(player));
            if (value < 0) throw new ArgumentOutOfRangeException(nameof(value));
            Value = value;
            AverageRating = averageRating;
        }
    }
}
