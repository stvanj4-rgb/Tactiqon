using System;
using System.Collections.Generic;
using System.Linq;

namespace Tactiqon.Domain.Competitions
{
    /// <summary>Basic league standings using points, goal difference and goals scored.</summary>
    public sealed class LeagueTable
    {
        private readonly Dictionary<string, LeagueTableEntry> _entries = new Dictionary<string, LeagueTableEntry>();

        public IReadOnlyList<LeagueTableEntry> Standings
        {
            get
            {
                return _entries.Values
                    .OrderByDescending(entry => entry.Points)
                    .ThenByDescending(entry => entry.GoalDifference)
                    .ThenByDescending(entry => entry.GoalsFor)
                    .ThenBy(entry => entry.ClubId, StringComparer.Ordinal)
                    .ToList()
                    .AsReadOnly();
            }
        }

        internal void RestoreEntry(string clubId, int played, int won, int drawn, int lost, int goalsFor, int goalsAgainst)
        {
            if (string.IsNullOrWhiteSpace(clubId) || _entries.ContainsKey(clubId))
                throw new InvalidOperationException("Cannot restore an invalid or duplicate league table club.");
            if (played < 0 || won < 0 || drawn < 0 || lost < 0 ||
                won + drawn + lost != played || goalsFor < 0 || goalsAgainst < 0)
                throw new FormatException("Saved league table entry is invalid.");
            var entry = new LeagueTableEntry(clubId)
            {
                Played = played, Won = won, Drawn = drawn, Lost = lost,
                GoalsFor = goalsFor, GoalsAgainst = goalsAgainst
            };
            _entries.Add(clubId, entry);
        }

        public void AddClub(string clubId)
        {
            if (string.IsNullOrWhiteSpace(clubId)) throw new ArgumentException("Club id is required.", nameof(clubId));
            if (_entries.ContainsKey(clubId)) throw new InvalidOperationException("Club is already in this table.");
            _entries.Add(clubId, new LeagueTableEntry(clubId));
        }

        public void RecordMatch(string homeClubId, string awayClubId, int homeGoals, int awayGoals)
        {
            if (homeClubId == awayClubId) throw new ArgumentException("A club cannot play against itself.");
            if (homeGoals < 0 || awayGoals < 0) throw new ArgumentOutOfRangeException("Goals cannot be negative.");
            if (!_entries.TryGetValue(homeClubId, out var home)) throw new KeyNotFoundException("Home club is not in this league.");
            if (!_entries.TryGetValue(awayClubId, out var away)) throw new KeyNotFoundException("Away club is not in this league.");

            home.Played++; away.Played++;
            home.GoalsFor += homeGoals; home.GoalsAgainst += awayGoals;
            away.GoalsFor += awayGoals; away.GoalsAgainst += homeGoals;

            if (homeGoals > awayGoals) { home.Won++; away.Lost++; }
            else if (homeGoals < awayGoals) { away.Won++; home.Lost++; }
            else { home.Drawn++; away.Drawn++; }

            // Points are derived from wins and draws by LeagueTableEntry.Points,
            // so no separate mutable points counter is needed.
        }
    }
}
