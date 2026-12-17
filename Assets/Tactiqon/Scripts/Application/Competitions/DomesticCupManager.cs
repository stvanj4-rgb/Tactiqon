using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain;
using Tactiqon.Domain.Competitions;
using Tactiqon.Simulation.Matches;

namespace Tactiqon.Application.Competitions
{
    /// <summary>One open-entry knockout cup for each of the five countries.</summary>
    public sealed class DomesticCupManager
    {
        private readonly Dictionary<string, KnockoutCompetitionSeason> _cups =
            new Dictionary<string, KnockoutCompetitionSeason>(StringComparer.Ordinal);
        private readonly HashSet<int> _playedRounds = new HashSet<int>();
        private string _pendingCountryId;
        private int _pendingRound;

        public int SeasonNumber { get; }
        public IReadOnlyDictionary<string, KnockoutCompetitionSeason> Cups => _cups;
        public int CupCount => _cups.Count;
        public bool IsComplete => _cups.Count == 5 && _cups.Values.All(cup => cup.IsComplete);
        public IReadOnlyCollection<int> PlayedRounds => _playedRounds;

        public DomesticCupManager(GeneratedFootballWorld world, int seasonNumber, int seed)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (seasonNumber < 1) throw new ArgumentOutOfRangeException(nameof(seasonNumber));
            SeasonNumber = seasonNumber;
            foreach (FootballCountry country in world.World.Countries)
            {
                List<string> participants = country.Leagues.SelectMany(league => league.ClubIds)
                    .Distinct(StringComparer.Ordinal).ToList();
                if (participants.Count != 68)
                    throw new InvalidOperationException("Each domestic cup must include all 68 senior clubs in its country.");
                _cups.Add(country.Id, new KnockoutCompetitionSeason(
                    country.Id + "_domestic_cup", world, seasonNumber, participants,
                    seed ^ StableHash(country.Id)));
            }
        }

        public IReadOnlyList<MatchDayResult> PlayRound(int round, DateTime matchDate, int seed)
        {
            if (round < 1) throw new ArgumentOutOfRangeException(nameof(round));
            if (_pendingCountryId != null)
                throw new InvalidOperationException("Complete the deferred managed cup fixture before advancing another round.");
            if (_playedRounds.Contains(round))
                throw new InvalidOperationException("This domestic cup round has already been played.");
            var results = new List<MatchDayResult>();
            foreach (KeyValuePair<string, KnockoutCompetitionSeason> cup in _cups.OrderBy(item => item.Key, StringComparer.Ordinal))
            {
                if (cup.Value.IsComplete) continue;
                if (cup.Value.CurrentRound != round)
                    throw new InvalidOperationException("Domestic cups are not at the same round.");
                results.AddRange(cup.Value.PlayRound(matchDate,
                    seed ^ StableHash(cup.Key) ^ (round * 7919)).Select(item => item.Result));
            }
            _playedRounds.Add(round);
            return results.AsReadOnly();
        }

        /// <summary>
        /// Runs every country's cup round while leaving the managed club's own
        /// knockout fixture pending for a full live match.
        /// </summary>
        public KnockoutFixture PlayRoundWithDeferredManagedFixture(int round,
            DateTime matchDate, int seed, string managedClubId, out string managedCountryId)
        {
            if (round < 1) throw new ArgumentOutOfRangeException(nameof(round));
            if (string.IsNullOrWhiteSpace(managedClubId))
                throw new ArgumentException("Managed club id is required.", nameof(managedClubId));
            if (_playedRounds.Contains(round) || _pendingCountryId != null)
                throw new InvalidOperationException("The domestic cup round is already played or has a pending managed fixture.");

            KnockoutFixture deferred = null;
            managedCountryId = null;
            foreach (KeyValuePair<string, KnockoutCompetitionSeason> cup in
                _cups.OrderBy(item => item.Key, StringComparer.Ordinal))
            {
                if (cup.Value.IsComplete) continue;
                if (cup.Value.CurrentRound != round)
                    throw new InvalidOperationException("Domestic cups are not at the same round.");
                if (cup.Value.CurrentFixtures.Any(item =>
                    item.HomeClubId == managedClubId || item.AwayClubId == managedClubId))
                {
                    deferred = cup.Value.PlayRoundWithDeferredManagedFixture(
                        matchDate, seed ^ StableHash(cup.Key) ^ (round * 7919), managedClubId);
                    if (deferred != null)
                    {
                        managedCountryId = cup.Key;
                        _pendingCountryId = cup.Key;
                        _pendingRound = round;
                    }
                }
                else
                {
                    cup.Value.PlayRound(matchDate, seed ^ StableHash(cup.Key) ^ (round * 7919));
                }
            }

            if (deferred == null) _playedRounds.Add(round);
            return deferred;
        }

        public void CompleteDeferredManagedFixture(MatchDayResult result)
        {
            if (_pendingCountryId == null || _pendingRound < 1)
                throw new InvalidOperationException("There is no deferred domestic cup fixture.");
            _cups[_pendingCountryId].CompleteDeferredManagedFixture(result);
            _playedRounds.Add(_pendingRound);
            _pendingCountryId = null;
            _pendingRound = 0;
        }

        internal void RestoreDeferredManagedFixture(string countryId, int round,
            int fixtureIndex, DateTime matchDate, int matchSeed)
        {
            if (_pendingCountryId != null || round < 1 || _playedRounds.Contains(round) ||
                !_cups.TryGetValue(countryId, out KnockoutCompetitionSeason cup) ||
                cup.CurrentRound != round)
                throw new FormatException("Saved domestic cup deferred fixture metadata is invalid.");
            cup.RestoreDeferredManagedFixture(fixtureIndex, matchDate, matchSeed);
            _pendingCountryId = countryId;
            _pendingRound = round;
        }

        public KnockoutCompetitionSeason GetCup(string countryId)
        {
            if (string.IsNullOrWhiteSpace(countryId)) throw new ArgumentException("Country id is required.", nameof(countryId));
            if (!_cups.TryGetValue(countryId, out KnockoutCompetitionSeason cup))
                throw new KeyNotFoundException("Domestic cup does not exist for country: " + countryId);
            return cup;
        }

        public void RestorePlayedRounds(IEnumerable<int> rounds)
        {
            if (rounds == null) throw new ArgumentNullException(nameof(rounds));
            foreach (int round in rounds)
                if (round < 1 || !_playedRounds.Add(round))
                    throw new FormatException("Saved domestic cup rounds are invalid or duplicated.");
        }

        internal void RestoreCup(string countryId, KnockoutCompetitionSeason cup)
        {
            if (string.IsNullOrWhiteSpace(countryId) || cup == null ||
                !_cups.ContainsKey(countryId) || cup.CompetitionId != countryId + "_domestic_cup" ||
                cup.SeasonNumber != SeasonNumber)
                throw new FormatException("Saved domestic cup references an unknown or mismatched competition.");
            _cups[countryId] = cup;
        }

        private static int StableHash(string value)
        {
            unchecked { int hash = 17; foreach (char character in value) hash = hash * 31 + character; return hash; }
        }
    }
}
