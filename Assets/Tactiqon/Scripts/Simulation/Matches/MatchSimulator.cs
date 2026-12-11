using System;
using System.Collections.Generic;

namespace Tactiqon.Simulation.Matches
{
    /// <summary>
    /// Deterministic first-prototype match engine. Same inputs and seed produce the same result.
    /// The engine is deliberately independent from Unity scenes, animation and frame rate.
    /// </summary>
    public sealed class MatchSimulator
    {
        public MatchResult Simulate(string homeTeamId, string awayTeamId, MatchSimulationSettings settings)
        {
            if (string.IsNullOrWhiteSpace(homeTeamId)) throw new ArgumentException("Home team id is required.", nameof(homeTeamId));
            if (string.IsNullOrWhiteSpace(awayTeamId)) throw new ArgumentException("Away team id is required.", nameof(awayTeamId));
            if (homeTeamId == awayTeamId) throw new ArgumentException("A team cannot play against itself.");
            if (settings == null) throw new ArgumentNullException(nameof(settings));

            var random = new Random(settings.Seed);
            var events = new List<MatchEvent>();
            int homeGoals = 0, awayGoals = 0, homeShots = 0, awayShots = 0;
            events.Add(new MatchEvent(0, MatchEventType.KickOff, null, "Kick-off"));

            for (int minute = 1; minute <= settings.DurationMinutes; minute++)
            {
                if (minute == settings.DurationMinutes / 2)
                    events.Add(new MatchEvent(minute, MatchEventType.HalfTime, null, "Half-time"));

                // Each minute has a small chance of producing a shot. Strength affects chance,
                // while the seeded random generator keeps the result reproducible.
                double homeChance = 0.075 * settings.HomeAttackStrength;
                double awayChance = 0.075 * settings.AwayAttackStrength;
                if (random.NextDouble() < homeChance)
                {
                    homeShots++;
                    bool goal = random.NextDouble() < 0.105 * settings.HomeAttackStrength;
                    if (goal) homeGoals++;
                    events.Add(new MatchEvent(minute, goal ? MatchEventType.Goal : MatchEventType.Shot,
                        homeTeamId, goal ? "Home team scores" : "Home team shot"));
                }

                if (random.NextDouble() < awayChance)
                {
                    awayShots++;
                    bool goal = random.NextDouble() < 0.105 * settings.AwayAttackStrength;
                    if (goal) awayGoals++;
                    events.Add(new MatchEvent(minute, goal ? MatchEventType.Goal : MatchEventType.Shot,
                        awayTeamId, goal ? "Away team scores" : "Away team shot"));
                }
            }

            events.Add(new MatchEvent(settings.DurationMinutes, MatchEventType.FullTime, null, "Full-time"));
            int homePossession = 45 + random.Next(11);
            return new MatchResult(homeTeamId, awayTeamId, homeGoals, awayGoals,
                homeShots, awayShots, homePossession, events);
        }
    }
}
