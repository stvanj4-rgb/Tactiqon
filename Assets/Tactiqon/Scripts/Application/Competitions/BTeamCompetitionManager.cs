using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Competitions;
using Tactiqon.Domain.Players;
using Tactiqon.Simulation.Matches;

namespace Tactiqon.Application.Competitions
{
    /// <summary>
    /// Runs two independent reserve divisions per country. Membership is derived from
    /// clubs that actually operate a B-team; divisions remain empty until at least four
    /// eligible clubs exist, and their size is determined by the available participants.
    /// </summary>
    public sealed class BTeamCompetitionManager
    {
        private readonly GeneratedFootballWorld _world;
        private readonly int _seasonNumber;
        private readonly Dictionary<string, LeagueSeason> _leagues =
            new Dictionary<string, LeagueSeason>(StringComparer.Ordinal);
        private readonly Dictionary<string, List<string>> _divisionMembership =
            new Dictionary<string, List<string>>(StringComparer.Ordinal);
        private readonly HashSet<int> _playedRounds = new HashSet<int>();
        private bool _finalized;

        public int SeasonNumber => _seasonNumber;
        public IReadOnlyDictionary<string, LeagueSeason> Leagues => _leagues;
        public int LeagueCount => _leagues.Count;
        public bool IsComplete => _leagues.Values.All(item => item.IsComplete);

        public BTeamCompetitionManager(GeneratedFootballWorld world, int seasonNumber)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            if (seasonNumber < 1) throw new ArgumentOutOfRangeException(nameof(seasonNumber));
            _seasonNumber = seasonNumber;

            foreach (FootballCountry country in world.World.Countries)
            {
                List<Club> countryClubs = country.Leagues.SelectMany(league => league.ClubIds)
                    .Distinct(StringComparer.Ordinal).Select(id => world.Clubs[id]).ToList();
                List<Club> participants = countryClubs.Where(club => club.Squads.IsBTeamUnlocked).ToList();
                foreach (Club club in participants)
                    BTeamSquadGenerator.EnsureManagedSquad(world, club,
                        world.Seed ^ StableHash(club.Id));

                // Every country starts with two reserve divisions. Only four clubs are
                // guaranteed an initial place; additional activated B-teams are admitted
                // dynamically and all available places are filled in pairs.
                while (participants.Count < 8 || participants.Count % 2 != 0)
                {
                    Club candidate = countryClubs.Where(club => !club.Squads.IsBTeamUnlocked)
                        .OrderByDescending(club => club.Squad.Average(player => player.OverallRating))
                        .ThenBy(club => club.Id, StringComparer.Ordinal).FirstOrDefault();
                    if (candidate == null) break;
                    candidate.Squads.CreateBTeam();
                    BTeamSquadGenerator.EnsureManagedSquad(world, candidate,
                        world.Seed ^ StableHash(candidate.Id));
                    participants.Add(candidate);
                }

                participants = participants.Where(club =>
                        club.Squads.GetPlayers(ClubTeamType.BTeam).Count >= 11)
                    .OrderByDescending(club => club.Squad.Average(player => player.OverallRating))
                    .ThenBy(club => club.Id, StringComparer.Ordinal).ToList();

                // Existing league assignments survive season changes and save/load.
                string firstId = country.Id + "_b1";
                string secondId = country.Id + "_b2";
                List<Club> first = participants.Where(club => club.BTeamLeagueId == firstId).ToList();
                List<Club> second = participants.Where(club => club.BTeamLeagueId == secondId).ToList();
                List<Club> unassigned = participants.Where(club =>
                    club.BTeamLeagueId != firstId && club.BTeamLeagueId != secondId).ToList();

                if (first.Count == 0 && second.Count == 0)
                {
                    if (participants.Count < 4) continue;
                    int usableCount = participants.Count - participants.Count % 2;
                    int firstCount = usableCount / 2;
                    if (firstCount % 2 != 0) firstCount--;
                    first = participants.Take(firstCount).ToList();
                    second = participants.Skip(firstCount).Take(usableCount - firstCount).ToList();
                }
                else
                {
                    if (first.Count % 2 != 0 || second.Count % 2 != 0 || unassigned.Count % 2 != 0)
                        throw new InvalidOperationException("Existing B-team division membership must remain balanced and even.");
                    for (int index = 0; index < unassigned.Count; index += 2)
                    {
                        List<Club> target = first.Count <= second.Count ? first : second;
                        target.Add(unassigned[index]);
                        target.Add(unassigned[index + 1]);
                    }
                }

                if (first.Count < 2 || second.Count < 2) continue;
                AddDivision(firstId, first);
                AddDivision(secondId, second);
            }
        }

        private void AddDivision(string leagueId, IEnumerable<Club> clubs)
        {
            List<string> ids = clubs.Select(club => club.Id).ToList();
            _leagues.Add(leagueId, new LeagueSeason(leagueId, ids));
            _divisionMembership.Add(leagueId, ids);
            foreach (string clubId in ids) _world.Clubs[clubId].AssignBTeamLeague(leagueId);
        }

        private void RefreshUnstartedMembership(DateTime contractStartDate)
        {
            foreach (FootballCountry country in _world.World.Countries)
            {
                List<Club> clubs = country.Leagues.SelectMany(league => league.ClubIds)
                    .Distinct(StringComparer.Ordinal).Select(id => _world.Clubs[id]).ToList();
                List<Club> participants = clubs.Where(club => club.Squads.IsBTeamUnlocked).ToList();
                foreach (Club club in participants)
                    BTeamSquadGenerator.EnsureManagedSquad(_world, club,
                        _world.Seed ^ StableHash(club.Id), contractStartDate);

                while (participants.Count < 8 || participants.Count % 2 != 0)
                {
                    Club candidate = clubs.Where(club => !club.Squads.IsBTeamUnlocked)
                        .OrderByDescending(club => club.Squad.Average(player => player.OverallRating))
                        .ThenBy(club => club.Id, StringComparer.Ordinal).FirstOrDefault();
                    if (candidate == null) break;
                    candidate.Squads.CreateBTeam();
                    BTeamSquadGenerator.EnsureManagedSquad(_world, candidate,
                        _world.Seed ^ StableHash(candidate.Id), contractStartDate);
                    participants.Add(candidate);
                }

                string firstId = country.Id + "_b1";
                string secondId = country.Id + "_b2";
                List<Club> first = participants.Where(club => club.BTeamLeagueId == firstId).ToList();
                List<Club> second = participants.Where(club => club.BTeamLeagueId == secondId).ToList();
                List<Club> unassigned = participants.Where(club =>
                    club.BTeamLeagueId != firstId && club.BTeamLeagueId != secondId).ToList();

                if (first.Count == 0 && second.Count == 0)
                {
                    int usableCount = participants.Count - participants.Count % 2;
                    int firstCount = usableCount / 2;
                    if (firstCount % 2 != 0) firstCount--;
                    first = participants.OrderByDescending(club => club.Squad.Average(player => player.OverallRating))
                        .ThenBy(club => club.Id, StringComparer.Ordinal).Take(firstCount).ToList();
                    var firstIds = new HashSet<string>(first.Select(club => club.Id), StringComparer.Ordinal);
                    second = participants.Where(club => !firstIds.Contains(club.Id))
                        .Take(usableCount - firstCount).ToList();
                    unassigned.Clear();
                }
                else
                {
                    if (first.Count % 2 != 0 || second.Count % 2 != 0 || unassigned.Count % 2 != 0)
                        throw new InvalidOperationException("Unstarted B-team divisions must have even participant counts.");
                    for (int index = 0; index < unassigned.Count; index += 2)
                    {
                        List<Club> target = first.Count <= second.Count ? first : second;
                        target.Add(unassigned[index]);
                        target.Add(unassigned[index + 1]);
                    }
                }

                if (first.Count < 4 || second.Count < 4 ||
                    first.Count % 2 != 0 || second.Count % 2 != 0)
                    throw new InvalidOperationException("Each country must maintain two even B-team divisions with at least four clubs.");

                if (!new HashSet<string>(_divisionMembership[firstId], StringComparer.Ordinal)
                        .SetEquals(first.Select(club => club.Id)) ||
                    !new HashSet<string>(_divisionMembership[secondId], StringComparer.Ordinal)
                        .SetEquals(second.Select(club => club.Id)))
                {
                    _divisionMembership[firstId] = first.Select(club => club.Id).ToList();
                    _divisionMembership[secondId] = second.Select(club => club.Id).ToList();
                    _leagues[firstId] = new LeagueSeason(firstId, _divisionMembership[firstId]);
                    _leagues[secondId] = new LeagueSeason(secondId, _divisionMembership[secondId]);
                    foreach (string clubId in _divisionMembership[firstId])
                        _world.Clubs[clubId].AssignBTeamLeague(firstId);
                    foreach (string clubId in _divisionMembership[secondId])
                        _world.Clubs[clubId].AssignBTeamLeague(secondId);
                }
            }
        }

        public LeagueSeason GetLeague(string leagueId)
        {
            if (string.IsNullOrWhiteSpace(leagueId)) throw new ArgumentException("League id is required.", nameof(leagueId));
            if (!_leagues.TryGetValue(leagueId, out LeagueSeason league))
                throw new KeyNotFoundException("B-team league does not exist: " + leagueId);
            return league;
        }

        public void PrepareForMatchDate(DateTime matchDate)
        {
            if (_playedRounds.Count == 0 &&
                _leagues.Values.All(league =>
                    league.Results.Count == 0 && league.DetailedResults.Count == 0))
                RefreshUnstartedMembership(matchDate);
        }

        public IReadOnlyList<MatchDayResult> PlayRound(int round, DateTime matchDate, int seed)
        {
            if (_finalized) throw new InvalidOperationException("A finalized B-team season cannot accept fixtures.");
            if (round < 1) throw new ArgumentOutOfRangeException(nameof(round));
            if (_playedRounds.Contains(round)) throw new InvalidOperationException("This B-team world round has already been played.");
            PrepareForMatchDate(matchDate);

            var results = new List<MatchDayResult>();
            foreach (KeyValuePair<string, LeagueSeason> pair in _leagues.OrderBy(item => item.Key, StringComparer.Ordinal))
            {
                LeagueSeason league = pair.Value;
                for (int index = 0; index < league.Fixtures.Count; index++)
                {
                    LeagueFixture fixture = league.Fixtures[index];
                    if (fixture.Round != round || league.IsFixturePlayed(index)) continue;
                    Club home = _world.Clubs[fixture.HomeClubId];
                    Club away = _world.Clubs[fixture.AwayClubId];
                    int matchSeed = seed ^ StableHash(pair.Key) ^ (index * 7919);
                    MatchFormation formation = MatchFormation.Create433();
                    MatchLineup homeLineup = BuildLineup(home, matchSeed, matchDate);
                    MatchLineup awayLineup = BuildLineup(away, ~matchSeed, matchDate);
                    MatchTactics homeTactics = BuildTactics(home);
                    MatchTactics awayTactics = BuildTactics(away);
                    var settings = new MatchDaySettings(matchSeed, _seasonNumber, matchDate, 60,
                        pair.Key + "_season_" + _seasonNumber + "_round_" + round + "_fixture_" + index);
                    MatchDayResult result = league.PlayQuickFixture(index, home, away,
                        homeLineup, awayLineup, homeTactics, awayTactics, settings,
                        recordClubHistory: false);
                    results.Add(result);
                }
            }

            // Mark the world round only after every fixture has completed successfully.
            // A lineup/simulation failure must not leave a falsely completed B-team round.
            _playedRounds.Add(round);
            return results.AsReadOnly();
        }

        public void RestoreLeague(LeagueSeason league)
        {
            if (league == null || !_leagues.ContainsKey(league.LeagueId))
                throw new FormatException("Saved B-team competition references an unknown division.");
            string countryId = league.LeagueId.Substring(0, league.LeagueId.Length - 3);
            List<string> members = league.Table.Standings.Select(item => item.ClubId).ToList();
            if (members.Count < 2 || members.Count % 2 != 0 ||
                members.Distinct(StringComparer.Ordinal).Count() != members.Count ||
                members.Any(id => !_world.Clubs.TryGetValue(id, out Club club) ||
                    club.CountryId != countryId || !club.Squads.IsBTeamUnlocked ||
                    club.Squads.GetPlayers(ClubTeamType.BTeam).Count < 11))
                throw new FormatException("Saved B-team division contains an invalid club or squad.");
            string otherId = countryId + (league.LeagueId.EndsWith("_b1", StringComparison.Ordinal) ? "_b2" : "_b1");
            if (_divisionMembership.ContainsKey(otherId) &&
                _divisionMembership[otherId].Intersect(members, StringComparer.Ordinal).Any())
                throw new FormatException("A club cannot belong to both B-team divisions.");
            _divisionMembership[league.LeagueId].Clear();
            _divisionMembership[league.LeagueId].AddRange(members);
            foreach (string clubId in members) _world.Clubs[clubId].AssignBTeamLeague(league.LeagueId);
            _leagues[league.LeagueId] = league;
        }

        public void RestorePlayedRounds(IEnumerable<int> rounds)
        {
            if (rounds == null) throw new ArgumentNullException(nameof(rounds));
            foreach (int round in rounds)
                if (round < 1 || !_playedRounds.Add(round))
                    throw new FormatException("Saved B-team world rounds are invalid or duplicated.");
        }

        public IReadOnlyCollection<int> PlayedRounds => _playedRounds;

        public IReadOnlyList<string> GetDivisionClubIds(string leagueId)
        {
            if (!_divisionMembership.TryGetValue(leagueId, out List<string> ids))
                throw new KeyNotFoundException("B-team division does not exist: " + leagueId);
            return ids.AsReadOnly();
        }

        public void ValidateCanFinalizeSeason()
        {
            if (_finalized) throw new InvalidOperationException("B-team season has already been finalized.");
            if (_world.World.Countries.Count != 5 || _leagues.Count != 10 ||
                _divisionMembership.Count != 10)
                throw new InvalidOperationException("Every country must have exactly two B-team divisions before season finalization.");

            foreach (FootballCountry country in _world.World.Countries)
            {
                string firstId = country.Id + "_b1";
                string secondId = country.Id + "_b2";
                if (!_leagues.TryGetValue(firstId, out LeagueSeason first) ||
                    !_leagues.TryGetValue(secondId, out LeagueSeason second) ||
                    !_divisionMembership.TryGetValue(firstId, out List<string> firstMembers) ||
                    !_divisionMembership.TryGetValue(secondId, out List<string> secondMembers) ||
                    !first.IsComplete || !second.IsComplete)
                    throw new InvalidOperationException("Both B-team divisions in every country must be complete before season finalization.");

                ValidateDivisionMembership(country.Id, firstId, first, firstMembers);
                ValidateDivisionMembership(country.Id, secondId, second, secondMembers);
                if (firstMembers.Intersect(secondMembers, StringComparer.Ordinal).Any())
                    throw new InvalidOperationException("A club cannot belong to both B-team divisions.");
                if (first.Table.Standings.Count == 0 || second.Table.Standings.Count == 0 ||
                    !firstMembers.Contains(first.Table.Standings.Last().ClubId) ||
                    !secondMembers.Contains(second.Table.Standings.First().ClubId) ||
                    first.Table.Standings.Last().ClubId == second.Table.Standings.First().ClubId)
                    throw new InvalidOperationException("B-team promotion and relegation candidates are inconsistent.");
            }
        }

        private void ValidateDivisionMembership(string countryId, string leagueId,
            LeagueSeason league, List<string> members)
        {
            if (members == null || members.Count < 4 || members.Count % 2 != 0 ||
                members.Distinct(StringComparer.Ordinal).Count() != members.Count ||
                league.Table.Standings.Count != members.Count ||
                !new HashSet<string>(members, StringComparer.Ordinal)
                    .SetEquals(league.Table.Standings.Select(entry => entry.ClubId)))
                throw new InvalidOperationException("A B-team division has invalid or inconsistent membership: " + leagueId);

            foreach (string clubId in members)
            {
                if (!_world.Clubs.TryGetValue(clubId, out Club club) ||
                    club.CountryId != countryId || !club.Squads.IsBTeamUnlocked ||
                    club.Squads.GetPlayers(ClubTeamType.BTeam).Count < 11 ||
                    club.BTeamLeagueId != leagueId)
                    throw new InvalidOperationException("A B-team club assignment does not match its division: " + clubId);
            }
        }

        public LeagueMovementReport FinalizeSeason()
        {
            ValidateCanFinalizeSeason();

            // Prepare every country's exchange before mutating any membership or club.
            var replacements = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            var movements = new List<ClubLeagueMovement>();
            foreach (FootballCountry country in _world.World.Countries)
            {
                string firstId = country.Id + "_b1";
                string secondId = country.Id + "_b2";
                List<string> firstMembers = _divisionMembership[firstId].ToList();
                List<string> secondMembers = _divisionMembership[secondId].ToList();
                string relegated = _leagues[firstId].Table.Standings.Last().ClubId;
                string promoted = _leagues[secondId].Table.Standings.First().ClubId;
                firstMembers.Remove(relegated);
                secondMembers.Remove(promoted);
                firstMembers.Add(promoted);
                secondMembers.Add(relegated);
                replacements.Add(firstId, firstMembers);
                replacements.Add(secondId, secondMembers);
                movements.Add(new ClubLeagueMovement(promoted, country.Id, secondId, firstId,
                    2, 1, LeagueMovementDirection.Promoted));
                movements.Add(new ClubLeagueMovement(relegated, country.Id, firstId, secondId,
                    1, 2, LeagueMovementDirection.Relegated));
            }

            foreach (KeyValuePair<string, List<string>> replacement in replacements)
            {
                List<string> members = _divisionMembership[replacement.Key];
                members.Clear();
                members.AddRange(replacement.Value);
                foreach (string clubId in replacement.Value)
                    _world.Clubs[clubId].AssignBTeamLeague(replacement.Key);
            }

            _finalized = true;
            return new LeagueMovementReport(movements);
        }

        private static MatchLineup BuildLineup(Club club, int seed, DateTime matchDate)
        {
            MatchFormation formation = (seed & int.MaxValue) % 2 == 0
                ? MatchFormation.Create433() : MatchFormation.Create4231();
            MatchSquadRecommendation recommendation = MatchSquadAnalyzer.RecommendBTeam(club, formation,
                matchDate: matchDate);
            List<Player> starters = recommendation.StartingEleven.ToList();
            // Enforce the competition registration limit at the final lineup boundary as
            // well as in the squad recommender. A B-team may use no more than three
            // first-team players across the entire match squad, including substitutes.
            int firstTeamStarterCount = starters.Count(player =>
                club.Squads.GetPlayers(ClubTeamType.FirstTeam).Any(first => first.Id == player.Id));
            if (firstTeamStarterCount > 3)
                throw new InvalidOperationException("B-team lineup recommendation exceeded the first-team player limit.");
            int remainingFirstTeamSlots = 3 - firstTeamStarterCount;
            List<Player> bench = new List<Player>();
            foreach (Player player in recommendation.Bench)
            {
                bool isFirstTeamPlayer = club.Squads.GetPlayers(ClubTeamType.FirstTeam)
                    .Any(first => first.Id == player.Id);
                if (isFirstTeamPlayer && remainingFirstTeamSlots == 0) continue;
                bench.Add(player);
                if (isFirstTeamPlayer) remainingFirstTeamSlots--;
                if (bench.Count == 9) break;
            }
            var substitutions = new List<PlannedSubstitution>();
            int changes = Math.Min(3, bench.Count);
            for (int i = 0; i < changes; i++)
                substitutions.Add(new PlannedSubstitution(60 + i * 10, starters[10 - i].Id, bench[i].Id));
            return new MatchLineup(club, ClubTeamType.BTeam,
                starters.Select(player => player.Id), bench.Select(player => player.Id),
                substitutions, formation);
        }

        private static MatchTactics BuildTactics(Club club)
        {
            IReadOnlyList<Player> players = club.Squads.GetPlayers(ClubTeamType.BTeam);
            double passing = players.Average(player => player.Attributes.Passing);
            double stamina = players.Average(player => player.Attributes.Stamina);
            double pace = players.Average(player => player.Attributes.Pace);
            return new MatchTactics(Clamp((int)Math.Round(38 + stamina * 0.25), 35, 70),
                Clamp((int)Math.Round(45 + passing * 0.18), 35, 72), 50,
                Clamp((int)Math.Round(40 + pace * 0.17), 35, 68), 50);
        }

        private static int StableHash(string value)
        {
            unchecked { int hash = 17; foreach (char character in value) hash = hash * 31 + character; return hash; }
        }

        private static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;
    }
}
