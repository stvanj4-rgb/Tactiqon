using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Players;
using Tactiqon.Simulation.Players;

namespace Tactiqon.Simulation.Matches
{
    /// <summary>
    /// Deterministic, event-focused simulation for fixtures that are not controlled live
    /// by the user. It preserves match outcomes and career consequences without running
    /// the minute-by-minute live engine.
    /// </summary>
    public sealed class QuickMatchSimulator
    {
        private sealed class PlayerLine
        {
            public Player Player;
            public int Minutes;
            public int StartMinute;
            public int EndMinute;
            public int Goals;
            public int Assists;
            public int Yellow;
            public int Red;
            public int RedMinute;
            public int Shots;
            public int KeyPasses;
            public int Tackles;
            public int Saves;
            public readonly List<int> YellowMinutes = new List<int>();
        }

        private sealed class GoalFact
        {
            public int Minute;
            public PlayerLine Scorer;
            public PlayerLine Assister;
        }

        private sealed class TeamLine
        {
            public Club Club;
            public MatchLineup Lineup;
            public MatchTactics Tactics;
            public List<PlayerLine> Players;
            public readonly List<GoalFact> GoalFacts = new List<GoalFact>();
            public int Goals;
            public int Shots;
            public int OnTarget;
            public int Corners;
            public int Fouls;
            public int Yellow;
            public int Red;
            public int Saves;
            public int Passes;
            public int CompletedPasses;
            public int Possession;
            public double Attack;
            public double Defence;
        }

        public MatchDayResult Simulate(Club home, Club away, MatchLineup homeLineup,
            MatchLineup awayLineup, MatchTactics homeTactics, MatchTactics awayTactics,
            MatchDaySettings settings)
        {
            if (home == null || away == null) throw new ArgumentNullException("Both clubs are required.");
            if (home.Id == away.Id) throw new ArgumentException("A club cannot play against itself.");
            if (homeLineup == null || awayLineup == null || homeTactics == null ||
                awayTactics == null || settings == null)
                throw new ArgumentNullException("Lineups, tactics and settings are required.");
            homeLineup.ValidateCurrentAvailability();
            awayLineup.ValidateCurrentAvailability();

            var random = new Random(settings.Seed);
            TeamLine homeTeam = BuildTeam(home, homeLineup, homeTactics);
            TeamLine awayTeam = BuildTeam(away, awayLineup, awayTactics);
            CalculateTeamStrength(homeTeam, awayTeam, true);
            CalculateTeamStrength(awayTeam, homeTeam, false);

            double homeExpectedGoals = ExpectedGoals(homeTeam, awayTeam, true);
            double awayExpectedGoals = ExpectedGoals(awayTeam, homeTeam, false);
            homeTeam.Goals = SamplePoisson(homeExpectedGoals, random);
            awayTeam.Goals = SamplePoisson(awayExpectedGoals, random);

            var substitutions = new List<MatchSubstitutionRecord>();
            substitutions.AddRange(ApplySubstitutions(homeTeam));
            substitutions.AddRange(ApplySubstitutions(awayTeam));
            GenerateTeamEvents(homeTeam, awayTeam, settings, random);
            GenerateTeamEvents(awayTeam, homeTeam, settings, random);
            AllocatePossessionAndPassing(homeTeam, awayTeam, random);

            var events = new List<MatchEvent>
            {
                new MatchEvent(0, MatchEventType.KickOff, null, "Kick-off")
            };
            AddGoalEvents(homeTeam, awayTeam, events, random);
            AddGoalEvents(awayTeam, homeTeam, events, random);
            AddCardEvents(homeTeam, events, random);
            AddCardEvents(awayTeam, events, random);
            AddSubstitutionEvents(homeTeam, substitutions, events);
            AddSubstitutionEvents(awayTeam, substitutions, events);
            events.Sort((first, second) => first.Minute.CompareTo(second.Minute));
            events.Add(new MatchEvent(90, MatchEventType.FullTime, null, "Full-time"));

            var performances = new List<MatchPlayerPerformance>(
                homeTeam.Players.Count + awayTeam.Players.Count);
            RecordTeamPerformances(homeTeam, awayTeam, settings, performances);
            RecordTeamPerformances(awayTeam, homeTeam, settings, performances);

            List<Player> homeParticipants = homeTeam.Players.Select(item => item.Player).ToList();
            List<Player> awayParticipants = awayTeam.Players.Select(item => item.Player).ToList();
            home.Dynamics.RecordSharedMatch(homeParticipants);
            away.Dynamics.RecordSharedMatch(awayParticipants);
            home.Dynamics.RecordMatchResult(homeTeam.Goals, awayTeam.Goals, homeParticipants);
            away.Dynamics.RecordMatchResult(awayTeam.Goals, homeTeam.Goals, awayParticipants);
            home.Dynamics.RecalculateChemistry(home.Squads.GetAllPlayers());
            away.Dynamics.RecalculateChemistry(away.Squads.GetAllPlayers());

            var homeStats = new MatchTeamStatistics(home.Id, homeTeam.Goals,
                homeTeam.Shots, homeTeam.OnTarget, homeTeam.Possession,
                homeTeam.Corners, homeTeam.Fouls, homeTeam.Passes,
                homeTeam.CompletedPasses, homeTeam.Yellow, homeTeam.Red, homeTeam.Saves);
            var awayStats = new MatchTeamStatistics(away.Id, awayTeam.Goals,
                awayTeam.Shots, awayTeam.OnTarget, awayTeam.Possession,
                awayTeam.Corners, awayTeam.Fouls, awayTeam.Passes,
                awayTeam.CompletedPasses, awayTeam.Yellow, awayTeam.Red, awayTeam.Saves);
            return new MatchDayResult(home.Id, away.Id, homeTeam.Goals, awayTeam.Goals,
                homeStats, awayStats, events, performances,
                substitutions, homeTeam.Players.Count);
        }

        private static TeamLine BuildTeam(Club club, MatchLineup lineup, MatchTactics tactics)
        {
            var players = lineup.StartingEleven.Concat(lineup.Bench)
                .Select(player => new PlayerLine
                {
                    Player = player,
                    Minutes = lineup.StartingEleven.Contains(player) ? 90 : 0,
                    StartMinute = lineup.StartingEleven.Contains(player) ? 0 : 91,
                    EndMinute = lineup.StartingEleven.Contains(player) ? 90 : 90
                })
                .ToList();
            var team = new TeamLine
            {
                Club = club,
                Lineup = lineup,
                Tactics = tactics,
                Players = players,
                Passes = 0
            };
            return team;
        }

        private static void CalculateTeamStrength(TeamLine team, TeamLine opponent, bool home)
        {
            IReadOnlyList<Player> starters = team.Lineup.StartingEleven;
            double quality = starters.Average(player =>
                (player.Attributes.Passing * 0.16 + player.Attributes.Technique * 0.16 +
                 player.Attributes.Shooting * 0.15 + player.Attributes.Pace * 0.12 +
                 player.Attributes.Defending * 0.14 + player.Attributes.Physical * 0.10 +
                 player.Attributes.Stamina * 0.10 + player.OverallRating * 0.07) *
                (0.84 + player.Condition.Fitness * 0.0016) *
                (0.90 + player.Condition.Morale * 0.002));
            double attack = starters.Average(player =>
                (player.Attributes.Shooting * 0.34 + player.Attributes.Technique * 0.22 +
                 player.Attributes.Pace * 0.16 + player.Attributes.Passing * 0.18 +
                 player.OverallRating * 0.10) *
                (0.85 + player.Condition.Fitness * 0.0015) *
                (0.92 + player.Condition.Morale * 0.0016));
            double defence = starters.Average(player =>
                (player.Attributes.Defending * 0.38 + player.Attributes.Physical * 0.18 +
                 player.Attributes.Pace * 0.14 + player.Attributes.Stamina * 0.16 +
                 player.OverallRating * 0.14) *
                (0.85 + player.Condition.Fitness * 0.0015) *
                (0.92 + player.Condition.Morale * 0.0016));
            team.Attack = attack * (0.90 + team.Tactics.Tempo * 0.0012) *
                (0.92 + team.Tactics.Mentality * 0.0010) *
                (0.94 + team.Club.Dynamics.Chemistry * 0.0012) *
                (0.94 + team.Club.Dynamics.TeamMorale * 0.0012);
            team.Defence = defence * (0.92 + team.Tactics.DefensiveLine * 0.0007) *
                (0.94 + team.Tactics.Pressing * 0.0008);
            if (home) team.Attack *= 1.035;
            // Keep a small team-wide quality signal for stable tie-breaking and possession.
            team.Attack = Math.Max(25, Math.Min(110, team.Attack + quality * 0.015));
            team.Defence = Math.Max(25, Math.Min(110, team.Defence));
        }

        private static double ExpectedGoals(TeamLine attack, TeamLine defence, bool home)
        {
            double ratio = attack.Attack / Math.Max(1.0, defence.Defence);
            double tactics = 1.0 + (attack.Tactics.Mentality - 50) * 0.003 +
                (attack.Tactics.Tempo - 50) * 0.0015 -
                Math.Max(0, attack.Tactics.Pressing - 78) * 0.001;
            double expected = 0.97 * Math.Pow(ratio, 1.18) * tactics;
            if (home) expected *= 1.035;
            return Math.Max(0.18, Math.Min(3.35, expected));
        }

        private static int SamplePoisson(double lambda, Random random)
        {
            double limit = Math.Exp(-lambda);
            int count = 0;
            double product = 1.0;
            do { count++; product *= random.NextDouble(); }
            while (product > limit && count < 10);
            return count - 1;
        }

        private static List<MatchSubstitutionRecord> ApplySubstitutions(TeamLine team)
        {
            var substitutions = new List<MatchSubstitutionRecord>();
            var usedOff = new HashSet<string>(StringComparer.Ordinal);
            var usedOn = new HashSet<string>(StringComparer.Ordinal);
            foreach (PlannedSubstitution plan in team.Lineup.PlannedSubstitutions.OrderBy(item => item.Minute))
            {
                PlayerLine outgoing = team.Players.FirstOrDefault(item => item.Player.Id == plan.PlayerOffId);
                PlayerLine incoming = team.Players.FirstOrDefault(item => item.Player.Id == plan.PlayerOnId);
                if (outgoing == null || incoming == null || outgoing.Minutes <= 0 ||
                    incoming.Minutes > 0 || !usedOff.Add(plan.PlayerOffId) ||
                    !usedOn.Add(plan.PlayerOnId)) continue;
                outgoing.EndMinute = plan.Minute;
                outgoing.Minutes = Math.Max(0, outgoing.EndMinute - outgoing.StartMinute);
                incoming.StartMinute = plan.Minute;
                incoming.EndMinute = 90;
                incoming.Minutes = Math.Max(0, incoming.EndMinute - incoming.StartMinute);
                substitutions.Add(new MatchSubstitutionRecord(plan.Minute,
                    plan.PlayerOffId, plan.PlayerOnId));
            }
            return substitutions;
        }

        private static void GenerateTeamEvents(TeamLine team, TeamLine opponent,
            MatchDaySettings settings, Random random)
        {
            int extraShots = Math.Max(0, (int)Math.Round(8 + team.Attack * 0.070 +
                team.Tactics.Tempo * 0.040 + random.NextDouble() * 5));
            team.Shots = Math.Max(team.Goals, extraShots);
            double accuracy = Math.Max(0.28, Math.Min(0.68,
                0.40 + (team.Attack - opponent.Defence) * 0.002 +
                (team.Tactics.Mentality - 50) * 0.001));
            team.OnTarget = Math.Min(team.Shots, Math.Max(team.Goals,
                (int)Math.Round(team.Shots * accuracy)));
            team.Saves = Math.Max(0, team.OnTarget - team.Goals);
            team.Corners = Math.Max(0, (int)Math.Round(team.Shots * 0.34 + random.NextDouble() * 2));
            team.Fouls = 8 + random.Next(0, 9);
            team.Yellow = random.NextDouble() < 0.14 ? 0 : 1 + random.Next(0, 3);

            for (int i = 0; i < team.Yellow; i++)
            {
                int minute = random.Next(1, 91);
                PlayerLine booked = PickDefender(team, random, minute);
                if (booked == null) continue;
                booked.Yellow++;
                booked.YellowMinutes.Add(minute);
                if (booked.Yellow == 2 && random.NextDouble() < 0.055)
                {
                    booked.Red++;
                    booked.RedMinute = minute;
                    booked.EndMinute = Math.Max(booked.StartMinute + 1, minute);
                    booked.Minutes = Math.Max(1, booked.EndMinute - booked.StartMinute);
                }
            }

            for (int i = 0; i < team.Goals; i++)
            {
                int minute = random.Next(1, 91);
                PlayerLine scorer = PickPlayer(team, random, true, null, minute);
                if (scorer == null) continue;
                scorer.Goals++;
                scorer.Shots++;
                PlayerLine assister = random.NextDouble() < 0.72
                    ? PickPlayer(team, random, false, scorer, minute) : null;
                if (assister != null) assister.Assists++;
                team.GoalFacts.Add(new GoalFact
                {
                    Minute = minute, Scorer = scorer, Assister = assister
                });
            }

            int remainingShots = Math.Max(0, team.Shots - team.Goals);
            for (int i = 0; i < remainingShots; i++)
            {
                int minute = random.Next(1, 91);
                PlayerLine shooter = PickPlayer(team, random, true, null, minute);
                if (shooter != null) shooter.Shots++;
            }

            PlayerLine goalkeeper = team.Players.FirstOrDefault(item =>
                item.Minutes > 0 && IsGoalkeeper(item.Player));
            if (goalkeeper != null) goalkeeper.Saves = team.Saves;
            team.Corners = Math.Min(20, team.Corners);
            team.Yellow = team.Players.Sum(item => item.Yellow);
            team.Red = team.Players.Sum(item => item.Red);
            team.Fouls = Math.Max(team.Fouls, team.Yellow * 2);
            foreach (PlayerLine player in team.Players.Where(item => item.Minutes > 0))
            {
                if (IsDefender(player.Player))
                    player.Tackles = random.Next(1, 6) * player.Minutes / 90;
                else if (IsMidfielder(player.Player))
                    player.Tackles = random.Next(0, 4) * player.Minutes / 90;
                if (IsMidfielder(player.Player) || IsAttacker(player.Player))
                    player.KeyPasses = random.Next(0, 4) * player.Minutes / 90;
            }
        }

        private static void AllocatePossessionAndPassing(TeamLine home, TeamLine away, Random random)
        {
            double homeShare = 50 + (home.Attack - away.Attack) * 0.16 +
                (home.Tactics.Tempo - away.Tactics.Tempo) * 0.08 +
                (home.Tactics.Pressing - away.Tactics.Pressing) * 0.035;
            home.Possession = Math.Max(30, Math.Min(70,
                (int)Math.Round(homeShare + (random.NextDouble() - 0.5) * 6)));
            away.Possession = 100 - home.Possession;
            home.Passes = 300 + random.Next(0, 181);
            away.Passes = 300 + random.Next(0, 181);
            home.CompletedPasses = (int)Math.Round(home.Passes *
                Math.Max(0.62, Math.Min(0.91, 0.63 + home.Attack * 0.0014)));
            away.CompletedPasses = (int)Math.Round(away.Passes *
                Math.Max(0.62, Math.Min(0.91, 0.63 + away.Attack * 0.0014)));
        }

        private static PlayerLine PickPlayer(TeamLine team, Random random, bool scorer,
            PlayerLine exclude, int minute)
        {
            double total = 0;
            foreach (PlayerLine item in team.Players)
                if (item != exclude && item.StartMinute <= minute &&
                    minute <= item.EndMinute && item.Minutes > 0)
                    total += PlayerWeight(item.Player, scorer);
            if (total <= 0) return null;

            double selection = random.NextDouble() * total;
            PlayerLine fallback = null;
            foreach (PlayerLine item in team.Players)
            {
                if (item == exclude || item.StartMinute > minute ||
                    minute > item.EndMinute || item.Minutes <= 0) continue;
                fallback = item;
                selection -= PlayerWeight(item.Player, scorer);
                if (selection <= 0) return item;
            }
            return fallback;
        }

        private static double PlayerWeight(Player player, bool scorer)
        {
            double role = scorer
                ? IsGoalkeeper(player) ? 0.02 : IsAttacker(player) ? 3.8 : IsMidfielder(player) ? 1.8 : 0.55
                : IsGoalkeeper(player) ? 0.02 : IsMidfielder(player) ? 2.4 : IsAttacker(player) ? 1.4 : 1.0;
            double ability = scorer
                ? player.Attributes.Shooting * 0.55 + player.Attributes.Technique * 0.25 + player.Attributes.Pace * 0.20
                : player.Attributes.Passing * 0.55 + player.Attributes.Technique * 0.25 + player.OverallRating * 0.20;
            return Math.Max(0.05, role * (0.65 + ability / 180.0));
        }

        private static PlayerLine PickDefender(TeamLine team, Random random, int minute)
        {
            PlayerLine selected = null;
            int eligibleCount = 0;
            foreach (PlayerLine item in team.Players)
            {
                if (item.StartMinute > minute || minute > item.EndMinute ||
                    item.Minutes <= 0 || item.Yellow >= 2 || item.Red > 0 ||
                    IsGoalkeeper(item.Player)) continue;
                eligibleCount++;
                if (random.Next(eligibleCount) == 0) selected = item;
            }
            return selected;
        }

        private static void AddGoalEvents(TeamLine team, TeamLine opponent,
            List<MatchEvent> events, Random random)
        {
            foreach (GoalFact goal in team.GoalFacts)
            {
                string description = goal.Scorer.Player.FullName + " scores";
                if (goal.Assister != null)
                    description += " (assist: " + goal.Assister.Player.FullName + ")";
                events.Add(new MatchEvent(goal.Minute, MatchEventType.Goal,
                    team.Club.Id, description));
            }
        }

        private static void AddCardEvents(TeamLine team, List<MatchEvent> events, Random random)
        {
            foreach (PlayerLine player in team.Players)
            {
                foreach (int minute in player.YellowMinutes)
                    events.Add(new MatchEvent(minute, MatchEventType.YellowCard,
                        team.Club.Id, player.Player.FullName + " is booked"));
                if (player.Red > 0)
                    events.Add(new MatchEvent(player.RedMinute, MatchEventType.RedCard,
                        team.Club.Id, player.Player.FullName + " is sent off"));
            }
        }

        private static void AddSubstitutionEvents(TeamLine team,
            IReadOnlyList<MatchSubstitutionRecord> substitutions, List<MatchEvent> events)
        {
            foreach (MatchSubstitutionRecord substitution in substitutions)
            {
                Player outgoing = team.Lineup.StartingEleven.FirstOrDefault(item =>
                    item.Id == substitution.PlayerOffId);
                Player incoming = team.Lineup.Bench.FirstOrDefault(item =>
                    item.Id == substitution.PlayerOnId);
                if (outgoing != null && incoming != null)
                    events.Add(new MatchEvent(substitution.Minute, MatchEventType.Substitution,
                        team.Club.Id, incoming.FullName + " replaces " + outgoing.FullName));
            }
        }

        private static void RecordTeamPerformances(TeamLine team, TeamLine opponent,
            MatchDaySettings settings, List<MatchPlayerPerformance> output)
        {
            foreach (PlayerLine line in team.Players)
            {
                Player player = line.Player;
                decimal rating = MatchPlayerRatingCalculator.Calculate(player, line.Minutes,
                    line.Goals, line.Assists, line.Yellow, line.Red, line.Shots,
                    line.KeyPasses, line.Tackles, line.Saves, team.Goals, opponent.Goals);
                if (line.Minutes > 0)
                {
                    bool cleanSheet = opponent.Goals == 0 && line.Minutes >= 60;
                    player.CareerHistory.RecordMatch(settings.SeasonNumber,
                        new PlayerMatchContribution(line.Minutes, line.Goals, line.Assists,
                            line.Yellow, line.Red, cleanSheet, rating, line.Saves,
                            line.Shots, line.KeyPasses, line.Tackles));
                    int tacticalLoad = (team.Tactics.Pressing + team.Tactics.Tempo +
                        team.Tactics.Mentality) / 3;
                    int intensity = Math.Max(1, Math.Min(100, settings.MatchIntensity +
                        (int)Math.Round((tacticalLoad - 50) * 0.35)));
                    PlayerConditionEngine.ApplyMatch(player, settings.MatchDate,
                        line.Minutes, intensity, settings.Seed ^ StableHash(player.Id));
                }
                player.Condition.ApplyMatchdayMorale(line.Minutes, rating,
                    team.Goals > opponent.Goals, team.Goals == opponent.Goals);
                output.Add(new MatchPlayerPerformance(player, line.Minutes,
                    line.Goals, line.Assists, line.Yellow, line.Red, line.Shots,
                    line.KeyPasses, line.Tackles, line.Saves, rating));
            }
        }

        private static bool IsGoalkeeper(Player player) => Contains(player.PrimaryPosition, "goalkeeper") ||
            string.Equals(player.PrimaryPosition, "GK", StringComparison.OrdinalIgnoreCase);
        private static bool IsDefender(Player player) => Contains(player.PrimaryPosition, "back") ||
            Contains(player.PrimaryPosition, "def") || Contains(player.PrimaryPosition, "centre") ||
            Contains(player.PrimaryPosition, "center");
        private static bool IsMidfielder(Player player) => Contains(player.PrimaryPosition, "mid");
        private static bool IsAttacker(Player player) => Contains(player.PrimaryPosition, "striker") ||
            Contains(player.PrimaryPosition, "wing") || Contains(player.PrimaryPosition, "forward");
        private static bool Contains(string value, string part) =>
            !string.IsNullOrEmpty(value) && value.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
        private static int StableHash(string value)
        {
            unchecked { int hash = 17; foreach (char character in value) hash = hash * 31 + character; return hash; }
        }
    }
}