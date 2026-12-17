using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Application.Competitions;
using Tactiqon.Domain;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Competitions;
using Tactiqon.Domain.Players;
using Tactiqon.Simulation.Matches;
using UnityEngine;

namespace Tactiqon.Application.Career
{
    /// <summary>Persists domestic league schedules, standings and authoritative match records.</summary>
    [Serializable]
    public sealed class WorldCompetitionSaveSnapshot
    {
        public int SchemaVersion = 4;
        public int SeasonNumber;
        public LeagueData[] Leagues;
        public LeagueData[] AcademyLeagues;
        public LeagueData[] BTeamLeagues;
        public DomesticCupData[] DomesticCups;
        public ChampionsLeagueData ChampionsLeague;
        public int[] PlayedWorldRounds;
        public int[] PlayedBTeamRounds;
        public int[] PlayedDomesticCupRounds;
        public bool HasDeferredRound;
        public DeferredRoundData DeferredRound;
        public LiveMatchControllerSaveSnapshot LiveMatch;

        public static WorldCompetitionSaveSnapshot Capture(WorldCompetitionManager manager)
        {
            if (manager == null) throw new ArgumentNullException(nameof(manager));
            if (manager.HasFinalizedSeason)
                throw new InvalidOperationException("A finalized season must be replaced by its next-season competition manager before saving.");
            if (manager.HasDeferredManagedRound && manager.DeferredLiveController == null)
                throw new InvalidOperationException("Register the active live match controller before saving a deferred managed round.");
            var snapshot = new WorldCompetitionSaveSnapshot
            {
                SeasonNumber = manager.SeasonNumber,
                Leagues = manager.Leagues.Values.OrderBy(item => item.LeagueId, StringComparer.Ordinal)
                    .Select(LeagueData.Capture).ToArray(),
                AcademyLeagues = manager.AcademyCompetitions.Leagues.Values
                    .OrderBy(item => item.LeagueId, StringComparer.Ordinal)
                    .Select(LeagueData.Capture).ToArray(),
                BTeamLeagues = manager.BTeamCompetitions.Leagues.Values
                    .OrderBy(item => item.LeagueId, StringComparer.Ordinal)
                    .Select(LeagueData.Capture).ToArray(),
                DomesticCups = manager.DomesticCups.Cups.OrderBy(item => item.Key, StringComparer.Ordinal)
                    .Select(item => DomesticCupData.Capture(item.Key, item.Value)).ToArray(),
                ChampionsLeague = ChampionsLeagueData.Capture(manager.ChampionsLeague),
                PlayedWorldRounds = manager.PlayedWorldRounds.OrderBy(value => value).ToArray(),
                PlayedBTeamRounds = manager.BTeamCompetitions.PlayedRounds.OrderBy(value => value).ToArray(),
                PlayedDomesticCupRounds = manager.DomesticCups.PlayedRounds.OrderBy(value => value).ToArray(),
                HasDeferredRound = manager.HasDeferredManagedRound,
                DeferredRound = manager.HasDeferredManagedRound ? new DeferredRoundData
                {
                    Round = manager.DeferredRoundNumber,
                    MatchDate = manager.DeferredRoundDate.ToString("O", System.Globalization.CultureInfo.InvariantCulture),
                    LeagueId = manager.DeferredLeagueId,
                    FixtureIndex = manager.DeferredFixtureIndex,
                    WeatherFactor = manager.DeferredWeatherFactor,
                    MatchImportance = manager.DeferredMatchImportance,
                    MatchKind = manager.DeferredMatchKind,
                    TeamType = manager.DeferredTeamType,
                    ManagedClubId = manager.DeferredManagedClubId,
                    WorldSeed = manager.DeferredWorldRoundSeed
                } : null,
                LiveMatch = manager.HasDeferredManagedRound
                    ? manager.DeferredLiveController.CaptureSaveSnapshot() : null
            };
            snapshot.Validate();
            return snapshot;
        }

        public string ToJson()
        {
            Validate();
            return JsonUtility.ToJson(this, false);
        }

        public static WorldCompetitionSaveSnapshot FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException("Competition snapshot JSON is empty.", nameof(json));
            WorldCompetitionSaveSnapshot snapshot;
            try { snapshot = JsonUtility.FromJson<WorldCompetitionSaveSnapshot>(json); }
            catch (Exception exception) { throw new FormatException("Competition snapshot JSON is invalid.", exception); }
            if (snapshot == null) throw new FormatException("Competition snapshot is empty.");
            snapshot.Validate();
            return snapshot;
        }

        public WorldCompetitionManager Restore(GeneratedFootballWorld world, string managedClubId = null)
        {
            Validate();
            if (world == null) throw new ArgumentNullException(nameof(world));
            var manager = new WorldCompetitionManager(world, SeasonNumber);
            if (manager.LeagueCount != Leagues.Length)
                throw new FormatException("Saved competition league count does not match the football world.");
            foreach (LeagueData data in Leagues)
                manager.RestoreLeague(data.Restore(world));
            if (AcademyLeagues != null)
            {
                if (AcademyLeagues.Length != manager.AcademyCompetitions.LeagueCount)
                    throw new FormatException("Saved academy league count does not match the football world.");
                foreach (LeagueData data in AcademyLeagues)
                    manager.RestoreAcademyLeague(data.RestoreAcademy(world));
            }
            if (BTeamLeagues != null)
            {
                if (BTeamLeagues.Length != manager.BTeamCompetitions.LeagueCount)
                    throw new FormatException("Saved B-team league count does not match the generated world.");
                foreach (LeagueData data in BTeamLeagues)
                    manager.RestoreBTeamLeague(data.RestoreBTeam(world));
            }
            if (PlayedBTeamRounds != null)
                manager.RestorePlayedBTeamRounds(PlayedBTeamRounds);
            if (DomesticCups != null)
            {
                if (DomesticCups.Length != manager.DomesticCups.CupCount)
                    throw new FormatException("Saved domestic cup count does not match the football world.");
                foreach (DomesticCupData data in DomesticCups)
                {
                    bool allowPartialCurrent = (HasDeferredRound ||
                        (DeferredRound != null && DeferredRound.Round > 0)) &&
                        DeferredRound != null && DeferredRound.MatchKind == 3 &&
                        DeferredRound.LeagueId == data.CompetitionId;
                    manager.RestoreDomesticCup(data.Restore(world, allowPartialCurrent));
                }
            }
            if (PlayedDomesticCupRounds != null)
                manager.RestorePlayedDomesticCupRounds(PlayedDomesticCupRounds);
            if (ChampionsLeague != null)
            {
                int deferredChampionsMatchKind = HasDeferredRound ||
                    (DeferredRound != null && DeferredRound.Round > 0)
                    ? (DeferredRound == null ? 0 : DeferredRound.MatchKind) : 0;
                int deferredChampionsFixtureIndex = deferredChampionsMatchKind == 4 &&
                    DeferredRound != null ? DeferredRound.FixtureIndex : -1;
                manager.RestoreChampionsLeague(ChampionsLeague.Restore(world,
                    deferredChampionsMatchKind, deferredChampionsFixtureIndex));
            }
            manager.RestorePlayedWorldRounds(PlayedWorldRounds);
            if (HasDeferredRound || (DeferredRound != null && DeferredRound.Round > 0))
            {
                DateTime date = DateTime.Parse(DeferredRound.MatchDate,
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.RoundtripKind);
                manager.RestoreDeferredManagedRound(DeferredRound.Round, date,
                    DeferredRound.LeagueId, DeferredRound.FixtureIndex,
                    DeferredRound.WeatherFactor, DeferredRound.MatchImportance,
                    DeferredRound.MatchKind, DeferredRound.TeamType, LiveMatch,
                    string.IsNullOrWhiteSpace(managedClubId) ? DeferredRound.ManagedClubId : managedClubId,
                    DeferredRound.WorldSeed);
            }
            return manager;
        }

        public void Validate()
        {
            if (SchemaVersion < 1 || SchemaVersion > 4) throw new FormatException("Unsupported world competition snapshot version.");
            if (SeasonNumber < 1 || Leagues == null || PlayedWorldRounds == null)
                throw new FormatException("World competition snapshot is missing required data.");
            var leagueIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (LeagueData league in Leagues)
            {
                if (league == null) throw new FormatException("Competition snapshot contains an empty league.");
                league.Validate();
                if (!leagueIds.Add(league.LeagueId))
                    throw new FormatException("Competition snapshot contains duplicate league IDs.");
            }
            if (BTeamLeagues != null)
            {
                var bTeamIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (LeagueData league in BTeamLeagues)
                {
                    if (league == null) throw new FormatException("B-team snapshot contains an empty division.");
                    league.Validate();
                    if (!bTeamIds.Add(league.LeagueId))
                        throw new FormatException("B-team snapshot contains duplicate division IDs.");
                }
            }
            if (PlayedBTeamRounds != null)
            {
                var bTeamRounds = new HashSet<int>();
                foreach (int round in PlayedBTeamRounds)
                    if (round < 1 || round > 35 || !bTeamRounds.Add(round))
                        throw new FormatException("Played B-team rounds contain invalid or duplicate values.");
                // The B-team manager is also a supported standalone subsystem and may
                // advance its own fixtures before the senior world calendar is advanced.
                // The world orchestrator must never claim a completed week that the reserve
                // calendar has not processed, but reserve-only progress is valid and must save.
                if (BTeamLeagues != null && PlayedWorldRounds.Any(round => !bTeamRounds.Contains(round)))
                    throw new FormatException("Completed world calendar weeks must also be completed in the B-team calendar.");
                foreach (LeagueData league in BTeamLeagues ?? Array.Empty<LeagueData>())
                foreach (int round in bTeamRounds)
                    if (league.Fixtures.Any(fixture => fixture.Round == round) &&
                        !league.IsRoundFullyPlayed(round))
                        throw new FormatException("A completed B-team calendar week contains an unplayed reserve fixture.");
            }
            if (DomesticCups != null)
            {
                if (DomesticCups.Length != 5)
                    throw new FormatException("Domestic cup snapshot must contain exactly five national cups.");
                var cupIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (DomesticCupData cup in DomesticCups)
                {
                    if (cup == null) throw new FormatException("Domestic cup snapshot contains an empty cup.");
                    cup.Validate(SeasonNumber,
                        (HasDeferredRound || (DeferredRound != null && DeferredRound.Round > 0)) &&
                        DeferredRound != null && DeferredRound.MatchKind == 3 &&
                        DeferredRound.LeagueId == cup.CompetitionId);
                    if (!cupIds.Add(cup.CountryId))
                        throw new FormatException("Domestic cup snapshot contains duplicate countries.");
                }
            }
            if (PlayedDomesticCupRounds != null)
            {
                var cupRounds = new HashSet<int>();
                foreach (int round in PlayedDomesticCupRounds)
                    if (round < 1 || round > 7 || !cupRounds.Add(round))
                        throw new FormatException("Played domestic cup rounds are invalid or duplicated.");
            }
            if (ChampionsLeague != null)
                ChampionsLeague.Validate(SeasonNumber,
                    HasDeferredRound || (DeferredRound != null && DeferredRound.Round > 0)
                        ? (DeferredRound == null ? 0 : DeferredRound.MatchKind) : 0,
                    HasDeferredRound || (DeferredRound != null && DeferredRound.Round > 0)
                        ? (DeferredRound == null ? -1 : DeferredRound.FixtureIndex) : -1);
            if (AcademyLeagues != null)
            {
                if (AcademyLeagues.Length != 50)
                    throw new FormatException("Academy competition snapshot must contain 50 divisions.");
                var academyIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (LeagueData league in AcademyLeagues)
                {
                    if (league == null) throw new FormatException("Academy snapshot contains an empty league.");
                    league.Validate();
                    if (!academyIds.Add(league.LeagueId))
                        throw new FormatException("Academy snapshot contains duplicate league IDs.");
                }
            }
            // Unity JsonUtility may deserialize a null serializable class field as an empty
            // instance. Use the explicit flag for new saves and infer presence from Round
            // for older saves that predate the flag.
            bool hasDeferredRound = HasDeferredRound || (DeferredRound != null && DeferredRound.Round > 0);
            bool hasLiveMatch = LiveMatch != null && !string.IsNullOrWhiteSpace(LiveMatch.MatchId);
            if (hasDeferredRound != hasLiveMatch)
                throw new FormatException("Deferred round metadata and live-match checkpoint must be stored together.");
            if (hasDeferredRound)
            {
                if (DeferredRound == null || LiveMatch == null)
                    throw new FormatException("Deferred round metadata is incomplete.");
                DeferredRound.Validate(Leagues, BTeamLeagues, AcademyLeagues, DomesticCups,
                    PlayedDomesticCupRounds, ChampionsLeague, PlayedWorldRounds, LiveMatch, SchemaVersion);
            }
            var rounds = new HashSet<int>();
            foreach (int round in PlayedWorldRounds)
            {
                if (round < 1 || round > 35 || !rounds.Add(round))
                    throw new FormatException("Played world round list contains an invalid or duplicate calendar week.");
                bool hasSeniorFixtures = Leagues.Any(league =>
                    league.Fixtures.Any(fixture => fixture.Round == round));
                if (hasSeniorFixtures && Leagues.Any(league =>
                    league.Fixtures.Any(fixture => fixture.Round == round) &&
                    !league.IsRoundFullyPlayed(round)))
                    throw new FormatException("A completed world round contains an unplayed league fixture.");
                // A week without senior fixtures is valid: the career calendar remains
                // continuous while domestic cups and continental stages use their own
                // schedule, and some weeks are intentionally left free for recovery.
            }
        }

        private static void ValidateKnockoutRoundProgression(int currentRound, bool isComplete,
            int[] expectedFixturesPerRound, KnockoutFixtureData[] currentFixtures,
            KnockoutFixtureData[] completedFixtures)
        {
            if (expectedFixturesPerRound == null || currentFixtures == null || completedFixtures == null ||
                currentRound < 1 || currentRound > expectedFixturesPerRound.Length)
                throw new FormatException("Saved knockout round progression metadata is invalid.");

            int expectedCurrentFixtures = isComplete ? 0 : expectedFixturesPerRound[currentRound - 1];
            if (currentFixtures.Length != expectedCurrentFixtures)
                throw new FormatException("Saved knockout current round has an invalid number of fixtures.");

            var completedByRound = new Dictionary<int, HashSet<int>>();
            foreach (KnockoutFixtureData fixture in completedFixtures)
            {
                if (fixture.Round < 1 || fixture.Round > expectedFixturesPerRound.Length)
                    throw new FormatException("Saved knockout contains a fixture outside its bracket.");
                if (!completedByRound.TryGetValue(fixture.Round, out HashSet<int> indexes))
                {
                    indexes = new HashSet<int>();
                    completedByRound.Add(fixture.Round, indexes);
                }
                if (!indexes.Add(fixture.Index))
                    throw new FormatException("Saved knockout contains a duplicate fixture index.");
            }

            int expectedCompleted = 0;
            for (int round = 1; round <= expectedFixturesPerRound.Length; round++)
            {
                bool shouldBeComplete = round < currentRound || (isComplete && round == currentRound);
                int expected = shouldBeComplete ? expectedFixturesPerRound[round - 1] : 0;
                int actual = completedByRound.TryGetValue(round, out HashSet<int> indexes) ? indexes.Count : 0;
                if (actual != expected)
                    throw new FormatException("Saved knockout completed rounds do not match the bracket progression.");
                if (shouldBeComplete)
                {
                    for (int index = 0; index < expected; index++)
                        if (!indexes.Contains(index))
                            throw new FormatException("Saved knockout round is missing a fixture index.");
                }
                expectedCompleted += expected;
            }

            if (completedFixtures.Length != expectedCompleted)
                throw new FormatException("Saved knockout completed fixture total does not match its round progression.");
            var currentIndexes = new HashSet<int>();
            foreach (KnockoutFixtureData fixture in currentFixtures)
                if (fixture.Index < 0 || fixture.Index >= expectedCurrentFixtures ||
                    !currentIndexes.Add(fixture.Index))
                    throw new FormatException("Saved knockout current round contains an invalid fixture index.");
        }

        [Serializable]
        public sealed class KnockoutData
        {
            public string CompetitionId, WinnerClubId;
            public int SeasonNumber, CurrentRound;
            public bool IsComplete;
            public string[] Participants, Byes;
            public KnockoutFixtureData[] CurrentFixtures, CompletedFixtures;

            public static KnockoutData Capture(KnockoutCompetitionSeason competition) =>
                new KnockoutData
                {
                    CompetitionId = competition.CompetitionId, SeasonNumber = competition.SeasonNumber,
                    CurrentRound = competition.CurrentRound, IsComplete = competition.IsComplete,
                    WinnerClubId = competition.WinnerClubId,
                    Participants = competition.InitialParticipants.ToArray(),
                    Byes = competition.SavedByes.ToArray(),
                    CurrentFixtures = competition.CurrentFixtures.Select(KnockoutFixtureData.Capture).ToArray(),
                    CompletedFixtures = competition.CompletedFixtures.Select(KnockoutFixtureData.Capture).ToArray()
                };

            public void Validate(int expectedSeason, string expectedCompetitionId, int expectedParticipants,
                bool allowPartialCurrent = false)
            {
                if (string.IsNullOrWhiteSpace(CompetitionId) || CompetitionId != expectedCompetitionId ||
                    SeasonNumber != expectedSeason || CurrentRound < 1 || CurrentRound > 7 ||
                    Participants == null || Participants.Length != expectedParticipants ||
                    Participants.Distinct(StringComparer.Ordinal).Count() != Participants.Length ||
                    Participants.Any(string.IsNullOrWhiteSpace) || Byes == null ||
                    CurrentFixtures == null || CompletedFixtures == null ||
                    CompletedFixtures.Length > Participants.Length - 1 ||
                    CurrentFixtures.Length > Participants.Length / 2)
                    throw new FormatException("Saved knockout competition metadata is invalid.");
                var participantSet = new HashSet<string>(Participants, StringComparer.Ordinal);
                if (Byes.Any(id => !participantSet.Contains(id)) ||
                    Byes.Distinct(StringComparer.Ordinal).Count() != Byes.Length)
                    throw new FormatException("Saved knockout byes contain invalid or duplicate clubs.");
                foreach (KnockoutFixtureData fixture in CurrentFixtures)
                {
                    if (fixture == null) throw new FormatException("Saved knockout contains an empty current fixture.");
                    bool hasResult = fixture.HasResult ||
                        (fixture.Result != null && !string.IsNullOrWhiteSpace(fixture.Result.HomeClubId));
                    if (hasResult && !allowPartialCurrent)
                        throw new FormatException("Saved knockout current round contains an unexpected partial result.");
                    fixture.Validate(participantSet, hasResult);
                    if (fixture.Round != CurrentRound)
                        throw new FormatException("Saved knockout current fixture belongs to another round.");
                }
                foreach (KnockoutFixtureData fixture in CompletedFixtures)
                {
                    if (fixture == null) throw new FormatException("Saved knockout contains an empty completed fixture.");
                    fixture.Validate(participantSet, true);
                    if (fixture.Round >= CurrentRound && !IsComplete)
                        throw new FormatException("Saved knockout result is ahead of the current round.");
                }
                var currentTeams = new HashSet<string>(StringComparer.Ordinal);
                foreach (KnockoutFixtureData fixture in CurrentFixtures)
                    if (!currentTeams.Add(fixture.HomeClubId) || !currentTeams.Add(fixture.AwayClubId))
                        throw new FormatException("Saved knockout round contains duplicate teams.");
                if (Byes.Any(id => currentTeams.Contains(id)))
                    throw new FormatException("A club cannot have both a knockout fixture and a bye.");
                if (expectedParticipants != 16)
                    throw new FormatException("This knockout format requires exactly sixteen participants.");
                ValidateKnockoutRoundProgression(CurrentRound, IsComplete,
                    new[] { 8, 4, 2, 1 }, CurrentFixtures, CompletedFixtures);
                if (Byes.Length != 0)
                    throw new FormatException("A sixteen-team knockout bracket cannot contain byes.");
                // The Champions League playoff is a completed qualifying stage,
                // not a tournament with its own champion. Its eight winners join
                // the four direct qualifiers in the separate round-of-16 bracket.
                if (string.Equals(CompetitionId, "champions_league_playoff", StringComparison.Ordinal))
                {
                    if (!IsComplete || CurrentRound != 1 || !string.IsNullOrWhiteSpace(WinnerClubId) ||
                        CompletedFixtures.Length != 8 || CurrentFixtures.Length != 0 || Byes.Length != 0)
                        throw new FormatException("Completed Champions League playoff must contain exactly eight decided ties and no tournament winner.");
                    return;
                }

                if (IsComplete)
                {
                    if (string.IsNullOrWhiteSpace(WinnerClubId) || !participantSet.Contains(WinnerClubId) ||
                        CompletedFixtures.Length != Participants.Length - 1 ||
                        CurrentFixtures.Length != 0 || Byes.Length != 0 ||
                        CompletedFixtures.Last().WinnerClubId != WinnerClubId)
                        throw new FormatException("Completed knockout competition is missing its winner or final.");
                }
                else if (!string.IsNullOrWhiteSpace(WinnerClubId))
                    throw new FormatException("An unfinished knockout competition cannot have a winner.");
            }

            public KnockoutCompetitionSeason Restore(GeneratedFootballWorld world)
            {
                if (world == null) throw new ArgumentNullException(nameof(world));
                if (Participants.Any(id => !world.Clubs.ContainsKey(id)))
                    throw new FormatException("Saved knockout competition references an unknown club.");
                var competition = new KnockoutCompetitionSeason(CompetitionId, world,
                    SeasonNumber, Participants, 0);
                competition.RestoreState(CurrentRound, IsComplete, WinnerClubId, Byes,
                    CurrentFixtures.Select(item => item.Restore(world)),
                    CompletedFixtures.Select(item => item.Restore(world)));
                return competition;
            }
        }

        [Serializable]
        public sealed class ChampionsLeagueData
        {
            public int SeasonNumber;
            public string[] Participants, PlayoffQualifiers;
            public int[] PlayedLeagueRounds;
            public ChampionsLeagueMatchData[] LeagueResults;
            public KnockoutData Playoff, Knockout;
            public bool HasPlayoff, HasKnockout;

            private bool ContainsPlayoff => HasPlayoff || HasKnockoutPayload(Playoff);
            private bool ContainsKnockout => HasKnockout || HasKnockoutPayload(Knockout);

            private static bool HasKnockoutPayload(KnockoutData data) => data != null &&
                (!string.IsNullOrWhiteSpace(data.CompetitionId) ||
                 (data.Participants != null && data.Participants.Length > 0) ||
                 (data.CurrentFixtures != null && data.CurrentFixtures.Length > 0) ||
                 (data.CompletedFixtures != null && data.CompletedFixtures.Length > 0) ||
                 data.SeasonNumber > 0);

            public static ChampionsLeagueData Capture(ChampionsLeagueSeason season) =>
                new ChampionsLeagueData
                {
                    SeasonNumber = season.SeasonNumber,
                    Participants = season.Participants.ToArray(),
                    PlayoffQualifiers = season.PlayoffQualifiers.ToArray(),
                    PlayedLeagueRounds = season.PlayedLeagueRounds.OrderBy(value => value).ToArray(),
                    LeagueResults = season.LeagueResults.OrderBy(pair => pair.Key)
                        .Select(pair => ChampionsLeagueMatchData.Capture(pair.Key, pair.Value)).ToArray(),
                    Playoff = season.Playoff == null ? null : KnockoutData.Capture(season.Playoff),
                    Knockout = season.Knockout == null ? null : KnockoutData.Capture(season.Knockout),
                    HasPlayoff = season.Playoff != null,
                    HasKnockout = season.Knockout != null
                };

            public void Validate(int expectedSeason, int deferredMatchKind = 0,
                int deferredFixtureIndex = -1)
            {
                if (SeasonNumber != expectedSeason || Participants == null || Participants.Length != 24 ||
                    Participants.Distinct(StringComparer.Ordinal).Count() != 24 ||
                    Participants.Any(string.IsNullOrWhiteSpace) || PlayoffQualifiers == null ||
                    PlayedLeagueRounds == null || LeagueResults == null)
                    throw new FormatException("Saved Champions League metadata is invalid.");
                var participantSet = new HashSet<string>(Participants, StringComparer.Ordinal);
                var schedule = LeagueScheduleGenerator.CreateDoubleRoundRobin(Participants)
                    .Where(item => item.Round <= ChampionsLeagueSeason.LeaguePhaseRounds).ToList();
                var resultIndexes = new HashSet<int>();
                var resultsByRound = new Dictionary<int, int>();
                var table = new LeagueTable();
                foreach (string id in Participants) table.AddClub(id);
                foreach (ChampionsLeagueMatchData item in LeagueResults)
                {
                    if (item == null || item.Result == null || item.FixtureIndex < 0 ||
                        item.FixtureIndex >= schedule.Count || !resultIndexes.Add(item.FixtureIndex))
                        throw new FormatException("Saved Champions League result index is invalid or duplicated.");
                    LeagueFixture fixture = schedule[item.FixtureIndex];
                    item.Result.Validate(fixture.HomeClubId, fixture.AwayClubId);
                    if (!participantSet.Contains(item.Result.HomeClubId) ||
                        !participantSet.Contains(item.Result.AwayClubId))
                        throw new FormatException("Saved Champions League result references a foreign club.");
                    bool belongsToUnfinishedManagedRound = deferredMatchKind == 4 &&
                        deferredFixtureIndex >= 0 &&
                        fixture.Round == schedule[deferredFixtureIndex].Round &&
                        item.FixtureIndex != deferredFixtureIndex;
                    if (!PlayedLeagueRounds.Contains(fixture.Round) &&
                        !belongsToUnfinishedManagedRound)
                        throw new FormatException("Saved Champions League result belongs to an unplayed round.");
                    resultsByRound[fixture.Round] = resultsByRound.TryGetValue(fixture.Round, out int count)
                        ? count + 1 : 1;
                    table.RecordMatch(fixture.HomeClubId, fixture.AwayClubId,
                        item.Result.HomeGoals, item.Result.AwayGoals);
                }

                var played = new HashSet<int>();
                foreach (int round in PlayedLeagueRounds)
                    if (round < 1 || round > ChampionsLeagueSeason.LeaguePhaseRounds ||
                        !played.Add(round) || !resultsByRound.TryGetValue(round, out int count) || count != 12)
                        throw new FormatException("Saved Champions League league round is invalid or incomplete.");
                int partialLeagueResults = 0;
                if (deferredMatchKind == 4)
                {
                    if (deferredFixtureIndex < 0 || deferredFixtureIndex >= schedule.Count ||
                        resultIndexes.Contains(deferredFixtureIndex))
                        throw new FormatException("Deferred Champions League fixture index is invalid or already played.");
                    int partialRound = schedule[deferredFixtureIndex].Round;
                    if (played.Contains(partialRound) ||
                        !resultsByRound.TryGetValue(partialRound, out partialLeagueResults) ||
                        partialLeagueResults != 11)
                        throw new FormatException("Deferred Champions League round must contain exactly eleven completed AI fixtures.");
                }
                if (LeagueResults.Length != played.Count * 12 + partialLeagueResults)
                    throw new FormatException("Saved Champions League result count does not match completed and deferred rounds.");

                bool hasPlayoff = ContainsPlayoff;
                bool hasKnockout = ContainsKnockout;
                if (deferredMatchKind == 5)
                {
                    if (!hasPlayoff || Playoff == null || hasKnockout || Knockout != null ||
                        PlayoffQualifiers.Length != 0 || played.Count != ChampionsLeagueSeason.LeaguePhaseRounds)
                        throw new FormatException("Deferred Champions League playoff state is incomplete.");
                    Playoff.Validate(expectedSeason, "champions_league_playoff", 16,
                        allowPartialCurrent: true);
                    int completedPlayoffTies = Playoff.CurrentFixtures.Count(item =>
                        item.HasResult || (item.Result != null &&
                            !string.IsNullOrWhiteSpace(item.Result.HomeClubId)));
                    if (Playoff.CompletedFixtures.Length != 0 ||
                        Playoff.CurrentFixtures.Length != 8 || completedPlayoffTies != 7)
                        throw new FormatException("Deferred Champions League playoff must contain seven simulated ties and one pending tie.");
                    List<string> expectedPlayoffTeams = table.Standings.Skip(8).Take(16)
                        .Select(item => item.ClubId).ToList();
                    if (!new HashSet<string>(Playoff.Participants, StringComparer.Ordinal)
                        .SetEquals(expectedPlayoffTeams))
                        throw new FormatException("Champions League playoff entrants do not match the league table.");
                    return;
                }

                if (!hasPlayoff)
                {
                    if (hasKnockout || PlayoffQualifiers.Length != 0)
                        throw new FormatException("Champions League knockout stages exist before the playoff.");
                }
                else
                {
                    if (Playoff == null || !hasKnockout || Knockout == null)
                        throw new FormatException("Saved Champions League knockout stage data is incomplete.");
                    if (played.Count != ChampionsLeagueSeason.LeaguePhaseRounds)
                        throw new FormatException("Champions League playoff cannot begin before the league phase ends.");
                    Playoff.Validate(expectedSeason, "champions_league_playoff", 16);
                    if (Playoff.CompletedFixtures.Length != 8 ||
                        PlayoffQualifiers.Length != 12 ||
                        PlayoffQualifiers.Distinct(StringComparer.Ordinal).Count() != 12)
                        throw new FormatException("Saved Champions League playoff output is invalid.");
                    List<string> expectedPlayoffTeams = table.Standings.Skip(8).Take(16)
                        .Select(item => item.ClubId).ToList();
                    if (!new HashSet<string>(Playoff.Participants, StringComparer.Ordinal)
                        .SetEquals(expectedPlayoffTeams))
                        throw new FormatException("Champions League playoff entrants do not match the league table.");
                    List<string> expectedQualifiers = table.Standings.Skip(4).Take(4)
                        .Select(item => item.ClubId)
                        .Concat(Playoff.CompletedFixtures.Select(item => item.WinnerClubId)).ToList();
                    if (!new HashSet<string>(PlayoffQualifiers, StringComparer.Ordinal)
                        .SetEquals(expectedQualifiers))
                        throw new FormatException("Champions League playoff qualifiers do not match the results.");
                    Knockout.Validate(expectedSeason, "champions_league_knockout", 16,
                        allowPartialCurrent: deferredMatchKind == 6);
                    List<string> expectedRoundOf16 = table.Standings.Take(4).Select(item => item.ClubId)
                        .Concat(PlayoffQualifiers).ToList();
                    if (!new HashSet<string>(Knockout.Participants, StringComparer.Ordinal)
                        .SetEquals(expectedRoundOf16))
                        throw new FormatException("Champions League round-of-16 entrants are invalid.");
                }
            }

            public ChampionsLeagueSeason Restore(GeneratedFootballWorld world,
                int deferredMatchKind = 0, int deferredFixtureIndex = -1)
            {
                Validate(SeasonNumber, deferredMatchKind, deferredFixtureIndex);
                ChampionsLeagueSeason season;
                try { season = new ChampionsLeagueSeason(world, SeasonNumber, Participants); }
                catch (InvalidOperationException exception)
                {
                    throw new FormatException("Saved Champions League participants do not match the restored world.", exception);
                }
                var results = LeagueResults.Select(item =>
                    new KeyValuePair<int, MatchDayResult>(item.FixtureIndex, item.Result.Restore(world))).ToList();
                season.RestoreState(PlayedLeagueRounds, results,
                    ContainsPlayoff ? Playoff.Restore(world) : null,
                    ContainsKnockout ? Knockout.Restore(world) : null, PlayoffQualifiers);
                return season;
            }
        }

        [Serializable]
        public sealed class ChampionsLeagueMatchData
        {
            public int FixtureIndex;
            public MatchDayResultData Result;

            public static ChampionsLeagueMatchData Capture(int index, MatchDayResult result) =>
                new ChampionsLeagueMatchData
                {
                    FixtureIndex = index,
                    Result = MatchDayResultData.Capture(index, result)
                };
        }

        [Serializable]
        public sealed class DomesticCupData
        {
            public string CountryId, CompetitionId, WinnerClubId;
            public int SeasonNumber, CurrentRound;
            public bool IsComplete;
            public string[] Participants, Byes;
            public KnockoutFixtureData[] CurrentFixtures, CompletedFixtures;

            public static DomesticCupData Capture(string countryId, KnockoutCompetitionSeason cup) =>
                new DomesticCupData
                {
                    CountryId = countryId, CompetitionId = cup.CompetitionId,
                    SeasonNumber = cup.SeasonNumber, CurrentRound = cup.CurrentRound,
                    IsComplete = cup.IsComplete, WinnerClubId = cup.WinnerClubId,
                    Participants = cup.InitialParticipants.ToArray(), Byes = cup.SavedByes.ToArray(),
                    CurrentFixtures = cup.CurrentFixtures.Select(KnockoutFixtureData.Capture).ToArray(),
                    CompletedFixtures = cup.CompletedFixtures.Select(KnockoutFixtureData.Capture).ToArray()
                };

            public void Validate(int expectedSeason, bool allowPartialCurrent = false)
            {
                if (string.IsNullOrWhiteSpace(CountryId) ||
                    CompetitionId != CountryId + "_domestic_cup" ||
                    SeasonNumber != expectedSeason || CurrentRound < 1 || CurrentRound > 7 ||
                    Participants == null || Participants.Length != 68 ||
                    Participants.Any(string.IsNullOrWhiteSpace) ||
                    Participants.Distinct(StringComparer.Ordinal).Count() != Participants.Length ||
                    Byes == null || CurrentFixtures == null || CompletedFixtures == null)
                    throw new FormatException("Saved domestic cup metadata is invalid.");
                var participantSet = new HashSet<string>(Participants, StringComparer.Ordinal);
                if (Byes.Any(id => !participantSet.Contains(id)) ||
                    Byes.Distinct(StringComparer.Ordinal).Count() != Byes.Length ||
                    CompletedFixtures.Length > 67 || CurrentFixtures.Length > 34)
                    throw new FormatException("Saved domestic cup bracket contains invalid participants or fixture counts.");
                foreach (KnockoutFixtureData fixture in CurrentFixtures)
                {
                    if (fixture == null) throw new FormatException("Saved domestic cup contains an empty current fixture.");
                    bool hasResult = fixture.HasResult ||
                        (fixture.Result != null && !string.IsNullOrWhiteSpace(fixture.Result.HomeClubId));
                    if (hasResult && !allowPartialCurrent)
                        throw new FormatException("Saved domestic cup contains an unexpected partial round result.");
                    fixture.Validate(participantSet, hasResult);
                    if (fixture.Round != CurrentRound)
                        throw new FormatException("Saved domestic cup current fixture belongs to another round.");
                }
                foreach (KnockoutFixtureData fixture in CompletedFixtures)
                {
                    if (fixture == null) throw new FormatException("Saved domestic cup contains an empty completed fixture.");
                    fixture.Validate(participantSet, true);
                    if (fixture.Round >= CurrentRound && !IsComplete)
                        throw new FormatException("Saved domestic cup completed fixture is ahead of the current round.");
                }
                var roundTeams = new HashSet<string>(StringComparer.Ordinal);
                var roundIndexes = new HashSet<string>(StringComparer.Ordinal);
                foreach (KnockoutFixtureData fixture in CurrentFixtures)
                {
                    if (!roundTeams.Add(fixture.HomeClubId) || !roundTeams.Add(fixture.AwayClubId) ||
                        !roundIndexes.Add(fixture.Round + "|" + fixture.Index))
                        throw new FormatException("Saved domestic cup round contains duplicate teams or fixture indexes.");
                }
                if (Byes.Any(id => roundTeams.Contains(id)))
                    throw new FormatException("A club cannot have both a fixture and a bye in the same cup round.");
                ValidateKnockoutRoundProgression(CurrentRound, IsComplete,
                    new[] { 4, 32, 16, 8, 4, 2, 1 }, CurrentFixtures, CompletedFixtures);
                int expectedByes = CurrentRound == 1 && !IsComplete ? 60 : 0;
                if (Byes.Length != expectedByes)
                    throw new FormatException("Saved domestic cup has an invalid number of byes for its current round.");
                if (IsComplete)
                {
                    if (string.IsNullOrWhiteSpace(WinnerClubId) || !participantSet.Contains(WinnerClubId) ||
                        CompletedFixtures.Length != 67 || CurrentFixtures.Length != 0 || Byes.Length != 0 ||
                        CompletedFixtures.Last().WinnerClubId != WinnerClubId)
                        throw new FormatException("Completed domestic cup is missing its winner or final bracket.");
                }
                else if (!string.IsNullOrWhiteSpace(WinnerClubId))
                    throw new FormatException("An unfinished domestic cup cannot have a winner.");
            }

            public KnockoutCompetitionSeason Restore(GeneratedFootballWorld world,
                bool allowPartialCurrent = false)
            {
                Validate(SeasonNumber, allowPartialCurrent);
                if (world == null) throw new ArgumentNullException(nameof(world));
                if (Participants.Any(id => !world.Clubs.ContainsKey(id) ||
                    world.Clubs[id].CountryId != CountryId))
                    throw new FormatException("Saved domestic cup references an unknown or foreign club.");
                FootballCountry country = world.World.Countries.SingleOrDefault(item => item.Id == CountryId);
                if (country == null || !new HashSet<string>(country.Leagues.SelectMany(item => item.ClubIds),
                    StringComparer.Ordinal).SetEquals(Participants))
                    throw new FormatException("Saved domestic cup participants do not match the country's current senior clubs.");
                var cup = new KnockoutCompetitionSeason(CompetitionId, world, SeasonNumber, Participants, 0);
                cup.RestoreState(CurrentRound, IsComplete, WinnerClubId, Byes,
                    CurrentFixtures.Select(item => item.Restore(world)),
                    CompletedFixtures.Select(item => item.Restore(world)));
                return cup;
            }
        }

        [Serializable]
        public sealed class KnockoutFixtureData
        {
            public int Round, Index;
            public string HomeClubId, AwayClubId, WinnerClubId;
            public bool DecidedByPenalties, HasResult;
            public MatchDayResultData Result;

            public static KnockoutFixtureData Capture(KnockoutFixture fixture) => new KnockoutFixtureData
            {
                Round = fixture.Round, Index = fixture.Index,
                HomeClubId = fixture.HomeClubId, AwayClubId = fixture.AwayClubId,
                WinnerClubId = fixture.WinnerClubId, DecidedByPenalties = fixture.DecidedByPenalties,
                HasResult = fixture.Result != null,
                Result = fixture.Result == null ? null : MatchDayResultData.Capture(fixture.Index, fixture.Result)
            };

            public void Validate(HashSet<string> participants, bool shouldBePlayed)
            {
                if (Round < 1 || Round > 7 || Index < 0 ||
                    string.IsNullOrWhiteSpace(HomeClubId) || string.IsNullOrWhiteSpace(AwayClubId) ||
                    HomeClubId == AwayClubId || !participants.Contains(HomeClubId) ||
                    !participants.Contains(AwayClubId))
                    throw new FormatException("Saved knockout fixture identity is invalid.");
                // JsonUtility can materialize a null nested serializable object as an empty
                // instance ({}). HasResult is authoritative for new snapshots; populated
                // legacy result payloads remain readable through the club-id fallback.
                bool hasResult = HasResult ||
                    (Result != null && !string.IsNullOrWhiteSpace(Result.HomeClubId));
                if (!shouldBePlayed)
                {
                    if (hasResult || !string.IsNullOrWhiteSpace(WinnerClubId) || DecidedByPenalties)
                        throw new FormatException("An unplayed knockout fixture contains a result.");
                }
                else
                {
                    if (!hasResult || Result == null)
                        throw new FormatException("A completed knockout fixture is missing its match result.");
                    Result.Validate(HomeClubId, AwayClubId);
                    if (Result.FixtureIndex != Index ||
                        (WinnerClubId != HomeClubId && WinnerClubId != AwayClubId) ||
                        (DecidedByPenalties && Result.HomeGoals != Result.AwayGoals) ||
                        (!DecidedByPenalties && Result.HomeGoals == Result.AwayGoals))
                        throw new FormatException("Saved knockout result or winner is inconsistent.");
                }
            }

            public KnockoutFixture Restore(GeneratedFootballWorld world)
            {
                var fixture = new KnockoutFixture(Round, Index, HomeClubId, AwayClubId)
                {
                    WinnerClubId = WinnerClubId,
                    DecidedByPenalties = DecidedByPenalties,
                    Result = HasResult || (Result != null && !string.IsNullOrWhiteSpace(Result.HomeClubId))
                        ? Result.Restore(world) : null
                };
                return fixture;
            }
        }

        [Serializable]
        public sealed class DeferredRoundData
        {
            public int Round, FixtureIndex, WorldSeed;
            public int MatchKind, TeamType;
            public string MatchDate, LeagueId, ManagedClubId;
            public double WeatherFactor, MatchImportance;

            public void Validate(LeagueData[] leagues, LeagueData[] bTeamLeagues,
                LeagueData[] academyLeagues, DomesticCupData[] domesticCups,
                int[] playedCupRounds, ChampionsLeagueData championsLeague,
                int[] playedRounds, LiveMatchControllerSaveSnapshot liveMatch,
                int schemaVersion)
            {
                DateTime date;
                if (Round < 1 || Round > 35 || FixtureIndex < 0 ||
                    string.IsNullOrWhiteSpace(LeagueId) ||
                    !DateTime.TryParse(MatchDate, System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.RoundtripKind, out date) ||
                    double.IsNaN(WeatherFactor) || double.IsInfinity(WeatherFactor) || WeatherFactor <= 0 ||
                    double.IsNaN(MatchImportance) || double.IsInfinity(MatchImportance) || MatchImportance <= 0 ||
                    playedRounds.Contains(Round) || liveMatch == null ||
                    MatchKind < 0 || MatchKind > 6 ||
                    (schemaVersion >= 4 && string.IsNullOrWhiteSpace(ManagedClubId)))
                    throw new FormatException("Deferred managed match metadata is invalid.");
                liveMatch.Validate();
                DateTime liveDate = DateTime.Parse(liveMatch.MatchDate,
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.RoundtripKind);
                if (liveDate.Date != date.Date || liveMatch.CurrentMinute < 0 ||
                    (MatchPlaybackState)liveMatch.PlaybackState == MatchPlaybackState.FullTime)
                    throw new FormatException("Live-match checkpoint does not match the deferred match date or active state.");

                if (MatchKind <= 2)
                {
                    LeagueData[] source = MatchKind == 0 ? leagues :
                        MatchKind == 1 ? (bTeamLeagues ?? Array.Empty<LeagueData>()) :
                        (academyLeagues ?? Array.Empty<LeagueData>());
                    LeagueData managedLeague = source.SingleOrDefault(item => item.LeagueId == LeagueId);
                    if (managedLeague == null || FixtureIndex >= managedLeague.Fixtures.Length)
                        throw new FormatException("Deferred managed fixture does not exist in its saved competition.");
                    FixtureData fixture = managedLeague.Fixtures[FixtureIndex];
                    string expectedMatchId = LeagueId + "_season_" + liveMatch.SeasonNumber +
                        "_round_" + Round + "_fixture_" + FixtureIndex;
                    if (MatchKind == 0)
                    {
                        if (fixture.Round != Round || liveMatch.HomeClubId != fixture.HomeClubId ||
                            liveMatch.AwayClubId != fixture.AwayClubId ||
                            liveMatch.MatchId != expectedMatchId ||
                            (schemaVersion >= 4 && ManagedClubId != fixture.HomeClubId &&
                                ManagedClubId != fixture.AwayClubId))
                            throw new FormatException("Live-match checkpoint does not match the deferred senior league fixture.");
                        var resultIndexes = leagues.ToDictionary(item => item.LeagueId,
                            item => new HashSet<int>(item.Results.Select(result => result.FixtureIndex)
                                .Concat(item.DetailedResults.Select(result => result.FixtureIndex))),
                            StringComparer.Ordinal);
                        if (resultIndexes[LeagueId].Contains(FixtureIndex))
                            throw new FormatException("Deferred managed fixture already has a saved result.");
                        foreach (LeagueData league in leagues)
                        {
                            int[] missing = Enumerable.Range(0, league.Fixtures.Length)
                                .Where(index => league.Fixtures[index].Round == Round &&
                                    !resultIndexes[league.LeagueId].Contains(index)).ToArray();
                            if (league.LeagueId == LeagueId)
                            {
                                if (missing.Length != 1 || missing[0] != FixtureIndex)
                                    throw new FormatException("Managed league round has unexpected missing fixtures.");
                            }
                            else if (missing.Length != 0)
                                throw new FormatException("Another league has unfinished fixtures in the deferred world round.");
                        }
                        return;
                    }

                    if ((MatchKind == 1 && TeamType != (int)ClubTeamType.BTeam) ||
                        (MatchKind == 2 && TeamType != (int)ClubTeamType.U15 &&
                            TeamType != (int)ClubTeamType.U19))
                        throw new FormatException("Deferred optional match has an invalid team type for its competition.");
                    if (fixture.Round != Round || liveMatch.HomeClubId != fixture.HomeClubId ||
                        liveMatch.AwayClubId != fixture.AwayClubId ||
                        liveMatch.HomeTeam != TeamType || liveMatch.AwayTeam != TeamType ||
                        liveMatch.MatchId != expectedMatchId + "_team_" + TeamType ||
                        (schemaVersion >= 4 && ManagedClubId != fixture.HomeClubId &&
                            ManagedClubId != fixture.AwayClubId))
                        throw new FormatException("Live-match checkpoint does not match the deferred B-team or academy fixture.");
                    if (managedLeague.Results.Any(item => item.FixtureIndex == FixtureIndex) ||
                        managedLeague.DetailedResults.Any(item => item.FixtureIndex == FixtureIndex))
                        throw new FormatException("Deferred optional fixture already has a saved result.");
                    return;
                }

                foreach (LeagueData league in leagues)
                    if (league.Fixtures.Any(fixture => fixture.Round == Round) &&
                        !league.IsRoundFullyPlayed(Round))
                        throw new FormatException("A deferred cup or European fixture cannot leave senior league fixtures unfinished.");
                foreach (LeagueData league in bTeamLeagues ?? Array.Empty<LeagueData>())
                    if (league.Fixtures.Any(fixture => fixture.Round == Round) &&
                        !league.IsRoundFullyPlayed(Round))
                        throw new FormatException("A deferred cup or European fixture cannot leave B-team fixtures unfinished.");
                foreach (LeagueData league in academyLeagues ?? Array.Empty<LeagueData>())
                    if (league.Fixtures.Any(fixture => fixture.Round == Round) &&
                        !league.IsRoundFullyPlayed(Round))
                        throw new FormatException("A deferred cup or European fixture cannot leave academy fixtures unfinished.");

                if (liveMatch.HomeTeam != (int)ClubTeamType.FirstTeam ||
                    liveMatch.AwayTeam != (int)ClubTeamType.FirstTeam)
                    throw new FormatException("Managed senior cup and Champions League matches must use first-team squads.");

                string homeClubId;
                string awayClubId;
                string expectedId;
                if (MatchKind == 3)
                {
                    int cupRound = Round / 4;
                    DomesticCupData cup = (domesticCups ?? Array.Empty<DomesticCupData>())
                        .SingleOrDefault(item => item.CompetitionId == LeagueId);
                    if (Round % 4 != 0 || cup == null || cupRound < 1 || cupRound > 7 ||
                        (playedCupRounds ?? Array.Empty<int>()).Contains(cupRound) ||
                        FixtureIndex >= cup.CurrentFixtures.Length)
                        throw new FormatException("Deferred domestic cup round or fixture is invalid.");
                    KnockoutFixtureData fixture = cup.CurrentFixtures[FixtureIndex];
                    if (fixture == null || fixture.Index != FixtureIndex || fixture.Round != cupRound ||
                        fixture.HasResult || (fixture.Result != null &&
                            !string.IsNullOrWhiteSpace(fixture.Result.HomeClubId)))
                        throw new FormatException("Deferred domestic cup fixture is already completed or mismatched.");
                    int unfinished = cup.CurrentFixtures.Count(item => !item.HasResult &&
                        (item.Result == null || string.IsNullOrWhiteSpace(item.Result.HomeClubId)));
                    if (unfinished != 1)
                        throw new FormatException("Domestic cup must have exactly one pending managed fixture.");
                    homeClubId = fixture.HomeClubId;
                    awayClubId = fixture.AwayClubId;
                    expectedId = cup.CompetitionId + "_season_" + liveMatch.SeasonNumber +
                        "_round_" + cupRound + "_fixture_" + FixtureIndex;
                }
                else if (MatchKind == 4)
                {
                    if (LeagueId != "champions_league" || championsLeague == null || Round < 2 || Round > 30 ||
                        (Round - 2) % 4 != 0 || FixtureIndex >=
                        LeagueScheduleGenerator.CreateDoubleRoundRobin(championsLeague.Participants)
                            .Count(item => item.Round <= ChampionsLeagueSeason.LeaguePhaseRounds))
                        throw new FormatException("Deferred Champions League league-phase fixture is invalid.");
                    List<LeagueFixture> schedule = LeagueScheduleGenerator
                        .CreateDoubleRoundRobin(championsLeague.Participants)
                        .Where(item => item.Round <= ChampionsLeagueSeason.LeaguePhaseRounds).ToList();
                    LeagueFixture fixture = schedule[FixtureIndex];
                    int championsRound = (Round - 2) / 4 + 1;
                    if (fixture.Round != championsRound ||
                        (championsLeague.PlayedLeagueRounds ?? Array.Empty<int>()).Contains(championsRound) ||
                        championsLeague.LeagueResults.Any(item => item.FixtureIndex == FixtureIndex))
                        throw new FormatException("Deferred Champions League fixture is already completed or mismatched.");
                    int resultsInRound = championsLeague.LeagueResults.Count(item =>
                        schedule[item.FixtureIndex].Round == championsRound);
                    if (resultsInRound != 11)
                        throw new FormatException("Deferred Champions League round must have eleven completed AI fixtures.");
                    homeClubId = fixture.HomeClubId;
                    awayClubId = fixture.AwayClubId;
                    expectedId = "champions_league_season_" + liveMatch.SeasonNumber +
                        "_round_" + championsRound + "_fixture_" + FixtureIndex;
                }
                else
                {
                    if (championsLeague == null)
                        throw new FormatException("Deferred Champions League knockout fixture has no competition snapshot.");
                    KnockoutData knockout = MatchKind == 5 ? championsLeague.Playoff : championsLeague.Knockout;
                    if (knockout == null || knockout.CompetitionId != LeagueId ||
                        FixtureIndex >= knockout.CurrentFixtures.Length)
                        throw new FormatException("Deferred Champions League knockout fixture is missing.");
                    KnockoutFixtureData fixture = knockout.CurrentFixtures[FixtureIndex];
                    if (fixture == null || fixture.Index != FixtureIndex ||
                        fixture.HasResult || (fixture.Result != null &&
                            !string.IsNullOrWhiteSpace(fixture.Result.HomeClubId)))
                        throw new FormatException("Deferred Champions League knockout fixture is already completed or mismatched.");
                    int unfinished = knockout.CurrentFixtures.Count(item => !item.HasResult &&
                        (item.Result == null || string.IsNullOrWhiteSpace(item.Result.HomeClubId)));
                    if (unfinished != 1)
                        throw new FormatException("Champions League knockout round must have exactly one pending managed fixture.");
                    if (MatchKind == 5 && Round != 31)
                        throw new FormatException("Champions League playoff must be scheduled in world round 31.");
                    if (MatchKind == 6 && (Round < 32 || Round > 35 ||
                        fixture.Round != Round - 31))
                        throw new FormatException("Champions League knockout round has an invalid world calendar week.");
                    homeClubId = fixture.HomeClubId;
                    awayClubId = fixture.AwayClubId;
                    expectedId = knockout.CompetitionId + "_season_" + liveMatch.SeasonNumber +
                        "_round_" + fixture.Round + "_fixture_" + FixtureIndex;
                }

                if (liveMatch.HomeClubId != homeClubId || liveMatch.AwayClubId != awayClubId ||
                    liveMatch.MatchId != expectedId ||
                    (schemaVersion >= 4 && ManagedClubId != homeClubId && ManagedClubId != awayClubId))
                    throw new FormatException("Live-match checkpoint does not match the deferred cup or Champions League fixture.");
            }
        }

        [Serializable]
        public sealed class LeagueData
        {
            public string LeagueId;
            public FixtureData[] Fixtures;
            public TableEntryData[] Standings;
            public MatchResultData[] Results;
            public MatchDayResultData[] DetailedResults;

            public static LeagueData Capture(LeagueSeason season) => new LeagueData
            {
                LeagueId = season.LeagueId,
                Fixtures = season.Fixtures.Select(FixtureData.Capture).ToArray(),
                Standings = season.Table.Standings.Select(TableEntryData.Capture).ToArray(),
                Results = season.Results.OrderBy(pair => pair.Key)
                    .Select(pair => MatchResultData.Capture(pair.Key, pair.Value)).ToArray(),
                DetailedResults = season.DetailedResults.OrderBy(pair => pair.Key)
                    .Select(pair => MatchDayResultData.Capture(pair.Key, pair.Value)).ToArray()
            };

            public LeagueSeason RestoreBTeam(GeneratedFootballWorld world)
            {
                Validate();
                if (world == null) throw new ArgumentNullException(nameof(world));
                string countryId = LeagueId.Substring(0, LeagueId.Length - 3);
                HashSet<string> members = new HashSet<string>(Standings.Select(item => item.ClubId), StringComparer.Ordinal);
                if (members.Count != Standings.Length || members.Count < 2 || members.Count % 2 != 0 ||
                    members.Any(id => !world.Clubs.TryGetValue(id, out var club) ||
                        club.CountryId != countryId || !club.Squads.IsBTeamUnlocked ||
                        club.Squads.GetPlayers(Tactiqon.Domain.Clubs.ClubTeamType.BTeam).Count < 11))
                    throw new FormatException("Saved B-team division contains an invalid participant.");
                var fixtures = Fixtures.Select(item => item.Restore()).ToList();
                var table = Standings.Select(item => item.Restore()).ToList();
                var season = new LeagueSeason(LeagueId, fixtures, table);
                foreach (MatchResultData result in Results)
                    season.RestorePlayedFixture(result.FixtureIndex, result.Restore(), null);
                foreach (MatchDayResultData result in DetailedResults)
                    season.RestorePlayedFixture(result.FixtureIndex, null, result.Restore(world));
                return season;
            }

            public LeagueSeason RestoreAcademy(GeneratedFootballWorld world)
            {
                Validate();
                AcademyLeagueDefinition definition = world.World.Countries
                    .SelectMany(country => country.GetAcademyLeagues())
                    .FirstOrDefault(item => item.Id == LeagueId);
                if (definition == null || !new HashSet<string>(definition.ClubIds, StringComparer.Ordinal)
                    .SetEquals(Standings.Select(item => item.ClubId)))
                    throw new FormatException("Saved academy league does not match the generated world's academy membership.");
                var fixtures = Fixtures.Select(item => item.Restore()).ToList();
                var table = Standings.Select(item => item.Restore()).ToList();
                var season = new LeagueSeason(LeagueId, fixtures, table);
                foreach (MatchResultData result in Results)
                    season.RestorePlayedFixture(result.FixtureIndex, result.Restore(), null);
                foreach (MatchDayResultData result in DetailedResults)
                    season.RestorePlayedFixture(result.FixtureIndex, null, result.Restore(world));
                return season;
            }

            public void Validate()
            {
                if (string.IsNullOrWhiteSpace(LeagueId) || Fixtures == null || Standings == null ||
                    Results == null || DetailedResults == null || Fixtures.Length == 0 || Standings.Length < 2)
                    throw new FormatException("Saved league season is incomplete.");
                var clubIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (TableEntryData entry in Standings)
                {
                    if (entry == null) throw new FormatException("Saved league table contains an empty entry.");
                    entry.Validate();
                    if (!clubIds.Add(entry.ClubId))
                        throw new FormatException("Saved league table contains duplicate clubs.");
                }
                if (clubIds.Count % 2 != 0 ||
                    Fixtures.Length != clubIds.Count * (clubIds.Count - 1))
                    throw new FormatException("Saved league schedule does not contain a complete double round-robin.");
                int expectedRounds = (clubIds.Count - 1) * 2;
                int fixturesPerRound = clubIds.Count / 2;
                var pairings = new HashSet<string>(StringComparer.Ordinal);
                var homeCounts = clubIds.ToDictionary(id => id, id => 0, StringComparer.Ordinal);
                var awayCounts = clubIds.ToDictionary(id => id, id => 0, StringComparer.Ordinal);
                var roundTeams = new Dictionary<int, HashSet<string>>();
                var roundFixtureCounts = new Dictionary<int, int>();
                foreach (FixtureData fixture in Fixtures)
                {
                    if (fixture == null) throw new FormatException("Saved schedule contains an empty fixture.");
                    fixture.Validate(clubIds);
                    if (fixture.Round > expectedRounds || fixture.Matchday != fixture.Round)
                        throw new FormatException("Saved league fixture is outside the season calendar or has a mismatched matchday.");
                    if (!pairings.Add(fixture.HomeClubId + "|" + fixture.AwayClubId))
                        throw new FormatException("Saved schedule contains a duplicate home-away pairing.");
                    homeCounts[fixture.HomeClubId]++;
                    awayCounts[fixture.AwayClubId]++;
                    if (!roundTeams.TryGetValue(fixture.Round, out HashSet<string> teams))
                    {
                        teams = new HashSet<string>(StringComparer.Ordinal);
                        roundTeams.Add(fixture.Round, teams);
                        roundFixtureCounts.Add(fixture.Round, 0);
                    }
                    if (!teams.Add(fixture.HomeClubId) || !teams.Add(fixture.AwayClubId))
                        throw new FormatException("A club appears more than once in the same saved league round.");
                    roundFixtureCounts[fixture.Round]++;
                }
                foreach (string clubId in clubIds)
                    if (homeCounts[clubId] != clubIds.Count - 1 || awayCounts[clubId] != clubIds.Count - 1)
                        throw new FormatException("Saved schedule does not give every club balanced home and away fixtures.");
                for (int round = 1; round <= expectedRounds; round++)
                    if (!roundFixtureCounts.TryGetValue(round, out int count) || count != fixturesPerRound ||
                        roundTeams[round].Count != clubIds.Count)
                        throw new FormatException("Saved league round does not contain one fixture for every club.");
                var indexes = new HashSet<int>();
                foreach (MatchResultData result in Results)
                {
                    if (result == null) throw new FormatException("Saved result list contains an empty result.");
                    result.Validate(Fixtures);
                    if (!indexes.Add(result.FixtureIndex))
                        throw new FormatException("A fixture has multiple saved results.");
                }
                foreach (MatchDayResultData result in DetailedResults)
                {
                    if (result == null) throw new FormatException("Saved detailed result list contains an empty result.");
                    result.Validate(Fixtures);
                    if (!indexes.Add(result.FixtureIndex))
                        throw new FormatException("A fixture has multiple saved results.");
                }

                // Recompute standings from all saved results to reject inconsistent or tampered tables.
                var expected = clubIds.ToDictionary(id => id, id => new int[6], StringComparer.Ordinal);
                foreach (MatchResultData result in Results)
                    Apply(expected, Fixtures[result.FixtureIndex], result.HomeGoals, result.AwayGoals);
                foreach (MatchDayResultData result in DetailedResults)
                    Apply(expected, Fixtures[result.FixtureIndex], result.HomeGoals, result.AwayGoals);
                foreach (TableEntryData entry in Standings)
                {
                    int[] values = expected[entry.ClubId];
                    if (values[0] != entry.Played || values[1] != entry.Won || values[2] != entry.Drawn ||
                        values[3] != entry.Lost || values[4] != entry.GoalsFor || values[5] != entry.GoalsAgainst)
                        throw new FormatException("Saved league standings do not match the saved match results.");
                }
            }

            public bool IsRoundFullyPlayed(int round)
            {
                var played = new HashSet<int>(Results.Select(item => item.FixtureIndex)
                    .Concat(DetailedResults.Select(item => item.FixtureIndex)));
                for (int i = 0; i < Fixtures.Length; i++)
                    if (Fixtures[i].Round == round && !played.Contains(i)) return false;
                return Fixtures.Any(item => item.Round == round);
            }

            private static void Apply(Dictionary<string, int[]> table, FixtureData fixture, int homeGoals, int awayGoals)
            {
                int[] home = table[fixture.HomeClubId], away = table[fixture.AwayClubId];
                home[0]++; away[0]++;
                home[4] += homeGoals; home[5] += awayGoals;
                away[4] += awayGoals; away[5] += homeGoals;
                if (homeGoals > awayGoals) { home[1]++; away[3]++; }
                else if (homeGoals < awayGoals) { away[1]++; home[3]++; }
                else { home[2]++; away[2]++; }
            }

            public LeagueSeason Restore(GeneratedFootballWorld world)
            {
                Validate();
                LeagueDefinition definition = world.World.Countries.SelectMany(country => country.Leagues)
                    .FirstOrDefault(item => item.Id == LeagueId);
                if (definition == null || !new HashSet<string>(definition.ClubIds, StringComparer.Ordinal)
                    .SetEquals(Standings.Select(item => item.ClubId)))
                    throw new FormatException("Saved league does not match the generated world's club membership.");
                var fixtures = Fixtures.Select(item => item.Restore()).ToList();
                var table = Standings.Select(item => item.Restore()).ToList();
                var season = new LeagueSeason(LeagueId, fixtures, table);
                foreach (MatchResultData result in Results)
                    season.RestorePlayedFixture(result.FixtureIndex, result.Restore(), null);
                foreach (MatchDayResultData result in DetailedResults)
                    season.RestorePlayedFixture(result.FixtureIndex, null, result.Restore(world));
                return season;
            }
        }

        [Serializable]
        public sealed class FixtureData
        {
            public int Round, Matchday;
            public string HomeClubId, AwayClubId;
            public bool IsReturnLeg;
            public static FixtureData Capture(LeagueFixture fixture) => new FixtureData
            {
                Round = fixture.Round, Matchday = fixture.Matchday,
                HomeClubId = fixture.HomeClubId, AwayClubId = fixture.AwayClubId,
                IsReturnLeg = fixture.IsReturnLeg
            };
            public void Validate(HashSet<string> clubIds)
            {
                if (Round < 1 || Matchday < 1 || string.IsNullOrWhiteSpace(HomeClubId) ||
                    string.IsNullOrWhiteSpace(AwayClubId) || HomeClubId == AwayClubId ||
                    !clubIds.Contains(HomeClubId) || !clubIds.Contains(AwayClubId))
                    throw new FormatException("Saved league fixture is invalid.");
            }
            public LeagueFixture Restore() => new LeagueFixture(Round, Matchday, HomeClubId, AwayClubId, IsReturnLeg);
        }

        [Serializable]
        public sealed class TableEntryData
        {
            public string ClubId;
            public int Played, Won, Drawn, Lost, GoalsFor, GoalsAgainst;
            public static TableEntryData Capture(LeagueTableEntry entry) => new TableEntryData
            {
                ClubId = entry.ClubId, Played = entry.Played, Won = entry.Won,
                Drawn = entry.Drawn, Lost = entry.Lost, GoalsFor = entry.GoalsFor,
                GoalsAgainst = entry.GoalsAgainst
            };
            public void Validate()
            {
                if (string.IsNullOrWhiteSpace(ClubId) || Played < 0 || Won < 0 || Drawn < 0 ||
                    Lost < 0 || Won + Drawn + Lost != Played || GoalsFor < 0 || GoalsAgainst < 0)
                    throw new FormatException("Saved league table entry is invalid.");
            }
            public LeagueTableEntry Restore()
            {
                Validate();
                return new LeagueTableEntry(ClubId)
                {
                    Played = Played, Won = Won, Drawn = Drawn, Lost = Lost,
                    GoalsFor = GoalsFor, GoalsAgainst = GoalsAgainst
                };
            }
        }

        [Serializable]
        public sealed class MatchResultData
        {
            public int FixtureIndex, HomeGoals, AwayGoals, HomeShots, AwayShots, HomePossession;
            public string HomeTeamId, AwayTeamId;
            public EventData[] Events;
            public static MatchResultData Capture(int index, MatchResult result) => new MatchResultData
            {
                FixtureIndex = index, HomeTeamId = result.HomeTeamId, AwayTeamId = result.AwayTeamId,
                HomeGoals = result.HomeGoals, AwayGoals = result.AwayGoals,
                HomeShots = result.HomeShots, AwayShots = result.AwayShots,
                HomePossession = result.HomePossession,
                Events = result.Events.Select(EventData.Capture).ToArray()
            };
            public void Validate(FixtureData[] fixtures)
            {
                if (FixtureIndex < 0 || FixtureIndex >= fixtures.Length || HomeGoals < 0 || AwayGoals < 0 ||
                    HomeShots < 0 || AwayShots < 0 || HomePossession < 0 || HomePossession > 100 ||
                    HomeTeamId != fixtures[FixtureIndex].HomeClubId || AwayTeamId != fixtures[FixtureIndex].AwayClubId ||
                    Events == null) throw new FormatException("Saved match result is invalid.");
                foreach (EventData item in Events) if (item == null) throw new FormatException("Saved match contains an empty event."); else item.Validate();
            }
            public MatchResult Restore() => new MatchResult(HomeTeamId, AwayTeamId, HomeGoals, AwayGoals,
                HomeShots, AwayShots, HomePossession, Events.Select(item => item.Restore()).ToList());
        }

        [Serializable]
        public sealed class MatchDayResultData
        {
            public int FixtureIndex, HomeGoals, AwayGoals, HomePlayerCount;
            public string HomeClubId, AwayClubId;
            public TeamStatisticsData HomeStatistics, AwayStatistics;
            public EventData[] Events;
            public PerformanceData[] Performances;
            public SubstitutionData[] Substitutions;

            public static MatchDayResultData Capture(int index, MatchDayResult result) => new MatchDayResultData
            {
                FixtureIndex = index, HomeClubId = result.HomeClubId, AwayClubId = result.AwayClubId,
                HomeGoals = result.HomeGoals, AwayGoals = result.AwayGoals, HomePlayerCount = result.HomePlayerCount,
                HomeStatistics = TeamStatisticsData.Capture(result.HomeStatistics),
                AwayStatistics = TeamStatisticsData.Capture(result.AwayStatistics),
                Events = result.Events.Select(EventData.Capture).ToArray(),
                Performances = result.PlayerPerformances.Select(PerformanceData.Capture).ToArray(),
                Substitutions = result.Substitutions.Select(SubstitutionData.Capture).ToArray()
            };

            public void Validate(FixtureData[] fixtures)
            {
                if (fixtures == null || FixtureIndex < 0 || FixtureIndex >= fixtures.Length)
                    throw new FormatException("Saved detailed match result references an invalid fixture.");
                Validate(fixtures[FixtureIndex].HomeClubId, fixtures[FixtureIndex].AwayClubId);
            }

            public void Validate(string expectedHomeClubId, string expectedAwayClubId)
            {
                if (FixtureIndex < 0 || HomeGoals < 0 || AwayGoals < 0 ||
                    HomeClubId != expectedHomeClubId || AwayClubId != expectedAwayClubId ||
                    HomeStatistics == null || AwayStatistics == null || Events == null ||
                    Performances == null || Substitutions == null || HomePlayerCount < 0 ||
                    HomePlayerCount > Performances.Length)
                    throw new FormatException("Saved detailed match result is invalid.");
                HomeStatistics.Validate(HomeClubId, HomeGoals);
                AwayStatistics.Validate(AwayClubId, AwayGoals);
                foreach (EventData item in Events) { if (item == null) throw new FormatException("Empty match event."); item.Validate(); }
                foreach (PerformanceData item in Performances) { if (item == null) throw new FormatException("Empty player performance."); item.Validate(); }
                foreach (SubstitutionData item in Substitutions) { if (item == null) throw new FormatException("Empty substitution."); item.Validate(); }
            }

            public MatchDayResult Restore(GeneratedFootballWorld world)
            {
                ValidateForRestore();
                var performances = Performances.Select(item => item.Restore(world)).ToList();
                return new MatchDayResult(HomeClubId, AwayClubId, HomeGoals, AwayGoals,
                    HomeStatistics.Restore(), AwayStatistics.Restore(),
                    Events.Select(item => item.Restore()).ToList(), performances,
                    Substitutions.Select(item => item.Restore()).ToList(), HomePlayerCount);
            }

            private void ValidateForRestore()
            {
                if (Performances == null || Events == null || Substitutions == null)
                    throw new FormatException("Saved detailed match data is incomplete.");
            }
        }

        [Serializable]
        public sealed class TeamStatisticsData
        {
            public string TeamId;
            public int Goals, Shots, ShotsOnTarget, Possession, Corners, Fouls,
                PassesAttempted, PassesCompleted, YellowCards, RedCards, Saves;
            public static TeamStatisticsData Capture(MatchTeamStatistics value) => new TeamStatisticsData
            {
                TeamId = value.TeamId, Goals = value.Goals, Shots = value.Shots,
                ShotsOnTarget = value.ShotsOnTarget, Possession = value.Possession,
                Corners = value.Corners, Fouls = value.Fouls, PassesAttempted = value.PassesAttempted,
                PassesCompleted = value.PassesCompleted, YellowCards = value.YellowCards,
                RedCards = value.RedCards, Saves = value.Saves
            };
            public void Validate(string teamId, int goals)
            {
                if (TeamId != teamId || Goals != goals || Goals < 0 || Shots < 0 ||
                    ShotsOnTarget < 0 || ShotsOnTarget > Shots || Possession < 0 || Possession > 100 ||
                    Corners < 0 || Fouls < 0 || PassesAttempted < 0 || PassesCompleted < 0 ||
                    PassesCompleted > PassesAttempted || YellowCards < 0 || RedCards < 0 || Saves < 0)
                    throw new FormatException("Saved team match statistics are invalid.");
            }
            public MatchTeamStatistics Restore() => new MatchTeamStatistics(TeamId, Goals, Shots,
                ShotsOnTarget, Possession, Corners, Fouls, PassesAttempted, PassesCompleted,
                YellowCards, RedCards, Saves);
        }

        [Serializable]
        public sealed class EventData
        {
            public int Minute, Type;
            public string TeamId, Description;
            public static EventData Capture(MatchEvent value) => new EventData
            {
                Minute = value.Minute, Type = (int)value.Type, TeamId = value.TeamId, Description = value.Description
            };
            public void Validate()
            {
                if (Minute < 0 || Minute > 120 ||
                    !Enum.IsDefined(typeof(MatchEventType), Type) || Description == null)
                    throw new FormatException("Saved match event is invalid.");

                MatchEventType eventType = (MatchEventType)Type;
                bool requiresTeam = eventType != MatchEventType.KickOff &&
                    eventType != MatchEventType.HalfTime &&
                    eventType != MatchEventType.FullTime;
                if (requiresTeam && string.IsNullOrWhiteSpace(TeamId))
                    throw new FormatException("A team-specific match event must identify its team.");
                if (!requiresTeam && !string.IsNullOrEmpty(TeamId))
                    throw new FormatException("A neutral match event cannot identify a team.");
            }
            public MatchEvent Restore() => new MatchEvent(Minute, (MatchEventType)Type, TeamId, Description);
        }

        [Serializable]
        public sealed class PerformanceData
        {
            public string PlayerId;
            public int MinutesPlayed, Goals, Assists, YellowCards, RedCards, Shots, KeyPasses, Tackles, Saves;
            public float Rating;
            public static PerformanceData Capture(MatchPlayerPerformance value) => new PerformanceData
            {
                PlayerId = value.Player.Id, MinutesPlayed = value.MinutesPlayed, Goals = value.Goals,
                Assists = value.Assists, YellowCards = value.YellowCards, RedCards = value.RedCards,
                Shots = value.Shots, KeyPasses = value.KeyPasses, Tackles = value.Tackles,
                Saves = value.Saves, Rating = (float)value.Rating
            };
            public void Validate()
            {
                if (string.IsNullOrWhiteSpace(PlayerId) || MinutesPlayed < 0 || MinutesPlayed > 120 ||
                    Goals < 0 || Assists < 0 || YellowCards < 0 || RedCards < 0 ||
                    Shots < 0 || KeyPasses < 0 || Tackles < 0 || Saves < 0 ||
                    float.IsNaN(Rating) || float.IsInfinity(Rating) || Rating < 0 || Rating > 10)
                    throw new FormatException("Saved player match performance is invalid.");
            }
            public MatchPlayerPerformance Restore(GeneratedFootballWorld world)
            {
                Validate();
                Player player;
                if (!world.Players.TryGetValue(PlayerId, out player) &&
                    !world.RetiredPlayers.TryGetValue(PlayerId, out player))
                    throw new FormatException("Saved match performance references an unknown player.");
                return new MatchPlayerPerformance(player, MinutesPlayed, Goals, Assists,
                    YellowCards, RedCards, Shots, KeyPasses, Tackles, Saves, (decimal)Rating);
            }
        }

        [Serializable]
        public sealed class SubstitutionData
        {
            public int Minute;
            public string PlayerOffId, PlayerOnId;
            public static SubstitutionData Capture(MatchSubstitutionRecord value) => new SubstitutionData
            { Minute = value.Minute, PlayerOffId = value.PlayerOffId, PlayerOnId = value.PlayerOnId };
            public void Validate()
            {
                if (Minute < 1 || Minute > 120 || string.IsNullOrWhiteSpace(PlayerOffId) ||
                    string.IsNullOrWhiteSpace(PlayerOnId) || PlayerOffId == PlayerOnId)
                    throw new FormatException("Saved substitution is invalid.");
            }
            public MatchSubstitutionRecord Restore() => new MatchSubstitutionRecord(Minute, PlayerOffId, PlayerOnId);
        }
    }
}