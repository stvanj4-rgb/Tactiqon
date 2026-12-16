using System;
using System.Linq;
using Tactiqon.Application.Competitions;
using Tactiqon.Domain.Competitions;

namespace Tactiqon.Simulation.Matches
{
    /// <summary>
    /// Estimates how strongly a league fixture should prioritize the strongest
    /// available lineup over rotation. It never changes player eligibility.
    /// </summary>
    public static class MatchImportanceCalculator
    {
        public static int CalculateLeagueFixtureImportance(LeagueSeason league,
            LeagueFixture fixture, string managedClubId)
        {
            if (league == null) throw new ArgumentNullException(nameof(league));
            if (fixture == null) throw new ArgumentNullException(nameof(fixture));
            if (string.IsNullOrWhiteSpace(managedClubId))
                throw new ArgumentException("Managed club id is required.", nameof(managedClubId));
            if (managedClubId != fixture.HomeClubId && managedClubId != fixture.AwayClubId)
                throw new ArgumentException("The managed club must participate in the fixture.", nameof(managedClubId));

            int totalRounds = league.Fixtures.Max(item => item.Round);
            int importance = 40;
            double seasonProgress = fixture.Round / (double)totalRounds;
            if (seasonProgress >= 0.75) importance += 10;
            if (seasonProgress >= 0.90) importance += 10;

            string opponentId = managedClubId == fixture.HomeClubId
                ? fixture.AwayClubId : fixture.HomeClubId;
            var standings = league.Table.Standings;
            int managedPosition = standings.ToList().FindIndex(entry => entry.ClubId == managedClubId);
            int opponentPosition = standings.ToList().FindIndex(entry => entry.ClubId == opponentId);
            if (managedPosition >= 0 && opponentPosition >= 0)
            {
                var managed = standings[managedPosition];
                var opponent = standings[opponentPosition];
                if (managed.Played >= 5 && opponent.Played >= 5)
                {
                    int bottomThreshold = Math.Max(0, standings.Count - 4);
                    bool titleRace = managedPosition < 4 && opponentPosition < 4;
                    bool relegationBattle = managedPosition >= bottomThreshold &&
                        opponentPosition >= bottomThreshold;
                    if (titleRace || relegationBattle) importance += 15;

                    int pointsGap = Math.Abs(managed.Points - opponent.Points);
                    if (pointsGap <= 3) importance += 10;
                    else if (pointsGap <= 6) importance += 5;
                }
            }

            return Math.Max(30, Math.Min(90, importance));
        }
    }
}
