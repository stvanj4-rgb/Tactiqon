using System;
using System.Collections.Generic;
using System.Linq;

namespace Tactiqon.Domain
{
    [Serializable]
    public sealed class League
    {
        public string Id;
        public string Name;
        public int Tier;
        public List<LeagueStanding> Table = new List<LeagueStanding>();

        public League(string id, string name, int tier)
        {
            Id = id;
            Name = name;
            Tier = tier;
        }

        public void RegisterClub(Club club)
        {
            if (club == null || Table.Any(row => row.ClubId == club.Id)) return;
            Table.Add(new LeagueStanding(club.Id, club.Name));
        }

        public void RecordResult(string homeClubId, string awayClubId, int homeGoals, int awayGoals)
        {
            if (homeGoals < 0 || awayGoals < 0) throw new ArgumentOutOfRangeException("Goals cannot be negative.");
            var home = Table.FirstOrDefault(row => row.ClubId == homeClubId);
            var away = Table.FirstOrDefault(row => row.ClubId == awayClubId);
            if (home == null || away == null) throw new InvalidOperationException("Both clubs must be registered in this league.");

            home.Played++; away.Played++;
            home.GoalsFor += homeGoals; home.GoalsAgainst += awayGoals;
            away.GoalsFor += awayGoals; away.GoalsAgainst += homeGoals;

            if (homeGoals > awayGoals) { home.Won++; away.Lost++; home.Points += 3; }
            else if (homeGoals < awayGoals) { away.Won++; home.Lost++; away.Points += 3; }
            else { home.Drawn++; away.Drawn++; home.Points++; away.Points++; }
        }

        public List<LeagueStanding> GetOrderedTable()
        {
            return Table.OrderByDescending(row => row.Points)
                .ThenByDescending(row => row.GoalDifference)
                .ThenByDescending(row => row.GoalsFor)
                .ThenBy(row => row.ClubName).ToList();
        }
    }

    [Serializable]
    public sealed class LeagueStanding
    {
        public string ClubId;
        public string ClubName;
        public int Played, Won, Drawn, Lost, GoalsFor, GoalsAgainst, Points;
        public int GoalDifference { get { return GoalsFor - GoalsAgainst; } }

        public LeagueStanding(string clubId, string clubName) { ClubId = clubId; ClubName = clubName; }
    }
}