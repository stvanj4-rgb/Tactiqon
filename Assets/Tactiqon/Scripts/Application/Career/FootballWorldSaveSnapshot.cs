using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Tactiqon.Domain;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Competitions;
using Tactiqon.Domain.Players;
using UnityEngine;

namespace Tactiqon.Application.Career
{
    /// <summary>
    /// Saves the player identity graph, country/league structure, all club departments and squad links.
    /// Active league-season fixtures and results are stored by the competition snapshot layer.
    /// </summary>
    [Serializable]
    public sealed class FootballWorldSaveSnapshot
    {
        public int SchemaVersion = 2;
        public int Seed;
        public CountryData[] Countries;
        public ClubData[] Clubs;
        public PlayerSaveSnapshot[] ActivePlayers;
        public PlayerSaveSnapshot[] RetiredPlayers;
        public string[] FreeAgentIds;
        public int[] ProcessedSeasons;
        public string[] ProcessedDays;

        public static FootballWorldSaveSnapshot Capture(GeneratedFootballWorld generated)
        {
            if (generated == null) throw new ArgumentNullException(nameof(generated));
            var snapshot = new FootballWorldSaveSnapshot
            {
                Seed = generated.Seed,
                Countries = generated.World.Countries.Select(CountryData.Capture).ToArray(),
                Clubs = generated.Clubs.Values.OrderBy(club => club.Id, StringComparer.Ordinal)
                    .Select(ClubData.Capture).ToArray(),
                ActivePlayers = generated.Players.Values.OrderBy(player => player.Id, StringComparer.Ordinal)
                    .Select(PlayerSaveSnapshot.Capture).ToArray(),
                RetiredPlayers = generated.RetiredPlayers.Values.OrderBy(player => player.Id, StringComparer.Ordinal)
                    .Select(PlayerSaveSnapshot.Capture).ToArray(),
                FreeAgentIds = generated.FreeAgents.Keys.OrderBy(id => id, StringComparer.Ordinal).ToArray(),
                ProcessedSeasons = generated.ProcessedSeasons.OrderBy(value => value).ToArray(),
                ProcessedDays = generated.ProcessedDays.OrderBy(value => value)
                    .Select(value => value.ToString("O", CultureInfo.InvariantCulture)).ToArray()
            };
            snapshot.Validate();
            return snapshot;
        }

        public string ToJson()
        {
            Validate();
            return JsonUtility.ToJson(this, false);
        }

        public static FootballWorldSaveSnapshot FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException("World snapshot JSON is empty.", nameof(json));
            FootballWorldSaveSnapshot snapshot;
            try { snapshot = JsonUtility.FromJson<FootballWorldSaveSnapshot>(json); }
            catch (Exception exception) { throw new FormatException("World snapshot JSON is invalid.", exception); }
            if (snapshot == null) throw new FormatException("World snapshot is empty.");
            snapshot.Validate();
            return snapshot;
        }

        public GeneratedFootballWorld RestoreWorld()
        {
            Validate();
            var active = new Dictionary<string, Player>(StringComparer.Ordinal);
            var retired = new Dictionary<string, Player>(StringComparer.Ordinal);
            foreach (PlayerSaveSnapshot playerData in ActivePlayers)
            {
                Player player = playerData.RestorePlayer();
                if (active.ContainsKey(player.Id))
                    throw new FormatException("World snapshot contains duplicate active player IDs.");
                active.Add(player.Id, player);
            }
            foreach (PlayerSaveSnapshot playerData in RetiredPlayers)
            {
                Player player = playerData.RestorePlayer();
                if (retired.ContainsKey(player.Id))
                    throw new FormatException("World snapshot contains duplicate retired player IDs.");
                retired.Add(player.Id, player);
            }

            var freeAgents = new Dictionary<string, Player>(StringComparer.Ordinal);
            foreach (string id in FreeAgentIds)
            {
                if (!active.TryGetValue(id, out Player player) || freeAgents.ContainsKey(id))
                    throw new FormatException("World snapshot contains an invalid free-agent reference.");
                freeAgents.Add(id, player);
            }

            var world = new FootballWorld();
            foreach (CountryData countryData in Countries)
            {
                var country = new FootballCountry(countryData.Id, countryData.Name);
                if (countryData.LastSeasonTopClubIds != null)
                    country.LastSeasonTopClubIds.AddRange(countryData.LastSeasonTopClubIds);
                world.Countries.Add(country);
                foreach (LeagueData leagueData in countryData.Leagues)
                {
                    var league = new LeagueDefinition(leagueData.Id, leagueData.Name,
                        leagueData.CountryId, leagueData.Tier);
                    league.ClubIds.AddRange(leagueData.ClubIds);
                    country.Leagues.Add(league);
                }
            }

            var clubs = new Dictionary<string, Club>(StringComparer.Ordinal);
            foreach (ClubData clubData in Clubs)
            {
                Club club = new Club(clubData.Id, clubData.Name, clubData.CountryId,
                    ResolvePlayers(clubData.FirstTeamIds, active),
                    ResolvePlayers(clubData.BTeamIds, active),
                    ResolvePlayers(clubData.U19Ids, active),
                    ResolvePlayers(clubData.U15Ids, active),
                    clubData.BTeamUnlocked, clubData.Finances.Restore());
                if (!string.IsNullOrWhiteSpace(clubData.BTeamLeagueId))
                    club.AssignBTeamLeague(clubData.BTeamLeagueId);
                club.Dynamics.RestoreState(clubData.TeamMorale, clubData.Chemistry,
                    clubData.CaptainPlayerId, club.Squads.GetAllPlayers(), clubData.ManagementTrust,
                    clubData.ViceCaptainPlayerId, clubData.LeadershipGroupPlayerIds);
                club.Dynamics.RestoreRelationships(
                    clubData.PlayerRelationships == null
                        ? Enumerable.Empty<PlayerRelationship>()
                        : clubData.PlayerRelationships.Select(item => item.Restore()),
                    club.Squads.GetAllPlayers());
                club.Dynamics.RestoreTacticalSettings(clubData.TacticalFormationName,
                    clubData.TacticalPressing, clubData.TacticalTempo, clubData.TacticalWidth,
                    clubData.TacticalDefensiveLine, clubData.TacticalMentality,
                    clubData.StartingElevenPlayerIds ?? Array.Empty<string>(),
                    clubData.PlayerTacticalInstructions == null
                        ? Enumerable.Empty<ClubPlayerTacticalInstruction>()
                        : clubData.PlayerTacticalInstructions.Select(item =>
                            new ClubPlayerTacticalInstruction(item.PlayerId, item.Role, item.Focus)),
                    club.Squads.GetPlayers(ClubTeamType.FirstTeam));
                club.Staff.RestoreMembers(clubData.Staff.Select(member => member.Restore()).ToArray(),
                    club.Finances);
                clubData.Commercial.Restore(club.Commercial);
                if (clubData.Media != null) clubData.Media.Restore(club.Media);
                foreach (ClubData.ScoutingReportData report in clubData.ScoutingReports)
                    club.Scouting.RestoreReport(report.Restore());
                foreach (ClubData.CompetitionSeasonData season in clubData.CompetitionSeasons)
                    club.CompetitionHistory.RestoreSeason(season.SeasonNumber,
                        season.MatchesPlayed, season.Wins, season.Draws, season.Losses,
                        season.GoalsFor, season.GoalsAgainst, season.CleanSheets);
                foreach (string matchId in clubData.RecordedMatchIds)
                    club.CompetitionHistory.RestoreRecordedMatchId(matchId);
                if (clubs.ContainsKey(club.Id))
                    throw new FormatException("World snapshot contains duplicate club IDs.");
                clubs.Add(club.Id, club);
            }

            var processedDates = new List<DateTime>(ProcessedDays.Length);
            foreach (string value in ProcessedDays)
                processedDates.Add(DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind));

            return new GeneratedFootballWorld(world, clubs, Seed, active, freeAgents,
                retired, ProcessedSeasons, processedDates);
        }

        private static List<Player> ResolvePlayers(string[] ids, Dictionary<string, Player> players)
        {
            var result = new List<Player>(ids.Length);
            foreach (string id in ids)
            {
                if (!players.TryGetValue(id, out Player player))
                    throw new FormatException("Club roster references an unknown active player: " + id);
                result.Add(player);
            }
            return result;
        }

        public void Validate()
        {
            if (SchemaVersion < 1 || SchemaVersion > 2) throw new FormatException("Unsupported football-world snapshot version.");
            if (Countries == null || Clubs == null || ActivePlayers == null ||
                RetiredPlayers == null || FreeAgentIds == null ||
                ProcessedSeasons == null || ProcessedDays == null)
                throw new FormatException("Football-world snapshot is missing required collections.");

            var countryIds = new HashSet<string>(StringComparer.Ordinal);
            var leagueIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (CountryData country in Countries)
            {
                if (country == null || string.IsNullOrWhiteSpace(country.Id) ||
                    string.IsNullOrWhiteSpace(country.Name) || !countryIds.Add(country.Id) ||
                    country.Leagues == null ||
                    (country.LastSeasonTopClubIds != null &&
                     (country.LastSeasonTopClubIds.Length > 6 ||
                      country.LastSeasonTopClubIds.Any(string.IsNullOrWhiteSpace) ||
                      country.LastSeasonTopClubIds.Distinct(StringComparer.Ordinal).Count() != country.LastSeasonTopClubIds.Length)))
                    throw new FormatException("Football-world snapshot contains invalid country data.");
                foreach (LeagueData league in country.Leagues)
                {
                    if (league == null || string.IsNullOrWhiteSpace(league.Id) ||
                        string.IsNullOrWhiteSpace(league.Name) || league.CountryId != country.Id ||
                        league.Tier < 1 || league.Tier > 5 || league.ClubIds == null ||
                        !leagueIds.Add(league.Id))
                        throw new FormatException("Football-world snapshot contains invalid league data.");
                }
            }

            var activeIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (PlayerSaveSnapshot player in ActivePlayers)
            {
                if (player == null) throw new FormatException("World snapshot contains an empty active player.");
                player.Validate();
                if (player.CareerStatus != (int)PlayerCareerStatus.Active || !activeIds.Add(player.Id))
                    throw new FormatException("World snapshot contains an invalid or duplicate active player.");
            }
            var retiredIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (PlayerSaveSnapshot player in RetiredPlayers)
            {
                if (player == null) throw new FormatException("World snapshot contains an empty retired player.");
                player.Validate();
                if (player.CareerStatus != (int)PlayerCareerStatus.Retired ||
                    activeIds.Contains(player.Id) || !retiredIds.Add(player.Id))
                    throw new FormatException("World snapshot contains an invalid or duplicate retired player.");
            }

            var freeIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in FreeAgentIds)
                if (string.IsNullOrWhiteSpace(id) || !activeIds.Contains(id) || !freeIds.Add(id))
                    throw new FormatException("World snapshot contains an invalid free-agent ID.");

            var allPlayerIds = new HashSet<string>(activeIds, StringComparer.Ordinal);
            allPlayerIds.UnionWith(retiredIds);
            var clubIds = new HashSet<string>(StringComparer.Ordinal);
            var rosterIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (ClubData club in Clubs)
            {
                if (club == null || string.IsNullOrWhiteSpace(club.Id) ||
                    string.IsNullOrWhiteSpace(club.Name) || !countryIds.Contains(club.CountryId) ||
                    !clubIds.Add(club.Id))
                    throw new FormatException("World snapshot contains invalid club data.");
                club.Validate(activeIds, allPlayerIds, rosterIds);
            }

            var leagueClubIds = new HashSet<string>(StringComparer.Ordinal);
            var clubCountryIds = Clubs.ToDictionary(club => club.Id, club => club.CountryId, StringComparer.Ordinal);
            foreach (CountryData country in Countries)
                foreach (LeagueData league in country.Leagues)
                    foreach (string clubId in league.ClubIds)
                    {
                        if (!clubIds.Contains(clubId) || !leagueClubIds.Add(clubId) ||
                            clubCountryIds[clubId] != country.Id)
                            throw new FormatException("A league references an unknown, duplicate or foreign-country club.");
                    }

            if (leagueClubIds.Count != clubIds.Count)
                throw new FormatException("One or more clubs are not assigned to a league.");
            foreach (CountryData country in Countries)
            {
                if (country.LastSeasonTopClubIds == null) continue;
                LeagueData topTierData = country.Leagues.SingleOrDefault(item => item.Tier == 1);
                var countryTopTierIds = new HashSet<string>(
                    topTierData == null ? Enumerable.Empty<string>() : topTierData.ClubIds,
                    StringComparer.Ordinal);
                if (country.LastSeasonTopClubIds.Any(id =>
                    !clubCountryIds.TryGetValue(id, out string clubCountry) || clubCountry != country.Id ||
                    !countryTopTierIds.Contains(id)))
                    throw new FormatException("Saved continental qualifiers must belong to the current top division.");
            }
            if (freeIds.Any(rosterIds.Contains))
                throw new FormatException("A free agent cannot also be registered in a club squad.");
            if (activeIds.Any(id => !rosterIds.Contains(id) && !freeIds.Contains(id)))
                throw new FormatException("An active player is neither registered to a club nor listed as a free agent.");

            var seasons = new HashSet<int>();
            foreach (int season in ProcessedSeasons)
                if (season < 1 || !seasons.Add(season))
                    throw new FormatException("Processed season data is invalid.");
            var dates = new HashSet<DateTime>();
            foreach (string dateText in ProcessedDays)
            {
                DateTime date;
                if (!DateTime.TryParse(dateText, CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out date) || !dates.Add(date.Date))
                    throw new FormatException("Processed day data is invalid.");
            }
        }

        [Serializable]
        public sealed class CountryData
        {
            public string Id, Name;
            public LeagueData[] Leagues;
            public string[] LastSeasonTopClubIds;
            public static CountryData Capture(FootballCountry country) => new CountryData
            {
                Id = country.Id, Name = country.Name,
                Leagues = country.Leagues.Select(LeagueData.Capture).ToArray(),
                LastSeasonTopClubIds = country.LastSeasonTopClubIds.ToArray()
            };
        }

        [Serializable]
        public sealed class LeagueData
        {
            public string Id, Name, CountryId;
            public int Tier;
            public string[] ClubIds;
            public static LeagueData Capture(LeagueDefinition league) => new LeagueData
            {
                Id = league.Id, Name = league.Name, CountryId = league.CountryId,
                Tier = league.Tier, ClubIds = league.ClubIds.ToArray()
            };
        }

        [Serializable]
        public sealed class ClubData
        {
            public string Id, Name, CountryId, BTeamLeagueId;
            public bool BTeamUnlocked;
            public string TacticalFormationName;
            public int TacticalPressing, TacticalTempo, TacticalWidth,
                TacticalDefensiveLine, TacticalMentality;
            public string[] StartingElevenPlayerIds;
            public PlayerTacticalInstructionData[] PlayerTacticalInstructions;
            public int TeamMorale, Chemistry, ManagementTrust = 50;
            public string CaptainPlayerId, ViceCaptainPlayerId;
            public string[] LeadershipGroupPlayerIds;
            public string[] FirstTeamIds, BTeamIds, U19Ids, U15Ids;
            public PlayerRelationshipData[] PlayerRelationships;
            public FinanceData Finances;
            public StaffMemberData[] Staff;
            public ScoutingReportData[] ScoutingReports;
            public CommercialData Commercial;
            public MediaData Media;
            public CompetitionSeasonData[] CompetitionSeasons;
            public string[] RecordedMatchIds;
            public static ClubData Capture(Club club) => new ClubData
            {
                Id = club.Id, Name = club.Name, CountryId = club.CountryId,
                BTeamLeagueId = club.BTeamLeagueId,
                BTeamUnlocked = club.Squads.IsBTeamUnlocked,
                TacticalFormationName = club.Dynamics.TacticalFormationName,
                TacticalPressing = club.Dynamics.TacticalPressing,
                TacticalTempo = club.Dynamics.TacticalTempo,
                TacticalWidth = club.Dynamics.TacticalWidth,
                TacticalDefensiveLine = club.Dynamics.TacticalDefensiveLine,
                TacticalMentality = club.Dynamics.TacticalMentality,
                StartingElevenPlayerIds = CaptureStartingEleven(club),
                PlayerTacticalInstructions = CapturePlayerTacticalInstructions(club),
                TeamMorale = club.Dynamics.TeamMorale,
                Chemistry = club.Dynamics.Chemistry,
                ManagementTrust = club.Dynamics.ManagementTrust,
                CaptainPlayerId = club.Dynamics.CaptainPlayerId,
                ViceCaptainPlayerId = club.Dynamics.ViceCaptainPlayerId,
                LeadershipGroupPlayerIds = club.Dynamics.LeadershipGroupPlayerIds.ToArray(),
                PlayerRelationships = CaptureCurrentPlayerRelationships(club),
                FirstTeamIds = club.Squads.GetPlayers(ClubTeamType.FirstTeam).Select(player => player.Id).ToArray(),
                BTeamIds = club.Squads.GetPlayers(ClubTeamType.BTeam).Select(player => player.Id).ToArray(),
                U19Ids = club.Squads.GetPlayers(ClubTeamType.U19).Select(player => player.Id).ToArray(),
                U15Ids = club.Squads.GetPlayers(ClubTeamType.U15).Select(player => player.Id).ToArray(),
                Finances = FinanceData.Capture(club.Finances),
                Staff = club.Staff.Members.Select(StaffMemberData.Capture).ToArray(),
                ScoutingReports = club.Scouting.Reports.Select(ScoutingReportData.Capture).ToArray(),
                Commercial = CommercialData.Capture(club.Commercial),
                Media = MediaData.Capture(club.Media),
                CompetitionSeasons = club.CompetitionHistory.Seasons
                    .Select(CompetitionSeasonData.Capture).ToArray(),
                RecordedMatchIds = club.CompetitionHistory.RecordedMatchIds
                    .OrderBy(id => id, StringComparer.Ordinal).ToArray()
            };

            private static string[] CaptureStartingEleven(Club club)
            {
                var firstTeamIds = new HashSet<string>(club.Squad.Select(player => player.Id),
                    StringComparer.Ordinal);
                string[] selected = club.Dynamics.StartingElevenPlayerIds.ToArray();
                return selected.Length == 11 && selected.All(firstTeamIds.Contains)
                    ? selected : Array.Empty<string>();
            }

            private static PlayerTacticalInstructionData[] CapturePlayerTacticalInstructions(Club club)
            {
                var firstTeamIds = new HashSet<string>(club.Squad.Select(player => player.Id),
                    StringComparer.Ordinal);
                return club.Dynamics.PlayerTacticalInstructions
                    .Where(item => firstTeamIds.Contains(item.PlayerId))
                    .Select(item => new PlayerTacticalInstructionData
                    {
                        PlayerId = item.PlayerId, Role = item.Role, Focus = item.Focus
                    }).ToArray();
            }

            private static PlayerRelationshipData[] CaptureCurrentPlayerRelationships(Club club)
            {
                // Relationships belong to the current squad, not to players who have since
                // transferred, been released or otherwise left the club.
                var rosterIds = new HashSet<string>(club.Squads.GetAllPlayers()
                    .Select(player => player.Id), StringComparer.Ordinal);
                return club.Dynamics.PlayerRelationships
                    .Where(relationship => rosterIds.Contains(relationship.FirstPlayerId) &&
                        rosterIds.Contains(relationship.SecondPlayerId))
                    .Select(PlayerRelationshipData.Capture).ToArray();
            }

            public void Validate(HashSet<string> activeIds, HashSet<string> allPlayerIds,
                HashSet<string> allRosterIds)
            {
                if (FirstTeamIds == null || BTeamIds == null || U19Ids == null || U15Ids == null)
                    throw new FormatException("Club snapshot is missing squad collections.");
                if (!string.IsNullOrWhiteSpace(BTeamLeagueId) &&
                    (!BTeamUnlocked || string.IsNullOrWhiteSpace(CountryId) ||
                     !BTeamLeagueId.StartsWith(CountryId + "_b", StringComparison.Ordinal) ||
                     !(BTeamLeagueId == CountryId + "_b1" || BTeamLeagueId == CountryId + "_b2")))
                    throw new FormatException("Saved B-team league affiliation is invalid.");
                if (ManagementTrust < 0 || ManagementTrust > 100)
                    throw new FormatException("Club management trust must be between 0 and 100.");
                if (PlayerRelationships != null)
                {
                    var clubRosterIds = new HashSet<string>(FirstTeamIds.Concat(BTeamIds)
                        .Concat(U19Ids).Concat(U15Ids), StringComparer.Ordinal);
                    var relationshipKeys = new HashSet<string>(StringComparer.Ordinal);
                    foreach (PlayerRelationshipData relationship in PlayerRelationships)
                    {
                        if (relationship == null)
                            throw new FormatException("Saved player relationship list contains an empty entry.");
                        relationship.Validate(clubRosterIds);
                        string key = relationship.FirstPlayerId + "|" + relationship.SecondPlayerId;
                        if (!relationshipKeys.Add(key))
                            throw new FormatException("Saved player relationships contain duplicate pairs.");
                    }
                }
                if (Finances == null) throw new FormatException("Club snapshot is missing financial data.");
                Finances.Validate();
                if (Staff == null || ScoutingReports == null || Commercial == null)
                    throw new FormatException("Club snapshot is missing staff, scouting or commercial data.");
                Commercial.Validate();
                if (Media != null) Media.Validate();
                var staffIds = new HashSet<string>(StringComparer.Ordinal);
                long staffWages = 0;
                foreach (StaffMemberData member in Staff)
                {
                    if (member == null) throw new FormatException("Saved staff list contains an empty member.");
                    member.Validate();
                    if (!staffIds.Add(member.Id)) throw new FormatException("Saved staff list contains duplicate IDs.");
                    staffWages = checked(staffWages + member.WeeklyWage);
                }
                if (staffWages != Finances.WeeklyStaffWages)
                    throw new FormatException("Saved staff wages do not match the financial wage ledger.");
                var reportPlayerIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (ScoutingReportData report in ScoutingReports)
                {
                    if (report == null) throw new FormatException("Saved scouting list contains an empty report.");
                    report.Validate(allPlayerIds);
                    if (!reportPlayerIds.Add(report.PlayerId))
                        throw new FormatException("Saved scouting list contains duplicate player reports.");
                }
                if (CompetitionSeasons == null || RecordedMatchIds == null)
                    throw new FormatException("Club snapshot is missing competition history.");
                var seasonNumbers = new HashSet<int>();
                int recordedMatches = 0;
                foreach (CompetitionSeasonData season in CompetitionSeasons)
                {
                    if (season == null) throw new FormatException("Club competition history contains an empty season.");
                    season.Validate();
                    if (!seasonNumbers.Add(season.SeasonNumber))
                        throw new FormatException("Club competition history contains duplicate seasons.");
                    recordedMatches += season.MatchesPlayed;
                }
                var matchIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (string matchId in RecordedMatchIds)
                    if (string.IsNullOrWhiteSpace(matchId) || !matchIds.Add(matchId))
                        throw new FormatException("Club competition history contains invalid or duplicate match IDs.");
                if (recordedMatches != matchIds.Count)
                    throw new FormatException("Club competition match records do not match the season totals.");
                if (TeamMorale < 0 || TeamMorale > 100 || Chemistry < 0 || Chemistry > 100)
                    throw new FormatException("Saved club dynamics are invalid.");
                bool legacyTactics = TacticalPressing == 0 && TacticalTempo == 0 &&
                    TacticalWidth == 0 && TacticalDefensiveLine == 0 && TacticalMentality == 0;
                if (!legacyTactics && (TacticalPressing < 1 || TacticalPressing > 100 ||
                    TacticalTempo < 1 || TacticalTempo > 100 || TacticalWidth < 1 ||
                    TacticalWidth > 100 || TacticalDefensiveLine < 1 ||
                    TacticalDefensiveLine > 100 || TacticalMentality < 1 || TacticalMentality > 100))
                    throw new FormatException("Saved club tactical values are invalid.");
                string[] formations = { "4-3-3", "4-2-3-1", "4-4-2", "3-5-2", "3-4-3", "5-4-1" };
                if (!string.IsNullOrWhiteSpace(TacticalFormationName) &&
                    !formations.Contains(TacticalFormationName, StringComparer.Ordinal))
                    throw new FormatException("Saved tactical formation is unsupported.");
                if (StartingElevenPlayerIds != null)
                {
                    if (StartingElevenPlayerIds.Length != 0 && StartingElevenPlayerIds.Length != 11)
                        throw new FormatException("Saved starting eleven must contain exactly eleven players.");
                    var starters = new HashSet<string>(StringComparer.Ordinal);
                    foreach (string playerId in StartingElevenPlayerIds)
                        if (string.IsNullOrWhiteSpace(playerId) ||
                            !FirstTeamIds.Contains(playerId, StringComparer.Ordinal) || !starters.Add(playerId))
                            throw new FormatException("Saved starting eleven contains an invalid or duplicate player.");
                }
                if (PlayerTacticalInstructions != null)
                {
                    var instructionIds = new HashSet<string>(StringComparer.Ordinal);
                    foreach (PlayerTacticalInstructionData instruction in PlayerTacticalInstructions)
                    {
                        if (instruction == null || string.IsNullOrWhiteSpace(instruction.PlayerId) ||
                            !FirstTeamIds.Contains(instruction.PlayerId, StringComparer.Ordinal) ||
                            !instructionIds.Add(instruction.PlayerId))
                            throw new FormatException("Saved player tactical instruction is invalid or duplicated.");
                        instruction.Validate();
                    }
                }
                if (!string.IsNullOrWhiteSpace(CaptainPlayerId) &&
                    !FirstTeamIds.Concat(BTeamIds).Concat(U19Ids).Concat(U15Ids)
                        .Contains(CaptainPlayerId, StringComparer.Ordinal))
                    throw new FormatException("Saved captain is not registered at this club.");
                if (LeadershipGroupPlayerIds != null)
                {
                    var leadershipIds = new HashSet<string>(StringComparer.Ordinal);
                    string[] squadIds = FirstTeamIds.Concat(BTeamIds).Concat(U19Ids).Concat(U15Ids).ToArray();
                    if (LeadershipGroupPlayerIds.Length > 5)
                        throw new FormatException("Saved leadership group exceeds five players.");
                    foreach (string leaderId in LeadershipGroupPlayerIds)
                        if (string.IsNullOrWhiteSpace(leaderId) ||
                            !squadIds.Contains(leaderId, StringComparer.Ordinal) ||
                            !leadershipIds.Add(leaderId))
                            throw new FormatException("Saved leadership group contains an invalid or duplicate player.");
                }
                if (!string.IsNullOrWhiteSpace(ViceCaptainPlayerId) &&
                    (ViceCaptainPlayerId == CaptainPlayerId ||
                     !FirstTeamIds.Concat(BTeamIds).Concat(U19Ids).Concat(U15Ids)
                        .Contains(ViceCaptainPlayerId, StringComparer.Ordinal)))
                    throw new FormatException("Saved vice-captain is invalid or not registered at this club.");
                if (LeadershipGroupPlayerIds != null &&
                    ((!string.IsNullOrWhiteSpace(CaptainPlayerId) &&
                        !LeadershipGroupPlayerIds.Contains(CaptainPlayerId, StringComparer.Ordinal)) ||
                     (!string.IsNullOrWhiteSpace(ViceCaptainPlayerId) &&
                        !LeadershipGroupPlayerIds.Contains(ViceCaptainPlayerId, StringComparer.Ordinal))))
                    throw new FormatException("Saved captain and vice-captain must belong to the leadership group.");
                ValidateTeam(FirstTeamIds, activeIds, allRosterIds, 28);
                ValidateTeam(BTeamIds, activeIds, allRosterIds, 25);
                ValidateTeam(U19Ids, activeIds, allRosterIds, 25);
                ValidateTeam(U15Ids, activeIds, allRosterIds, 25);
                if (BTeamIds.Length > 0 && !BTeamUnlocked)
                    throw new FormatException("Club snapshot contains B-team players but the B-team is locked.");
            }

            [Serializable]
        public sealed class PlayerRelationshipData
        {
            public string FirstPlayerId, SecondPlayerId;
            public int Affinity, SharedAppearances;
            public static PlayerRelationshipData Capture(PlayerRelationship relationship) =>
                new PlayerRelationshipData
                {
                    FirstPlayerId = relationship.FirstPlayerId,
                    SecondPlayerId = relationship.SecondPlayerId,
                    Affinity = relationship.Affinity,
                    SharedAppearances = relationship.SharedAppearances
                };
            public PlayerRelationship Restore() => new PlayerRelationship(
                FirstPlayerId, SecondPlayerId, Affinity, SharedAppearances);
            public void Validate(HashSet<string> rosterIds)
            {
                if (string.IsNullOrWhiteSpace(FirstPlayerId) ||
                    string.IsNullOrWhiteSpace(SecondPlayerId) ||
                    string.CompareOrdinal(FirstPlayerId, SecondPlayerId) >= 0 ||
                    FirstPlayerId == SecondPlayerId ||
                    !rosterIds.Contains(FirstPlayerId) || !rosterIds.Contains(SecondPlayerId) ||
                    Affinity < -100 || Affinity > 100 || SharedAppearances < 0)
                    throw new FormatException("Saved player relationship data is invalid.");
            }
        }

        [Serializable]
        public sealed class MediaData
        {
            public int Reputation;
            public PressConferenceData[] History;

            public static MediaData Capture(ClubMediaRelations media) => new MediaData
            {
                Reputation = media.Reputation,
                History = media.History.Select(PressConferenceData.Capture).ToArray()
            };

            public void Restore(ClubMediaRelations media)
            {
                media.RestoreState(Reputation, (History ?? Array.Empty<PressConferenceData>())
                    .Select(item => item.Restore()));
            }

            public void Validate()
            {
                if (Reputation < 0 || Reputation > 100 || History == null || History.Length > 20)
                    throw new FormatException("Saved club media relations are invalid.");
                DateTime previous = DateTime.MinValue;
                foreach (PressConferenceData item in History)
                {
                    if (item == null) throw new FormatException("Saved press-conference history contains an empty entry.");
                    PressConferenceRecord record = item.Restore();
                    if (record.Date < previous)
                        throw new FormatException("Saved press-conference history is out of order.");
                    previous = record.Date;
                }
                if (History.Length > 0 && History[History.Length - 1].ReputationAfter != Reputation)
                    throw new FormatException("Saved media reputation does not match press-conference history.");
            }
        }

        [Serializable]
        public sealed class PressConferenceData
        {
            public string Date;
            public int Approach, ReputationBefore, ReputationAfter;
            public int TeamMoraleBefore, TeamMoraleAfter;
            public int SupporterMoodBefore, SupporterMoodAfter;
            public int ManagementTrustBefore, ManagementTrustAfter;

            public static PressConferenceData Capture(PressConferenceRecord record) =>
                new PressConferenceData
                {
                    Date = record.Date.ToString("O", CultureInfo.InvariantCulture),
                    Approach = (int)record.Approach,
                    ReputationBefore = record.ReputationBefore,
                    ReputationAfter = record.ReputationAfter,
                    TeamMoraleBefore = record.TeamMoraleBefore,
                    TeamMoraleAfter = record.TeamMoraleAfter,
                    ManagementTrustBefore = record.ManagementTrustBefore,
                    ManagementTrustAfter = record.ManagementTrustAfter,
                    SupporterMoodBefore = record.SupporterMoodBefore,
                    SupporterMoodAfter = record.SupporterMoodAfter
                };

            public PressConferenceRecord Restore()
            {
                DateTime date;
                if (!DateTime.TryParse(Date, CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out date))
                    throw new FormatException("Saved press-conference date is invalid.");
                return new PressConferenceRecord(date, (PressConferenceApproach)Approach,
                    ReputationBefore, ReputationAfter, TeamMoraleBefore, TeamMoraleAfter,
                    ManagementTrustBefore, ManagementTrustAfter,
                    SupporterMoodBefore, SupporterMoodAfter);
            }
        }

        [Serializable]
            public sealed class CommercialData
            {
                public string StadiumName;
                public int StadiumCapacity, StadiumCondition;
                public int GeneralTicketPrice, PremiumTicketPrice, FamilyTicketPrice;
                public int SupporterBase, SupporterLoyalty, SupporterMood, SupporterExpectations;
                public int Reputation, PeakReputation;
                public SponsorData[] Sponsors;
                public MatchdayReportData[] MatchdayReports;
                public string[] ProcessedMatchIds;

                public static CommercialData Capture(ClubCommercialOperations commercial) => new CommercialData
                {
                    StadiumName = commercial.Stadium.Name,
                    StadiumCapacity = commercial.Stadium.Capacity,
                    StadiumCondition = commercial.Stadium.Condition,
                    GeneralTicketPrice = commercial.Stadium.GeneralTicketPrice,
                    PremiumTicketPrice = commercial.Stadium.PremiumTicketPrice,
                    FamilyTicketPrice = commercial.Stadium.FamilyTicketPrice,
                    SupporterBase = commercial.Supporters.SupporterBase,
                    SupporterLoyalty = commercial.Supporters.Loyalty,
                    SupporterMood = commercial.Supporters.Mood,
                    SupporterExpectations = commercial.Supporters.Expectations,
                    Reputation = commercial.Reputation.Value,
                    PeakReputation = commercial.Reputation.PeakValue,
                    Sponsors = commercial.Sponsors.Select(SponsorData.Capture).ToArray(),
                    MatchdayReports = commercial.MatchdayReports.Select(MatchdayReportData.Capture).ToArray(),
                    ProcessedMatchIds = commercial.ProcessedMatchIds.OrderBy(id => id, StringComparer.Ordinal).ToArray()
                };

                public void Validate()
                {
                    if (string.IsNullOrWhiteSpace(StadiumName) || StadiumCapacity < 1000 ||
                        StadiumCapacity > 150000 || StadiumCondition < 1 || StadiumCondition > 100 ||
                        GeneralTicketPrice < 1 || PremiumTicketPrice < GeneralTicketPrice ||
                        FamilyTicketPrice < 1 || SupporterBase < 100 ||
                        SupporterLoyalty < 1 || SupporterLoyalty > 100 ||
                        SupporterMood < 1 || SupporterMood > 100 ||
                        SupporterExpectations < 1 || SupporterExpectations > 100 ||
                        Reputation < 1 || Reputation > 100 || PeakReputation < Reputation ||
                        PeakReputation > 100 || Sponsors == null || MatchdayReports == null ||
                        ProcessedMatchIds == null)
                        throw new FormatException("Saved club commercial state is invalid.");

                    var sponsorIds = new HashSet<string>(StringComparer.Ordinal);
                    foreach (SponsorData sponsor in Sponsors)
                    {
                        if (sponsor == null) throw new FormatException("Saved sponsor list contains an empty agreement.");
                        sponsor.Validate();
                        if (!sponsorIds.Add(sponsor.Id))
                            throw new FormatException("Saved sponsor list contains duplicate IDs.");
                    }

                    var reportIds = new HashSet<string>(StringComparer.Ordinal);
                    foreach (MatchdayReportData report in MatchdayReports)
                    {
                        if (report == null) throw new FormatException("Saved matchday report list contains an empty report.");
                        report.Validate();
                        if (!reportIds.Add(report.MatchId))
                            throw new FormatException("Saved matchday reports contain duplicate match IDs.");
                    }

                    var processedIds = new HashSet<string>(StringComparer.Ordinal);
                    foreach (string id in ProcessedMatchIds)
                        if (string.IsNullOrWhiteSpace(id) || !processedIds.Add(id))
                            throw new FormatException("Saved processed commercial match IDs are invalid.");
                    if (!reportIds.SetEquals(processedIds))
                        throw new FormatException("Saved commercial match reports do not match processed match IDs.");
                }

                public void Restore(ClubCommercialOperations commercial)
                {
                    Validate();
                    commercial.Stadium.RestoreState(StadiumName, StadiumCapacity, StadiumCondition,
                        GeneralTicketPrice, PremiumTicketPrice, FamilyTicketPrice);
                    commercial.Supporters.RestoreState(SupporterBase, SupporterLoyalty,
                        SupporterMood, SupporterExpectations);
                    commercial.Reputation.RestoreState(Reputation, PeakReputation);
                    foreach (SponsorData sponsor in Sponsors)
                        commercial.AddSponsor(sponsor.Restore());
                    foreach (MatchdayReportData report in MatchdayReports)
                        commercial.RestoreMatchdayReport(report.Restore());
                }
            }

            [Serializable]
            public sealed class SponsorData
            {
                public string Id, SponsorName, StartDate, EndDate;
                public long AnnualValue, WinBonus, CleanSheetBonus;
                public int LastPaidYear, LastPaidMonth;

                public static SponsorData Capture(SponsorshipAgreement sponsor) => new SponsorData
                {
                    Id = sponsor.Id, SponsorName = sponsor.SponsorName,
                    StartDate = sponsor.StartDate.ToString("O", CultureInfo.InvariantCulture),
                    EndDate = sponsor.EndDate.ToString("O", CultureInfo.InvariantCulture),
                    AnnualValue = sponsor.AnnualValue, WinBonus = sponsor.WinBonus,
                    CleanSheetBonus = sponsor.CleanSheetBonus,
                    LastPaidYear = sponsor.LastPaidYear, LastPaidMonth = sponsor.LastPaidMonth
                };

                public void Validate()
                {
                    DateTime start, end;
                    if (string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(SponsorName) ||
                        !DateTime.TryParse(StartDate, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out start) ||
                        !DateTime.TryParse(EndDate, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out end) ||
                        end.Date < start.Date || AnnualValue < 0 || WinBonus < 0 ||
                        CleanSheetBonus < 0 || LastPaidYear < 0 || LastPaidYear > 9999 ||
                        LastPaidMonth < 0 || LastPaidMonth > 12 ||
                        (LastPaidYear == 0) != (LastPaidMonth == 0))
                        throw new FormatException("Saved sponsorship agreement is invalid.");
                }

                public SponsorshipAgreement Restore()
                {
                    Validate();
                    var sponsor = new SponsorshipAgreement(Id, SponsorName,
                        DateTime.Parse(StartDate, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                        DateTime.Parse(EndDate, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                        AnnualValue, WinBonus, CleanSheetBonus);
                    sponsor.RestorePaymentState(LastPaidYear, LastPaidMonth);
                    return sponsor;
                }
            }

            [Serializable]
            public sealed class MatchdayReportData
            {
                public string MatchId;
                public int Attendance;
                public long TicketRevenue, SponsorBonus, MonthlySponsorIncome;

                public static MatchdayReportData Capture(MatchdayFinancialReport report) => new MatchdayReportData
                {
                    MatchId = report.MatchId, Attendance = report.Attendance,
                    TicketRevenue = report.TicketRevenue, SponsorBonus = report.SponsorBonus,
                    MonthlySponsorIncome = report.MonthlySponsorIncome
                };

                public void Validate()
                {
                    if (string.IsNullOrWhiteSpace(MatchId) || Attendance < 0 || Attendance > 150000 ||
                        TicketRevenue < 0 || SponsorBonus < 0 || MonthlySponsorIncome < 0)
                        throw new FormatException("Saved matchday financial report is invalid.");
                }

                public MatchdayFinancialReport Restore() =>
                    new MatchdayFinancialReport(MatchId, Attendance, TicketRevenue,
                        SponsorBonus, MonthlySponsorIncome);
            }

            [Serializable]
            public sealed class StaffMemberData
            {
                public string Id, Name;
                public int Role, Quality, ExperienceYears;
                public long WeeklyWage;

                public static StaffMemberData Capture(ClubStaffMember member) => new StaffMemberData
                {
                    Id = member.Id, Name = member.Name, Role = (int)member.Role,
                    Quality = member.Quality, ExperienceYears = member.ExperienceYears,
                    WeeklyWage = member.WeeklyWage
                };

                public void Validate()
                {
                    if (string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(Name) ||
                        !Enum.IsDefined(typeof(StaffRole), Role) || Quality < 1 || Quality > 100 ||
                        ExperienceYears < 0 || WeeklyWage < 0)
                        throw new FormatException("Saved staff member data is invalid.");
                }

                public ClubStaffMember Restore()
                {
                    Validate();
                    return new ClubStaffMember(Id, Name, (StaffRole)Role, Quality,
                        ExperienceYears, WeeklyWage);
                }
            }

            [Serializable]
            public sealed class ScoutingReportData
            {
                public string PlayerId, PlayerName, Position, ReportDate, ScoutId;
                public int EstimatedAbilityMin, EstimatedAbilityMax;
                public int EstimatedDevelopmentMin, EstimatedDevelopmentMax;
                public int ScoutQuality, AnalystQuality, ScoutObservedAbility, ScoutObservedPotential;
                public int CareerAppearances, CareerGoals, CareerAssists, CareerShots;
                public int CareerKeyPasses, CareerTackles, RecentFormMatchCount;
                // JsonUtility does not reliably serialize decimal fields. Store ratings
                // as integer hundredths to preserve their exact two-decimal precision.
                public int CareerAverageRatingHundredths, RecentFormRatingHundredths;

                public static ScoutingReportData Capture(ScoutingReport report) => new ScoutingReportData
                {
                    PlayerId = report.PlayerId, PlayerName = report.PlayerName,
                    Position = report.Position,
                    ReportDate = report.ReportDate.ToString("O", CultureInfo.InvariantCulture),
                    ScoutId = report.ScoutId,
                    EstimatedAbilityMin = report.EstimatedAbilityMin,
                    EstimatedAbilityMax = report.EstimatedAbilityMax,
                    EstimatedDevelopmentMin = report.EstimatedDevelopmentMin,
                    EstimatedDevelopmentMax = report.EstimatedDevelopmentMax,
                    ScoutQuality = report.ScoutQuality, AnalystQuality = report.AnalystQuality,
                    ScoutObservedAbility = report.ScoutObservedAbility,
                    ScoutObservedPotential = report.ScoutObservedPotential,
                    CareerAppearances = report.CareerAppearances,
                    CareerGoals = report.CareerGoals,
                    CareerAssists = report.CareerAssists,
                    CareerShots = report.CareerShots,
                    CareerKeyPasses = report.CareerKeyPasses,
                    CareerTackles = report.CareerTackles,
                    CareerAverageRatingHundredths = (int)decimal.Round(
                        report.CareerAverageRating * 100m, 0, MidpointRounding.AwayFromZero),
                    RecentFormRatingHundredths = (int)decimal.Round(
                        report.RecentFormRating * 100m, 0, MidpointRounding.AwayFromZero),
                    RecentFormMatchCount = report.RecentFormMatchCount
                };

                public void Validate(HashSet<string> knownPlayerIds)
                {
                    DateTime date;
                    if (string.IsNullOrWhiteSpace(PlayerId) || !knownPlayerIds.Contains(PlayerId) ||
                        string.IsNullOrWhiteSpace(PlayerName) || string.IsNullOrWhiteSpace(Position) ||
                        string.IsNullOrWhiteSpace(ScoutId) ||
                        !DateTime.TryParse(ReportDate, CultureInfo.InvariantCulture,
                            DateTimeStyles.RoundtripKind, out date) ||
                        EstimatedAbilityMin < 1 || EstimatedAbilityMax > 100 ||
                        EstimatedAbilityMin > EstimatedAbilityMax ||
                        EstimatedDevelopmentMin < 1 || EstimatedDevelopmentMax > 100 ||
                        EstimatedDevelopmentMin > EstimatedDevelopmentMax ||
                        ScoutQuality < 1 || ScoutQuality > 100 || AnalystQuality < 0 ||
                        AnalystQuality > 100 || ScoutObservedAbility < 1 ||
                        ScoutObservedAbility > 100 || ScoutObservedPotential < 1 ||
                        ScoutObservedPotential > 100 ||
                        CareerAppearances < 0 || CareerGoals < 0 || CareerAssists < 0 ||
                        CareerShots < 0 || CareerKeyPasses < 0 || CareerTackles < 0 ||
                        CareerAverageRatingHundredths < 0 || CareerAverageRatingHundredths > 1000 ||
                        RecentFormRatingHundredths < 0 || RecentFormRatingHundredths > 1000 ||
                        RecentFormMatchCount < 0 || RecentFormMatchCount > 5 ||
                        RecentFormMatchCount > CareerAppearances ||
                        (CareerAppearances == 0 && CareerAverageRatingHundredths != 0) ||
                        (RecentFormMatchCount == 0 && RecentFormRatingHundredths != 0))
                        throw new FormatException("Saved scouting report data is invalid.");

                    // Scout and analyst identifiers/qualities are historical report data.
                    // The staff members may legitimately have left the club since the report was created.
                }

                public ScoutingReport Restore()
                {
                    DateTime date = DateTime.Parse(ReportDate, CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind);
                    return new ScoutingReport(PlayerId, PlayerName, Position, date,
                        EstimatedAbilityMin, EstimatedAbilityMax, EstimatedDevelopmentMin,
                        EstimatedDevelopmentMax, ScoutId, ScoutQuality, AnalystQuality,
                        ScoutObservedAbility, ScoutObservedPotential, CareerAppearances,
                        CareerGoals, CareerAssists, CareerShots, CareerKeyPasses, CareerTackles,
                        CareerAverageRatingHundredths / 100m,
                        RecentFormRatingHundredths / 100m, RecentFormMatchCount);
                }
            }

            [Serializable]
            public sealed class CompetitionSeasonData
            {
                public int SeasonNumber, MatchesPlayed, Wins, Draws, Losses;
                public int GoalsFor, GoalsAgainst, CleanSheets;

                public static CompetitionSeasonData Capture(ClubSeasonStatistics season) =>
                    new CompetitionSeasonData
                    {
                        SeasonNumber = season.SeasonNumber,
                        MatchesPlayed = season.MatchesPlayed,
                        Wins = season.Wins,
                        Draws = season.Draws,
                        Losses = season.Losses,
                        GoalsFor = season.GoalsFor,
                        GoalsAgainst = season.GoalsAgainst,
                        CleanSheets = season.CleanSheets
                    };

                public void Validate()
                {
                    if (SeasonNumber < 1 || MatchesPlayed < 0 || Wins < 0 || Draws < 0 ||
                        Losses < 0 || Wins + Draws + Losses != MatchesPlayed ||
                        GoalsFor < 0 || GoalsAgainst < 0 || CleanSheets < 0 ||
                        CleanSheets > MatchesPlayed)
                        throw new FormatException("Club competition season data is invalid.");
                }
            }

            [Serializable]
            public sealed class FinanceData
            {
                public long Balance, TransferBudget, WeeklyWageBudget;
                public long WeeklyPlayerWages, WeeklyStaffWages;
                public TransactionData[] Transactions;
                public PayrollObligationData[] OutstandingPayrollObligations;

                public static FinanceData Capture(ClubFinances finances) => new FinanceData
                {
                    Balance = finances.Balance,
                    TransferBudget = finances.TransferBudget,
                    WeeklyWageBudget = finances.WeeklyWageBudget,
                    WeeklyPlayerWages = finances.WeeklyPlayerWages,
                    WeeklyStaffWages = finances.WeeklyStaffWages,
                    Transactions = finances.Transactions.Select(TransactionData.Capture).ToArray(),
                    OutstandingPayrollObligations = finances.OutstandingPayrollObligations
                        .Select(PayrollObligationData.Capture).ToArray()
                };

                public ClubFinances Restore()
                {
                    Validate();
                    return new ClubFinances(Balance, TransferBudget, WeeklyWageBudget,
                        WeeklyPlayerWages, WeeklyStaffWages,
                        Transactions.Select(transaction => transaction.Restore()).ToArray(),
                        (OutstandingPayrollObligations ?? Array.Empty<PayrollObligationData>())
                            .Select(obligation => obligation.Restore()).ToArray());
                }

                public void Validate()
                {
                    if (Balance < 0 || TransferBudget < 0 || WeeklyWageBudget < 0 ||
                        WeeklyPlayerWages < 0 || WeeklyStaffWages < 0 || Transactions == null)
                        throw new FormatException("Saved club financial totals are invalid.");
                    var ids = new HashSet<string>(StringComparer.Ordinal);
                    foreach (TransactionData transaction in Transactions)
                    {
                        if (transaction == null) throw new FormatException("Saved financial ledger contains an empty transaction.");
                        transaction.Validate();
                        if (!ids.Add(transaction.Id))
                            throw new FormatException("Saved financial ledger contains duplicate transaction IDs.");
                    }
                    var obligationIds = new HashSet<string>(StringComparer.Ordinal);
                    if (OutstandingPayrollObligations != null)
                    {
                        foreach (PayrollObligationData obligation in OutstandingPayrollObligations)
                        {
                            if (obligation == null)
                                throw new FormatException("Saved payroll obligations contain an empty entry.");
                            obligation.Validate();
                            if (!obligationIds.Add(obligation.Id) ||
                                ids.Contains(obligation.Id))
                                throw new FormatException("Saved payroll obligations contain duplicate or already-paid IDs.");
                        }
                    }
                }
            }

            [Serializable]
            public sealed class PayrollObligationData
            {
                public string Id, DueDate;
                public long Amount;

                public static PayrollObligationData Capture(OutstandingPayrollObligation obligation) =>
                    new PayrollObligationData
                    {
                        Id = obligation.Id,
                        DueDate = obligation.DueDate.ToString("O", CultureInfo.InvariantCulture),
                        Amount = obligation.Amount
                    };

                public void Validate()
                {
                    DateTime parsed;
                    if (string.IsNullOrWhiteSpace(Id) || Amount <= 0 ||
                        !DateTime.TryParse(DueDate, CultureInfo.InvariantCulture,
                            DateTimeStyles.RoundtripKind, out parsed))
                        throw new FormatException("Saved outstanding payroll obligation is invalid.");
                }

                public OutstandingPayrollObligation Restore()
                {
                    Validate();
                    return new OutstandingPayrollObligation(Id,
                        DateTime.Parse(DueDate, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                        Amount);
                }
            }

            [Serializable]
            public sealed class TransactionData
            {
                public string Id, Date, Description;
                public int Type;
                public long Amount;

                public static TransactionData Capture(FinancialTransaction transaction) => new TransactionData
                {
                    Id = transaction.Id,
                    Date = transaction.Date.ToString("O", CultureInfo.InvariantCulture),
                    Description = transaction.Description,
                    Type = (int)transaction.Type,
                    Amount = transaction.Amount
                };

                public void Validate()
                {
                    DateTime parsed;
                    if (string.IsNullOrWhiteSpace(Id) || Amount < 0 ||
                        !Enum.IsDefined(typeof(FinancialTransactionType), Type) ||
                        !DateTime.TryParse(Date, CultureInfo.InvariantCulture,
                            DateTimeStyles.RoundtripKind, out parsed))
                        throw new FormatException("Saved financial transaction is invalid.");
                }

                public FinancialTransaction Restore()
                {
                    Validate();
                    DateTime date = DateTime.Parse(Date, CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind);
                    return new FinancialTransaction(Id, date,
                        (FinancialTransactionType)Type, Amount, Description);
                }
            }

            [Serializable]
            public sealed class PlayerTacticalInstructionData
            {
                public string PlayerId, Role, Focus;

                public void Validate()
                {
                    string[] roles = { "Goalkeeper", "CentreBack", "FullBack", "DefensiveMidfielder",
                        "CentralMidfielder", "AttackingMidfielder", "Winger", "Striker" };
                    string[] focuses = { "Balanced", "Attack", "Defend", "HoldPosition", "Roam", "Press" };
                    if (!roles.Contains(Role, StringComparer.Ordinal) ||
                        !focuses.Contains(Focus, StringComparer.Ordinal))
                        throw new FormatException("Saved player tactical role or focus is unsupported.");
                }
            }

            private static void ValidateTeam(string[] ids, HashSet<string> activeIds,
                HashSet<string> allRosterIds, int maximum)
            {
                if (ids.Length > maximum) throw new FormatException("Saved club squad exceeds its maximum size.");
                foreach (string id in ids)
                    if (string.IsNullOrWhiteSpace(id) || !activeIds.Contains(id) || !allRosterIds.Add(id))
                        throw new FormatException("Club squad contains an unknown or duplicate player ID.");
            }
        }
    }
}
