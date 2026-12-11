using System;
using System.Collections.Generic;
using Tactiqon.Domain.Competitions;
using Tactiqon.Simulation.Matches;

namespace Tactiqon.Application.Competitions
{
    /// <summary>
    /// Coordinates one league season: schedule, match simulation and table updates.
    /// A fixture can only be played once in a season instance.
    /// </summary>
    public sealed class LeagueSeason
    {
        private readonly HashSet<int> _playedFixtureIndexes = new HashSet<int>();
        private readonly Dictionary<int, MatchResult> _results = new Dictionary<int, MatchResult>();
        private readonly MatchSimulator _simulator;

        public string LeagueId { get; }
        public IReadOnlyList<LeagueFixture> Fixtures { get; }
        public LeagueTable Table { get; }
        public IReadOnlyDictionary<int, MatchResult> Results => _results;

        public LeagueSeason(string leagueId, IReadOnlyList<string> clubIds, MatchSimulator simulator = null)
        {
            if (string.IsNullOrWhiteSpace(leagueId))
                throw new ArgumentException("League id is required.", nameof(leagueId));

            LeagueId = leagueId;
            Fixtures = LeagueScheduleGenerator.CreateDoubleRoundRobin(clubIds);
            Table = new LeagueTable();
            _simulator = simulator ?? new MatchSimulator();

            for (int i = 0; i < clubIds.Count; i++)
                Table.AddClub(clubIds[i]);
        }

        public MatchResult PlayFixture(int fixtureIndex, MatchSimulationSettings settings)
        {
            if (fixtureIndex < 0 || fixtureIndex >= Fixtures.Count)
                throw new ArgumentOutOfRangeException(nameof(fixtureIndex));
            if (settings == null)
                throw new ArgumentNullException(nameof(settings));
            if (_playedFixtureIndexes.Contains(fixtureIndex))
                throw new InvalidOperationException("This fixture has already been played.");

            LeagueFixture fixture = Fixtures[fixtureIndex];
            MatchResult result = _simulator.Simulate(
                fixture.HomeClubId,
                fixture.AwayClubId,
                settings);

            // Only commit the result after simulation has completed successfully.
            Table.RecordMatch(
                fixture.HomeClubId,
                fixture.AwayClubId,
                result.HomeGoals,
                result.AwayGoals);

            _results.Add(fixtureIndex, result);
            _playedFixtureIndexes.Add(fixtureIndex);
            return result;
        }

        public IReadOnlyList<MatchResult> PlayRound(int round, Func<LeagueFixture, MatchSimulationSettings> settingsFactory)
        {
            if (round < 1)
                throw new ArgumentOutOfRangeException(nameof(round));
            if (settingsFactory == null)
                throw new ArgumentNullException(nameof(settingsFactory));

            var roundResults = new List<MatchResult>();
            for (int i = 0; i < Fixtures.Count; i++)
            {
                if (Fixtures[i].Round != round)
                    continue;

                MatchSimulationSettings settings = settingsFactory(Fixtures[i]);
                roundResults.Add(PlayFixture(i, settings));
            }

            if (roundResults.Count == 0)
                throw new ArgumentException("The requested round does not exist in this league season.", nameof(round));

            return roundResults.AsReadOnly();
        }

        public bool IsFixturePlayed(int fixtureIndex)
        {
            return _playedFixtureIndexes.Contains(fixtureIndex);
        }
    }
}