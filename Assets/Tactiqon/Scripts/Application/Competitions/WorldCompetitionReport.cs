using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Simulation.Matches;

namespace Tactiqon.Application.Competitions
{
    public sealed class WorldCompetitionReport
    {
        public int Round { get; }
        public DateTime MatchDate { get; }
        public int LeaguesProcessed { get; }
        public int MatchesPlayed { get; }
        public int ClubsInvolved { get; }
        public int GoalsScored { get; }
        public int EventsGenerated { get; }
        public int PlayerAppearances { get; }
        public IReadOnlyList<MatchDayResult> Matches { get; }

        internal WorldCompetitionReport(int round, DateTime matchDate, int leagues,
            List<MatchDayResult> matches)
        {
            Round = round;
            MatchDate = matchDate.Date;
            LeaguesProcessed = leagues;
            Matches = matches.AsReadOnly();
            MatchesPlayed = matches.Count;
            ClubsInvolved = matches.Count * 2;
            GoalsScored = matches.Sum(match => match.HomeGoals + match.AwayGoals);
            EventsGenerated = matches.Sum(match => match.Events.Count);
            PlayerAppearances = matches.Sum(match => match.PlayerPerformances.Count(item => item.MinutesPlayed > 0));
        }
    }
}