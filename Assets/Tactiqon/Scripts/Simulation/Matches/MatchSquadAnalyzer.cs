using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Players;

namespace Tactiqon.Simulation.Matches
{
    public static class MatchSquadAnalyzer
    {
        public static MatchSquadRecommendation RecommendFirstTeam(Club club,
            MatchFormation formation, int benchSize = 9, int matchImportance = 50)
        {
            if (club == null) throw new ArgumentNullException(nameof(club));
            ValidateMatchImportance(matchImportance);
            return Recommend(club, ClubTeamType.FirstTeam,
                club.Squads.GetPlayers(ClubTeamType.FirstTeam), formation, benchSize, 0,
                matchImportance);
        }

        public static MatchSquadRecommendation RecommendBTeam(Club club, MatchFormation formation,
            int benchSize = 9, DateTime? matchDate = null, int maxFirstTeamPlayers = 3)
        {
            if (club == null) throw new ArgumentNullException(nameof(club));
            if (!club.Squads.IsBTeamUnlocked)
                throw new InvalidOperationException("This club does not have a B-team.");
            if (maxFirstTeamPlayers < 0 || maxFirstTeamPlayers > 3)
                throw new ArgumentOutOfRangeException(nameof(maxFirstTeamPlayers));
            DateTime? earliestFirstTeamReturn = matchDate.HasValue
                ? matchDate.Value.Date.AddDays(-3) : (DateTime?)null;
            List<Player> eligible = club.Squads.GetPlayers(ClubTeamType.BTeam)
                .Concat(club.Squads.GetPlayers(ClubTeamType.FirstTeam).Where(player =>
                    !earliestFirstTeamReturn.HasValue ||
                    player.Condition.LastAppearanceDate == DateTime.MinValue ||
                    player.Condition.LastAppearanceDate.Date <= earliestFirstTeamReturn.Value))
                .Where(player => player.IsActive && player.Condition.IsMatchFit).ToList();
            return Recommend(club, ClubTeamType.BTeam, eligible, formation, benchSize,
                maxFirstTeamPlayers, 50);
        }

        public static MatchSquadRecommendation RecommendAcademyTeam(Club club,
            ClubTeamType team, MatchFormation formation, int benchSize = 9)
        {
            if (club == null) throw new ArgumentNullException(nameof(club));
            if (team != ClubTeamType.U15 && team != ClubTeamType.U19)
                throw new ArgumentOutOfRangeException(nameof(team));
            return Recommend(club, team, club.Squads.GetPlayers(team),
                formation, benchSize, 0, 50);
        }

        public static MatchLineup CreateLineup(Club club, MatchSquadRecommendation recommendation)
        {
            if (club == null || recommendation == null) throw new ArgumentNullException();
            return new MatchLineup(club, recommendation.Team,
                recommendation.StartingEleven.Select(player => player.Id),
                recommendation.Bench.Select(player => player.Id), null, recommendation.Formation);
        }

        private static MatchSquadRecommendation Recommend(Club club, ClubTeamType team,
            IEnumerable<Player> candidates, MatchFormation formation, int benchSize,
            int maxFirstTeamPlayers, int matchImportance)
        {
            if (formation == null) throw new ArgumentNullException(nameof(formation));
            if (benchSize < 0 || benchSize > 9) throw new ArgumentOutOfRangeException(nameof(benchSize));
            ValidateMatchImportance(matchImportance);
            List<Player> available = candidates.Where(player => player.IsActive && player.Condition.IsMatchFit).ToList();
            if (available.Count < 11)
                throw new InvalidOperationException("At least eleven fit players are required for this team.");
            var scores = available.ToDictionary(player => player.Id,
                player => OverallSuitability(player, matchImportance));
            var selected = new List<Player>();

            bool CanSelect(Player player, IEnumerable<Player> current)
            {
                return team != ClubTeamType.BTeam ||
                    !club.Squads.GetPlayers(ClubTeamType.FirstTeam).Any(first => first.Id == player.Id) ||
                    current.Count(item => club.Squads.GetPlayers(ClubTeamType.FirstTeam)
                        .Any(first => first.Id == item.Id)) < maxFirstTeamPlayers;
            }

            Player goalkeeper = available.Where(IsGoalkeeper)
                .Where(player => CanSelect(player, selected))
                .OrderByDescending(player => scores[player.Id]).FirstOrDefault();
            if (goalkeeper == null)
                throw new InvalidOperationException("The selected team has no eligible available goalkeeper.");
            selected.Add(goalkeeper);
            AddBest(selected, available, formation.Defenders, IsDefender,
                player => scores[player.Id] + player.Attributes.Defending + player.Attributes.Physical,
                player => CanSelect(player, selected));
            AddBest(selected, available, formation.Midfielders, IsMidfielder,
                player => scores[player.Id] + player.Attributes.Passing + player.Attributes.Technique + player.Attributes.Stamina,
                player => CanSelect(player, selected));
            AddBest(selected, available, formation.Forwards, IsForward,
                player => scores[player.Id] + player.Attributes.Shooting + player.Attributes.Pace + player.Attributes.Technique,
                player => CanSelect(player, selected));
            foreach (Player player in available.Where(player => !selected.Contains(player) && CanSelect(player, selected))
                .OrderByDescending(player => scores[player.Id]).Take(11 - selected.Count))
                selected.Add(player);
            if (selected.Count != 11)
                throw new InvalidOperationException("Could not assemble a complete starting eleven within the team eligibility rules.");

            var bench = new List<Player>();
            foreach (Player player in available.Where(player => !selected.Contains(player))
                .OrderByDescending(player => scores[player.Id]))
            {
                if (bench.Count >= benchSize) break;
                if (CanSelect(player, selected.Concat(bench)))
                    bench.Add(player);
            }
            return new MatchSquadRecommendation(selected, bench, scores, formation, team);
        }

        private static void AddBest(List<Player> selected, List<Player> available, int count,
            Func<Player, bool> predicate, Func<Player, int> score, Func<Player, bool> canSelect)
        {
            int added = 0;
            // Re-evaluate eligibility after every selection. Filtering the whole
            // candidate set up front is unsafe for rules whose allowance depends
            // on the players already selected (such as the B-team first-team cap).
            foreach (Player player in available.Where(player =>
                !selected.Contains(player) && predicate(player)).OrderByDescending(score))
            {
                if (added >= count) break;
                if (!canSelect(player)) continue;
                selected.Add(player);
                added++;
            }
        }

        private static int OverallSuitability(Player player, int matchImportance)
        {
            // Rotation matters more in routine fixtures. In decisive matches the
            // player's actual quality dominates, while fitness and sharpness still
            // contribute enough to avoid selecting an unready player unnecessarily.
            int readinessWeight = 100 - matchImportance * 65 / 100; // 100% down to 35%.
            int fitnessContribution =
                (player.Condition.Fitness * readinessWeight + 500) / 1000;
            int sharpnessContribution =
                (player.Condition.MatchSharpness * readinessWeight + 1000) / 2000;
            int formContribution = 0;
            if (player.RecentFormMatchCount > 0)
            {
                // Form is a modest tie-breaker, not a replacement for underlying ability.
                // The latest five actual appearances matter, with newer ratings weighted more.
                formContribution = Math.Max(-3, Math.Min(3,
                    (int)Math.Round((double)(player.RecentFormRating - 6.5m) * 1.5,
                        MidpointRounding.AwayFromZero)));
            }
            return player.OverallRating + fitnessContribution +
                sharpnessContribution + formContribution +
                GetDevelopmentOpportunityBonus(player, matchImportance) +
                (player.Condition.Morale - 50) / 25;
        }

        /// <summary>
        /// Gives promising, lightly-used young players a small selection tie-breaker.
        /// The bonus is removed in decisive fixtures so development never outweighs
        /// established quality when the result matters most.
        /// </summary>
        public static int GetDevelopmentOpportunityBonus(Player player, int matchImportance)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            ValidateMatchImportance(matchImportance);
            if (player.Age > 22) return 0;

            int potentialGap = player.PotentialOverallRating - player.OverallRating;
            if (potentialGap < 4) return 0;

            int potentialBonus = potentialGap >= 15 ? 2 : 1;
            int ageBonus = player.Age <= 19 ? 1 : 0;
            // Apply the experience reduction after the cap. Otherwise a very
            // promising teenager can reach the three-point cap from potential
            // and age alone, making regular first-team experience meaningless.
            int opportunity = Math.Min(3, potentialBonus + ageBonus + 1);
            if (player.CareerHistory.MatchesPlayed > 5)
                opportunity = Math.Max(0, opportunity - 1);
            return (opportunity * (100 - matchImportance) + 50) / 100;
        }

        private static void ValidateMatchImportance(int matchImportance)
        {
            if (matchImportance < 0 || matchImportance > 100)
                throw new ArgumentOutOfRangeException(nameof(matchImportance));
        }
        private static bool IsGoalkeeper(Player p) => p.PrimaryPosition.IndexOf("Goalkeeper", StringComparison.OrdinalIgnoreCase) >= 0;
        private static bool IsDefender(Player p) => p.PrimaryPosition.IndexOf("Back", StringComparison.OrdinalIgnoreCase) >= 0;
        private static bool IsMidfielder(Player p) => p.PrimaryPosition.IndexOf("Midfielder", StringComparison.OrdinalIgnoreCase) >= 0;
        private static bool IsForward(Player p) => p.PrimaryPosition.IndexOf("Winger", StringComparison.OrdinalIgnoreCase) >= 0 || p.PrimaryPosition.IndexOf("Striker", StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
