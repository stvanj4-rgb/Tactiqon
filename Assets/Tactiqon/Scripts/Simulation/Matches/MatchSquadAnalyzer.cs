using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Players;
namespace Tactiqon.Simulation.Matches
{
    public static class MatchSquadAnalyzer
    {
        public static MatchSquadRecommendation RecommendFirstTeam(Club club, MatchFormation formation, int benchSize = 9)
        {
            if (club == null) throw new ArgumentNullException(nameof(club));
            if (formation == null) throw new ArgumentNullException(nameof(formation));
            if (benchSize < 0 || benchSize > 9) throw new ArgumentOutOfRangeException(nameof(benchSize));
            List<Player> available = club.Squads.GetPlayers(ClubTeamType.FirstTeam)
                .Where(player => player.IsActive && player.Condition.IsMatchFit).ToList();
            if (available.Count < 11) throw new InvalidOperationException("At least eleven fit first-team players are required.");
            var scores = available.ToDictionary(player => player.Id, OverallSuitability);
            var selected = new List<Player>();
            Player goalkeeper = available.Where(IsGoalkeeper).OrderByDescending(player => scores[player.Id]).FirstOrDefault();
            if (goalkeeper == null) throw new InvalidOperationException("The club has no available goalkeeper.");
            selected.Add(goalkeeper);
            AddBest(selected, available, formation.Defenders, IsDefender, player => scores[player.Id] + player.Attributes.Defending + player.Attributes.Physical);
            AddBest(selected, available, formation.Midfielders, IsMidfielder, player => scores[player.Id] + player.Attributes.Passing + player.Attributes.Technique + player.Attributes.Stamina);
            AddBest(selected, available, formation.Forwards, IsForward, player => scores[player.Id] + player.Attributes.Shooting + player.Attributes.Pace + player.Attributes.Technique);
            foreach (Player player in available.Where(player => !selected.Contains(player)).OrderByDescending(player => scores[player.Id]).Take(11 - selected.Count))
                selected.Add(player);
            if (selected.Count != 11) throw new InvalidOperationException("Could not assemble a complete starting eleven.");
            List<Player> bench = available.Where(player => !selected.Contains(player)).OrderByDescending(player => scores[player.Id]).Take(benchSize).ToList();
            return new MatchSquadRecommendation(selected, bench, scores, formation);
        }
        public static MatchLineup CreateLineup(Club club, MatchSquadRecommendation recommendation)
        {
            if (club == null || recommendation == null) throw new ArgumentNullException();
            return new MatchLineup(club, ClubTeamType.FirstTeam,
                recommendation.StartingEleven.Select(player => player.Id),
                recommendation.Bench.Select(player => player.Id), null, recommendation.Formation);
        }
        private static void AddBest(List<Player> selected, List<Player> available, int count,
            Func<Player, bool> predicate, Func<Player, int> score)
        {
            foreach (Player player in available.Where(player => !selected.Contains(player) && predicate(player))
                .OrderByDescending(score).Take(count)) selected.Add(player);
        }
        private static int OverallSuitability(Player p) =>
            (p.Attributes.Pace + p.Attributes.Shooting + p.Attributes.Passing + p.Attributes.Technique +
             p.Attributes.Defending + p.Attributes.Physical + p.Attributes.Stamina) / 7 +
             p.Condition.Fitness / 10 + p.Condition.MatchSharpness / 20;
        private static bool IsGoalkeeper(Player p) => p.PrimaryPosition.IndexOf("Goalkeeper", StringComparison.OrdinalIgnoreCase) >= 0;
        private static bool IsDefender(Player p) => p.PrimaryPosition.IndexOf("Back", StringComparison.OrdinalIgnoreCase) >= 0;
        private static bool IsMidfielder(Player p) => p.PrimaryPosition.IndexOf("Midfielder", StringComparison.OrdinalIgnoreCase) >= 0;
        private static bool IsForward(Player p) => p.PrimaryPosition.IndexOf("Winger", StringComparison.OrdinalIgnoreCase) >= 0 || p.PrimaryPosition.IndexOf("Striker", StringComparison.OrdinalIgnoreCase) >= 0;
    }
}