using System;
using System.Collections.Generic;
using System.Linq;

namespace Tactiqon.Domain.Players
{
    /// <summary>
    /// Stores season-by-season and lifetime statistics for one player.
    /// Historical seasons remain available after the player retires or changes clubs.
    /// </summary>
    public sealed class PlayerCareerHistory
    {
        private readonly SortedDictionary<int, PlayerSeasonStatistics> _seasons =
            new SortedDictionary<int, PlayerSeasonStatistics>();
        private readonly List<PlayerCareerMatchRecord> _matchRecords =
            new List<PlayerCareerMatchRecord>();

        public IReadOnlyCollection<PlayerSeasonStatistics> Seasons => _seasons.Values.ToList().AsReadOnly();
        public IReadOnlyList<PlayerCareerMatchRecord> MatchRecords => _matchRecords.AsReadOnly();
        /// <summary>Recency-weighted average rating across the player's last five actual appearances.</summary>
        public decimal RecentFormRating
        {
            get
            {
                if (_matchRecords.Count == 0) return 0m;
                PlayerCareerMatchRecord[] recent = _matchRecords.Skip(Math.Max(0, _matchRecords.Count - 5)).ToArray();
                decimal weightedTotal = 0m;
                int totalWeight = 0;
                for (int i = 0; i < recent.Length; i++)
                {
                    int weight = i + 1;
                    weightedTotal += recent[i].Contribution.Rating * weight;
                    totalWeight += weight;
                }
                return decimal.Round(weightedTotal / totalWeight, 2, MidpointRounding.AwayFromZero);
            }
        }
        public int RecentFormMatchCount => Math.Min(5, _matchRecords.Count);

        public int MatchesPlayed => _seasons.Values.Sum(season => season.MatchesPlayed);
        public int MinutesPlayed => _seasons.Values.Sum(season => season.MinutesPlayed);
        public int Goals => _seasons.Values.Sum(season => season.Goals);
        public int Assists => _seasons.Values.Sum(season => season.Assists);
        public int YellowCards => _seasons.Values.Sum(season => season.YellowCards);
        public int RedCards => _seasons.Values.Sum(season => season.RedCards);
        public int Saves => _seasons.Values.Sum(season => season.Saves);
        public int Shots => _seasons.Values.Sum(season => season.Shots);
        public int KeyPasses => _seasons.Values.Sum(season => season.KeyPasses);
        public int Tackles => _seasons.Values.Sum(season => season.Tackles);
        public int CleanSheets => _seasons.Values.Sum(season => season.CleanSheets);
        public decimal AverageRating
        {
            get
            {
                int appearances = MatchesPlayed;
                if (appearances == 0) return 0m;
                decimal total = _seasons.Values.Sum(season => season.TotalRating);
                return decimal.Round(total / appearances, 2, MidpointRounding.AwayFromZero);
            }
        }

        public void RecordMatch(int seasonNumber, PlayerMatchContribution contribution)
        {
            if (seasonNumber < 1) throw new ArgumentOutOfRangeException(nameof(seasonNumber));
            if (contribution == null) throw new ArgumentNullException(nameof(contribution));

            if (!_seasons.TryGetValue(seasonNumber, out PlayerSeasonStatistics season))
            {
                season = new PlayerSeasonStatistics(seasonNumber);
                _seasons.Add(seasonNumber, season);
            }

            if (contribution.MinutesPlayed == 0) return;
            season.Record(contribution);
            _matchRecords.Add(new PlayerCareerMatchRecord(seasonNumber, contribution));
        }

        internal void RestoreMatchRecord(int seasonNumber, PlayerMatchContribution contribution)
        {
            if (seasonNumber < 1) throw new ArgumentOutOfRangeException(nameof(seasonNumber));
            if (contribution == null) throw new ArgumentNullException(nameof(contribution));
            if (contribution.MinutesPlayed == 0)
                throw new FormatException("A saved player match record must contain playing time.");
            if (!_seasons.ContainsKey(seasonNumber))
                throw new FormatException("A saved player match record references an unknown season.");
            _matchRecords.Add(new PlayerCareerMatchRecord(seasonNumber, contribution));
        }

        public bool TryGetSeason(int seasonNumber, out PlayerSeasonStatistics statistics)
        {
            return _seasons.TryGetValue(seasonNumber, out statistics);
        }

        internal void RestoreSeason(int seasonNumber, int matchesPlayed, int minutesPlayed,
            int goals, int assists, int yellowCards, int redCards, int saves, int cleanSheets,
            decimal totalRating, int shots = 0, int keyPasses = 0, int tackles = 0)
        {
            if (seasonNumber < 1) throw new ArgumentOutOfRangeException(nameof(seasonNumber));
            if (_seasons.ContainsKey(seasonNumber))
                throw new InvalidOperationException("Season statistics already exist.");
            if (matchesPlayed < 0 || minutesPlayed < 0 || goals < 0 || assists < 0 ||
                yellowCards < 0 || redCards < 0 || saves < 0 || cleanSheets < 0 || shots < 0 || keyPasses < 0 || tackles < 0 ||
                cleanSheets > matchesPlayed || totalRating < 0m || totalRating > matchesPlayed * 10m)
                throw new ArgumentOutOfRangeException(nameof(matchesPlayed));
            _seasons.Add(seasonNumber, PlayerSeasonStatistics.Restore(seasonNumber,
                matchesPlayed, minutesPlayed, goals, assists, yellowCards, redCards,
                saves, cleanSheets, totalRating, shots, keyPasses, tackles));
        }
    }


    /// <summary>One preserved appearance in a player's career, including its individual rating.</summary>
    public sealed class PlayerCareerMatchRecord
    {
        public int SeasonNumber { get; }
        public PlayerMatchContribution Contribution { get; }

        internal PlayerCareerMatchRecord(int seasonNumber, PlayerMatchContribution contribution)
        {
            SeasonNumber = seasonNumber;
            Contribution = contribution ?? throw new ArgumentNullException(nameof(contribution));
        }
    }

    /// <summary>Statistics accumulated during one season.</summary>
    public sealed class PlayerSeasonStatistics
    {
        public int SeasonNumber { get; }
        public int MatchesPlayed { get; private set; }
        public int MinutesPlayed { get; private set; }
        public int Goals { get; private set; }
        public int Assists { get; private set; }
        public int YellowCards { get; private set; }
        public int RedCards { get; private set; }
        public int Saves { get; private set; }
        public int Shots { get; private set; }
        public int KeyPasses { get; private set; }
        public int Tackles { get; private set; }
        public int CleanSheets { get; private set; }
        public decimal TotalRating { get; private set; }
        public decimal AverageRating => MatchesPlayed == 0
            ? 0m
            : decimal.Round(TotalRating / MatchesPlayed, 2, MidpointRounding.AwayFromZero);

        internal PlayerSeasonStatistics(int seasonNumber)
        {
            SeasonNumber = seasonNumber;
        }

        internal static PlayerSeasonStatistics Restore(int seasonNumber, int matchesPlayed,
            int minutesPlayed, int goals, int assists, int yellowCards, int redCards,
            int saves, int cleanSheets, decimal totalRating, int shots = 0, int keyPasses = 0, int tackles = 0)
        {
            return new PlayerSeasonStatistics(seasonNumber)
            {
                MatchesPlayed = matchesPlayed,
                MinutesPlayed = minutesPlayed,
                Goals = goals,
                Assists = assists,
                YellowCards = yellowCards,
                RedCards = redCards,
                Saves = saves,
                Shots = shots, KeyPasses = keyPasses, Tackles = tackles,
                CleanSheets = cleanSheets,
                TotalRating = totalRating
            };
        }

        internal void Record(PlayerMatchContribution contribution)
        {
            if (contribution.MinutesPlayed == 0) return;

            MatchesPlayed++;
            MinutesPlayed += contribution.MinutesPlayed;
            Goals += contribution.Goals;
            Assists += contribution.Assists;
            YellowCards += contribution.YellowCards;
            RedCards += contribution.RedCards;
            Saves += contribution.Saves;
            Shots += contribution.Shots;
            KeyPasses += contribution.KeyPasses;
            Tackles += contribution.Tackles;
            if (contribution.CleanSheet) CleanSheets++;
            TotalRating += contribution.Rating;
        }
    }
}