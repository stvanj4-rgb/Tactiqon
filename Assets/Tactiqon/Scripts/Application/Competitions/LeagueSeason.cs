using System;
using System.Collections.Generic;
using Tactiqon.Domain.Competitions;
using Tactiqon.Domain.Clubs;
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
        private readonly Dictionary<int, MatchDayResult> _detailedResults = new Dictionary<int, MatchDayResult>();
        private readonly MatchDaySimulator _detailedSimulator = new MatchDaySimulator();
        private readonly QuickMatchSimulator _quickSimulator = new QuickMatchSimulator();
        private readonly MatchSimulator _simulator;

        internal IReadOnlyCollection<int> PlayedFixtureIndexes => _playedFixtureIndexes;

        public string LeagueId { get; }
        public IReadOnlyList<LeagueFixture> Fixtures { get; }
        public LeagueTable Table { get; }
        public IReadOnlyDictionary<int, MatchResult> Results => _results;
        public IReadOnlyDictionary<int, MatchDayResult> DetailedResults => _detailedResults;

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

        internal LeagueSeason(string leagueId, IReadOnlyList<LeagueFixture> fixtures,
            IReadOnlyList<LeagueTableEntry> standings)
        {
            if (string.IsNullOrWhiteSpace(leagueId)) throw new ArgumentException("League id is required.", nameof(leagueId));
            if (fixtures == null || standings == null) throw new ArgumentNullException("Fixtures and standings are required.");
            LeagueId = leagueId;
            Fixtures = new List<LeagueFixture>(fixtures).AsReadOnly();
            Table = new LeagueTable();
            _simulator = new MatchSimulator();
            foreach (LeagueTableEntry entry in standings)
                Table.RestoreEntry(entry.ClubId, entry.Played, entry.Won, entry.Drawn, entry.Lost,
                    entry.GoalsFor, entry.GoalsAgainst);
        }

        internal void RestorePlayedFixture(int fixtureIndex, MatchResult result, MatchDayResult detailedResult)
        {
            if (fixtureIndex < 0 || fixtureIndex >= Fixtures.Count || _playedFixtureIndexes.Contains(fixtureIndex))
                throw new FormatException("Saved league fixture index is invalid or duplicated.");
            if (result == null && detailedResult == null)
                throw new FormatException("A played fixture must contain a result.");
            LeagueFixture fixture = Fixtures[fixtureIndex];
            int homeGoals = detailedResult != null ? detailedResult.HomeGoals : result.HomeGoals;
            int awayGoals = detailedResult != null ? detailedResult.AwayGoals : result.AwayGoals;
            string homeId = detailedResult != null ? detailedResult.HomeClubId : result.HomeTeamId;
            string awayId = detailedResult != null ? detailedResult.AwayClubId : result.AwayTeamId;
            if (homeId != fixture.HomeClubId || awayId != fixture.AwayClubId)
                throw new FormatException("Saved match result does not match its fixture.");
            if (result != null) _results.Add(fixtureIndex, result);
            if (detailedResult != null) _detailedResults.Add(fixtureIndex, detailedResult);
            _playedFixtureIndexes.Add(fixtureIndex);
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

        public MatchDayResult PlayDetailedFixture(int fixtureIndex, Club homeClub, Club awayClub,
            MatchLineup homeLineup, MatchLineup awayLineup, MatchTactics homeTactics,
            MatchTactics awayTactics, MatchDaySettings settings,
            IEnumerable<MatchTacticalChange> homeChanges = null,
            IEnumerable<MatchTacticalChange> awayChanges = null, bool recordClubHistory = true)
        {
            if (fixtureIndex < 0 || fixtureIndex >= Fixtures.Count)
                throw new ArgumentOutOfRangeException(nameof(fixtureIndex));
            if (homeClub == null || awayClub == null)
                throw new ArgumentNullException("Both fixture clubs are required.");
            if (_playedFixtureIndexes.Contains(fixtureIndex))
                throw new InvalidOperationException("This fixture has already been played.");

            LeagueFixture fixture = Fixtures[fixtureIndex];
            if (fixture.HomeClubId != homeClub.Id || fixture.AwayClubId != awayClub.Id)
                throw new InvalidOperationException("The supplied clubs do not match the scheduled fixture.");

            string matchId = settings.MatchId ?? LeagueId + "_season_" + settings.SeasonNumber + "_fixture_" + fixtureIndex;
            if (recordClubHistory &&
                (homeClub.CompetitionHistory.HasRecorded(matchId) || awayClub.CompetitionHistory.HasRecorded(matchId)))
                throw new InvalidOperationException("This match is already present in a club's permanent history.");
            MatchDayResult result = _detailedSimulator.Simulate(homeClub, awayClub,
                homeLineup, awayLineup, homeTactics, awayTactics, settings, homeChanges, awayChanges);
            Table.RecordMatch(fixture.HomeClubId, fixture.AwayClubId, result.HomeGoals, result.AwayGoals);
            if (recordClubHistory)
            {
                homeClub.CompetitionHistory.RecordMatch(settings.SeasonNumber, matchId, result.HomeGoals, result.AwayGoals);
                awayClub.CompetitionHistory.RecordMatch(settings.SeasonNumber, matchId, result.AwayGoals, result.HomeGoals);
            }
            _detailedResults.Add(fixtureIndex, result);
            _playedFixtureIndexes.Add(fixtureIndex);
            return result;
        }

        /// <summary>
        /// Simulates an AI-controlled fixture without minute-by-minute playback while
        /// preserving player statistics, condition, club morale, history and league tables.
        /// </summary>
        public MatchDayResult PlayQuickFixture(int fixtureIndex, Club homeClub, Club awayClub,
            MatchLineup homeLineup, MatchLineup awayLineup, MatchTactics homeTactics,
            MatchTactics awayTactics, MatchDaySettings settings, bool recordClubHistory = true)
        {
            if (fixtureIndex < 0 || fixtureIndex >= Fixtures.Count)
                throw new ArgumentOutOfRangeException(nameof(fixtureIndex));
            if (homeClub == null || awayClub == null || settings == null)
                throw new ArgumentNullException("Both clubs and match settings are required.");
            if (_playedFixtureIndexes.Contains(fixtureIndex))
                throw new InvalidOperationException("This fixture has already been played.");

            LeagueFixture fixture = Fixtures[fixtureIndex];
            if (fixture.HomeClubId != homeClub.Id || fixture.AwayClubId != awayClub.Id)
                throw new InvalidOperationException("The supplied clubs do not match the scheduled fixture.");
            string matchId = settings.MatchId ?? LeagueId + "_season_" +
                settings.SeasonNumber + "_fixture_" + fixtureIndex;
            if (recordClubHistory &&
                (homeClub.CompetitionHistory.HasRecorded(matchId) ||
                 awayClub.CompetitionHistory.HasRecorded(matchId)))
                throw new InvalidOperationException("This match is already present in a club's permanent history.");

            MatchDayResult result = _quickSimulator.Simulate(homeClub, awayClub,
                homeLineup, awayLineup, homeTactics, awayTactics, settings);
            Table.RecordMatch(fixture.HomeClubId, fixture.AwayClubId,
                result.HomeGoals, result.AwayGoals);
            if (recordClubHistory)
            {
                homeClub.CompetitionHistory.RecordMatch(settings.SeasonNumber,
                    matchId, result.HomeGoals, result.AwayGoals);
                awayClub.CompetitionHistory.RecordMatch(settings.SeasonNumber,
                    matchId, result.AwayGoals, result.HomeGoals);
            }
            _detailedResults.Add(fixtureIndex, result);
            _playedFixtureIndexes.Add(fixtureIndex);
            return result;
        }

        /// <summary>Records a result produced by an externally-driven authoritative live session.</summary>
        public MatchDayResult RecordDetailedFixtureResult(int fixtureIndex, Club homeClub,
            Club awayClub, MatchDayResult result, MatchDaySettings settings,
            bool recordClubHistory = true)
        {
            if (fixtureIndex < 0 || fixtureIndex >= Fixtures.Count)
                throw new ArgumentOutOfRangeException(nameof(fixtureIndex));
            if (homeClub == null || awayClub == null || result == null || settings == null)
                throw new ArgumentNullException("Clubs, result and settings are required.");
            if (_playedFixtureIndexes.Contains(fixtureIndex))
                throw new InvalidOperationException("This fixture has already been played.");
            LeagueFixture fixture = Fixtures[fixtureIndex];
            if (fixture.HomeClubId != homeClub.Id || fixture.AwayClubId != awayClub.Id ||
                result.HomeClubId != homeClub.Id || result.AwayClubId != awayClub.Id)
                throw new InvalidOperationException("The live result does not match the scheduled fixture.");
            string matchId = settings.MatchId ?? LeagueId + "_season_" + settings.SeasonNumber + "_fixture_" + fixtureIndex;
            if (recordClubHistory &&
                (homeClub.CompetitionHistory.HasRecorded(matchId) || awayClub.CompetitionHistory.HasRecorded(matchId)))
                throw new InvalidOperationException("This match is already present in a club's permanent history.");
            Table.RecordMatch(fixture.HomeClubId, fixture.AwayClubId, result.HomeGoals, result.AwayGoals);
            if (recordClubHistory)
            {
                homeClub.CompetitionHistory.RecordMatch(settings.SeasonNumber, matchId, result.HomeGoals, result.AwayGoals);
                awayClub.CompetitionHistory.RecordMatch(settings.SeasonNumber, matchId, result.AwayGoals, result.HomeGoals);
            }
            _detailedResults.Add(fixtureIndex, result);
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

        public bool IsComplete => _playedFixtureIndexes.Count == Fixtures.Count;

        public bool IsFixturePlayed(int fixtureIndex)
        {
            return _playedFixtureIndexes.Contains(fixtureIndex);
        }
    }
}