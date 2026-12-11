using System;
using System.Collections.Generic;
using System.Linq;

namespace Tactiqon.Domain.Clubs
{
    /// <summary>Permanent club results archive. Season records survive later seasons.</summary>
    public sealed class ClubCompetitionHistory
    {
        private readonly SortedDictionary<int, ClubSeasonStatistics> _seasons =
            new SortedDictionary<int, ClubSeasonStatistics>();
        private readonly HashSet<string> _recordedMatchIds = new HashSet<string>(StringComparer.Ordinal);

        public IReadOnlyCollection<ClubSeasonStatistics> Seasons => _seasons.Values.ToList().AsReadOnly();
        public int MatchesPlayed => _seasons.Values.Sum(item => item.MatchesPlayed);
        public int Wins => _seasons.Values.Sum(item => item.Wins);
        public int Draws => _seasons.Values.Sum(item => item.Draws);
        public int Losses => _seasons.Values.Sum(item => item.Losses);
        public int GoalsFor => _seasons.Values.Sum(item => item.GoalsFor);
        public int GoalsAgainst => _seasons.Values.Sum(item => item.GoalsAgainst);
        public int GoalDifference => GoalsFor - GoalsAgainst;
        public int CleanSheets => _seasons.Values.Sum(item => item.CleanSheets);

        public bool HasRecorded(string matchId) => _recordedMatchIds.Contains(matchId);

        public void RecordMatch(int seasonNumber, string matchId, int goalsFor, int goalsAgainst)
        {
            if (seasonNumber < 1) throw new ArgumentOutOfRangeException(nameof(seasonNumber));
            if (string.IsNullOrWhiteSpace(matchId)) throw new ArgumentException("Match id is required.", nameof(matchId));
            if (goalsFor < 0 || goalsAgainst < 0) throw new ArgumentOutOfRangeException(nameof(goalsFor));
            if (_recordedMatchIds.Contains(matchId)) throw new InvalidOperationException("This match is already in the club history.");
            if (!_seasons.TryGetValue(seasonNumber, out ClubSeasonStatistics season))
            {
                season = new ClubSeasonStatistics(seasonNumber);
                _seasons.Add(seasonNumber, season);
            }
            season.Record(goalsFor, goalsAgainst);
            _recordedMatchIds.Add(matchId);
        }

        public bool TryGetSeason(int seasonNumber, out ClubSeasonStatistics statistics) =>
            _seasons.TryGetValue(seasonNumber, out statistics);
    }

    public sealed class ClubSeasonStatistics
    {
        public int SeasonNumber { get; }
        public int MatchesPlayed { get; private set; }
        public int Wins { get; private set; }
        public int Draws { get; private set; }
        public int Losses { get; private set; }
        public int GoalsFor { get; private set; }
        public int GoalsAgainst { get; private set; }
        public int CleanSheets { get; private set; }
        public int Points => Wins * 3 + Draws;
        public int GoalDifference => GoalsFor - GoalsAgainst;

        internal ClubSeasonStatistics(int seasonNumber) { SeasonNumber = seasonNumber; }

        internal void Record(int goalsFor, int goalsAgainst)
        {
            MatchesPlayed++;
            GoalsFor += goalsFor;
            GoalsAgainst += goalsAgainst;
            if (goalsFor > goalsAgainst) Wins++;
            else if (goalsFor < goalsAgainst) Losses++;
            else Draws++;
            if (goalsAgainst == 0) CleanSheets++;
        }
    }
}