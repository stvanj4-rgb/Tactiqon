#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Application.Career;
using Tactiqon.Application.Competitions;
using Tactiqon.Application.Seasons;
using Tactiqon.Application.Transfers;
using Tactiqon.Domain;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Competitions;
using Tactiqon.Domain.Players;
using Tactiqon.Domain.Transfers;
using Tactiqon.Simulation.Matches;
using Tactiqon.Simulation.Players;
using Tactiqon.Presentation.UI;
using UnityEditor;
using UnityEngine;

namespace Tactiqon.Editor
{
    /// <summary>Lightweight in-editor checks for the core football domain and season simulation.</summary>
    internal static class TactiqonCoreValidation
    {
        [MenuItem("Tactiqon/Run Extended Validation")]
        private static void RunExtended()
        {
            var validationTimer = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                ValidateBootSceneConfiguration();
                ValidateCareerSaveMetadata();
                ValidateCareerSaveStore();
                ValidateFullCareerSaveStore();
                ValidateClubSeasonReportSaveSnapshot();
                ValidateWorldStructure();
                ValidateGeneratedWorld();
                ValidateAcademyCompetitionStructure();
                ValidateAcademyCompetitionSeasons();
                ValidateLeagueFormatsAndSchedules();
                ValidateLeagueMovement();
                ValidateLeagueTablePoints();
                ValidateSeasonSimulationAndTable();
                ValidatePlayerCareerStatistics();
                ValidateRecentPlayerForm();
                ValidatePositionAwareMatchRatings();
                ValidateUnusedSubstituteCondition();
                ValidatePlayerCareerLeaderboards();
                ValidatePlayerSaveSnapshot();
                ValidateFootballWorldSaveSnapshot();
                ValidateWorldCompetitionSaveSnapshot();
                ValidateAcademyAndSquadRules();
                ValidatePlayerDevelopment();
                ValidateScoutingExperience();
                ValidateSeasonalProgression();
                ValidateSquadExpectations();
                ValidateWholeWorldSeason();
                ValidateDailyPlayerAndClubSystems();
                ValidateWholeWorldDailyProcessing();
                ValidateCareerCalendarProgression();
                ValidateUnpaidPayrollPersistence();
                ValidateDetailedMatchdaySimulation();
                ValidateLineupAvailabilityAtKickoff();
                ValidateLargeBatchMatchBalance();
                ValidateMatchManagementSystems();
                ValidateTransfersAndClubOperations();
                ValidatePlayerLoans();
                ValidateContingentTransferPayments();
                ValidateSellOnTransferPayments();
                ValidatePlayerClubRequests();
                ValidatePlayerRelationships();
                ValidateClubLeadershipHierarchy();
                ValidatePlayerAgentNegotiations();
                ValidateAgentNegotiationPackages();
                ValidateClubTransferRelationships();
                ValidateAiTransferInterest();
                ValidateClubCommercialOperations();
                ValidateClubMediaRelations();
                ValidateStaffSeasonalDevelopment();
                ValidateMatchStaffImpact();
                ValidateClubFinancialForecast();
                ValidateWorldCompetitionRound();
                ValidateDeferredLiveWorldRound();
                ValidateOptionalLiveYouthMatches();
                validationTimer.Stop();
                Debug.Log("[Tactiqon] Extended validation passed in " +
                    validationTimer.Elapsed.TotalMinutes.ToString("F1") +
                    " minutes. Full world, season, match-balance and competition checks passed.");
            }
            catch (Exception exception)
            {
                validationTimer.Stop();
                Debug.LogError("[Tactiqon] Extended validation failed after " +
                    validationTimer.Elapsed.TotalMinutes.ToString("F1") +
                    " minutes: " + exception.Message);
                Debug.LogException(exception);
            }
        }

        [MenuItem("Tactiqon/Run Core Validation")]
        private static void Run()
        {
            var validationTimer = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                // Fast everyday gate: representative smoke checks only. The extended
                // menu retains the exhaustive world-scale and multi-seed stress suite.
                ValidateBootSceneConfiguration();
                ValidateCareerSaveMetadata();
                ValidateCareerSaveStore();
                ValidatePlayerCareerStatistics();
                ValidateRecentPlayerForm();
                ValidatePositionAwareMatchRatings();
                ValidateAcademyAndSquadRules();
                ValidatePlayerDevelopment();
                ValidateDailyPlayerAndClubSystems();
                ValidateDetailedMatchdaySimulation();
                ValidateLineupAvailabilityAtKickoff();
                ValidateMatchManagementSystems();
                ValidateManagedCupAndChampionsLeagueFixtures();
                validationTimer.Stop();
                Debug.Log("[Tactiqon] Core validation passed in " +
                    validationTimer.Elapsed.TotalSeconds.ToString("F1") +
                    " seconds. Fast smoke checks passed; use Run Extended Validation for the complete world-scale suite.");
            }
            catch (Exception exception)
            {
                validationTimer.Stop();
                Debug.LogError("[Tactiqon] Core validation failed after " +
                    validationTimer.Elapsed.TotalSeconds.ToString("F1") +
                    " seconds: " + exception.Message);
                Debug.LogException(exception);
            }
        }


        private static void ValidateBootSceneConfiguration()
        {
            const string bootScenePath = "Assets/Tactiqon/Scenes/TactiqonBoot.unity";
            bool sceneEnabled = EditorBuildSettings.scenes.Any(scene =>
                scene != null && scene.enabled && scene.path == bootScenePath);
            Require(sceneEnabled,
                "The Tactiqon boot scene must be enabled in EditorBuildSettings before building a player.");

            SceneAsset bootScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(bootScenePath);
            Require(bootScene != null,
                "The Tactiqon boot scene asset must import successfully.");

            UnityEngine.UIElements.ThemeStyleSheet runtimeTheme =
                AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.ThemeStyleSheet>(
                    "Assets/Resources/TactiqonRuntimeTheme.tss");
            Require(runtimeTheme != null,
                "The runtime UI theme must be available in Resources for player builds.");
        }

        private static void ValidateClubSeasonReportSaveSnapshot()
        {
            Player newcomer = CreateValidationPlayer("season_report_newcomer", 16);
            Player released = CreateValidationPlayer("season_report_released", 18);
            Player retired = CreateValidationPlayer("season_report_retired", 40);
            var assessment = new PlayerSquadExpectationAssessment(
                PlayerSquadRole.FirstTeam, 1650, 900, -1,
                "The player received fewer minutes than expected.");
            var report = new ClubSeasonReport("season_report_club", 3, 1, 1,
                new List<Player> { retired }, new List<Player> { released },
                new List<Player> { newcomer },
                new List<PlayerSquadExpectationAssessment> { assessment });
            ClubSeasonReportSaveSnapshot snapshot = ClubSeasonReportSaveSnapshot.Capture(report);
            ClubSeasonReport restored = ClubSeasonReportSaveSnapshot.FromJson(
                snapshot.ToJson()).Restore();

            Require(restored.ClubId == report.ClubId &&
                    restored.PlayersDeveloped == 3 && restored.PlayersPromoted == 1 &&
                    restored.PlayersReleased == 1 &&
                    restored.NewAcademyPlayers.Single().Id == newcomer.Id &&
                    restored.ReleasedPlayers.Single().Id == released.Id &&
                    restored.RetiredPlayers.Single().Id == retired.Id &&
                    restored.PlayerExpectations.Single().ExpectedSeasonMinutes == 1650 &&
                    restored.PlayerExpectations.Single().ActualSeasonMinutes == 900 &&
                    restored.PlayerExpectations.Single().MoraleAdjustment == -1,
                "A club season report must preserve academy movement, player identities and squad-expectation assessments across serialization.");
        }

        private static void ValidateFullCareerSaveStore()
        {
            string directory = Path.Combine(Path.GetTempPath(), "TactiqonFullSaveValidation_" + Guid.NewGuid().ToString("N"));
            try
            {
                GeneratedFootballWorld world = FootballWorldGenerator.Generate(73131);
                string activeClubId = world.Clubs.Keys.OrderBy(id => id, StringComparer.Ordinal).First();
                var career = new CareerState("full_save_validation", activeClubId, 1,
                    new DateTime(2026, 8, 14));
                var competitions = new WorldCompetitionManager(world, career.SeasonNumber);
                Club transferSeller = world.Clubs["valtorra_t1_c01"];
                Club transferBuyer = world.Clubs["castelia_t1_c01"];
                var transferMarket = TransferMarket.ForWorld(world);
                DateTime offerDate = new DateTime(2026, 8, 14);
                TransferOffer pendingOffer = transferMarket.MakeOffer("save_pending_offer",
                    transferSeller.Squad[0].Id, transferBuyer.Id, 0, offerDate);
                TransferOffer acceptedOffer = transferMarket.MakeOffer("save_accepted_offer",
                    transferSeller.Squad[1].Id, transferBuyer.Id, 1000, offerDate);
                transferMarket.AcceptOffer(acceptedOffer.Id);
                LeagueSeason league = competitions.Leagues.Values.First();
                MatchResult result = league.PlayFixture(0,
                    new MatchSimulationSettings(12345, 1.0, 1.0));
                var store = new CareerSaveStore(directory);
                Player reportNewcomer = CreateValidationPlayer("full_save_report_newcomer", 16);
                var savedSeasonReport = new ClubSeasonReport(activeClubId, 2, 1, 0,
                    new List<Player>(), new List<Player>(),
                    new List<Player> { reportNewcomer },
                    new List<PlayerSquadExpectationAssessment>
                    {
                        new PlayerSquadExpectationAssessment(PlayerSquadRole.Prospect,
                            0, 0, 0, "Development players are assessed by their development pathway.")
                    });
                store.SaveFull(career, world, competitions, "full_slot",
                    new DateTime(2026, 12, 12, 12, 0, 0, DateTimeKind.Utc),
                    savedSeasonReport);
                Require(store.ExistsFull("full_slot"),
                    "A full career save must be discoverable as a resumable save.");
                career.AdvanceDay();
                store.SaveFull(career, world, competitions, "full_slot",
                    new DateTime(2026, 12, 12, 12, 1, 0, DateTimeKind.Utc),
                    savedSeasonReport);
                Require(File.Exists(Path.Combine(directory, "full_slot.json.bak")),
                    "Every successful full career save after the first must retain the previous valid save as a recovery backup.");
                store.Save(career, "full_slot",
                    new DateTime(2026, 12, 12, 12, 2, 0, DateTimeKind.Utc));
                Require(store.Load("full_slot").CareerId == career.CareerId &&
                    store.LoadFull("full_slot").Career.CareerId == career.CareerId,
                    "Metadata-only and full career saves must coexist without overwriting each other.");

                CareerSaveEnvelope loaded = store.LoadFull("full_slot");
                ClubSeasonReport restoredSeasonReport = loaded.RestoreLastClubSeasonReport();
                Require(restoredSeasonReport != null &&
                    restoredSeasonReport.ClubId == activeClubId &&
                    restoredSeasonReport.NewAcademyPlayers.Single().Id == reportNewcomer.Id &&
                    restoredSeasonReport.PlayersPromoted == 1,
                    "Full career saves must restore the latest active-club academy season report when continuing a career.");
                GeneratedFootballWorld restoredWorld = loaded.RestoreWorld();
                WorldCompetitionManager restoredCompetitions = loaded.RestoreCompetitions(restoredWorld);
                TransferMarket restoredMarket = loaded.RestoreTransferMarket(restoredWorld);
                Require(restoredMarket.Offers.Count == 2 &&
                    restoredMarket.Offers.Single(item => item.Id == pendingOffer.Id).Status == TransferOfferStatus.Pending &&
                    restoredMarket.Offers.Single(item => item.Id == acceptedOffer.Id).Status == TransferOfferStatus.Accepted,
                    "Full career save must preserve pending and accepted transfer offers.");
                Require(restoredMarket.ProcessPendingOffers(offerDate.AddDays(3)) == 1 &&
                    restoredMarket.Offers.Single(item => item.Id == pendingOffer.Id).Status == TransferOfferStatus.Rejected &&
                    restoredMarket.Offers.Single(item => item.Id == acceptedOffer.Id).Status == TransferOfferStatus.Accepted,
                    "Restored transfer offers must retain their response dates and independent states.");
                restoredMarket.CompleteTransfer(acceptedOffer.Id, ClubTeamType.FirstTeam, offerDate);
                Require(restoredMarket.Offers.Single(item => item.Id == acceptedOffer.Id).Status == TransferOfferStatus.Completed &&
                    restoredWorld.Clubs[transferBuyer.Id].Squad.Any(player => player.Id == acceptedOffer.PlayerId),
                    "An accepted offer must remain completable after restoring the career.");
                Require(loaded.RestoreCareerState().CareerId == career.CareerId,
                    "Full career save must preserve career metadata.");
                Require(restoredWorld.Clubs.Count == world.Clubs.Count,
                    "Full career save must preserve the generated football world.");
                LeagueSeason restoredLeague = restoredCompetitions.GetLeague(league.LeagueId);
                Require(restoredLeague.IsFixturePlayed(0) &&
                    restoredLeague.Results[0].HomeGoals == result.HomeGoals &&
                    restoredLeague.Results[0].AwayGoals == result.AwayGoals,
                    "Full career save must restore league results and standings.");

                string slotPath = Path.Combine(directory, "full_slot.json");
                string backupPath = slotPath + ".bak";
                File.WriteAllText(slotPath, "{broken");
                loaded = store.LoadFull("full_slot");
                Require(loaded.Career.CareerId == career.CareerId &&
                    DateTime.Parse(loaded.Career.CurrentDate, System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.RoundtripKind) == new DateTime(2026, 8, 14) &&
                    File.Exists(backupPath) && File.Exists(slotPath),
                    "Full career save must recover the previous valid career date from its retained backup and repair the primary file.");
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }


        private static void ValidateCareerSaveMetadata()
        {
            var original = new CareerState("save_validation", "valtorra_t1_c01",
                new DateTime(2026, 8, 14));
            original.AdvanceDay();
            original.BeginNextSeason(new DateTime(2027, 7, 1));
            original.SetActiveClub("castelia_t1_c01");

            CareerSaveMetadata captured = CareerSaveMetadata.Capture(original,
                new DateTime(2026, 12, 12, 12, 30, 0, DateTimeKind.Utc));
            CareerSaveMetadata restoredMetadata = CareerSaveMetadata.FromJson(captured.ToJson());
            CareerState restored = restoredMetadata.RestoreCareerState();

            Require(restored.CareerId == original.CareerId, "Career save metadata must preserve the career id.");
            Require(restored.ActiveClubId == original.ActiveClubId, "Career save metadata must preserve the active club.");
            Require(restored.SeasonNumber == original.SeasonNumber, "Career save metadata must preserve the season number.");
            Require(restored.CurrentDate == original.CurrentDate, "Career save metadata must preserve the current date.");
            Require(restored.CurrentDate == new DateTime(2027, 7, 1),
                "Beginning a new career season must reset the career date to the supplied season start.");
            bool rejectedEarlierSeasonDate = false;
            try { original.BeginNextSeason(new DateTime(2027, 6, 30)); }
            catch (ArgumentOutOfRangeException) { rejectedEarlierSeasonDate = true; }
            Require(rejectedEarlierSeasonDate && original.SeasonNumber == 2 &&
                    original.CurrentDate == new DateTime(2027, 7, 1),
                "A career season transition must reject dates that move the career calendar backwards.");

            bool rejectedVersion = false;
            try
            {
                restoredMetadata.SchemaVersion = CareerSaveMetadata.CurrentSchemaVersion + 1;
                restoredMetadata.Validate();
            }
            catch (NotSupportedException) { rejectedVersion = true; }
            Require(rejectedVersion, "Career save metadata must reject unsupported schema versions.");

            bool rejectedMissingClub = false;
            try
            {
                restoredMetadata.SchemaVersion = CareerSaveMetadata.CurrentSchemaVersion;
                restoredMetadata.ActiveClubId = "";
                restoredMetadata.Validate();
            }
            catch (FormatException) { rejectedMissingClub = true; }
            Require(rejectedMissingClub, "Career save metadata must reject a missing active club id.");
        }


        private static void ValidateCareerSaveStore()
        {
            string directory = Path.Combine(Path.GetTempPath(), "TactiqonSaveValidation_" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new CareerSaveStore(directory);
                var career = new CareerState("disk_save_validation", "valtorra_t1_c01",
                    new DateTime(2026, 9, 3));
                Require(!store.Exists("slot_1"), "A new career save slot must not already exist.");

                store.Save(career, "slot_1", new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc));
                Require(store.Exists("slot_1"), "Saving a career must create its slot file.");
                Require(!store.ExistsFull("slot_1"),
                    "A metadata-only slot must not be presented as a resumable full career.");

                CareerState loaded = store.Load("slot_1");
                Require(loaded.CareerId == career.CareerId, "Disk save must preserve career id.");
                Require(loaded.ActiveClubId == career.ActiveClubId, "Disk save must preserve active club.");
                Require(loaded.SeasonNumber == career.SeasonNumber, "Disk save must preserve season number.");
                Require(loaded.CurrentDate == career.CurrentDate, "Disk save must preserve current date.");

                career.AdvanceDay();
                store.Save(career, "slot_1", new DateTime(2026, 12, 12, 11, 0, 0, DateTimeKind.Utc));
                loaded = store.Load("slot_1");
                Require(loaded.CurrentDate == career.CurrentDate, "Saving an existing slot must replace its previous state.");

                string slotPath = Path.Combine(directory, "slot_1.json.metadata");
                string backupPath = slotPath + ".bak";
                File.Copy(slotPath, backupPath, true);
                File.WriteAllText(slotPath, "{corrupt");
                Require(store.Exists("slot_1"), "A recoverable backup must keep the save slot available.");
                loaded = store.Load("slot_1");
                Require(loaded.CurrentDate == career.CurrentDate && File.Exists(backupPath),
                    "Loading a corrupt primary save must restore the validated backup without discarding it.");

                File.Delete(slotPath);
                Require(store.Exists("slot_1"), "A backup-only slot must still be discoverable.");
                loaded = store.Load("slot_1");
                Require(loaded.CurrentDate == career.CurrentDate && File.Exists(slotPath),
                    "Loading a backup-only slot must repair the missing primary save.");

                string legacyBackupPath = Path.Combine(directory, "legacy_slot.json.bak");
                File.WriteAllText(legacyBackupPath, CareerSaveMetadata.Capture(career,
                    new DateTime(2026, 12, 12, 11, 30, 0, DateTimeKind.Utc)).ToJson());
                CareerState migratedLegacy = store.Load("legacy_slot");
                Require(migratedLegacy.CareerId == career.CareerId &&
                    File.Exists(Path.Combine(directory, "legacy_slot.json.metadata")),
                    "Legacy metadata-only backup files must migrate into the separated metadata slot.");

                bool rejectedTraversal = false;
                try { store.Exists("../outside"); }
                catch (ArgumentException) { rejectedTraversal = true; }
                Require(rejectedTraversal, "Save slot ids must reject path traversal.");

                Require(store.Delete("slot_1"), "Deleting an existing save slot must succeed.");
                Require(!store.Exists("slot_1"), "A deleted save slot must no longer exist.");
                Require(!store.Delete("slot_1"), "Deleting a missing save slot must return false.");
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        private static void ValidateWorldStructure()
        {
            FootballWorld world = FootballWorld.CreateInitialStructure();
            Require(world.Countries.Count == 5, "The world must contain exactly five countries.");
            var expectedCountryIds = new HashSet<string> { "valtorra", "castelia", "germinie", "marevia", "lutavsko" };
            foreach (FootballCountry country in world.Countries)
            {
                Require(expectedCountryIds.Contains(country.Id), "Unexpected country id: " + country.Id);
                Require(country.Leagues.Count == 5, country.Name + " must contain five league tiers.");
                Require(country.Leagues[0].Tier == 1, "The top division must be tier one.");
                Require(country.Leagues[0].Name == (country.Id == "valtorra" ? "Alsvik Liga" : "1. Liga"),
                    "Unexpected top-division name for " + country.Name + ".");
            }
        }

        private static void ValidateGeneratedWorld()
        {
            GeneratedFootballWorld generated = FootballWorldGenerator.Generate(20261211);
            Require(generated.ClubCount == 340, "The generated world must contain exactly 340 clubs.");
            Require(generated.PlayerCount == 16660, "The generated world must contain 16,660 initial players.");
            var initialClubNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (Club club in generated.Clubs.Values)
                Require(initialClubNames.Add(club.Name),
                    "Generated clubs must have distinct names across all countries and divisions.");
            Require(initialClubNames.Count == 340 &&
                    initialClubNames.All(name => name.Length > 0 && !char.IsDigit(name[name.Length - 1])),
                "The expanded club catalogue must name all 340 clubs without artificial numeric suffixes.");
            Require(generated.ActivePlayerCount == 16660, "Every initial player must be in the active registry.");
            var initialPlayerNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (Club club in generated.Clubs.Values)
            {
                Require(club.Squads.GetPlayers(ClubTeamType.U15).Count > 0 &&
                    club.Squads.GetPlayers(ClubTeamType.U19).Count > 0 &&
                    club.Squads.GetPlayers(ClubTeamType.U15).Count +
                    club.Squads.GetPlayers(ClubTeamType.U19).Count == 24,
                    "Every generated club must begin with 24 players across both academy age groups.");
                foreach (Player youth in club.Squads.GetPlayers(ClubTeamType.U15)
                    .Concat(club.Squads.GetPlayers(ClubTeamType.U19)))
                {
                    Require(generated.Players.ContainsKey(youth.Id),
                        "Every initial academy player must be registered in the world player database.");
                }
            }
            foreach (Player player in generated.Players.Values)
                Require(initialPlayerNames.Add(player.FullName),
                    "Initial senior and academy player names must be unique across the world.");
            Require(initialPlayerNames.Count == 16660 &&
                    initialPlayerNames.All(name => name.Length > 0 && !char.IsDigit(name[name.Length - 1])),
                "Expanded country-specific name pools must provide unique initial player names without artificial numeric suffixes.");
            foreach (FootballCountry country in generated.World.Countries)
            {
                foreach (LeagueDefinition league in country.Leagues)
                {
                    Require(league.ClubIds.Count == LeagueFormat.GetClubCount(league.Tier),
                        league.Name + " has an incorrect number of clubs.");
                    foreach (string clubId in league.ClubIds)
                    {
                        Require(generated.TryGetClub(clubId, out var club), "A league references a missing club: " + clubId);
                        Require(club.Squad.Count == 25, club.Name + " must start with 25 first-team players.");
                        Require(!club.Squads.IsBTeamUnlocked, "B-teams must not be automatically unlocked for every club.");
                        Require(club.Finances.WeeklyWageTotal > 0 &&
                                club.Finances.WeeklyWageBudget >= club.Finances.WeeklyWageTotal,
                            club.Name + " must start with a wage budget that covers its generated squad.");
                        Require(club.Finances.TransferBudget >=
                                (long)(club.Finances.Balance * 0.44) &&
                                club.Finances.TransferBudget <= club.Finances.Balance &&
                                club.Finances.Balance > club.Finances.WeeklyWageTotal * 4 +
                                    club.Commercial.Stadium.MonthlyOperatingCost,
                            club.Name + " must have a solvent balance and a meaningful tier-scaled starting transfer allocation.");
                        foreach (Player player in club.Squad)
                        {
                            Require(player.Attributes.Pace >= 1 && player.Attributes.Pace <= 100,
                                "Player attributes must remain within the 1-100 range.");
                            Require(player.CareerHistory != null, "Every player must have career history storage.");
                        }
                    }
                }
            }
            long eliteBalance = generated.Clubs["castelia_t1_c01"].Finances.Balance;
            long smallestTopTierBalance = generated.Clubs["castelia_t1_c16"].Finances.Balance;
            long secondTierBalance = generated.Clubs["castelia_t2_c01"].Finances.Balance;
            long lowestTierBalance = generated.Clubs["castelia_t5_c10"].Finances.Balance;
            Require(eliteBalance >= 90000000,
                "An elite top-flight club must begin with a balance close to one hundred million.");
            Require(smallestTopTierBalance >= 30000000 && smallestTopTierBalance < eliteBalance,
                "Smaller top-flight clubs must have budgets in the tens of millions, below elite clubs.");
            Require(secondTierBalance < smallestTopTierBalance && secondTierBalance >= 10000000,
                "Second-tier clubs must have materially smaller budgets than top-flight clubs.");
            Require(lowestTierBalance < 1000000,
                "The weakest fifth-tier clubs must start below one million.");
            Require(generated.Clubs["castelia_t1_c01"].Finances.WeeklyWageTotal >
                    generated.Clubs["castelia_t5_c10"].Finances.WeeklyWageTotal * 5,
                "Elite clubs must support substantially higher weekly payrolls than the weakest lower-tier clubs.");

            GeneratedFootballWorld repeated = FootballWorldGenerator.Generate(20261211);
            Require(repeated.ClubCount == generated.ClubCount && repeated.PlayerCount == generated.PlayerCount,
                "The same world-generation seed must produce the same world size.");
            Require(repeated.Clubs["valtorra_t1_c01"].Name == generated.Clubs["valtorra_t1_c01"].Name,
                "The same seed must produce stable club identities and names.");
            var career = new CareerState("ui_validation_career", "valtorra_t1_c01", new DateTime(2026, 7, 1));
            var competitions = new WorldCompetitionManager(generated, career.SeasonNumber);
            Require(competitions.ChampionsLeague.Participants.Count == 24 &&
                    competitions.ChampionsLeague.Participants.Count(id =>
                        generated.Clubs[id].CountryId == "castelia") == 6 &&
                    competitions.ChampionsLeague.Participants.Count(id =>
                        generated.Clubs[id].CountryId == "germinie") == 6 &&
                    competitions.ChampionsLeague.Participants.Count(id =>
                        generated.Clubs[id].CountryId == "valtorra") == 5 &&
                    competitions.ChampionsLeague.Participants.Count(id =>
                        generated.Clubs[id].CountryId == "marevia") == 4 &&
                    competitions.ChampionsLeague.Participants.Count(id =>
                        generated.Clubs[id].CountryId == "lutavsko") == 3,
                "Champions League qualification must respect the approved 24-club country allocation.");
            var uiData = new TactiqonCareerUiDataSource(generated, career.ActiveClubId, competitions, career);
            Require(uiData.SeasonLabel == "Sezóna 2026/27" &&
                    TactiqonCareerUiDataSource.FormatSeasonLabel(new DateTime(2027, 2, 15)) == "Sezóna 2026/27" &&
                    TactiqonCareerUiDataSource.FormatSeasonLabel(new DateTime(2027, 7, 1)) == "Sezóna 2027/28",
                "Career season labels must remain tied to the July-to-June football season across calendar-year boundaries.");
            Require(uiData.FirstTeamPlayers.Count == 25, "Career UI adapter must expose the active first-team squad.");
            Player uiCareerLeader = uiData.FirstTeamPlayers[0];
            uiCareerLeader.CareerHistory.RecordMatch(1,
                new PlayerMatchContribution(90, 3, 1, 0, 0, false, 8.6m, 0));
            Require(uiData.CareerTopScorers.Any(entry =>
                    entry.PlayerId == uiCareerLeader.Id && entry.Value == 3) &&
                    uiData.CareerTopAssists.Any(entry =>
                    entry.PlayerId == uiCareerLeader.Id && entry.Value == 1) &&
                    uiData.CareerTopAppearances.Any(entry =>
                    entry.PlayerId == uiCareerLeader.Id && entry.Value == 1),
                "Career UI leaderboards must expose real player career totals from the generated world, not only presentation demo values.");
            int careerSaveNotifications = 0;
            uiData.CareerAdvanced += () => careerSaveNotifications++;
            Require(uiData.HireStaff(Tactiqon.Domain.Clubs.StaffRole.Analyst) &&
                    careerSaveNotifications == 1 &&
                    uiData.StaffMembers.Any(member => member.Role == Tactiqon.Domain.Clubs.StaffRole.Analyst),
                "Successful career management actions must notify the bootstrap so the changed career can be autosaved.");
            Require(uiData.HireStaff(Tactiqon.Domain.Clubs.StaffRole.YouthCoach) &&
                    careerSaveNotifications == 2 &&
                    uiData.StaffMembers.Any(member => member.Role == Tactiqon.Domain.Clubs.StaffRole.YouthCoach) &&
                    uiData.U19Players.Count > 0 &&
                    uiData.GetYouthCoachBonus(uiData.U19Players[0].Id) > 0 &&
                    uiData.GetYouthCoachBonus(uiData.FirstTeamPlayers[0].Id) == 0,
                "The career UI must hire and autosave a youth coach, expose its bonus for academy players and keep senior players unaffected.");
            Require(uiData.LeagueStandings.Count == 16, "Career UI adapter must expose the active league table.");
            Require(!string.IsNullOrWhiteSpace(uiData.NextOpponent), "Career UI adapter must expose the next scheduled opponent.");
            Require(uiData.ClubBalance > 0 && uiData.TransferBudget > 0,
                "Career UI adapter must expose the club's actual financial state.");

            Require(uiData.FinancialForecast != null &&
                    uiData.FinancialForecast.ForecastDate == career.CurrentDate.Date &&
                    uiData.FinancialForecast.MonthlyPayroll > 0 &&
                    uiData.CommittedIncomingWeeklyWages >= 0 &&
                    uiData.OutstandingPayrollObligations != null,
                "Career UI adapter must expose a current financial forecast and any outstanding payroll obligations.");
            string selectedPlayerId = uiData.FirstTeamPlayers[1].Id;
            uiData.SelectPlayer(selectedPlayerId);
            Require(uiData.SelectedPlayer != null && uiData.SelectedPlayer.Id == selectedPlayerId,
                "Career UI adapter must preserve the selected player for the profile screen.");
        }

        private static void ValidateLeagueMovement()
        {
            GeneratedFootballWorld incompleteWorld = FootballWorldGenerator.Generate(73143);
            var incompleteCompetitions = new WorldCompetitionManager(incompleteWorld, 1);
            bool incompleteSeasonRejected = false;
            try { incompleteCompetitions.FinalizeSeason(); }
            catch (InvalidOperationException) { incompleteSeasonRejected = true; }
            Require(incompleteSeasonRejected && !incompleteCompetitions.IsSeasonReadyToFinalize &&
                    !incompleteCompetitions.IsReadyToFinalize &&
                    incompleteWorld.World.Countries.All(country =>
                        country.Leagues.Sum(league => league.ClubIds.Count) == 68),
                "Promotion and relegation must refuse to mutate a world while any senior league fixtures remain unplayed.");

            GeneratedFootballWorld world = FootballWorldGenerator.Generate(73142);
            var competitions = new WorldCompetitionManager(world, 1);
            foreach (LeagueSeason league in competitions.Leagues.Values)
            {
                for (int index = 0; index < league.Fixtures.Count; index++)
                    league.PlayFixture(index, new MatchSimulationSettings(73142 ^ index, 1.0, 1.0));
            }

            Require(competitions.Leagues.Values.All(item => item.IsComplete),
                "Every senior division must expose an accurate completed-season state.");
            Require(competitions.DomesticCups.CupCount == 5 &&
                    competitions.DomesticCups.Cups.Values.All(cup => cup.InitialParticipants.Count == 68),
                "Each country must receive an open-entry domestic cup with all 68 senior clubs.");
            DateTime competitionStart = new DateTime(2026, 8, 7);
            DateTime lastRecoveryDate = competitionStart;
            for (int worldRound = 1; worldRound <= 35; worldRound++)
            {
                DateTime baseDate = competitionStart.AddDays((worldRound - 1) * 7);
                DateTime reserveDate = baseDate.AddDays(2);
                RecoverWorldPlayersUntil(world, ref lastRecoveryDate, reserveDate);
                competitions.BTeamCompetitions.PlayRound(worldRound, reserveDate,
                    73142 ^ (worldRound * 17));
                if (competitions.AcademyCompetitions.Leagues.Values.Any(league =>
                    league.Fixtures.Any(fixture => fixture.Round == worldRound)))
                    competitions.AcademyCompetitions.PlayRound(worldRound,
                        73142 ^ (worldRound * 23), competitions.SeasonNumber);

                if (worldRound % 4 == 0 && worldRound / 4 <= 7)
                {
                    DateTime cupDate = baseDate.AddDays(3);
                    RecoverWorldPlayersUntil(world, ref lastRecoveryDate, cupDate);
                    competitions.DomesticCups.PlayRound(worldRound / 4, cupDate,
                        73142 ^ (worldRound * 31));
                }

                bool championsLeagueRound =
                    (worldRound >= 2 && worldRound <= 30 && (worldRound - 2) % 4 == 0) ||
                    (worldRound >= 31 && worldRound <= 35);
                if (championsLeagueRound)
                {
                    DateTime continentalDate = baseDate.AddDays(4);
                    RecoverWorldPlayersUntil(world, ref lastRecoveryDate, continentalDate);
                    if (worldRound <= 30)
                        competitions.ChampionsLeague.PlayLeagueRound((worldRound - 2) / 4 + 1,
                            continentalDate, 73142 ^ (worldRound * 101));
                    else if (worldRound == 31)
                        competitions.ChampionsLeague.PlayPlayoff(continentalDate, 73142 ^ 8801);
                    else
                        competitions.ChampionsLeague.PlayKnockoutRound(continentalDate,
                            73142 ^ (worldRound * 1009));
                }
            }

            Require(competitions.AcademyCompetitions.Leagues.Values.All(league => league.IsComplete),
                "Every academy division must finish its season alongside the senior world calendar.");
            competitions.RestorePlayedWorldRounds(Enumerable.Range(1, 35));
            Require(competitions.IsSeasonReadyToFinalize && competitions.IsReadyToFinalize,
                "The world season may be finalized only after every competition family is complete and no live round is deferred.");
            Require(competitions.BTeamCompetitions.IsComplete,
                "All reserve divisions must finish before the world season can close.");
            Require(competitions.DomesticCups.IsComplete &&
                    competitions.DomesticCups.Cups.Values.All(cup =>
                        !string.IsNullOrWhiteSpace(cup.WinnerClubId) &&
                        cup.CompletedFixtures.Count == 67),
                "Every domestic cup must complete its seven-round knockout bracket and crown one winner.");
            Require(competitions.ChampionsLeague.Standings.Count == 24 &&
                    competitions.ChampionsLeague.Standings.All(entry => entry.Played == 8),
                "Every Champions League club must complete eight league-phase matches.");
            Require(competitions.ChampionsLeague.IsComplete &&
                    competitions.ChampionsLeague.PlayoffQualifiers.Count == 12 &&
                    !string.IsNullOrWhiteSpace(competitions.ChampionsLeague.WinnerClubId),
                "The Champions League must complete its playoff and full knockout bracket.");
            string championsWinner = competitions.ChampionsLeague.WinnerClubId;
            WorldCompetitionManager restoredChampionsSeason =
                WorldCompetitionSaveSnapshot.Capture(competitions).Restore(world);
            Require(restoredChampionsSeason.ChampionsLeague.IsComplete &&
                    restoredChampionsSeason.ChampionsLeague.WinnerClubId == championsWinner &&
                    restoredChampionsSeason.ChampionsLeague.PlayoffQualifiers.Count == 12 &&
                    restoredChampionsSeason.DomesticCups.IsComplete &&
                    restoredChampionsSeason.BTeamCompetitions.IsComplete &&
                    restoredChampionsSeason.AcademyCompetitions.Leagues.Values.All(league => league.IsComplete),
                "Champions League, domestic cups, reserve and academy competition state must survive a complete world competition save/load.");

            FootballCountry seniorTestCountry = world.World.Countries[0];
            LeagueDefinition seniorTestLeague = seniorTestCountry.Leagues[0];
            string originalSeniorClubId = seniorTestLeague.ClubIds[0];
            string foreignSeniorClubId = world.Clubs.Values
                .First(club => club.CountryId != seniorTestCountry.Id).Id;
            seniorTestLeague.ClubIds[0] = foreignSeniorClubId;
            bool inconsistentSeniorFinalizeRejected = false;
            try { competitions.ValidateCanFinalizeSeason(); }
            catch (InvalidOperationException) { inconsistentSeniorFinalizeRejected = true; }
            seniorTestLeague.ClubIds[0] = originalSeniorClubId;
            Require(inconsistentSeniorFinalizeRejected && !world.IsSeasonProcessed(1) &&
                    seniorTestLeague.ClubIds[0] == originalSeniorClubId,
                "Invalid senior league membership must be rejected before any player development or league transition mutates the world.");

            FootballCountry reserveTestCountry = world.World.Countries[0];
            string reserveFirstId = reserveTestCountry.Id + "_b1";
            string reserveSecondId = reserveTestCountry.Id + "_b2";
            string reserveTestClubId = competitions.BTeamCompetitions.GetDivisionClubIds(reserveFirstId)[0];
            string[] seniorMembershipBeforeRejectedFinalize = reserveTestCountry.Leagues
                .SelectMany(league => league.ClubIds).ToArray();
            string[] firstReserveMembershipBeforeRejectedFinalize =
                competitions.BTeamCompetitions.GetDivisionClubIds(reserveFirstId).ToArray();
            world.Clubs[reserveTestClubId].AssignBTeamLeague(reserveSecondId);
            bool inconsistentReserveFinalizeRejected = false;
            try { competitions.FinalizeSeason(); }
            catch (InvalidOperationException) { inconsistentReserveFinalizeRejected = true; }
            Require(inconsistentReserveFinalizeRejected &&
                    reserveTestCountry.Leagues.SelectMany(league => league.ClubIds)
                        .SequenceEqual(seniorMembershipBeforeRejectedFinalize) &&
                    competitions.BTeamCompetitions.GetDivisionClubIds(reserveFirstId)
                        .SequenceEqual(firstReserveMembershipBeforeRejectedFinalize),
                "An invalid reserve assignment must reject season finalization before any senior or reserve membership is mutated.");
            world.Clubs[reserveTestClubId].AssignBTeamLeague(reserveFirstId);

            var transitionedCareer = new CareerState("season_transition_validation",
                world.Clubs.Keys.OrderBy(id => id, StringComparer.Ordinal).First(), 1,
                new DateTime(2027, 4, 2));
            CareerSeasonTransitionResult transition =
                new CareerSeasonTransitionProcessor().CompleteSeason(
                    transitionedCareer, world, competitions, 73142 ^ 0x5A17);
            LeagueMovementReport report = transition.SeniorMovement;
            bool repeatedFinalizationRejected = false;
            try { competitions.FinalizeSeason(); }
            catch (InvalidOperationException) { repeatedFinalizationRejected = true; }
            Require(repeatedFinalizationRejected && !competitions.IsSeasonReadyToFinalize &&
                    !competitions.IsReadyToFinalize,
                "A finalized league season must no longer be advertised as ready for another transition.");
            Require(report.Movements.Count == 120,
                "Four adjacent tier boundaries in each of five countries must exchange three clubs in both directions.");
            Require(competitions.LastBTeamMovementReport != null &&
                    competitions.LastBTeamMovementReport.Movements.Count == 10,
                "Each country must exchange one B-team between its two reserve divisions at season end.");
            foreach (FootballCountry country in world.World.Countries)
            {
                string firstId = country.Id + "_b1";
                string secondId = country.Id + "_b2";
                IReadOnlyList<string> firstMembers = competitions.BTeamCompetitions.GetDivisionClubIds(firstId);
                IReadOnlyList<string> secondMembers = competitions.BTeamCompetitions.GetDivisionClubIds(secondId);
                Require(firstMembers.Count == 4 && secondMembers.Count == 4 &&
                        !firstMembers.Intersect(secondMembers, StringComparer.Ordinal).Any() &&
                        firstMembers.Concat(secondMembers).All(id =>
                            world.Clubs[id].BTeamLeagueId == (firstMembers.Contains(id) ? firstId : secondId)),
                    "B-team promotion and relegation must preserve four unique clubs in each national reserve division.");
            }

            foreach (FootballCountry country in world.World.Countries)
            {
                Require(country.Leagues.Count == 5, "League movement must preserve all five senior tiers per country.");
                var membership = new HashSet<string>(StringComparer.Ordinal);
                foreach (LeagueDefinition league in country.Leagues.OrderBy(item => item.Tier))
                {
                    Require(league.ClubIds.Count == LeagueFormat.GetClubCount(league.Tier),
                        "Promotion and relegation must preserve each division's approved capacity.");
                    foreach (string clubId in league.ClubIds)
                        Require(membership.Add(clubId) && world.Clubs[clubId].CountryId == country.Id,
                            "A club must appear in exactly one senior division in its own country after movement.");
                }
                Require(membership.Count == 68,
                    "Every country must retain all 68 senior clubs after promotion and relegation.");
            }

            bool finalizedSaveBlocked = false;
            try { WorldCompetitionSaveSnapshot.Capture(competitions); }
            catch (InvalidOperationException) { finalizedSaveBlocked = true; }
            Require(finalizedSaveBlocked,
                "A completed season must not be saved against post-movement league membership.");

            Require(transition.CompletedSeasonNumber == 1 &&
                    transition.PlayerProgression.ClubsProcessed == 340 &&
                    transition.ReserveMovement.Movements.Count == 10 &&
                    world.IsSeasonProcessed(1) && transitionedCareer.SeasonNumber == 2 &&
                    transitionedCareer.CurrentDate == new DateTime(2027, 7, 1),
                "The coordinated career transition must develop all clubs, move reserve teams and advance the career to the next season date exactly once.");
            WorldCompetitionManager nextSeason = transition.NextCompetitions;
            Require(nextSeason.SeasonNumber == 2 && nextSeason.LeagueCount == 25 &&
                    nextSeason.Leagues.Values.All(item => item.Table.Standings.All(entry => entry.Played == 0)),
                "The next career season must build fresh league schedules and empty tables from the promoted and relegated membership.");

            CareerSaveEnvelope rolloverSave = CareerSaveEnvelope.FromJson(
                CareerSaveEnvelope.Capture(transitionedCareer, world, nextSeason,
                    new DateTime(2027, 7, 1, 12, 0, 0, DateTimeKind.Utc)).ToJson());
            Require(rolloverSave.RestoreLastClubSeasonReport() == null,
                "A full career save without an optional club season report must round-trip as no report.");
            GeneratedFootballWorld rolloverWorld = rolloverSave.RestoreWorld();
            CareerState rolloverCareer = rolloverSave.RestoreCareerState();
            WorldCompetitionManager rolloverCompetitions = rolloverSave.RestoreCompetitions(rolloverWorld);
            Require(rolloverCareer.SeasonNumber == 2 &&
                    rolloverCareer.CurrentDate == new DateTime(2027, 7, 1) &&
                    rolloverWorld.IsSeasonProcessed(1) &&
                    rolloverCompetitions.SeasonNumber == 2 &&
                    rolloverCompetitions.LeagueCount == 25 &&
                    rolloverCompetitions.Leagues.Values.All(item => item.Table.Standings.All(entry => entry.Played == 0)),
                "A complete career save after season rollover must restore the new season, prior-season processing guard and fresh competition schedules.");
            var continentalQuotas = new Dictionary<string, int>(StringComparer.Ordinal)
            {
                { "castelia", 6 }, { "germinie", 6 }, { "valtorra", 5 },
                { "marevia", 4 }, { "lutavsko", 3 }
            };
            foreach (FootballCountry country in world.World.Countries)
                Require(new HashSet<string>(nextSeason.ChampionsLeague.Participants
                        .Where(id => world.Clubs[id].CountryId == country.Id), StringComparer.Ordinal)
                    .SetEquals(country.LastSeasonTopClubIds.Take(continentalQuotas[country.Id])),
                    "Next-season Champions League entrants must follow the actual previous top-flight table.");


            GeneratedFootballWorld restored = FootballWorldSaveSnapshot.FromJson(
                FootballWorldSaveSnapshot.Capture(world).ToJson()).RestoreWorld();
            foreach (FootballCountry country in restored.World.Countries)
                foreach (LeagueDefinition league in country.Leagues)
                    Require(league.ClubIds.SequenceEqual(world.World.Countries
                        .Single(item => item.Id == country.Id).Leagues
                        .Single(item => item.Id == league.Id).ClubIds),
                        "Promoted and relegated league membership must survive full world save/load.");
        }

        private static void ValidateLeagueTablePoints()
        {
            var table = new LeagueTable();
            table.AddClub("table_a"); table.AddClub("table_b"); table.AddClub("table_c");
            table.RecordMatch("table_a", "table_b", 2, 0);
            table.RecordMatch("table_b", "table_c", 1, 1);
            IReadOnlyList<LeagueTableEntry> standings = table.Standings;
            LeagueTableEntry homeWinner = standings.Single(entry => entry.ClubId == "table_a");
            LeagueTableEntry awayDraw = standings.Single(entry => entry.ClubId == "table_b");
            LeagueTableEntry otherDraw = standings.Single(entry => entry.ClubId == "table_c");
            Require(homeWinner.Points == 3, "A league win must award three points.");
            Require(awayDraw.Points == 1 && otherDraw.Points == 1, "A league draw must award one point to both clubs.");
            Require(standings[1].ClubId == "table_c" && standings[2].ClubId == "table_b",
                "Equal points must be ordered by goal difference before goals scored.");
        }

        private static void ValidateAcademyCompetitionStructure()
        {
            GeneratedFootballWorld generated = FootballWorldGenerator.Generate(73130);
            Require(generated.World.Countries.Count == 5,
                "Academy competitions must exist in all five countries.");

            foreach (FootballCountry country in generated.World.Countries)
            {
                IReadOnlyList<AcademyLeagueDefinition> academyLeagues = country.GetAcademyLeagues();
                Require(academyLeagues.Count == 10,
                    "Each country must have five U15 and five U19 academy divisions.");

                foreach (AcademyAgeGroup ageGroup in new[] { AcademyAgeGroup.U15, AcademyAgeGroup.U19 })
                {
                    List<AcademyLeagueDefinition> ageGroupLeagues = academyLeagues
                        .Where(item => item.AgeGroup == ageGroup)
                        .OrderBy(item => item.Tier).ToList();
                    Require(ageGroupLeagues.Count == 5,
                        "Each academy age group must contain all five competition tiers.");

                    for (int tier = 1; tier <= 5; tier++)
                    {
                        AcademyLeagueDefinition academy = ageGroupLeagues[tier - 1];
                        LeagueDefinition senior = country.Leagues.Single(item => item.Tier == tier);
                        Require(academy.Tier == tier && academy.CountryId == country.Id &&
                            academy.ClubIds.SequenceEqual(senior.ClubIds),
                            "Academy membership must mirror the corresponding A-team league tier.");
                        IReadOnlyList<LeagueFixture> fixtures =
                            LeagueScheduleGenerator.CreateDoubleRoundRobin(academy.ClubIds);
                        Require(fixtures.Count == academy.ClubIds.Count * (academy.ClubIds.Count - 1),
                            "Every academy division must have a complete home-and-away schedule.");
                    }
                }
            }

            FootballCountry testCountry = generated.World.Countries[0];
            LeagueDefinition firstTier = testCountry.Leagues.Single(item => item.Tier == 1);
            LeagueDefinition secondTier = testCountry.Leagues.Single(item => item.Tier == 2);
            string promotedClubId = secondTier.ClubIds[0];
            secondTier.ClubIds.RemoveAt(0);
            firstTier.ClubIds.Add(promotedClubId);
            AcademyLeagueDefinition promotedU19 = testCountry.GetAcademyLeagues()
                .Single(item => item.AgeGroup == AcademyAgeGroup.U19 && item.Tier == 1);
            Require(promotedU19.ClubIds.Contains(promotedClubId),
                "Academy league membership must update automatically when the A-team changes tier.");
        }

        private static void ValidateAcademyCompetitionSeasons()
        {
            GeneratedFootballWorld world = FootballWorldGenerator.Generate(73132);
            var manager = new WorldCompetitionManager(world, 1);
            Require(manager.AcademyCompetitions.LeagueCount == 50,
                "The world competition manager must own all 50 academy seasons.");

            LeagueSeason trackedLeague = manager.AcademyCompetitions.Leagues.Values.First();
            int trackedFixtureIndex = Enumerable.Range(0, trackedLeague.Fixtures.Count)
                .First(index => trackedLeague.Fixtures[index].Round == 1);
            LeagueFixture trackedFixture = trackedLeague.Fixtures[trackedFixtureIndex];
            ClubTeamType trackedAgeGroup = trackedLeague.LeagueId.IndexOf("_u15_", StringComparison.Ordinal) >= 0
                ? ClubTeamType.U15 : ClubTeamType.U19;
            Player trackedYouth = world.Clubs[trackedFixture.HomeClubId]
                .Squads.GetPlayers(trackedAgeGroup).First();

            int playedFixtures = manager.AcademyCompetitions.PlayRound(1, 55123);
            Require(playedFixtures == 340,
                "An academy matchday must simulate every U15 and U19 fixture across all countries.");
            Require(trackedYouth.CareerHistory.MatchesPlayed == 1 &&
                    trackedYouth.CareerHistory.TryGetSeason(1, out PlayerSeasonStatistics youthSeason) &&
                    youthSeason.MatchesPlayed == 1 && youthSeason.MinutesPlayed == 90 &&
                    youthSeason.AverageRating >= 1m && youthSeason.AverageRating <= 10m &&
                    trackedYouth.CareerHistory.MatchRecords.Count == 1 &&
                    trackedYouth.CareerHistory.MatchRecords[0].Contribution.Rating >= 1m &&
                    trackedYouth.CareerHistory.MatchRecords[0].Contribution.Rating <= 10m,
                "Academy fixtures must record individual youth appearances, minutes and match ratings.");

            Player restoredYouth = PlayerSaveSnapshot.FromJson(
                PlayerSaveSnapshot.Capture(trackedYouth).ToJson()).RestorePlayer();
            Require(restoredYouth.CareerHistory.MatchesPlayed == trackedYouth.CareerHistory.MatchesPlayed &&
                    restoredYouth.CareerHistory.Goals == trackedYouth.CareerHistory.Goals &&
                    restoredYouth.CareerHistory.Assists == trackedYouth.CareerHistory.Assists &&
                    restoredYouth.CareerHistory.AverageRating == trackedYouth.CareerHistory.AverageRating &&
                    restoredYouth.CareerHistory.MatchRecords.Count == trackedYouth.CareerHistory.MatchRecords.Count &&
                    restoredYouth.CareerHistory.MatchRecords[0].Contribution.Rating ==
                        trackedYouth.CareerHistory.MatchRecords[0].Contribution.Rating &&
                    restoredYouth.CareerHistory.Shots == trackedYouth.CareerHistory.Shots &&
                    restoredYouth.CareerHistory.KeyPasses == trackedYouth.CareerHistory.KeyPasses &&
                    restoredYouth.CareerHistory.Tackles == trackedYouth.CareerHistory.Tackles,
                "Individual academy statistics must survive player save/load.");

            foreach (LeagueSeason league in manager.AcademyCompetitions.Leagues.Values)
            {
                Require(league.Table.Standings.All(entry => entry.Played == 1),
                    "Every academy club must play exactly once in a complete matchday.");
                Require(league.Results.Count == league.Fixtures.Count(fixture => fixture.Round == 1),
                    "Academy match results must be recorded against their scheduled fixtures.");
            }

            WorldCompetitionSaveSnapshot captured = WorldCompetitionSaveSnapshot.Capture(manager);
            WorldCompetitionSaveSnapshot parsed = WorldCompetitionSaveSnapshot.FromJson(captured.ToJson());
            WorldCompetitionManager restored = parsed.Restore(world);
            Require(restored.AcademyCompetitions.LeagueCount == 50,
                "All academy seasons must survive a career save/load round trip.");

            foreach (KeyValuePair<string, LeagueSeason> pair in manager.AcademyCompetitions.Leagues)
            {
                LeagueSeason restoredLeague = restored.AcademyCompetitions.GetLeague(pair.Key);
                Require(restoredLeague.Results.Count == pair.Value.Results.Count &&
                    restoredLeague.Table.Standings.SequenceEqual(pair.Value.Table.Standings,
                        new AcademyTableEntryComparer()),
                    "Academy match results and standings must be preserved by career saves.");
            }
        }

        private sealed class AcademyTableEntryComparer : IEqualityComparer<LeagueTableEntry>
        {
            public bool Equals(LeagueTableEntry left, LeagueTableEntry right)
            {
                return left != null && right != null && left.ClubId == right.ClubId &&
                    left.Played == right.Played && left.Won == right.Won &&
                    left.Drawn == right.Drawn && left.Lost == right.Lost &&
                    left.GoalsFor == right.GoalsFor && left.GoalsAgainst == right.GoalsAgainst;
            }

            public int GetHashCode(LeagueTableEntry entry) => entry == null ? 0 : entry.ClubId.GetHashCode();
        }

        private static void ValidateLeagueFormatsAndSchedules()
        {
            int[] expectedClubs = { 16, 16, 14, 12, 10 };
            int[] expectedMatches = { 30, 30, 26, 22, 18 };
            for (int tier = 1; tier <= 5; tier++)
            {
                int count = LeagueFormat.GetClubCount(tier);
                Require(count == expectedClubs[tier - 1], "Incorrect club count for tier " + tier + ".");
                Require(LeagueFormat.GetMatchesPerClub(tier) == expectedMatches[tier - 1],
                    "Incorrect matches-per-club count for tier " + tier + ".");
                var clubIds = Enumerable.Range(1, count).Select(i => "T" + tier + "_C" + i).ToList();
                IReadOnlyList<LeagueFixture> fixtures = LeagueScheduleGenerator.CreateDoubleRoundRobin(clubIds);
                Require(fixtures.Count == count * (count - 1), "Incorrect fixture count for tier " + tier + ".");
                int rounds = count * 2 - 2;
                for (int round = 1; round <= rounds; round++)
                {
                    List<LeagueFixture> roundFixtures = fixtures.Where(fixture => fixture.Round == round).ToList();
                    Require(roundFixtures.Count == count / 2, "Incorrect number of fixtures in round " + round + ".");
                    var participatingClubs = new HashSet<string>();
                    foreach (LeagueFixture fixture in roundFixtures)
                    {
                        Require(participatingClubs.Add(fixture.HomeClubId), "A club appears twice in round " + round + ".");
                        Require(participatingClubs.Add(fixture.AwayClubId), "A club appears twice in round " + round + ".");
                    }
                    Require(participatingClubs.Count == count, "A club is missing from round " + round + ".");
                }
                var pairings = new Dictionary<string, List<LeagueFixture>>();
                foreach (LeagueFixture fixture in fixtures)
                {
                    string key = string.CompareOrdinal(fixture.HomeClubId, fixture.AwayClubId) < 0
                        ? fixture.HomeClubId + "|" + fixture.AwayClubId : fixture.AwayClubId + "|" + fixture.HomeClubId;
                    if (!pairings.ContainsKey(key)) pairings.Add(key, new List<LeagueFixture>());
                    pairings[key].Add(fixture);
                }
                Require(pairings.Count == count * (count - 1) / 2, "Incorrect unique pairings in tier " + tier + ".");
                foreach (List<LeagueFixture> pairing in pairings.Values)
                {
                    Require(pairing.Count == 2, "Every pairing must be played exactly twice.");
                    Require(pairing[0].HomeClubId == pairing[1].AwayClubId &&
                            pairing[0].AwayClubId == pairing[1].HomeClubId,
                        "Each pairing must have one home and one away match.");
                }
            }
        }

        private static void ValidateSeasonSimulationAndTable()
        {
            var season = new LeagueSeason("validation_league", new List<string> { "club_a", "club_b", "club_c", "club_d" });
            MatchResult result = season.PlayFixture(0, new MatchSimulationSettings(12345, 1.0, 1.0));
            Require(result != null && result.HomeGoals >= 0 && result.AwayGoals >= 0, "Invalid match result.");
            Require(season.IsFixturePlayed(0), "The played fixture was not marked as completed.");
            Require(season.Table.Standings.Sum(row => row.Played) == 2, "A completed fixture must update both clubs.");
            bool duplicateRejected = false;
            try { season.PlayFixture(0, new MatchSimulationSettings(12345, 1.0, 1.0)); }
            catch (InvalidOperationException) { duplicateRejected = true; }
            Require(duplicateRejected, "A completed fixture must not be playable twice.");
        }

        private static void ValidatePlayerCareerStatistics()
        {
            var history = new PlayerCareerHistory();
            history.RecordMatch(1, new PlayerMatchContribution(90, 1, 1, 0, 0, true, 8.2m));
            history.RecordMatch(1, new PlayerMatchContribution(30, 0, 0, 1, 0, false, 6.4m));
            history.RecordMatch(2, new PlayerMatchContribution(90, 2, 0, 0, 0, false, 9.0m));
            Require(history.MatchesPlayed == 3 && history.Goals == 3 && history.Assists == 1,
                "Career appearances, goals or assists were not accumulated correctly.");
            Require(history.YellowCards == 1 && history.CleanSheets == 1 && history.Seasons.Count == 2,
                "Career cards, clean sheets or season history were not preserved.");
            Require(history.AverageRating > 0m, "Career average rating was not calculated.");

            Player profilePlayer = CreateValidationPlayer("profile_traits_validation", 22);
            Require(profilePlayer.PotentialOverallRating >= profilePlayer.OverallRating &&
                    profilePlayer.PotentialOverallRating <= 100,
                "Estimated positional OVR potential must be at least the current rating and remain within the valid rating range.");
            Require(profilePlayer.MentalAttributes.Decisions >= 1 &&
                    profilePlayer.MentalAttributes.Decisions <= 100 &&
                    profilePlayer.MentalAttributes.Professionalism >= 1 &&
                    profilePlayer.MentalAttributes.Professionalism <= 100 &&
                    profilePlayer.Behavior.RiskTaking >= 1 &&
                    profilePlayer.Behavior.RiskTaking <= 100 &&
                    profilePlayer.Behavior.HoldsUpPlay >= 1 &&
                    profilePlayer.Behavior.HoldsUpPlay <= 100 &&
                    !string.IsNullOrWhiteSpace(profilePlayer.PersonalityLabel) &&
                    !string.IsNullOrWhiteSpace(profilePlayer.PlayingStyle),
                "Every player profile must expose valid mental attributes, football behaviour, personality and a generated playing style.");
            Player repeatedProfilePlayer = CreateValidationPlayer("profile_traits_validation", 22);
            Require(profilePlayer.MentalAttributes.Decisions == repeatedProfilePlayer.MentalAttributes.Decisions &&
                    profilePlayer.Behavior.RiskTaking == repeatedProfilePlayer.Behavior.RiskTaking &&
                    profilePlayer.PlayingStyle == repeatedProfilePlayer.PlayingStyle,
                "Player mental and behavioural identity must remain deterministic for stable saves and world generation.");
            Require(profilePlayer.Attributes.Acceleration >= 1 &&
                    profilePlayer.Attributes.SprintSpeed >= 1 &&
                    profilePlayer.Attributes.Finishing >= 1 &&
                    profilePlayer.Attributes.ThroughBalls >= 1 &&
                    profilePlayer.Attributes.Tackling >= 1 &&
                    profilePlayer.Attributes.FatigueResistance >= 1,
                "Every player must expose the full set of detailed technical and physical subskills.");
            Require(profilePlayer.Attributes.Acceleration != profilePlayer.Attributes.ReactionSpeed ||
                    profilePlayer.Attributes.SprintSpeed != profilePlayer.Attributes.Agility,
                "Generated players should have individual strengths inside their seven parent categories.");
            Require(profilePlayer.Attributes.Acceleration == repeatedProfilePlayer.Attributes.Acceleration &&
                    profilePlayer.Attributes.Finishing == repeatedProfilePlayer.Attributes.Finishing &&
                    profilePlayer.Attributes.ThroughBalls == repeatedProfilePlayer.Attributes.ThroughBalls,
                "Generated player subskills must be deterministic for stable world generation and saves.");
            Require(PlayerRatingCalculator.GetPositionRating(profilePlayer, "Winger") >= 1 &&
                    PlayerRatingCalculator.GetPositionRating(profilePlayer, "Centre Back") >= 1 &&
                    PlayerRatingCalculator.GetPositionRating(profilePlayer, "Striker") >= 1 &&
                    PlayerRatingCalculator.GetPositionRating(profilePlayer, "Goalkeeper") >= 1,
                "Position-specific ratings, including the goalkeeper physical and stamina weighting, must be calculable from detailed subskills.");
        }

        private static void ValidateRecentPlayerForm()
        {
            var history = new PlayerCareerHistory();
            Require(history.RecentFormMatchCount == 0 && history.RecentFormRating == 0m,
                "A player without appearances must have no fabricated recent form.");
            history.RecordMatch(1, new PlayerMatchContribution(90, 0, 0, 0, 0, false, 5.0m));
            history.RecordMatch(1, new PlayerMatchContribution(90, 0, 0, 0, 0, false, 6.0m));
            history.RecordMatch(1, new PlayerMatchContribution(90, 1, 0, 0, 0, false, 7.0m));
            history.RecordMatch(1, new PlayerMatchContribution(90, 0, 1, 0, 0, false, 8.0m));
            history.RecordMatch(1, new PlayerMatchContribution(90, 1, 1, 0, 0, false, 9.0m));
            decimal expectedWeighted = (5.0m * 1 + 6.0m * 2 + 7.0m * 3 +
                8.0m * 4 + 9.0m * 5) / 15m;
            Require(history.RecentFormMatchCount == 5 &&
                    history.RecentFormRating == decimal.Round(expectedWeighted, 2,
                        MidpointRounding.AwayFromZero),
                "Recent form must use the last five actual appearances and weight newer ratings more heavily.");
            history.RecordMatch(1, new PlayerMatchContribution(90, 0, 0, 0, 0, false, 4.0m));
            Require(history.RecentFormMatchCount == 5 &&
                    history.RecentFormRating < decimal.Round(expectedWeighted, 2,
                        MidpointRounding.AwayFromZero),
                "A new poor performance must replace the oldest rating in the five-match form window.");
            var noAppearance = new PlayerCareerHistory();
            noAppearance.RecordMatch(1, new PlayerMatchContribution(0, 0, 0, 0, 0, false, 6.0m));
            Require(noAppearance.RecentFormMatchCount == 0,
                "Unused substitutes must not affect a player's recent form.");

            var detailedHistory = new PlayerCareerHistory();
            detailedHistory.RecordMatch(1, new PlayerMatchContribution(
                87, 1, 2, 1, 0, false, 8.4m, 4, 6, 5, 3));
            Require(detailedHistory.Shots == 6 && detailedHistory.KeyPasses == 5 &&
                    detailedHistory.Tackles == 3 &&
                    detailedHistory.MatchRecords[0].Contribution.Shots == 6 &&
                    detailedHistory.MatchRecords[0].Contribution.KeyPasses == 5 &&
                    detailedHistory.MatchRecords[0].Contribution.Tackles == 3,
                "Player career history must retain shots, key passes and tackles at lifetime and match level.");

            Player detailedPlayer = CreateValidationPlayer("detailed_career_stats_save", 24);
            detailedPlayer.CareerHistory.RecordMatch(1, new PlayerMatchContribution(
                90, 0, 1, 0, 0, false, 7.6m, 2, 11, 4, 6));
            Player detailedRestored = PlayerSaveSnapshot.FromJson(
                PlayerSaveSnapshot.Capture(detailedPlayer).ToJson()).RestorePlayer();
            Require(detailedRestored.CareerHistory.Shots == 11 &&
                    detailedRestored.CareerHistory.KeyPasses == 4 &&
                    detailedRestored.CareerHistory.Tackles == 6 &&
                    detailedRestored.CareerHistory.MatchRecords[0].Contribution.Shots == 11 &&
                    detailedRestored.CareerHistory.MatchRecords[0].Contribution.KeyPasses == 4 &&
                    detailedRestored.CareerHistory.MatchRecords[0].Contribution.Tackles == 6 &&
                    detailedRestored.CareerHistory.TryGetSeason(1, out PlayerSeasonStatistics detailedSeason) &&
                    detailedSeason.Shots == 11 && detailedSeason.KeyPasses == 4 && detailedSeason.Tackles == 6,
                "Detailed match actions must survive full player career save/load at match, season and lifetime levels.");
        }


        private static void ValidateUnusedSubstituteCondition()
        {
            Player unused = CreateValidationPlayer("unused_substitute_condition", 24);
            int initialSharpness = unused.Condition.MatchSharpness;
            DateTime matchDate = new DateTime(2026, 8, 15);
            unused.Condition.ApplyMatch(matchDate, 0, 75, 0, false, 0);
            Require(unused.Condition.LastMatchDate == matchDate &&
                    unused.Condition.LastAppearanceDate == DateTime.MinValue,
                "An unused substitute must retain the matchday checkpoint without recording an actual appearance.");
            Require(unused.Condition.MatchesPlayed == 0 &&
                    unused.Condition.MinutesPlayed == 0 &&
                    unused.Condition.MatchSharpness == initialSharpness,
                "An unused substitute must not gain match sharpness or inflate personal appearances/minutes.");
            Player substituteAppearance = CreateValidationPlayer("short_substitute_condition", 24);
            substituteAppearance.Condition.ApplyMatch(matchDate, 30, 75, 0, false, 0);
            Require(substituteAppearance.Condition.MatchesPlayed == 1 &&
                    substituteAppearance.Condition.MinutesPlayed == 30 &&
                    substituteAppearance.Condition.MatchSharpness == 37 &&
                    substituteAppearance.Condition.LastAppearanceDate == matchDate,
                "A substitute who actually enters the pitch must receive an appearance, minutes and match-sharpness progress.");
        }


        private static void ValidatePlayerCareerLeaderboards()
        {
            Player scorer = CreateValidationPlayer("leaderboard_scorer", 25);
            Player retiredScorer = CreateValidationPlayer("leaderboard_retired_scorer", 36);
            Player goalkeeper = new Player("leaderboard_goalkeeper", "Validation Player leaderboard_goalkeeper", 29, "Goalkeeper",
                new PlayerAttributes(50, 50, 50, 50, 50, 50, 50));
            Player lowSample = CreateValidationPlayer("leaderboard_low_sample", 24);

            scorer.CareerHistory.RecordMatch(1,
                new PlayerMatchContribution(90, 2, 1, 0, 0, false, 8.4m));
            scorer.CareerHistory.RecordMatch(2,
                new PlayerMatchContribution(90, 1, 2, 0, 0, false, 8.1m));
            retiredScorer.CareerHistory.RecordMatch(1,
                new PlayerMatchContribution(90, 4, 0, 0, 0, false, 7.8m));
            retiredScorer.Retire();
            goalkeeper.CareerHistory.RecordMatch(1,
                new PlayerMatchContribution(90, 0, 0, 0, 0, true, 8.7m, 7));
            goalkeeper.CareerHistory.RecordMatch(2,
                new PlayerMatchContribution(90, 0, 1, 0, 0, true, 8.9m, 9));
            lowSample.CareerHistory.RecordMatch(1,
                new PlayerMatchContribution(90, 3, 0, 0, 0, false, 9.9m));

            PlayerCareerRankingEntry topScorer = PlayerCareerLeaderboard.GetTopScorers(
                new[] { scorer, retiredScorer, goalkeeper, lowSample }, 1).Single();
            Require(topScorer.Player.Id == "leaderboard_retired_scorer" && topScorer.Value == 4,
                "Career scoring leaderboards must include retired players and rank lifetime goals.");

            PlayerCareerRankingEntry topAssists = PlayerCareerLeaderboard.GetTopAssists(
                new[] { scorer, retiredScorer, goalkeeper, lowSample }, 1).Single();
            Require(topAssists.Player.Id == "leaderboard_scorer" && topAssists.Value == 3,
                "Career assist leaderboards must rank lifetime assists across all seasons.");

            PlayerCareerRankingEntry topKeeper = PlayerCareerLeaderboard.GetTopGoalkeepersBySaves(
                new[] { scorer, retiredScorer, goalkeeper, lowSample }, 1).Single();
            Require(topKeeper.Player.Id == "leaderboard_goalkeeper" && topKeeper.Value == 16,
                "Goalkeeper save leaderboards must include only goalkeeper career records.");

            PlayerCareerRankingEntry topCleanSheets = PlayerCareerLeaderboard.GetTopGoalkeepersByCleanSheets(
                new[] { scorer, retiredScorer, goalkeeper, lowSample }, 1).Single();
            Require(topCleanSheets.Player.Id == "leaderboard_goalkeeper" && topCleanSheets.Value == 2,
                "Goalkeeper clean-sheet leaderboards must aggregate career totals.");

            PlayerCareerRankingEntry topRated = PlayerCareerLeaderboard.GetTopRatedPlayers(
                new[] { scorer, retiredScorer, goalkeeper, lowSample }, 10, 2).First();
            Require(topRated.Player.Id == "leaderboard_goalkeeper" && topRated.Player.CareerHistory.MatchesPlayed == 2,
                "Average-rating leaderboards must enforce their minimum appearance sample.");

            Player creator = new Player("leaderboard_creator", "Validation Creator", 25, "CentralMidfielder",
                new PlayerAttributes(50, 50, 50, 50, 50, 50, 50));
            Player defender = new Player("leaderboard_defender", "Validation Defender", 27, "CentreBack",
                new PlayerAttributes(50, 50, 50, 50, 50, 50, 50));
            scorer.CareerHistory.RecordMatch(3,
                new PlayerMatchContribution(90, 0, 0, 0, 0, false, 7.1m, 0, 8, 1, 0));
            creator.CareerHistory.RecordMatch(3,
                new PlayerMatchContribution(90, 0, 0, 0, 0, false, 8.2m, 0, 2, 12, 1));
            defender.CareerHistory.RecordMatch(3,
                new PlayerMatchContribution(90, 0, 0, 0, 0, false, 8.0m, 0, 0, 2, 14));
            goalkeeper.CareerHistory.RecordMatch(3,
                new PlayerMatchContribution(90, 0, 0, 0, 0, false, 6.8m, 0, 0, 0, 30));

            PlayerCareerRankingEntry topShots = PlayerCareerLeaderboard.GetTopShots(
                new[] { scorer, creator, defender, goalkeeper }, 1).Single();
            PlayerCareerRankingEntry topCreator = PlayerCareerLeaderboard.GetTopKeyPasses(
                new[] { scorer, creator, defender, goalkeeper }, 1).Single();
            PlayerCareerRankingEntry topDefender = PlayerCareerLeaderboard.GetTopTackles(
                new[] { scorer, creator, defender, goalkeeper }, 1).Single();
            Require(topShots.Player.Id == "leaderboard_scorer" && topShots.Value == 8,
                "Career shot rankings must aggregate total shots across seasons.");
            Require(topCreator.Player.Id == "leaderboard_creator" && topCreator.Value == 12,
                "Career chance-creation rankings must rank players by lifetime key passes.");
            Require(topDefender.Player.Id == "leaderboard_defender" && topDefender.Value == 14,
                "Defensive tackle rankings must exclude goalkeepers and rank outfield players by lifetime tackles.");


            bool invalidLimitRejected = false;
            try { PlayerCareerLeaderboard.GetTopScorers(new[] { scorer }, 0); }
            catch (ArgumentOutOfRangeException) { invalidLimitRejected = true; }
            Require(invalidLimitRejected, "Career leaderboard limits must be validated.");
        }

        private static void ValidatePlayerSaveSnapshot()
        {
            Player player = CreateValidationPlayer("snapshot_player", 24);
            player.CareerHistory.RecordMatch(1,
                new PlayerMatchContribution(90, 2, 1, 1, 0, true, 8.7m, 4));
            player.CareerHistory.RecordMatch(1,
                new PlayerMatchContribution(45, 0, 0, 0, 0, false, 6.8m, 2));
            player.CareerHistory.RecordMatch(2,
                new PlayerMatchContribution(90, 1, 2, 0, 0, false, 9.1m, 3));
            player.Contract.Renew(new DateTime(2030, 6, 30), 4200);
            player.Condition.AdjustMorale(13);
            player.Condition.ApplyMatch(new DateTime(2026, 11, 3), 90, 85, 18, true, 12);
            player.RecordTransfer(new PlayerTransferRecord(new DateTime(2025, 7, 1),
                "club_before", "club_after", 125000, 4200, 10, 25000));
            player.Retire();

            PlayerSaveSnapshot captured = PlayerSaveSnapshot.Capture(player);
            Player restored = PlayerSaveSnapshot.FromJson(captured.ToJson()).RestorePlayer();

            Require(restored.Id == player.Id && restored.FullName == player.FullName &&
                restored.Age == player.Age && restored.PrimaryPosition == player.PrimaryPosition,
                "Player snapshot must preserve player identity.");
            Require(restored.CareerStatus == player.CareerStatus,
                "Player snapshot must preserve active or retired career status.");
            Require(restored.Attributes.Acceleration == player.Attributes.Acceleration &&
                    restored.Attributes.SprintSpeed == player.Attributes.SprintSpeed &&
                    restored.Attributes.Finishing == player.Attributes.Finishing &&
                    restored.Attributes.ThroughBalls == player.Attributes.ThroughBalls &&
                    restored.Attributes.Tackling == player.Attributes.Tackling &&
                    restored.Attributes.FatigueResistance == player.Attributes.FatigueResistance,
                "Player save/load must preserve every detailed football subskill exactly.");

            PlayerSaveSnapshot legacyAttributes = PlayerSaveSnapshot.Capture(player);
            legacyAttributes.Attributes.Acceleration = 0;
            legacyAttributes.Attributes.SprintSpeed = 0;
            legacyAttributes.Attributes.Agility = 0;
            legacyAttributes.Attributes.ReactionSpeed = 0;
            legacyAttributes.Attributes.Finishing = 0;
            legacyAttributes.Attributes.LongShots = 0;
            legacyAttributes.Attributes.Heading = 0;
            legacyAttributes.Attributes.Volleys = 0;
            legacyAttributes.Attributes.Penalties = 0;
            legacyAttributes.Attributes.ShortPassing = 0;
            legacyAttributes.Attributes.LongPassing = 0;
            legacyAttributes.Attributes.Crossing = 0;
            legacyAttributes.Attributes.ThroughBalls = 0;
            legacyAttributes.Attributes.Dribbling = 0;
            legacyAttributes.Attributes.FirstTouch = 0;
            legacyAttributes.Attributes.BallControl = 0;
            legacyAttributes.Attributes.SkillMoves = 0;
            legacyAttributes.Attributes.Tackling = 0;
            legacyAttributes.Attributes.Marking = 0;
            legacyAttributes.Attributes.Interceptions = 0;
            legacyAttributes.Attributes.DefensiveDuels = 0;
            legacyAttributes.Attributes.ShotBlocking = 0;
            legacyAttributes.Attributes.Strength = 0;
            legacyAttributes.Attributes.Jumping = 0;
            legacyAttributes.Attributes.Balance = 0;
            legacyAttributes.Attributes.AerialStrength = 0;
            legacyAttributes.Attributes.Endurance = 0;
            legacyAttributes.Attributes.Recovery = 0;
            legacyAttributes.Attributes.FatigueResistance = 0;
            legacyAttributes.Attributes.WorkCapacity = 0;
            Player legacyAttributePlayer = PlayerSaveSnapshot.FromJson(legacyAttributes.ToJson()).RestorePlayer();
            Require(legacyAttributePlayer.Attributes.Pace == player.Attributes.Pace &&
                    legacyAttributePlayer.Attributes.Shooting == player.Attributes.Shooting &&
                    legacyAttributePlayer.Attributes.Acceleration == legacyAttributePlayer.Attributes.SprintSpeed,
                "Legacy saves containing only seven category ratings must remain loadable.");
            PlayerSaveSnapshot legacySnapshot = PlayerSaveSnapshot.Capture(player);
            legacySnapshot.Mental = null;
            legacySnapshot.Behaviour = null;
            Player legacyRestored = PlayerSaveSnapshot.FromJson(legacySnapshot.ToJson()).RestorePlayer();
            PlayerMentalAttributes legacyMental = PlayerMentalAttributes.CreateFor(player.Id, player.PrimaryPosition);
            PlayerBehaviorProfile legacyBehaviour = PlayerBehaviorProfile.CreateFor(player.Id, player.PrimaryPosition);
            string legacyHistoryJson = legacySnapshot.ToJson();
            const string historyJsonToken = ",\"DevelopmentHistory\":[]";
            Require(legacyHistoryJson.Contains(historyJsonToken),
                "Player save JSON must include the development-history collection.");
            legacyHistoryJson = legacyHistoryJson.Replace(historyJsonToken, string.Empty);
            Player legacyHistoryRestored = PlayerSaveSnapshot.FromJson(legacyHistoryJson).RestorePlayer();
            Require(legacyHistoryRestored.DevelopmentHistory.Count == 0,
                "Legacy player saves without development-history data must remain loadable with an empty timeline.");
            Require(legacyRestored.MentalAttributes.Decisions == legacyMental.Decisions &&
                    legacyRestored.MentalAttributes.Professionalism == legacyMental.Professionalism &&
                    legacyRestored.Behavior.RiskTaking == legacyBehaviour.RiskTaking &&
                    legacyRestored.Behavior.Flair == legacyBehaviour.Flair,
                "Older player saves without explicit profile sections must restore the original deterministic identity profile.");

            Require(restored.MentalAttributes.Decisions == player.MentalAttributes.Decisions &&
                    restored.MentalAttributes.Professionalism == player.MentalAttributes.Professionalism &&
                    restored.MentalAttributes.Temperament == player.MentalAttributes.Temperament &&
                    restored.Behavior.RiskTaking == player.Behavior.RiskTaking &&
                    restored.Behavior.Flair == player.Behavior.Flair &&
                    restored.Behavior.HoldsUpPlay == player.Behavior.HoldsUpPlay,
                "Player snapshots must preserve all mental, personality and behaviour values exactly.");
            Require(restored.Attributes.Pace == player.Attributes.Pace &&
                restored.Attributes.Shooting == player.Attributes.Shooting &&
                restored.Attributes.Passing == player.Attributes.Passing &&
                restored.Attributes.Technique == player.Attributes.Technique &&
                restored.Attributes.Defending == player.Attributes.Defending &&
                restored.Attributes.Physical == player.Attributes.Physical &&
                restored.Attributes.Stamina == player.Attributes.Stamina,
                "Player snapshot must preserve all current attributes.");
            player.DevelopmentProfile.SetTrainingFocus(PlayerTrainingFocus.Passing);
            captured = PlayerSaveSnapshot.Capture(player);
            restored = PlayerSaveSnapshot.FromJson(captured.ToJson()).RestorePlayer();
            Require(restored.DevelopmentProfile.TrainingFocus == PlayerTrainingFocus.Passing,
                "Player snapshots must preserve the selected individual training focus.");
            player.DevelopmentProfile.SetTrainingFocus(PlayerTrainingFocus.Adaptability);
            captured = PlayerSaveSnapshot.Capture(player);
            restored = PlayerSaveSnapshot.FromJson(captured.ToJson()).RestorePlayer();
            Require(restored.DevelopmentProfile.TrainingFocus == PlayerTrainingFocus.Adaptability,
                "Player snapshots must preserve mental training-focus enum values.");
            PlayerSaveSnapshot invalidTrainingFocus = PlayerSaveSnapshot.Capture(player);
            invalidTrainingFocus.Development.TrainingFocus = 99;
            bool rejectedInvalidTrainingFocus = false;
            try { invalidTrainingFocus.ToJson(); }
            catch (FormatException) { rejectedInvalidTrainingFocus = true; }
            Require(rejectedInvalidTrainingFocus,
                "Player snapshots must reject undefined individual training-focus values.");
            string legacyFocusJson = captured.ToJson();
            const string focusJsonToken = ",\"TrainingFocus\":18";
            Require(legacyFocusJson.Contains(focusJsonToken),
                "Player save JSON must include the selected training focus.");
            legacyFocusJson = legacyFocusJson.Replace(focusJsonToken, string.Empty);
            Player legacyFocusRestored = PlayerSaveSnapshot.FromJson(legacyFocusJson).RestorePlayer();
            Require(legacyFocusRestored.DevelopmentProfile.TrainingFocus == PlayerTrainingFocus.Balanced,
                "Legacy player snapshots with no training-focus field must default to balanced development.");
            Require(restored.DevelopmentProfile.PacePotential == player.DevelopmentProfile.PacePotential &&
                restored.DevelopmentProfile.DevelopmentRate == player.DevelopmentProfile.DevelopmentRate &&
                restored.DevelopmentProfile.PeakAge == player.DevelopmentProfile.PeakAge,
                "Player snapshot must preserve the individual development profile.");
            Require(restored.Contract.StartDate == player.Contract.StartDate &&
                restored.Contract.EndDate == player.Contract.EndDate &&
                restored.Contract.WeeklyWage == player.Contract.WeeklyWage,
                "Player snapshot must preserve contract dates and wages.");
            Require(restored.Condition.Fitness == player.Condition.Fitness &&
                restored.Condition.Morale == player.Condition.Morale &&
                restored.Condition.MatchSharpness == player.Condition.MatchSharpness &&
                restored.Condition.InjuryDaysRemaining == player.Condition.InjuryDaysRemaining &&
                restored.Condition.LastMatchDate == player.Condition.LastMatchDate,
                "Player snapshot must preserve physical and mental condition.");
            Require(restored.CareerHistory.MatchesPlayed == player.CareerHistory.MatchesPlayed &&
                restored.CareerHistory.Goals == player.CareerHistory.Goals &&
                restored.CareerHistory.Assists == player.CareerHistory.Assists &&
                restored.CareerHistory.AverageRating == player.CareerHistory.AverageRating &&
                restored.CareerHistory.Seasons.Count == player.CareerHistory.Seasons.Count,
                "Player snapshot must preserve season-by-season career statistics.");
            Require(restored.TransferHistory.Count == 1 &&
                restored.TransferHistory[0].Fee == player.TransferHistory[0].Fee &&
                restored.TransferHistory[0].FromClubId == player.TransferHistory[0].FromClubId &&
                restored.TransferHistory[0].ToClubId == player.TransferHistory[0].ToClubId,
                "Player snapshot must preserve transfer history.");

            bool rejectedInvalidAge = false;
            captured.Age = 99;
            try { captured.ToJson(); }
            catch (FormatException) { rejectedInvalidAge = true; }
            Require(rejectedInvalidAge, "Player snapshots must reject invalid player ages before serialization.");
            PlayerSaveSnapshot invalidMental = PlayerSaveSnapshot.Capture(player);
            invalidMental.Mental.Decisions = 101;
            bool rejectedInvalidMental = false;
            try { invalidMental.ToJson(); }
            catch (FormatException) { rejectedInvalidMental = true; }
            Require(rejectedInvalidMental,
                "Player snapshots must reject mental attributes outside the 1-100 range.");
            PlayerSaveSnapshot invalidBehaviour = PlayerSaveSnapshot.Capture(player);
            invalidBehaviour.Behaviour.RiskTaking = 0;
            bool rejectedInvalidBehaviour = false;
            try { invalidBehaviour.ToJson(); }
            catch (FormatException) { rejectedInvalidBehaviour = true; }
            Require(rejectedInvalidBehaviour,
                "Player snapshots must reject behaviour tendencies outside the 1-100 range.");
        }

        private static void ValidateWorldCompetitionSaveSnapshot()
        {
            GeneratedFootballWorld generated = FootballWorldGenerator.Generate(73130);
            var original = new WorldCompetitionManager(generated, 1);
            LeagueSeason league = original.Leagues.Values.First();
            MatchResult result = league.PlayFixture(0,
                new MatchSimulationSettings(90210, 1.0, 0.95));
            WorldCompetitionSaveSnapshot captured = WorldCompetitionSaveSnapshot.Capture(original);
            WorldCompetitionSaveSnapshot restoredData =
                WorldCompetitionSaveSnapshot.FromJson(captured.ToJson());
            GeneratedFootballWorld restoredWorld = FootballWorldSaveSnapshot.FromJson(
                FootballWorldSaveSnapshot.Capture(generated).ToJson()).RestoreWorld();
            WorldCompetitionManager restored = restoredData.Restore(restoredWorld);
            LeagueSeason restoredLeague = restored.GetLeague(league.LeagueId);

            Require(restored.LeagueCount == original.LeagueCount,
                "Competition save must preserve all domestic leagues.");
            Require(restoredLeague.Fixtures.Count == league.Fixtures.Count,
                "Competition save must preserve the complete league schedule.");
            Require(restoredLeague.IsFixturePlayed(0),
                "Competition save must preserve played fixture state.");
            Require(restoredLeague.Results.ContainsKey(0) &&
                restoredLeague.Results[0].HomeGoals == result.HomeGoals &&
                restoredLeague.Results[0].AwayGoals == result.AwayGoals,
                "Competition save must preserve the authoritative match result.");
            Require(restoredLeague.Table.Standings.First(item => item.ClubId == result.HomeTeamId).Played == 1,
                "Competition save must preserve standings and played-match totals.");

            GeneratedFootballWorld deferredWorld = FootballWorldGenerator.Generate(73132);
            Club managedClub = deferredWorld.Clubs["valtorra_t1_c01"];
            LeagueDefinition managedDefinition = deferredWorld.World.Countries
                .SelectMany(country => country.Leagues)
                .First(item => item.ClubIds.Contains(managedClub.Id));
            var deferredManager = new WorldCompetitionManager(deferredWorld, 1);
            LeagueSeason deferredLeague = deferredManager.GetLeague(managedDefinition.Id);
            int managedFixtureIndex = Enumerable.Range(0, deferredLeague.Fixtures.Count)
                .First(index => deferredLeague.Fixtures[index].Round == 1 &&
                    (deferredLeague.Fixtures[index].HomeClubId == managedClub.Id ||
                     deferredLeague.Fixtures[index].AwayClubId == managedClub.Id));
            LeagueFixture managedFixture = deferredLeague.Fixtures[managedFixtureIndex];
            MatchLineup managedLineup = MatchSquadAnalyzer.CreateLineup(managedClub,
                MatchSquadAnalyzer.RecommendFirstTeam(managedClub, MatchFormation.Create433()));
            deferredManager.PlayRound(1, new DateTime(2026, 8, 14), 73132,
                managedClub.Id, managedLineup, MatchTacticsPresets.Balanced(), true);
            Club deferredHome = deferredWorld.Clubs[managedFixture.HomeClubId];
            Club deferredAway = deferredWorld.Clubs[managedFixture.AwayClubId];
            MatchLineup deferredHomeLineup = managedFixture.HomeClubId == managedClub.Id
                ? managedLineup : MatchSquadAnalyzer.CreateLineup(deferredHome,
                    MatchSquadAnalyzer.RecommendFirstTeam(deferredHome, MatchFormation.Create433()));
            MatchLineup deferredAwayLineup = managedFixture.AwayClubId == managedClub.Id
                ? managedLineup : MatchSquadAnalyzer.CreateLineup(deferredAway,
                    MatchSquadAnalyzer.RecommendFirstTeam(deferredAway, MatchFormation.Create433()));
            var deferredLive = new LiveMatchController(deferredHome, deferredAway,
                deferredHomeLineup, deferredAwayLineup, MatchTacticsPresets.Balanced(),
                MatchTacticsPresets.Balanced(), deferredManager.GetDeferredManagedMatchSettings());
            deferredLive.Start();
            deferredLive.AdvanceFrame(6);
            Player queuedOff = managedLineup.StartingEleven.First(player =>
                !managedLineup.PlannedSubstitutions.Any(plan => plan.PlayerOffId == player.Id));
            Player queuedOn = managedLineup.Bench.First(player =>
                !managedLineup.PlannedSubstitutions.Any(plan => plan.PlayerOnId == player.Id));
            deferredLive.QueueSubstitution(managedFixture.HomeClubId == managedClub.Id,
                queuedOff.Id, queuedOn.Id);
            deferredManager.RegisterDeferredLiveController(deferredLive);
            var deferredCareer = new CareerState("live_match_save_validation",
                managedClub.Id, 1, new DateTime(2026, 8, 14));
            CareerSaveEnvelope deferredEnvelope = CareerSaveEnvelope.FromJson(
                CareerSaveEnvelope.Capture(deferredCareer, deferredWorld, deferredManager,
                    new DateTime(2026, 12, 12, 12, 0, 0, DateTimeKind.Utc)).ToJson());
            GeneratedFootballWorld deferredRestoredWorld = deferredEnvelope.RestoreWorld();
            WorldCompetitionManager deferredRestored = deferredEnvelope.RestoreCompetitions(deferredRestoredWorld);
            Require(deferredRestored.DeferredLiveController != null &&
                    deferredRestored.DeferredLiveController.CurrentMinute == deferredLive.CurrentMinute &&
                    deferredRestored.DeferredLiveController.LiveEvents.Count == deferredLive.LiveEvents.Count &&
                    deferredRestored.DeferredLiveController.HomeGoals == deferredLive.HomeGoals &&
                    deferredRestored.DeferredLiveController.AwayGoals == deferredLive.AwayGoals,
                "A full competition checkpoint must preserve and restore a deferred live managed match.");
            var restoredCareerUi = new TactiqonCareerUiDataSource(deferredRestoredWorld,
                managedClub.Id, deferredRestored, deferredEnvelope.RestoreCareerState());
            Require(restoredCareerUi.HasMatchPlayback &&
                    restoredCareerUi.MatchPlaybackMinute == deferredLive.CurrentMinute &&
                    restoredCareerUi.MatchHomeName == deferredRestoredWorld.Clubs[managedFixture.HomeClubId].Name &&
                    !restoredCareerUi.MatchSubstitutionOutOptions.Any(player => player.Id == queuedOff.Id) &&
                    !restoredCareerUi.MatchSubstitutionInOptions.Any(player => player.Id == queuedOn.Id),
                "Opening the career UI after loading must restore the live match, club context and pending substitution selections.");
            while (!restoredCareerUi.MatchPlaybackIsComplete)
            {
                if (restoredCareerUi.MatchPlaybackIsHalfTime)
                    restoredCareerUi.ContinueAfterHalfTime();
                restoredCareerUi.AdvanceMatchPlayback(180);
            }
            Require(deferredRestored.IsRoundPlayed(1) &&
                    deferredRestored.GetLeague(managedDefinition.Id).IsFixturePlayed(managedFixtureIndex),
                "The restored career UI must commit the completed live match and finish the deferred world round.");

            bool rejectedFutureVersion = false;
            restoredData.SchemaVersion++;
            try { restoredData.Validate(); }
            catch (FormatException) { rejectedFutureVersion = true; }
            Require(rejectedFutureVersion,
                "Competition save must reject unsupported schema versions.");
        }


        private static void ValidateFootballWorldSaveSnapshot()
        {
            GeneratedFootballWorld generated = FootballWorldGenerator.Generate(73129);
            Club financeTestClub = generated.Clubs.Values.First();
            financeTestClub.Finances.RecordIncome("snapshot_income", new DateTime(2026, 12, 12),
                FinancialTransactionType.Sponsorship, 12500, "Snapshot validation income");
            Player captain = financeTestClub.Squads.GetPlayers(ClubTeamType.FirstTeam)[0];
            List<Player> tacticalTestSquad = financeTestClub.Squads.GetPlayers(ClubTeamType.FirstTeam).ToList();
            string[] tacticalTestLineup = tacticalTestSquad.Take(11).Select(player => player.Id).ToArray();
            string tacticalSwap = tacticalTestLineup[0];
            tacticalTestLineup[0] = tacticalTestLineup[1];
            tacticalTestLineup[1] = tacticalSwap;
            financeTestClub.Dynamics.SetTacticalFormation("4-2-3-1");
            financeTestClub.Dynamics.SetTeamTactics(81, 63, 70, 62, 75);
            financeTestClub.Dynamics.SetStartingEleven(tacticalTestLineup, tacticalTestSquad);
            financeTestClub.Dynamics.SetPlayerTacticalInstruction(captain.Id,
                "Striker", "Attack", tacticalTestSquad);
            financeTestClub.Dynamics.AdjustTeamMorale(9);
            financeTestClub.Dynamics.SetCaptain(captain.Id, financeTestClub.Squads.GetAllPlayers());
            financeTestClub.CompetitionHistory.RecordMatch(1, "snapshot_match", 2, 1);
            var validationScout = new ClubStaffMember("snapshot_scout", "Validation Scout",
                StaffRole.Scout, 85, 10, 3000);
            var validationAnalyst = new ClubStaffMember("snapshot_analyst", "Validation Analyst",
                StaffRole.Analyst, 78, 8, 2500);
            var validationYouthCoach = new ClubStaffMember("snapshot_youth_coach",
                "Validation Youth Coach", StaffRole.YouthCoach, 82, 6, 4200);
            financeTestClub.Staff.Hire(validationScout, financeTestClub.Finances);
            financeTestClub.Staff.Hire(validationAnalyst, financeTestClub.Finances);
            financeTestClub.Staff.Hire(validationYouthCoach, financeTestClub.Finances);
            for (int i = 0; i < 12; i++)
                captain.CareerHistory.RecordMatch(1,
                    new PlayerMatchContribution(90, i % 2, i % 3, 0, 0, false,
                        6.5m + (i % 4) * 0.4m, 0, 4 + i, 2 + i % 3, 1 + i % 4));
            ScoutingReport savedReport = financeTestClub.Scouting.Scout(captain, validationScout,
                new DateTime(2026, 12, 12));
            financeTestClub.Commercial.Stadium.SetTicketPrices(28, 54, 16);
            financeTestClub.Commercial.Supporters.SetSupporterBase(24500);
            financeTestClub.Commercial.ProcessMonthlySponsorPayments(
                new DateTime(2026, 12, 12), financeTestClub.Finances);
            financeTestClub.Commercial.ProcessHomeMatch("snapshot_home_match",
                new DateTime(2026, 12, 12), financeTestClub.Finances, 62, 1.2, 0.95, 2, 0);
            FootballWorldSaveSnapshot captured = FootballWorldSaveSnapshot.Capture(generated);
            GeneratedFootballWorld restored = FootballWorldSaveSnapshot.FromJson(captured.ToJson()).RestoreWorld();

            Require(restored.Seed == generated.Seed && restored.ClubCount == generated.ClubCount &&
                restored.World.Countries.Count == generated.World.Countries.Count,
                "World snapshot must preserve the world seed, countries and club count.");
            Require(restored.ActivePlayerCount == generated.ActivePlayerCount &&
                restored.RetiredPlayerCount == generated.RetiredPlayerCount &&
                restored.FreeAgents.Count == generated.FreeAgents.Count,
                "World snapshot must preserve active, retired and free-agent registries.");

            foreach (KeyValuePair<string, Club> clubEntry in generated.Clubs)
            {
                Require(restored.Clubs.ContainsKey(clubEntry.Key),
                    "World snapshot must preserve every club.");
                Club restoredClub = restored.Clubs[clubEntry.Key];
                foreach (ClubTeamType team in Enum.GetValues(typeof(ClubTeamType)))
                {
                    IReadOnlyList<Player> originalPlayers = clubEntry.Value.Squads.GetPlayers(team);
                    IReadOnlyList<Player> restoredPlayers = restoredClub.Squads.GetPlayers(team);
                    Require(originalPlayers.Count == restoredPlayers.Count,
                        "World snapshot must preserve the size of every club squad.");
                    for (int i = 0; i < originalPlayers.Count; i++)
                    {
                        Require(originalPlayers[i].Id == restoredPlayers[i].Id &&
                            ReferenceEquals(restored.Players[restoredPlayers[i].Id], restoredPlayers[i]),
                            "All squad references must resolve to the one restored global player instance.");
                    }
                }
            }

            Require(restored.Players.Count == generated.Players.Count &&
                restored.World.Countries.SelectMany(country => country.Leagues)
                    .Sum(league => league.ClubIds.Count) == restored.ClubCount,
                "The restored player registry and country/league/club links must remain complete.");

            Club restoredFinanceClub = restored.Clubs[financeTestClub.Id];
            ScoutingReport restoredScoutingReport = restoredFinanceClub.Scouting.Reports.Single();
            Require(restoredScoutingReport.CareerAppearances == savedReport.CareerAppearances &&
                    restoredScoutingReport.CareerGoals == savedReport.CareerGoals &&
                    restoredScoutingReport.CareerAssists == savedReport.CareerAssists &&
                    restoredScoutingReport.CareerShots == savedReport.CareerShots &&
                    restoredScoutingReport.CareerKeyPasses == savedReport.CareerKeyPasses &&
                    restoredScoutingReport.CareerTackles == savedReport.CareerTackles &&
                    restoredScoutingReport.CareerAverageRating == savedReport.CareerAverageRating &&
                    restoredScoutingReport.RecentFormRating == savedReport.RecentFormRating &&
                    restoredScoutingReport.RecentFormMatchCount == savedReport.RecentFormMatchCount,
                "World save/load must preserve the career performance and recent-form snapshot contained in each scouting report.");
            Require(restoredFinanceClub.Finances.Balance == financeTestClub.Finances.Balance &&
                restoredFinanceClub.Finances.TransferBudget == financeTestClub.Finances.TransferBudget &&
                restoredFinanceClub.Finances.WeeklyWageBudget == financeTestClub.Finances.WeeklyWageBudget &&
                restoredFinanceClub.Finances.WeeklyPlayerWages == financeTestClub.Finances.WeeklyPlayerWages &&
                restoredFinanceClub.Finances.Transactions.Count == financeTestClub.Finances.Transactions.Count &&
                restoredFinanceClub.Finances.Transactions[0].Id == "snapshot_income" &&
                restoredFinanceClub.Finances.Transactions.Any(item => item.Id.StartsWith("sponsor_month_", StringComparison.Ordinal)),
                "World snapshot must preserve club balances, wage budgets and financial transaction history.");
            Require(restoredFinanceClub.Dynamics.TeamMorale == financeTestClub.Dynamics.TeamMorale &&
                restoredFinanceClub.Dynamics.Chemistry == financeTestClub.Dynamics.Chemistry &&
                restoredFinanceClub.Dynamics.CaptainPlayerId == captain.Id,
                "World snapshot must preserve club morale, chemistry and captaincy.");
            Require(restoredFinanceClub.Dynamics.TacticalFormationName == "4-2-3-1" &&
                restoredFinanceClub.Dynamics.TacticalPressing == 81 &&
                restoredFinanceClub.Dynamics.TacticalTempo == 63 &&
                restoredFinanceClub.Dynamics.TacticalWidth == 70 &&
                restoredFinanceClub.Dynamics.TacticalDefensiveLine == 62 &&
                restoredFinanceClub.Dynamics.TacticalMentality == 75 &&
                restoredFinanceClub.Dynamics.StartingElevenPlayerIds.SequenceEqual(tacticalTestLineup),
                "World snapshot must preserve the club's formation, team tactics and exact starting eleven.");
            ClubPlayerTacticalInstruction restoredInstruction =
                restoredFinanceClub.Dynamics.GetPlayerTacticalInstruction(captain.Id);
            Require(restoredInstruction != null && restoredInstruction.Role == "Striker" &&
                restoredInstruction.Focus == "Attack",
                "World snapshot must preserve individual player tactical roles and focus.");
            Require(restoredFinanceClub.CompetitionHistory.MatchesPlayed ==
                financeTestClub.CompetitionHistory.MatchesPlayed &&
                restoredFinanceClub.CompetitionHistory.Wins == financeTestClub.CompetitionHistory.Wins &&
                restoredFinanceClub.CompetitionHistory.GoalsFor == financeTestClub.CompetitionHistory.GoalsFor &&
                restoredFinanceClub.CompetitionHistory.HasRecorded("snapshot_match"),
                "World snapshot must preserve permanent club season records and duplicate-match protection.");
            Require(restoredFinanceClub.Staff.Members.Count == financeTestClub.Staff.Members.Count &&
                restoredFinanceClub.Staff.WeeklyWages == financeTestClub.Staff.WeeklyWages &&
                restoredFinanceClub.Staff.Members.Any(member =>
                    member.Id == validationYouthCoach.Id && member.Role == StaffRole.YouthCoach &&
                    member.Quality == validationYouthCoach.Quality) &&
                restoredFinanceClub.Scouting.TryGetReport(captain.Id, out ScoutingReport restoredReport) &&
                restoredReport.ScoutId == validationScout.Id &&
                restoredReport.AnalystQuality == validationAnalyst.Quality,
                "World snapshot must preserve youth-coach contracts, staff payroll and scouting report detail.");
            Require(restoredFinanceClub.Commercial.Stadium.Name == financeTestClub.Commercial.Stadium.Name &&
                restoredFinanceClub.Commercial.Stadium.Capacity == financeTestClub.Commercial.Stadium.Capacity &&
                restoredFinanceClub.Commercial.Stadium.Condition == financeTestClub.Commercial.Stadium.Condition &&
                restoredFinanceClub.Commercial.Stadium.GeneralTicketPrice == 28 &&
                restoredFinanceClub.Commercial.Supporters.SupporterBase == 24500 &&
                restoredFinanceClub.Commercial.Supporters.Mood == financeTestClub.Commercial.Supporters.Mood &&
                restoredFinanceClub.Commercial.Reputation.Value == financeTestClub.Commercial.Reputation.Value &&
                restoredFinanceClub.Commercial.Reputation.PeakValue == financeTestClub.Commercial.Reputation.PeakValue &&
                restoredFinanceClub.Commercial.Sponsors.Count == financeTestClub.Commercial.Sponsors.Count &&
                restoredFinanceClub.Commercial.MatchdayReports.Count == 1 &&
                restoredFinanceClub.Commercial.HasProcessedMatch("snapshot_home_match"),
                "World snapshot must preserve stadium, supporters, reputation, sponsor and matchday state.");
            Require(restoredFinanceClub.Commercial.Sponsors[0].MonthlyPayment(new DateTime(2026, 12, 13)) == 0,
                "Restored sponsorships must not pay the same calendar month twice.");

            captured.Clubs[0].FirstTeamIds = new[] { "missing_player_id" };
            bool rejectedUnknownRosterReference = false;
            try { captured.Validate(); }
            catch (FormatException) { rejectedUnknownRosterReference = true; }
            Require(rejectedUnknownRosterReference,
                "World snapshots must reject club rosters that reference unknown players.");
        }

        private static void ValidateAcademyAndSquadRules()
        {
            IReadOnlyList<Player> cohort = AcademySeasonGenerator.GenerateCohort("validation_club", "valtorra", 1, 20, 7654);
            Require(cohort.Count == 20, "An academy cohort must contain the requested number of players.");
            foreach (Player player in cohort)
                Require(player.Age >= 12 && player.Age <= 18, "New academy players must be aged 12-18.");
            IReadOnlyList<Player> repeated = AcademySeasonGenerator.GenerateCohort("validation_club", "valtorra", 1, 20, 7654);
            Require(repeated[0].Id == cohort[0].Id && repeated[0].FullName == cohort[0].FullName,
                "Academy generation must be deterministic for the same seed.");
            Require(cohort.Take(10).Any(player => player.PrimaryPosition == "Goalkeeper") &&
                    cohort.Skip(10).Any(player => player.PrimaryPosition == "Goalkeeper"),
                "Every generated annual cohort must add a goalkeeper to both U15 and U19 age groups.");
            IReadOnlyList<Player> initialAcademy = AcademySeasonGenerator.GenerateInitialCohort(
                "validation_initial_academy", "valtorra", 24, 7655);
            Require(initialAcademy.Count(player => player.Age <= 15) == 12 &&
                    initialAcademy.Count(player => player.Age >= 16) == 12 &&
                    initialAcademy.Take(12).Count(player => player.PrimaryPosition == "Goalkeeper") >= 2 &&
                    initialAcademy.Skip(12).Count(player => player.PrimaryPosition == "Goalkeeper") >= 2,
                "Initial academies must have balanced U15/U19 groups with at least one goalkeeper in each.");

            var squad = new ClubSquadSystem(new[]
            {
                CreateValidationPlayer("first_1", 25), CreateValidationPlayer("first_2", 26),
                CreateValidationPlayer("first_3", 27), CreateValidationPlayer("first_4", 28)
            }, true);
            squad.AddPlayer(ClubTeamType.BTeam, CreateValidationPlayer("b_player", 18));
            squad.AddPlayer(ClubTeamType.U19, CreateValidationPlayer("u19_player", 17));
            squad.AddPlayer(ClubTeamType.U15, CreateValidationPlayer("u15_player", 15));
            squad.MovePlayer("u15_player", ClubTeamType.U19);
            squad.MovePlayer("u15_player", ClubTeamType.U19);
            Require(squad.GetPlayers(ClubTeamType.U15).Count == 0 && squad.GetPlayers(ClubTeamType.U19).Count == 2,
                "Squad moves must be valid and moving to the same squad must be harmless.");
            IReadOnlyList<Player> valid = squad.SelectBTeamMatchSquad(new[] { "first_1", "first_2", "first_3", "b_player" });
            Require(valid.Count == 4, "A B-team match may include up to three first-team players.");

            var mixedLineupClub = new Club("mixed_b_lineup", "Mixed B Lineup", "valtorra",
                new[]
                {
                    CreateValidationPlayer("mixed_first_1", 25),
                    CreateValidationPlayer("mixed_first_2", 26),
                    CreateValidationPlayer("mixed_first_3", 27),
                    CreateValidationPlayer("mixed_first_4", 28)
                }, true);
            mixedLineupClub.Squads.AddPlayer(ClubTeamType.BTeam,
                new Player("mixed_b_0", "Mixed B Goalkeeper", 18, "Goalkeeper",
                    new PlayerAttributes(50, 50, 50, 50, 50, 50, 50)));
            for (int i = 1; i < 8; i++)
                mixedLineupClub.Squads.AddPlayer(ClubTeamType.BTeam,
                    CreateValidationPlayer("mixed_b_" + i, 18));
            var mixedLineup = new MatchLineup(mixedLineupClub, ClubTeamType.BTeam,
                mixedLineupClub.Squads.GetPlayers(ClubTeamType.BTeam).Select(player => player.Id)
                    .Take(8).Concat(mixedLineupClub.Squad.Take(3).Select(player => player.Id)));
            Require(mixedLineup.StartingEleven.Count == 11 &&
                    mixedLineup.StartingEleven.Count(player =>
                        mixedLineupClub.Squad.Any(first => first.Id == player.Id)) == 3,
                "B-team lineups must accept up to three eligible first-team players.");
            MatchSquadRecommendation bTeamRecommendation =
                MatchSquadAnalyzer.RecommendBTeam(mixedLineupClub, MatchFormation.Create433());
            MatchLineup recommendedBTeamLineup =
                MatchSquadAnalyzer.CreateLineup(mixedLineupClub, bTeamRecommendation);
            Require(bTeamRecommendation.Team == ClubTeamType.BTeam &&
                    recommendedBTeamLineup.StartingEleven.Count == 11 &&
                    recommendedBTeamLineup.StartingEleven.Count(player =>
                        mixedLineupClub.Squad.Any(first => first.Id == player.Id)) <= 3,
                "B-team squad recommendations must build valid mixed lineups without exceeding first-team eligibility.");

            var congestedBClub = new Club("congested_b_lineup", "Congested B Lineup", "valtorra",
                new[]
                {
                    CreateValidationPlayer("congested_first_1", 25),
                    CreateValidationPlayer("congested_first_2", 26),
                    CreateValidationPlayer("congested_first_3", 27),
                    CreateValidationPlayer("congested_first_4", 28)
                }, true);
            congestedBClub.Squads.AddPlayer(ClubTeamType.BTeam,
                new Player("congested_b_0", "Congested B Goalkeeper", 18, "Goalkeeper",
                    new PlayerAttributes(50, 50, 50, 50, 50, 50, 50)));
            for (int i = 1; i < 8; i++)
                congestedBClub.Squads.AddPlayer(ClubTeamType.BTeam,
                    CreateValidationPlayer("congested_b_" + i, 18));
            DateTime firstTeamMatchDate = new DateTime(2026, 8, 10);
            for (int i = 0; i < 3; i++)
                congestedBClub.Squad[i].Condition.ApplyMatch(
                    firstTeamMatchDate, 0, 70, 0, false, 0);
            congestedBClub.Squad[3].Condition.ApplyMatch(
                firstTeamMatchDate, 90, 85, 10, false, 0);
            MatchSquadRecommendation congestedBRecommendation =
                MatchSquadAnalyzer.RecommendBTeam(congestedBClub,
                    MatchFormation.Create433(), 9, new DateTime(2026, 8, 12));
            Require(congestedBRecommendation.PlayerSuitability.ContainsKey("congested_first_1") &&
                    congestedBRecommendation.PlayerSuitability.ContainsKey("congested_first_2") &&
                    congestedBRecommendation.PlayerSuitability.ContainsKey("congested_first_3") &&
                    !congestedBRecommendation.PlayerSuitability.ContainsKey("congested_first_4"),
                "B-team eligibility must use actual first-team minutes: unused substitutes remain eligible, while a player who played 90 minutes two days earlier is protected by the three-day cooldown.");

            bool mixedLineupFourthRejected = false;
            try
            {
                new MatchLineup(mixedLineupClub, ClubTeamType.BTeam,
                    mixedLineupClub.Squads.GetPlayers(ClubTeamType.BTeam).Take(7).Select(player => player.Id)
                        .Concat(mixedLineupClub.Squad.Select(player => player.Id)));
            }
            catch (InvalidOperationException) { mixedLineupFourthRejected = true; }
            Require(mixedLineupFourthRejected,
                "B-team lineups must reject more than three first-team players.");

            bool fourthRejected = false;
            try { squad.SelectBTeamMatchSquad(new[] { "first_1", "first_2", "first_3", "first_4" }); }
            catch (InvalidOperationException) { fourthRejected = true; }
            Require(fourthRejected, "A B-team match must reject more than three first-team players.");
            bool academyRejected = false;
            try { squad.SelectBTeamMatchSquad(new[] { "u19_player" }); }
            catch (InvalidOperationException) { academyRejected = true; }
            Require(academyRejected, "Academy players cannot be selected directly for B-team matches.");

            var locked = new ClubSquadSystem(new[] { CreateValidationPlayer("locked_first", 24) });
            bool lockedRejected = false;
            try { locked.AddPlayer(ClubTeamType.BTeam, CreateValidationPlayer("locked_b", 18)); }
            catch (InvalidOperationException) { lockedRejected = true; }
            Require(lockedRejected, "B-team registration must be blocked until the team is unlocked.");
            locked.CreateBTeam();
            locked.AddPlayer(ClubTeamType.BTeam, CreateValidationPlayer("unlocked_b", 18));

            GeneratedFootballWorld progressionWorld = FootballWorldGenerator.Generate(20261221);
            Club progressionClub = progressionWorld.Clubs["valtorra_t1_c01"];
            progressionClub.Squads.CreateBTeam();
            long payrollBeforeBTeam = progressionClub.Finances.WeeklyPlayerWages;
            int generatedBTeamPlayers = BTeamSquadGenerator.EnsureManagedSquad(
                progressionWorld, progressionClub, progressionWorld.Seed ^ 12345);
            Require(generatedBTeamPlayers == BTeamSquadGenerator.TargetSquadSize &&
                    progressionClub.Squads.GetPlayers(ClubTeamType.BTeam).Count == BTeamSquadGenerator.TargetSquadSize,
                "Activating a managed B-team must generate a complete independent reserve squad.");
            Require(progressionClub.Squads.GetPlayers(ClubTeamType.BTeam)
                    .All(player => progressionWorld.Players.ContainsKey(player.Id)) &&
                    progressionClub.Squads.GetPlayers(ClubTeamType.BTeam)
                    .All(player => player.Age >= 17 && player.Age <= 23),
                "Generated reserve players must be registered in the world and have the intended development age.");
            Require(progressionClub.Finances.WeeklyPlayerWages > payrollBeforeBTeam,
                "B-team player wages must be included in the club payroll.");
            Require(BTeamSquadGenerator.EnsureManagedSquad(
                    progressionWorld, progressionClub, progressionWorld.Seed ^ 12345) == 0,
                "Managed B-team generation must be idempotent.");
            GeneratedFootballWorld restoredBTeamWorld =
                FootballWorldSaveSnapshot.Capture(progressionWorld).RestoreWorld();
            Club restoredBTeamClub = restoredBTeamWorld.Clubs[progressionClub.Id];
            Require(restoredBTeamClub.Squads.IsBTeamUnlocked &&
                    restoredBTeamClub.Squads.GetPlayers(ClubTeamType.BTeam).Count ==
                        BTeamSquadGenerator.TargetSquadSize &&
                    restoredBTeamClub.Squads.GetPlayers(ClubTeamType.BTeam)
                        .All(player => restoredBTeamWorld.Players.ContainsKey(player.Id)),
                "Managed B-team activation, reserve players and player registry must survive world save/load.");

            for (int index = 2; index <= 4; index++)
            {
                Club reserveClub = progressionWorld.Clubs["valtorra_t1_c0" + index];
                reserveClub.Squads.CreateBTeam();
                BTeamSquadGenerator.EnsureManagedSquad(progressionWorld, reserveClub,
                    progressionWorld.Seed ^ (12345 + index));
            }
            var worldCompetitions = new WorldCompetitionManager(progressionWorld, 1);
            Require(worldCompetitions.BTeamCompetitions.LeagueCount == 10 &&
                    progressionWorld.World.Countries.All(country =>
                        worldCompetitions.BTeamCompetitions.Leagues.ContainsKey(country.Id + "_b1") &&
                        worldCompetitions.BTeamCompetitions.Leagues.ContainsKey(country.Id + "_b2")),
                "Every country must have two independent B-team divisions with dynamically seeded participants.");
            Club lateManagedBTeam = progressionWorld.World.Countries
                .Single(country => country.Id == "valtorra").Leagues.SelectMany(league => league.ClubIds)
                .Select(id => progressionWorld.Clubs[id]).Where(club => !club.Squads.IsBTeamUnlocked)
                .OrderBy(club => club.Squad.Average(player => player.OverallRating)).First();
            lateManagedBTeam.Squads.CreateBTeam();
            BTeamSquadGenerator.EnsureManagedSquad(progressionWorld, lateManagedBTeam,
                progressionWorld.Seed ^ 98765, new DateTime(2026, 8, 7));
            int seniorClubMatchesBeforeReserveSeason = progressionClub.CompetitionHistory.MatchesPlayed;
            worldCompetitions.BTeamCompetitions.PlayRound(1, new DateTime(2026, 8, 9), 771);
            Require(!string.IsNullOrWhiteSpace(lateManagedBTeam.BTeamLeagueId) &&
                    worldCompetitions.BTeamCompetitions.GetDivisionClubIds(lateManagedBTeam.BTeamLeagueId)
                        .Contains(lateManagedBTeam.Id),
                "A newly activated managed B-team must join the reserve divisions before the first round.");
            Require(worldCompetitions.BTeamCompetitions.Leagues.Values.All(league =>
                    league.Table.Standings.All(entry => entry.Played == 1)),
                "Every reserve division must play its own opening round after late managed-team enrollment.");
            Require(progressionClub.CompetitionHistory.MatchesPlayed == seniorClubMatchesBeforeReserveSeason,
                "B-team results must not inflate the senior club's first-team competition history.");
            WorldCompetitionSaveSnapshot reserveSnapshot =
                WorldCompetitionSaveSnapshot.Capture(worldCompetitions);
            WorldCompetitionManager restoredCompetitions = reserveSnapshot.Restore(progressionWorld);
            Require(restoredCompetitions.BTeamCompetitions.LeagueCount == 10 &&
                    restoredCompetitions.BTeamCompetitions.PlayedRounds.Contains(1) &&
                    restoredCompetitions.BTeamCompetitions.GetDivisionClubIds(lateManagedBTeam.BTeamLeagueId)
                        .Contains(lateManagedBTeam.Id),
                "B-team affiliation, opening results and standings must survive competition save/load.");
            while (progressionClub.Squads.GetPlayers(ClubTeamType.U19).Count < 25)
                progressionClub.Squads.AddPlayer(ClubTeamType.U19,
                    CreateValidationPlayer("u19_capacity_" + progressionClub.Squads.GetPlayers(ClubTeamType.U19).Count, 17));
            Player overageYouth = CreateValidationPlayer("u15_overflow_preservation", 15);
            progressionClub.Squads.AddPlayer(ClubTeamType.U15, overageYouth);
            PlayerDevelopmentEngine.AdvanceSeason(overageYouth, 0, 1);
            Require(overageYouth.Age == 16,
                "The academy capacity scenario must age the registered U15 player into the promotion bracket.");
            bool promoted = AcademyProgressionPolicy.Apply(
                progressionClub, overageYouth, ClubTeamType.U15);
            Require(promoted &&
                    !progressionClub.Squads.GetPlayers(ClubTeamType.U15).Any(player => player.Id == overageYouth.Id) &&
                    progressionClub.Squads.GetPlayers(ClubTeamType.U19).Count == 25 &&
                    !progressionClub.Squads.TryGetTeam(overageYouth.Id, out _),
                "An over-age U15 player must be released when the U19 squad is full instead of remaining in an invalid age group.");

            var fullSeniorClub = new Club("full_senior_academy", "Full Senior Academy FC", "valtorra",
                Enumerable.Range(0, 28).Select(index =>
                    CreateValidationPlayer("full_senior_first_" + index, 25)));
            for (int index = 0; index < 24; index++)
                fullSeniorClub.Squads.AddPlayer(ClubTeamType.U19,
                    CreateValidationPlayer("full_senior_u19_" + index, 17));
            Player overageSenior = CreateValidationPlayer("u19_overflow_release", 19);
            fullSeniorClub.Squads.AddPlayer(ClubTeamType.U19, overageSenior);
            PlayerDevelopmentEngine.AdvanceSeason(overageSenior, 0, 1);
            bool seniorProgressed = AcademyProgressionPolicy.Apply(
                fullSeniorClub, overageSenior, ClubTeamType.U19);
            Require(seniorProgressed &&
                    !fullSeniorClub.Squads.TryGetTeam(overageSenior.Id, out _) &&
                    fullSeniorClub.Squads.GetPlayers(ClubTeamType.U19).Count == 24 &&
                    fullSeniorClub.Squads.GetPlayers(ClubTeamType.FirstTeam).Count == 28,
                "An over-age U19 player must be released when both B-team and A-team destinations are unavailable.");

            // Career UI promotion must use the same squad rules and prefer the B-team
            // as a development bridge when it is available.
            Club academyBridgeClub = progressionWorld.Clubs.Values
                .Where(club => !club.Squads.IsBTeamUnlocked &&
                    club.Squads.GetPlayers(ClubTeamType.U19).Count < 25)
                .OrderBy(club => club.Id, StringComparer.Ordinal).First();
            academyBridgeClub.Squads.CreateBTeam();
            BTeamSquadGenerator.EnsureManagedSquad(progressionWorld, academyBridgeClub,
                progressionWorld.Seed ^ 67891);
            Player bridgeYouth = CreateValidationPlayer("academy_bridge_youth", 17);
            academyBridgeClub.Squads.AddPlayer(ClubTeamType.U19, bridgeYouth);
            var academyCareer = new CareerState("academy_bridge_ui_validation",
                academyBridgeClub.Id, new DateTime(2026, 8, 1));
            var academyCompetitions = new WorldCompetitionManager(progressionWorld, 1);
            var academyUi = new TactiqonCareerUiDataSource(progressionWorld,
                academyBridgeClub.Id, academyCompetitions, academyCareer);
            int bridgeBTeamCount = academyUi.BTeamPlayers.Count;
            Require(academyUi.HasBTeam && bridgeBTeamCount >= BTeamSquadGenerator.TargetSquadSize &&
                    academyUi.CanPromoteAcademyPlayer(bridgeYouth.Id) &&
                    academyUi.GetAcademyPromotionLabel(bridgeYouth.Id) == "Povýšit do B-týmu" &&
                    academyUi.PromoteAcademyPlayer(bridgeYouth.Id) &&
                    academyBridgeClub.Squads.GetPlayers(ClubTeamType.BTeam).Count == bridgeBTeamCount + 1 &&
                    academyBridgeClub.Squads.GetPlayers(ClubTeamType.BTeam)
                        .Any(player => player.Id == bridgeYouth.Id),
                "A U19 prospect must be promoted into an available B-team before the first team.");

            Club directPromotionClub = progressionWorld.Clubs.Values
                .Where(club => club.Id != academyBridgeClub.Id && !club.Squads.IsBTeamUnlocked &&
                    club.Squads.GetPlayers(ClubTeamType.U19).Count < 25 &&
                    club.Squads.GetPlayers(ClubTeamType.FirstTeam).Count < 28)
                .OrderBy(club => club.Id, StringComparer.Ordinal).First();
            Player directYouth = CreateValidationPlayer("academy_direct_youth", 17);
            Player u15Youth = CreateValidationPlayer("academy_u15_ui_youth", 15);
            directPromotionClub.Squads.AddPlayer(ClubTeamType.U19, directYouth);
            directPromotionClub.Squads.AddPlayer(ClubTeamType.U15, u15Youth);
            var directCareer = new CareerState("academy_direct_ui_validation",
                directPromotionClub.Id, new DateTime(2026, 8, 1));
            var directUi = new TactiqonCareerUiDataSource(progressionWorld,
                directPromotionClub.Id, academyCompetitions, directCareer);
            Require(!directUi.HasBTeam &&
                    directUi.GetAcademyPromotionLabel(directYouth.Id) == "Povýšit do A-týmu" &&
                    directUi.PromoteAcademyPlayer(directYouth.Id) &&
                    directPromotionClub.Squads.GetPlayers(ClubTeamType.FirstTeam)
                        .Any(player => player.Id == directYouth.Id) &&
                    directUi.GetAcademyPromotionLabel(u15Youth.Id) == "Povýšit do U19" &&
                    directUi.PromoteAcademyPlayer(u15Youth.Id) &&
                    directPromotionClub.Squads.GetPlayers(ClubTeamType.U19)
                        .Any(player => player.Id == u15Youth.Id),
                "Clubs without a B-team must support direct U19-to-first-team promotions and the U15-to-U19 pathway.");

            Club fallbackPromotionClub = progressionWorld.Clubs.Values
                .Where(club => club.Id != academyBridgeClub.Id &&
                    club.Id != directPromotionClub.Id && !club.Squads.IsBTeamUnlocked &&
                    club.Squads.GetPlayers(ClubTeamType.U19).Count < 25 &&
                    club.Squads.GetPlayers(ClubTeamType.FirstTeam).Count < 28)
                .OrderBy(club => club.Id, StringComparer.Ordinal).First();
            fallbackPromotionClub.Squads.CreateBTeam();
            for (int index = 0; index < 25; index++)
                fallbackPromotionClub.Squads.AddPlayer(ClubTeamType.BTeam,
                    CreateValidationPlayer("academy_full_b_" + index, 18));
            Player fallbackYouth = CreateValidationPlayer("academy_fallback_youth", 17);
            fallbackPromotionClub.Squads.AddPlayer(ClubTeamType.U19, fallbackYouth);
            var fallbackCareer = new CareerState("academy_fallback_ui_validation",
                fallbackPromotionClub.Id, new DateTime(2026, 8, 1));
            var fallbackUi = new TactiqonCareerUiDataSource(progressionWorld,
                fallbackPromotionClub.Id, academyCompetitions, fallbackCareer);
            Require(fallbackUi.GetAcademyPromotionLabel(fallbackYouth.Id) == "Povýšit do A-týmu" &&
                    fallbackUi.PromoteAcademyPlayer(fallbackYouth.Id) &&
                    fallbackPromotionClub.Squads.GetPlayers(ClubTeamType.FirstTeam)
                        .Any(player => player.Id == fallbackYouth.Id),
                "A full B-team must fall back to the first team when that squad has capacity.");
        }

        private static void ValidatePlayerDevelopment()
        {
            Player player = CreateValidationPlayer("development_test", 19);
            int initialDecisions = player.MentalAttributes.Decisions;
            int initialProfessionalism = player.MentalAttributes.Professionalism;
            int initialRiskTaking = player.Behavior.RiskTaking;
            int initialOffBallMovement = player.Behavior.OffBallMovement;
            PlayerDevelopmentReport report = PlayerDevelopmentEngine.AdvanceSeason(player, 2400, 90);
            Require(report.PreviousAge == 19 && report.NewAge == 20, "A player must age by one year after seasonal development.");
            Require(report.PreviousMentalAttributes != null && report.NewMentalAttributes != null &&
                    report.NewMentalAttributes.Decisions >= report.PreviousMentalAttributes.Decisions &&
                    report.NewMentalAttributes.Vision >= report.PreviousMentalAttributes.Vision &&
                    report.NewMentalAttributes.Professionalism == report.PreviousMentalAttributes.Professionalism,
                "Seasonal development reports must expose football intelligence growth while preserving stable personality traits.");
            Require(player.Attributes != null && player.DevelopmentProfile != null,
                "Every player must retain attributes and an individual development profile.");
            Require(player.DevelopmentProfile.TrainingFocus == PlayerTrainingFocus.Balanced,
                "New players must begin with a balanced individual training focus.");
            Player balancedSubskill = CreateValidationPlayer("subskill_focus_growth", 19);
            Player focusedSubskill = CreateValidationPlayer("subskill_focus_growth", 19);
            focusedSubskill.DevelopmentProfile.SetTrainingFocus(PlayerTrainingFocus.Finishing);
            PlayerDevelopmentEngine.AdvanceSeason(balancedSubskill, 0, 100, 7.2m, 25);
            PlayerDevelopmentEngine.AdvanceSeason(focusedSubskill, 0, 100, 7.2m, 25);
            Require(focusedSubskill.Attributes.Finishing > balancedSubskill.Attributes.Finishing &&
                    focusedSubskill.Attributes.LongShots >= balancedSubskill.Attributes.LongShots &&
                    focusedSubskill.Attributes.Penalties >= balancedSubskill.Attributes.Penalties,
                "A focused subskill such as finishing must grow faster than the same player's balanced-development counterpart without suppressing related skills.");
            string focusSensitiveId = null;
            for (int i = 0; i < 10000; i++)
            {
                Player candidate = CreateValidationPlayer("focus_growth_" + i, 19);
                int personality = (candidate.MentalAttributes.Professionalism - 50) / 10 +
                    (candidate.MentalAttributes.Determination - 50) / 20 +
                    (candidate.MentalAttributes.Discipline - 50) / 25;
                int baseGrowth = candidate.DevelopmentProfile.DevelopmentRate * 75 / 100 + 12 + personality;
                if (baseGrowth >= 50 && baseGrowth < 75 &&
                    candidate.DevelopmentProfile.PacePotential - candidate.Attributes.Pace > 12)
                { focusSensitiveId = candidate.Id; break; }
            }
            Require(focusSensitiveId != null,
                "Development validation must find a player whose pace growth responds to an individual focus.");
            Player balancedFocus = CreateValidationPlayer(focusSensitiveId, 19);
            Player paceFocus = CreateValidationPlayer(focusSensitiveId, 19);
            paceFocus.DevelopmentProfile.SetTrainingFocus(PlayerTrainingFocus.Pace);
            PlayerDevelopmentEngine.AdvanceSeason(balancedFocus, 0, 80);
            PlayerDevelopmentEngine.AdvanceSeason(paceFocus, 0, 80);
            Require(paceFocus.Attributes.Pace > balancedFocus.Attributes.Pace &&
                    paceFocus.Attributes.Shooting >= balancedFocus.Attributes.Shooting &&
                    paceFocus.Attributes.Passing >= balancedFocus.Attributes.Passing &&
                    paceFocus.Attributes.Technique >= balancedFocus.Attributes.Technique &&
                    paceFocus.Attributes.Defending >= balancedFocus.Attributes.Defending &&
                    paceFocus.Attributes.Physical >= balancedFocus.Attributes.Physical &&
                    paceFocus.Attributes.Stamina >= balancedFocus.Attributes.Stamina,
                "An individual focus must accelerate its selected attribute without suppressing the others.");

            Player balancedMentalFocus = CreateValidationPlayer("mental_focus_growth", 19);
            Player focusedMental = CreateValidationPlayer("mental_focus_growth", 19);
            focusedMental.DevelopmentProfile.SetTrainingFocus(PlayerTrainingFocus.Decisions);
            PlayerDevelopmentEngine.AdvanceSeason(balancedMentalFocus, 0, 100, 7.2m, 25);
            PlayerDevelopmentEngine.AdvanceSeason(focusedMental, 0, 100, 7.2m, 25);
            Require(focusedMental.MentalAttributes.Decisions > balancedMentalFocus.MentalAttributes.Decisions &&
                    focusedMental.MentalAttributes.Professionalism == balancedMentalFocus.MentalAttributes.Professionalism &&
                    focusedMental.MentalAttributes.Ambition == balancedMentalFocus.MentalAttributes.Ambition &&
                    focusedMental.MentalAttributes.Loyalty == balancedMentalFocus.MentalAttributes.Loyalty &&
                    focusedMental.MentalAttributes.Temperament == balancedMentalFocus.MentalAttributes.Temperament,
                "Mental training focus must accelerate a trainable football skill without altering stable personality traits.");

            Player lowMinutesMental = CreateValidationPlayer("minutes_sensitive_mental_growth", 19);
            Player highMinutesMental = CreateValidationPlayer("minutes_sensitive_mental_growth", 19);
            PlayerDevelopmentEngine.AdvanceSeason(lowMinutesMental, 300, 90, 0m, 0);
            PlayerDevelopmentEngine.AdvanceSeason(highMinutesMental, 2200, 90, 0m, 0);
            Require(highMinutesMental.MentalAttributes.Decisions > lowMinutesMental.MentalAttributes.Decisions &&
                    highMinutesMental.MentalAttributes.Vision > lowMinutesMental.MentalAttributes.Vision,
                "Mental development must reward actual match exposure: substantial playing minutes must improve learning beyond a low-minute season with the same appearances.");

            Player trackedPlayer = CreateValidationPlayer("development_history_validation", 19);
            var trackedClub = new Club("development_history_club", "Development History FC",
                "valtorra", new[] { trackedPlayer });
            int trackedOvrBefore = trackedPlayer.OverallRating;
            PlayerAttributes trackedAttributesBefore = trackedPlayer.Attributes;
            PlayerMentalAttributes trackedMentalBefore = trackedPlayer.MentalAttributes.Clone();
            ClubSeasonProcessor.Process(trackedClub, 1, 20261242);
            Require(trackedPlayer.DevelopmentHistory.Count == 1 &&
                    trackedPlayer.DevelopmentHistory[0].SeasonNumber == 1 &&
                    trackedPlayer.DevelopmentHistory[0].PreviousAge == 19 &&
                    trackedPlayer.DevelopmentHistory[0].NewAge == 20 &&
                    trackedPlayer.DevelopmentHistory[0].PreviousOverallRating == trackedOvrBefore &&
                    trackedPlayer.DevelopmentHistory[0].PreviousAttributes.Pace == trackedAttributesBefore.Pace &&
                    trackedPlayer.DevelopmentHistory[0].PreviousMentalAttributes.Decisions == trackedMentalBefore.Decisions,
                "A completed club season must create an accurate immutable player development-history entry.");
            Player trackedRestored = PlayerSaveSnapshot.FromJson(
                PlayerSaveSnapshot.Capture(trackedPlayer).ToJson()).RestorePlayer();
            PlayerSaveSnapshot legacyTimelineSnapshot = PlayerSaveSnapshot.Capture(trackedPlayer);
            legacyTimelineSnapshot.DevelopmentHistory[0].PreviousMentalAttributes = null;
            legacyTimelineSnapshot.DevelopmentHistory[0].NewMentalAttributes = null;
            Player legacyTimelinePlayer = PlayerSaveSnapshot.FromJson(
                legacyTimelineSnapshot.ToJson()).RestorePlayer();
            Require(legacyTimelinePlayer.DevelopmentHistory.Count == 1 &&
                    legacyTimelinePlayer.DevelopmentHistory[0].PreviousMentalAttributes == null &&
                    legacyTimelinePlayer.DevelopmentHistory[0].NewMentalAttributes == null,
                "Player saves containing older technical-only development history must remain loadable.");
            Require(trackedRestored.DevelopmentHistory.Count == 1 &&
                    trackedRestored.DevelopmentHistory[0].SeasonNumber == 1 &&
                    trackedRestored.DevelopmentHistory[0].PreviousOverallRating ==
                        trackedPlayer.DevelopmentHistory[0].PreviousOverallRating &&
                    trackedRestored.DevelopmentHistory[0].NewOverallRating ==
                        trackedPlayer.DevelopmentHistory[0].NewOverallRating &&
                    trackedRestored.DevelopmentHistory[0].TrainingFocus ==
                        trackedPlayer.DevelopmentHistory[0].TrainingFocus &&
                    trackedRestored.DevelopmentHistory[0].NewAttributes.Pace ==
                        trackedPlayer.DevelopmentHistory[0].NewAttributes.Pace &&
                    trackedRestored.DevelopmentHistory[0].NewMentalAttributes.Decisions ==
                        trackedPlayer.DevelopmentHistory[0].NewMentalAttributes.Decisions,
                "Player development history must preserve seasonal attribute and OVR changes through save/load.");

            GeneratedFootballWorld focusWorld = FootballWorldGenerator.Generate(20261241);
            Club managedFocusClub = focusWorld.Clubs["valtorra_t1_c01"];
            Player managedFocusPlayer = managedFocusClub.Squad[0];
            Player otherClubPlayer = focusWorld.Clubs["castelia_t1_c01"].Squad[0];
            var focusCareer = new CareerState("training_focus_ui_validation", managedFocusClub.Id,
                1, new DateTime(2026, 8, 1));
            var focusDataSource = new TactiqonCareerUiDataSource(focusWorld, managedFocusClub.Id,
                new WorldCompetitionManager(focusWorld, 1), focusCareer);
            int focusAutosaveSignals = 0;
            focusDataSource.CareerAdvanced += () => focusAutosaveSignals++;
            Require(focusDataSource.CanManagePlayerDevelopment(managedFocusPlayer.Id) &&
                    !focusDataSource.CanManagePlayerDevelopment(otherClubPlayer.Id) &&
                    focusDataSource.SetPlayerTrainingFocus(managedFocusPlayer.Id, PlayerTrainingFocus.Stamina) &&
                    managedFocusPlayer.DevelopmentProfile.TrainingFocus == PlayerTrainingFocus.Stamina &&
                    focusAutosaveSignals == 1 &&
                    !focusDataSource.SetPlayerTrainingFocus(otherClubPlayer.Id, PlayerTrainingFocus.Pace),
                "Career UI must allow focus changes only for the managed club's active squad and signal autosave exactly once.");
            Require(player.MentalAttributes != null && player.Behavior != null &&
                    player.MentalAttributes.Decisions >= 1 && player.MentalAttributes.Decisions <= 100 &&
                    player.Behavior.RiskTaking >= 1 && player.Behavior.RiskTaking <= 100,
                "Every player must have valid individual mental and on-pitch behaviour profiles.");
            Require(player.OverallRating >= 1 && player.OverallRating <= 100 &&
                    PlayerRatingCalculator.GetPositionRating(player, "Goalkeeper") >= 1 &&
                    PlayerRatingCalculator.GetPositionRating(player, "Striker") <= 100 &&
                    !string.IsNullOrWhiteSpace(player.PlayingStyle) &&
                    !string.IsNullOrWhiteSpace(player.PersonalityLabel),
                "Every player must expose a valid position-aware overall rating, playing style and personality summary.");
            Player positionalStriker = new Player("positional_identity_test", "Positional Striker",
                21, "Striker", new PlayerAttributes(50, 50, 50, 50, 50, 50, 50));
            Player positionalDefender = new Player("positional_identity_test", "Positional Defender",
                21, "Centre Back", new PlayerAttributes(50, 50, 50, 50, 50, 50, 50));
            Require(positionalStriker.Behavior.RunsInBehind > positionalDefender.Behavior.RunsInBehind &&
                    positionalDefender.Behavior.PositionalDiscipline > positionalStriker.Behavior.PositionalDiscipline,
                "Natural player behaviour must reflect the player's primary position instead of using identical generic tendencies.");
            Player mentalGrowth = CreateValidationPlayer("mental_growth_validation", 19);
            int decisionsBefore = mentalGrowth.MentalAttributes.Decisions;
            int visionBefore = mentalGrowth.MentalAttributes.Vision;
            int professionalismBefore = mentalGrowth.MentalAttributes.Professionalism;
            PlayerDevelopmentEngine.AdvanceSeason(mentalGrowth, 2400, 150, 8.0m, 30);
            Require(mentalGrowth.MentalAttributes.Decisions >= decisionsBefore &&
                    mentalGrowth.MentalAttributes.Vision >= visionBefore &&
                    mentalGrowth.MentalAttributes.Professionalism == professionalismBefore,
                "Football intelligence must develop through sustained training and match experience while core personality remains stable.");
            Player sameIdentity = CreateValidationPlayer("development_test", 19);
            Require(initialDecisions == sameIdentity.MentalAttributes.Decisions &&
                    initialProfessionalism == sameIdentity.MentalAttributes.Professionalism &&
                    initialRiskTaking == sameIdentity.Behavior.RiskTaking &&
                    initialOffBallMovement == sameIdentity.Behavior.OffBallMovement,
                "A player's mental and behaviour profiles must remain stable when reconstructed from a save.");

            Require(report.NewAttributes.Pace >= 1 && report.NewAttributes.Pace <= 100,
                "Development must preserve valid attribute ranges.");

            string formSensitiveId = null;
            for (int i = 0; i < 10000; i++)
            {
                string candidateId = "development_form_" + i;
                Player candidate = CreateValidationPlayer(candidateId, 19);
                int personalityGrowth = (candidate.MentalAttributes.Professionalism - 50) / 10 +
                    (candidate.MentalAttributes.Determination - 50) / 20 +
                    (candidate.MentalAttributes.Discipline - 50) / 25;
                int baseline = candidate.DevelopmentProfile.DevelopmentRate * 85 / 100 +
                    12 + personalityGrowth;
                if (baseline < 75 && baseline + 5 >= 75 &&
                    candidate.DevelopmentProfile.PacePotential - candidate.Attributes.Pace > 12)
                {
                    formSensitiveId = candidateId;
                    break;
                }
            }
            Require(formSensitiveId != null,
                "Development validation must find a player whose growth responds to sustained match form.");
            Player highForm = CreateValidationPlayer(formSensitiveId, 19);
            Player neutralForm = CreateValidationPlayer(formSensitiveId, 19);
            Player lowForm = CreateValidationPlayer(formSensitiveId, 19);
            Player shortForm = CreateValidationPlayer(formSensitiveId, 19);
            PlayerMatchContribution strongContribution = new PlayerMatchContribution(
                90, 0, 0, 0, 0, false, 8.0m);
            PlayerMatchContribution poorContribution = new PlayerMatchContribution(
                90, 0, 0, 0, 0, false, 5.0m);
            for (int match = 0; match < 6; match++)
            {
                highForm.CareerHistory.RecordMatch(1, strongContribution);
                neutralForm.CareerHistory.RecordMatch(1,
                    new PlayerMatchContribution(90, 0, 0, 0, 0, false, 6.0m));
                lowForm.CareerHistory.RecordMatch(1, poorContribution);
            }
            for (int match = 0; match < 4; match++)
                shortForm.CareerHistory.RecordMatch(1, strongContribution);
            PlayerDevelopmentEngine.AdvanceSeason(highForm, 0, 100,
                highForm.CareerHistory.TryGetSeason(1, out PlayerSeasonStatistics highStats) ? highStats.AverageRating : 0m,
                highStats.MatchesPlayed);
            PlayerDevelopmentEngine.AdvanceSeason(neutralForm, 0, 100,
                neutralForm.CareerHistory.TryGetSeason(1, out PlayerSeasonStatistics neutralStats) ? neutralStats.AverageRating : 0m,
                neutralStats.MatchesPlayed);
            PlayerDevelopmentEngine.AdvanceSeason(lowForm, 0, 100,
                lowForm.CareerHistory.TryGetSeason(1, out PlayerSeasonStatistics lowStats) ? lowStats.AverageRating : 0m,
                lowStats.MatchesPlayed);
            PlayerDevelopmentEngine.AdvanceSeason(shortForm, 0, 100, 8.0m, 4);
            Require(highForm.Attributes.Pace > neutralForm.Attributes.Pace &&
                    neutralForm.Attributes.Pace > lowForm.Attributes.Pace &&
                    shortForm.Attributes.Pace == neutralForm.Attributes.Pace,
                "Sustained high form must improve development, poor form must slow it, and fewer than five appearances must not over-weight a small sample.");

            Player lowExposure = CreateValidationPlayer("development_exposure_comparison", 19);
            Player highExposure = CreateValidationPlayer("development_exposure_comparison", 19);
            PlayerDevelopmentEngine.AdvanceSeason(lowExposure, 0, 20);
            PlayerDevelopmentEngine.AdvanceSeason(highExposure, 2400, 90);
            int lowGrowth = lowExposure.Attributes.Pace + lowExposure.Attributes.Shooting +
                lowExposure.Attributes.Passing + lowExposure.Attributes.Technique +
                lowExposure.Attributes.Defending + lowExposure.Attributes.Physical +
                lowExposure.Attributes.Stamina - 350;
            int highGrowth = highExposure.Attributes.Pace + highExposure.Attributes.Shooting +
                highExposure.Attributes.Passing + highExposure.Attributes.Technique +
                highExposure.Attributes.Defending + highExposure.Attributes.Physical +
                highExposure.Attributes.Stamina - 350;
            Require(highGrowth > lowGrowth,
                "High-quality training and meaningful match exposure must produce more development than minimal training without match minutes.");

            string focusPlayerId = null;
            for (int i = 0; i < 10000; i++)
            {
                string candidateId = "position_focus_" + i;
                Player candidate = CreateValidationPlayer(candidateId, 19);
                if (candidate.DevelopmentProfile.DevelopmentRate <= 85 &&
                    candidate.DevelopmentProfile.ShootingPotential >= 63 &&
                    candidate.DevelopmentProfile.PassingPotential >= 63)
                {
                    focusPlayerId = candidateId;
                    break;
                }
            }
            Require(focusPlayerId != null,
                "Development validation must find a stable profile for positional training comparisons.");
            Player strikerFocus = new Player(focusPlayerId, "Position Focus Striker", 19, "Striker",
                new PlayerAttributes(50, 50, 50, 50, 50, 50, 50));
            Player midfielderFocus = new Player(focusPlayerId, "Position Focus Midfielder", 19, "Central Midfielder",
                new PlayerAttributes(50, 50, 50, 50, 50, 50, 50));
            PlayerDevelopmentEngine.AdvanceSeason(strikerFocus, 0, 20);
            PlayerDevelopmentEngine.AdvanceSeason(midfielderFocus, 0, 20);
            Require(strikerFocus.Attributes.Shooting > midfielderFocus.Attributes.Shooting &&
                    midfielderFocus.Attributes.Passing > strikerFocus.Attributes.Passing,
                "Position-specific coaching emphasis must favour relevant attributes without changing the player's potential profile.");

            GeneratedFootballWorld coachingWorld = FootballWorldGenerator.Generate(20261213);
            Club coachingClub = coachingWorld.Clubs["valtorra_t1_c01"];
            foreach (StaffRole role in new[] { StaffRole.HeadCoach, StaffRole.AssistantCoach,
                StaffRole.FitnessCoach, StaffRole.GoalkeepingCoach })
            {
                foreach (ClubStaffMember existing in coachingClub.Staff.Members
                    .Where(member => member.Role == role).ToList())
                    coachingClub.Staff.Fire(existing.Id, coachingClub.Finances);
            }
            Player coachingStriker = CreateValidationPlayer("coaching_experience_striker", 24);
            Player coachingGoalkeeper = new Player("coaching_experience_keeper",
                "Coaching Experience Keeper", 24, "Goalkeeper",
                new PlayerAttributes(50, 50, 50, 50, 50, 50, 50));
            int noCoachBonus = ClubSeasonProcessor.CalculateTrainingBonus(coachingClub, coachingStriker);
            coachingClub.Staff.Hire(new ClubStaffMember("experienced_head_coach",
                "Experienced Head Coach", StaffRole.HeadCoach, 50, 20, 0), coachingClub.Finances);
            int experiencedCoachBonus = ClubSeasonProcessor.CalculateTrainingBonus(coachingClub, coachingStriker);
            coachingClub.Staff.Hire(new ClubStaffMember("experienced_goalkeeping_coach",
                "Experienced Goalkeeping Coach", StaffRole.GoalkeepingCoach, 50, 20, 0),
                coachingClub.Finances);
            int goalkeeperCoachingBonus = ClubSeasonProcessor.CalculateTrainingBonus(coachingClub, coachingGoalkeeper);
            int effectiveGoalkeeperTraining = ClubSeasonProcessor.CalculateEffectiveTrainingQuality(
                100, coachingClub, coachingGoalkeeper);
            Require(effectiveGoalkeeperTraining == 100 + goalkeeperCoachingBonus &&
                    effectiveGoalkeeperTraining > 100 && effectiveGoalkeeperTraining <= 150,
                "Coaching bonuses must stack on top of full base training quality instead of being clipped at 100.");
            Require(noCoachBonus == 0 && experiencedCoachBonus > noCoachBonus &&
                    goalkeeperCoachingBonus > experiencedCoachBonus,
                "Coaching experience must improve seasonal development, with specialist goalkeeper coaching adding a position-specific benefit.");

            Player seniorProspect = CreateValidationPlayer("youth_coach_senior", 19);
            Player academyProspect = CreateValidationPlayer("youth_coach_academy", 17);
            var youthStaffClub = new Club("youth_coach_validation", "Youth Coach Validation",
                "valtorra", new[] { seniorProspect });
            youthStaffClub.Squads.AddPlayer(ClubTeamType.U19, academyProspect);
            int seniorTrainingBefore = ClubSeasonProcessor.CalculateTrainingBonus(
                youthStaffClub, seniorProspect);
            int academyTrainingBefore = ClubSeasonProcessor.CalculateTrainingBonus(
                youthStaffClub, academyProspect);
            youthStaffClub.Staff.Hire(new ClubStaffMember("academy_specialist_validation",
                "Academy Specialist", StaffRole.YouthCoach, 90, 12, 0), youthStaffClub.Finances);
            int seniorTrainingAfter = ClubSeasonProcessor.CalculateTrainingBonus(
                youthStaffClub, seniorProspect);
            int academyTrainingAfter = ClubSeasonProcessor.CalculateTrainingBonus(
                youthStaffClub, academyProspect);
            Require(seniorTrainingAfter == seniorTrainingBefore &&
                    academyTrainingAfter > academyTrainingBefore &&
                    academyTrainingAfter - academyTrainingBefore == 12 &&
                    ClubSeasonProcessor.CalculateYouthCoachBonus(youthStaffClub, seniorProspect) == 0 &&
                    ClubSeasonProcessor.CalculateYouthCoachBonus(youthStaffClub, academyProspect) == 12,
                "Youth coaches must improve only registered U15/U19 training and must not affect senior players.");

            Player lowResistance = null;
            Player highResistance = null;
            for (int i = 0; i < 10000 && (lowResistance == null || highResistance == null); i++)
            {
                Player candidate = CreateValidationPlayer("decline_profile_" + i, 39);
                if (candidate.DevelopmentProfile.DeclineResistance <= 75 && lowResistance == null)
                    lowResistance = candidate;
                if (candidate.DevelopmentProfile.DeclineResistance >= 125 && highResistance == null)
                    highResistance = candidate;
            }
            Require(lowResistance != null && highResistance != null,
                "Development validation must find both low- and high-decline-resistance player profiles.");

            int lowResistanceBefore = lowResistance.Attributes.Pace + lowResistance.Attributes.Shooting +
                lowResistance.Attributes.Passing + lowResistance.Attributes.Technique +
                lowResistance.Attributes.Defending + lowResistance.Attributes.Physical +
                lowResistance.Attributes.Stamina;
            int highResistanceBefore = highResistance.Attributes.Pace + highResistance.Attributes.Shooting +
                highResistance.Attributes.Passing + highResistance.Attributes.Technique +
                highResistance.Attributes.Defending + highResistance.Attributes.Physical +
                highResistance.Attributes.Stamina;
            PlayerDevelopmentEngine.AdvanceSeason(lowResistance, 1800, 60);
            PlayerDevelopmentEngine.AdvanceSeason(highResistance, 1800, 60);
            int lowResistanceLoss = lowResistanceBefore - (lowResistance.Attributes.Pace +
                lowResistance.Attributes.Shooting + lowResistance.Attributes.Passing +
                lowResistance.Attributes.Technique + lowResistance.Attributes.Defending +
                lowResistance.Attributes.Physical + lowResistance.Attributes.Stamina);
            int highResistanceLoss = highResistanceBefore - (highResistance.Attributes.Pace +
                highResistance.Attributes.Shooting + highResistance.Attributes.Passing +
                highResistance.Attributes.Technique + highResistance.Attributes.Defending +
                highResistance.Attributes.Physical + highResistance.Attributes.Stamina);
            Require(lowResistanceLoss >= highResistanceLoss && lowResistanceLoss <= 14,
                "Age-related decline must respect individual resistance without causing extreme single-season attribute losses.");

            Player ageingProfile = null;
            for (int i = 0; i < 10000; i++)
            {
                Player candidate = CreateValidationPlayer("ageing_attribute_profile_" + i, 39);
                if (candidate.DevelopmentProfile.DeclineResistance <= 75 &&
                    candidate.DevelopmentProfile.PeakAge <= 27)
                {
                    ageingProfile = candidate;
                    break;
                }
            }
            Require(ageingProfile != null,
                "Development validation must find a veteran profile with meaningful age-related decline.");
            int paceBeforeAgeing = ageingProfile.Attributes.Pace;
            int techniqueBeforeAgeing = ageingProfile.Attributes.Technique;
            PlayerDevelopmentEngine.AdvanceSeason(ageingProfile, 1800, 60);
            int paceLoss = paceBeforeAgeing - ageingProfile.Attributes.Pace;
            int techniqueLoss = techniqueBeforeAgeing - ageingProfile.Attributes.Technique;
            Require(paceLoss > techniqueLoss,
                "Veteran ageing must affect physical pace more strongly than retained technical ability.");

            Player veteranRegular = CreateValidationPlayer("retirement_form_comparison", 38);
            Player veteranFringe = CreateValidationPlayer("retirement_form_comparison", 38);
            for (int match = 0; match < 25; match++)
            {
                veteranRegular.CareerHistory.RecordMatch(2027,
                    new PlayerMatchContribution(90, 0, 0, 0, 0, false, 8.0m));
                veteranFringe.CareerHistory.RecordMatch(2027,
                    new PlayerMatchContribution(10, 0, 0, 0, 0, false, 5.5m));
            }
            int regularRetirementChance = PlayerRetirementEngine.CalculateRetirementChance(veteranRegular, 2027);
            int fringeRetirementChance = PlayerRetirementEngine.CalculateRetirementChance(veteranFringe, 2027);
            Require(regularRetirementChance < fringeRetirementChance,
                "Veterans who remain regular high-performing players must be less likely to retire than fringe players.");
        }

        private static void ValidateScoutingExperience()
        {
            GeneratedFootballWorld world = FootballWorldGenerator.Generate(20261220);
            Club club = world.Clubs["valtorra_t1_c01"];
            Player target = club.Squads.GetAllPlayers().First();
            for (int i = 0; i < 12; i++)
                target.CareerHistory.RecordMatch(1,
                    new PlayerMatchContribution(90, i % 3 == 0 ? 1 : 0, i % 4 == 0 ? 1 : 0,
                        0, 0, false, 6.0m + (i % 5) * 0.5m, 0,
                        3 + i, 1 + (i % 2), 2 + i % 4));
            var juniorScout = new ClubStaffMember("junior_scout_validation",
                "Junior Scout", StaffRole.Scout, 70, 0, 1000);
            var veteranScout = new ClubStaffMember("veteran_scout_validation",
                "Veteran Scout", StaffRole.Scout, 70, 20, 1000);
            club.Staff.Hire(juniorScout, club.Finances);
            club.Staff.Hire(veteranScout, club.Finances);

            ScoutingReport juniorReport = club.Scouting.Scout(target, juniorScout,
                new DateTime(2026, 12, 12));
            ScoutingReport veteranReport = club.Scouting.Scout(target, veteranScout,
                new DateTime(2026, 12, 13));
            int juniorRange = juniorReport.EstimatedAbilityMax - juniorReport.EstimatedAbilityMin;
            int veteranRange = veteranReport.EstimatedAbilityMax - veteranReport.EstimatedAbilityMin;
            Require(veteranRange < juniorRange,
                "An experienced scout must produce a more precise ability estimate than an equally skilled novice.");
            Require(veteranReport.ScoutQuality == juniorReport.ScoutQuality &&
                    veteranReport.ScoutId == veteranScout.Id,
                "Scouting accuracy must reward experience without changing the scout's recorded quality or identity.");
            Require(veteranReport.CareerAppearances == target.CareerHistory.MatchesPlayed &&
                    veteranReport.CareerGoals == target.CareerHistory.Goals &&
                    veteranReport.CareerAssists == target.CareerHistory.Assists &&
                    veteranReport.CareerShots == target.CareerHistory.Shots &&
                    veteranReport.CareerKeyPasses == target.CareerHistory.KeyPasses &&
                    veteranReport.CareerTackles == target.CareerHistory.Tackles &&
                    veteranReport.CareerAverageRating == target.CareerHistory.AverageRating &&
                    veteranReport.RecentFormRating == target.CareerHistory.RecentFormRating &&
                    veteranReport.RecentFormMatchCount == 5,
                "Scouting reports must preserve the player's real career production and recent form at the report date.");
            long valueAtReportDate = TransferMarket.EstimateScoutedMarketValue(target,
                veteranReport, new DateTime(2026, 12, 13));
            target.CareerHistory.RecordMatch(1,
                new PlayerMatchContribution(90, 0, 0, 0, 0, false, 1.0m, 0, 0, 0, 0));
            long valueFromHistoricalReport = TransferMarket.EstimateScoutedMarketValue(target,
                veteranReport, new DateTime(2026, 12, 13));
            Require(valueAtReportDate == valueFromHistoricalReport,
                "A scouting-based transfer valuation must use the performance evidence captured in the report, not newer career statistics.");
            ScoutingReport refreshedReport = club.Scouting.Scout(target, veteranScout,
                new DateTime(2026, 12, 14));
            long refreshedScoutedValue = TransferMarket.EstimateScoutedMarketValue(target,
                refreshedReport, new DateTime(2026, 12, 14));
            Require(refreshedReport.RecentFormRating < veteranReport.RecentFormRating &&
                    refreshedScoutedValue < valueAtReportDate,
                "A refreshed scouting report with sharply declining recent form must reduce the performance-based transfer valuation.");

            DateTime reportDate = veteranReport.ReportDate;
            int freshAbilityWidth = veteranReport.EstimatedAbilityMax - veteranReport.EstimatedAbilityMin;
            int freshDevelopmentWidth = veteranReport.EstimatedDevelopmentMax - veteranReport.EstimatedDevelopmentMin;
            Require(veteranReport.GetAgeUncertainty(reportDate.AddDays(29)) == 0 &&
                    veteranReport.GetAgeUncertainty(reportDate.AddDays(30)) == 1 &&
                    veteranReport.GetCurrentEstimatedAbilityMin(reportDate.AddDays(30)) ==
                        Math.Max(1, veteranReport.EstimatedAbilityMin - 1) &&
                    veteranReport.GetCurrentEstimatedAbilityMax(reportDate.AddDays(30)) ==
                        Math.Min(100, veteranReport.EstimatedAbilityMax + 1) &&
                    veteranReport.GetCurrentEstimatedDevelopmentMin(reportDate.AddDays(30)) ==
                        Math.Max(1, veteranReport.EstimatedDevelopmentMin - 1) &&
                    veteranReport.GetCurrentEstimatedDevelopmentMax(reportDate.AddDays(30)) ==
                        Math.Min(100, veteranReport.EstimatedDevelopmentMax + 1),
                "A scouting report must widen its current ability and development ranges by one point after each 30 days.");

            Require(veteranReport.GetAgeUncertainty(reportDate.AddDays(900)) == 20 &&
                    veteranReport.GetCurrentEstimatedAbilityMin(reportDate.AddDays(900)) >= 1 &&
                    veteranReport.GetCurrentEstimatedAbilityMax(reportDate.AddDays(900)) <= 100 &&
                    veteranReport.GetCurrentEstimatedDevelopmentMin(reportDate.AddDays(900)) >= 1 &&
                    veteranReport.GetCurrentEstimatedDevelopmentMax(reportDate.AddDays(900)) <= 100 &&
                    veteranReport.GetCurrentEstimatedAbilityMax(reportDate.AddDays(900)) -
                        veteranReport.GetCurrentEstimatedAbilityMin(reportDate.AddDays(900)) >= freshAbilityWidth &&
                    veteranReport.GetCurrentEstimatedDevelopmentMax(reportDate.AddDays(900)) -
                        veteranReport.GetCurrentEstimatedDevelopmentMin(reportDate.AddDays(900)) >= freshDevelopmentWidth,
                "Old scouting reports must become less precise over time while keeping estimates inside valid attribute bounds.");

            bool rejectedEarlierValuation = false;
            try { veteranReport.GetCurrentEstimatedAbilityMin(reportDate.AddDays(-1)); }
            catch (ArgumentException) { rejectedEarlierValuation = true; }
            Require(rejectedEarlierValuation,
                "A scouting report must not be evaluated at a date before it was created.");

            Require(typeof(ScoutingReport).GetProperty("ScoutObservedAbility",
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance) == null &&
                    typeof(ScoutingReport).GetProperty("ScoutObservedPotential",
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance) == null,
                "Exact scouting observations must remain hidden from the public gameplay-facing report API.");
        }

        private static void ValidateSquadExpectations()
        {
            var keyPlayer = CreateValidationPlayer("expectation_key", 27);
            var rotationPlayer = CreateValidationPlayer("expectation_rotation", 24);
            var prospect = CreateValidationPlayer("expectation_prospect", 18);
            var club = new Club("expectation_club", "Expectations FC", "valtorra",
                new[] { keyPlayer, rotationPlayer });
            club.Squads.AddPlayer(ClubTeamType.U19, prospect);

            PlayerSquadExpectationAssessment keyAssessment =
                PlayerSquadExpectationEngine.Evaluate(club, keyPlayer, ClubTeamType.FirstTeam, 1);
            Require(keyAssessment.Role == PlayerSquadRole.KeyPlayer &&
                keyAssessment.ExpectedSeasonMinutes == 2400 &&
                keyAssessment.MoraleAdjustment < 0,
                "A key first-team player with no recorded minutes must be frustrated by insufficient use.");

            PlayerSquadExpectationAssessment prospectAssessment =
                PlayerSquadExpectationEngine.Evaluate(club, prospect, ClubTeamType.U19, 1);
            Require(prospectAssessment.Role == PlayerSquadRole.Prospect &&
                prospectAssessment.MoraleAdjustment == 0,
                "A youth prospect must not be penalized for limited senior match exposure.");

            for (int appearance = 0; appearance < 14; appearance++)
                keyPlayer.CareerHistory.RecordMatch(1,
                    new PlayerMatchContribution(90, 0, 0, 0, 0, false, 7.0m));
            PlayerSquadExpectationAssessment involvedAssessment =
                PlayerSquadExpectationEngine.Evaluate(club, keyPlayer, ClubTeamType.FirstTeam, 1);
            Require(involvedAssessment.ActualSeasonMinutes == 1260 &&
                involvedAssessment.MoraleAdjustment > keyAssessment.MoraleAdjustment,
                "A player's morale assessment must improve as recorded minutes approach the expected role.");

            bool rejectedInvalidSeason = false;
            try
            {
                PlayerSquadExpectationEngine.Evaluate(club, keyPlayer,
                    ClubTeamType.FirstTeam, 0);
            }
            catch (ArgumentOutOfRangeException) { rejectedInvalidSeason = true; }
            Require(rejectedInvalidSeason,
                "Squad-expectation reviews must reject invalid season numbers.");
        }

        private static void ValidateSeasonalProgression()
        {
            var academyPlayer = CreateValidationPlayer("u15_turns_16", 15);
            var club = new Club("progression_club", "Progression FC", "valtorra",
                new[] { CreateValidationPlayer("progression_first", 25) });
            club.Squads.AddPlayer(ClubTeamType.U15, academyPlayer);
            ClubSeasonReport report = ClubSeasonProcessor.Process(club, 1, 1122);
            Require(club.Squads.GetPlayers(ClubTeamType.U19).Any(player => player.Id == academyPlayer.Id),
                "A player turning 16 must move from U15 to U19.");
            Require(report.PlayersPromoted >= 1, "The season report must count academy promotions.");
            Require(report.NewAcademyPlayers.Count == 6 &&
                    report.NewAcademyPlayers.All(player =>
                        club.Squads.GetAllPlayers().Any(registered => registered.Id == player.Id) &&
                        player.Age >= 12 && player.Age <= 18),
                "The seasonal academy intake must register all six generated youth players in an eligible age group.");
            Require(report.PlayerExpectations.Count == report.PlayersDeveloped &&
                    report.PlayersSatisfiedWithPlayingTime + report.PlayersFrustratedWithPlayingTime <=
                    report.PlayerExpectations.Count,
                "The season report must retain each developed player's squad expectation assessment.");

            string minutesSensitiveId = null;
            for (int i = 0; i < 10000; i++)
            {
                string candidateId = "academy_minutes_" + i;
                Player candidate = CreateValidationPlayer(candidateId, 15);
                int rate = candidate.DevelopmentProfile.DevelopmentRate;
                int personalityGrowth = (candidate.MentalAttributes.Professionalism - 50) / 10 +
                    (candidate.MentalAttributes.Determination - 50) / 20 +
                    (candidate.MentalAttributes.Discipline - 50) / 25;
                int lowExposureGrowth = rate * 73 / 100 + 12 + personalityGrowth + 1;
                int highExposureGrowth = rate * 81 / 100 + 12 + personalityGrowth + 1;
                if (lowExposureGrowth < 75 && highExposureGrowth >= 75 &&
                    candidate.DevelopmentProfile.PacePotential - candidate.Attributes.Pace > 12)
                {
                    minutesSensitiveId = candidateId;
                    break;
                }
            }
            Require(minutesSensitiveId != null,
                "Development validation must find a youth profile sensitive to match exposure.");
            Player lowMinutesYouth = CreateValidationPlayer(minutesSensitiveId, 15);
            Player highMinutesYouth = CreateValidationPlayer(minutesSensitiveId, 15);
            lowMinutesYouth.CareerHistory.RecordMatch(1,
                new PlayerMatchContribution(90, 0, 0, 0, 0, false, 7.0m));
            for (int appearance = 0; appearance < 4; appearance++)
                highMinutesYouth.CareerHistory.RecordMatch(1,
                    new PlayerMatchContribution(90, 0, 0, 0, 0, false, 7.0m));
            var lowMinutesClub = new Club("low_minutes_club", "Low Minutes FC", "valtorra",
                new[] { CreateValidationPlayer("low_minutes_first", 25) });
            var highMinutesClub = new Club("high_minutes_club", "High Minutes FC", "valtorra",
                new[] { CreateValidationPlayer("high_minutes_first", 25) });
            lowMinutesClub.Squads.AddPlayer(ClubTeamType.U15, lowMinutesYouth);
            highMinutesClub.Squads.AddPlayer(ClubTeamType.U15, highMinutesYouth);
            ClubSeasonProcessor.Process(lowMinutesClub, 1, 1125);
            ClubSeasonProcessor.Process(highMinutesClub, 1, 1125);
            Require(lowMinutesYouth.Attributes.Pace < highMinutesYouth.Attributes.Pace,
                "Academy development must use recorded match minutes instead of a fixed youth exposure estimate.");

            string moraleSensitiveId = null;
            for (int i = 0; i < 10000; i++)
            {
                string candidateId = "academy_morale_" + i;
                Player candidate = CreateValidationPlayer(candidateId, 15);
                int personality = (candidate.MentalAttributes.Professionalism - 50) / 10 +
                    (candidate.MentalAttributes.Determination - 50) / 20 +
                    (candidate.MentalAttributes.Discipline - 50) / 25;
                int lowMoraleGrowth = candidate.DevelopmentProfile.DevelopmentRate * 85 / 100 +
                    12 + personality - 5;
                int highMoraleGrowth = candidate.DevelopmentProfile.DevelopmentRate * 85 / 100 +
                    12 + personality + 5;
                if (lowMoraleGrowth < 75 && highMoraleGrowth >= 75 &&
                    candidate.DevelopmentProfile.PacePotential - candidate.Attributes.Pace > 12)
                {
                    moraleSensitiveId = candidateId;
                    break;
                }
            }
            Require(moraleSensitiveId != null,
                "Development validation must find a youth profile whose growth responds to morale.");
            Player lowMoraleYouth = CreateValidationPlayer(moraleSensitiveId, 15);
            Player highMoraleYouth = CreateValidationPlayer(moraleSensitiveId, 15);
            lowMoraleYouth.Condition.AdjustMorale(-60);
            highMoraleYouth.Condition.AdjustMorale(40);
            PlayerDevelopmentEngine.AdvanceSeason(lowMoraleYouth, 0, 100);
            PlayerDevelopmentEngine.AdvanceSeason(highMoraleYouth, 0, 100);
            Require(lowMoraleYouth.Attributes.Pace < highMoraleYouth.Attributes.Pace,
                "High player morale must support seasonal development more effectively than low morale.");

            string seniorMinutesSensitiveId = null;
            for (int i = 0; i < 10000; i++)
            {
                string candidateId = "senior_minutes_" + i;
                Player candidate = CreateValidationPlayer(candidateId, 25);
                int rate = candidate.DevelopmentProfile.DevelopmentRate;
                // The engine applies its late-peak adjustment only within two years
                // of the individual player's peak age.
                int ageAdjustment = 25 >= candidate.DevelopmentProfile.PeakAge - 2 ? 10 : 0;
                int personalityGrowth = (candidate.MentalAttributes.Professionalism - 50) / 10 +
                    (candidate.MentalAttributes.Determination - 50) / 20 +
                    (candidate.MentalAttributes.Discipline - 50) / 25;
                int lowExposureGrowth = rate * 71 / 100 - ageAdjustment + personalityGrowth + 1;
                int highExposureGrowth = rate * 119 / 100 - ageAdjustment + personalityGrowth + 1;
                if (candidate.DevelopmentProfile.PeakAge > 25 &&
                    lowExposureGrowth < 75 && highExposureGrowth >= 75 &&
                    candidate.DevelopmentProfile.PacePotential - candidate.Attributes.Pace > 12)
                {
                    seniorMinutesSensitiveId = candidateId;
                    break;
                }
            }
            Require(seniorMinutesSensitiveId != null,
                "Development validation must find a senior profile sensitive to match exposure.");
            Player lowMinutesSenior = CreateValidationPlayer(seniorMinutesSensitiveId, 25);
            Player highMinutesSenior = CreateValidationPlayer(seniorMinutesSensitiveId, 25);
            lowMinutesSenior.CareerHistory.RecordMatch(1,
                new PlayerMatchContribution(90, 0, 0, 0, 0, false, 7.0m));
            for (int appearance = 0; appearance < 20; appearance++)
                highMinutesSenior.CareerHistory.RecordMatch(1,
                    new PlayerMatchContribution(90, 0, 0, 0, 0, false, 7.0m));
            var lowMinutesSeniorClub = new Club("low_minutes_senior_club",
                "Low Minutes Senior FC", "valtorra", new[] { lowMinutesSenior });
            var highMinutesSeniorClub = new Club("high_minutes_senior_club",
                "High Minutes Senior FC", "valtorra", new[] { highMinutesSenior });
            ClubSeasonProcessor.Process(lowMinutesSeniorClub, 1, 1126);
            ClubSeasonProcessor.Process(highMinutesSeniorClub, 1, 1126);
            Require(lowMinutesSenior.Attributes.Pace < highMinutesSenior.Attributes.Pace,
                "Senior player development must use actual season appearances and minutes.");

            var seniorYouth = CreateValidationPlayer("u19_turns_20", 19);
            var clubWithSpace = new Club("promotion_club", "Promotion FC", "valtorra",
                new[] { CreateValidationPlayer("promotion_first", 25) });
            clubWithSpace.Squads.AddPlayer(ClubTeamType.U19, seniorYouth);
            ClubSeasonProcessor.Process(clubWithSpace, 1, 1123);
            Require(clubWithSpace.Squads.GetPlayers(ClubTeamType.FirstTeam).Any(player => player.Id == seniorYouth.Id),
                "A player turning 20 must be promoted to the A-team when there is room.");

            var veteran = CreateValidationPlayer("veteran_44", 44);
            var veteranClub = new Club("veteran_club", "Veteran FC", "valtorra", new[] { veteran });
            ClubSeasonReport veteranReport = ClubSeasonProcessor.Process(veteranClub, 1, 1124);
            Require(veteranReport.RetiredPlayers.Any(player => player.Id == veteran.Id) && !veteran.IsActive,
                "A player reaching 45 must retire and leave the active squad.");
        }

        private static void ValidateWholeWorldSeason()
        {
            GeneratedFootballWorld world = FootballWorldGenerator.Generate(20261211);
            Player trackedPlayer = world.Clubs.Values.OrderBy(club => club.Id, StringComparer.Ordinal)
                .SelectMany(club => club.Squads.GetAllPlayers())
                .First(player => player.Age >= 20 && player.Age <= 30);
            trackedPlayer.CareerHistory.RecordMatch(1,
                new PlayerMatchContribution(90, 1, 1, 0, 0, false, 8.1m));
            Player freeAgent = CreateValidationPlayer("world_season_free_agent", 24);
            world.RegisterAcademyPlayer(freeAgent);
            world.RegisterFreeAgent(freeAgent);
            int freeAgentAgeBefore = freeAgent.Age;
            Player retiringFreeAgent = CreateValidationPlayer("world_season_retiring_free_agent", 44);
            world.RegisterAcademyPlayer(retiringFreeAgent);
            world.RegisterFreeAgent(retiringFreeAgent);
            var processor = new WorldSeasonProcessor();
            WorldSeasonReport report = processor.ProcessSeason(world, 1, 9001);
            Require(report.ClubsProcessed == 340, "A world season must process all 340 clubs.");
            Require(report.PlayersDeveloped == 16662 && report.FreeAgentsProcessed == 2 &&
                    freeAgent.Age == freeAgentAgeBefore + 1 && world.FreeAgents.ContainsKey(freeAgent.Id) &&
                    !world.FreeAgents.ContainsKey(retiringFreeAgent.Id) &&
                    world.RetiredPlayers.ContainsKey(retiringFreeAgent.Id) && !retiringFreeAgent.IsActive,
                "Free agents must age once per season and retire into the archive when reaching the career limit.");
            Require(report.NewAcademyPlayers == 2040, "Each of the 340 clubs must receive six new youth players.");
            Require(world.PlayerCount == 18702 && world.RetiredPlayerCount == report.PlayersRetired &&
                    world.ActivePlayerCount == 18702 - report.PlayersRetired,
                "Active, retired and newly generated players must all remain accounted for in the world.");
            Require(world.FreeAgents.Count == report.PlayersReleased + 1,
                "Released players and the pre-existing free agent must remain available in the world free-agent registry.");
            Require(world.Players.Values.Concat(world.RetiredPlayers.Values)
                    .Select(player => player.FullName).Distinct(StringComparer.Ordinal).Count() == world.PlayerCount,
                "Player names must remain unique across active and retired players after each world season.");
            var registeredActiveIds = new HashSet<string>(world.FreeAgents.Keys, StringComparer.Ordinal);
            foreach (Club club in world.Clubs.Values)
            {
                foreach (Player player in club.Squads.GetAllPlayers())
                {
                    Require(player.IsActive, "A retired player cannot remain registered in a club squad.");
                    Require(registeredActiveIds.Add(player.Id), "An active player cannot appear in multiple squads or registries.");
                }
            }
            Require(registeredActiveIds.Count == world.ActivePlayerCount,
                "Every active player must belong to one club squad or the free-agent registry.");
            bool duplicateRejected = false;
            try { processor.ProcessSeason(world, 1, 9001); }
            catch (InvalidOperationException) { duplicateRejected = true; }
            Require(duplicateRejected, "A world season must not be processed twice.");

            Require(trackedPlayer.CareerHistory.TryGetSeason(1, out PlayerSeasonStatistics firstSeason) &&
                    firstSeason.MatchesPlayed == 1 && firstSeason.Goals == 1 &&
                    firstSeason.Assists == 1 && firstSeason.AverageRating == 8.1m,
                "The first season's player statistics must remain intact after seasonal development.");
            int ageAfterFirstSeason = trackedPlayer.Age;
            WorldSeasonReport secondSeason = processor.ProcessSeason(world, 2, 9002);
            Require(secondSeason.ClubsProcessed == 340 && trackedPlayer.Age == ageAfterFirstSeason + 1 &&
                    trackedPlayer.CareerHistory.TryGetSeason(1, out PlayerSeasonStatistics preservedSeason) &&
                    preservedSeason.MatchesPlayed == 1 && preservedSeason.Goals == 1 &&
                    preservedSeason.Assists == 1 && preservedSeason.AverageRating == 8.1m,
                "Processing the next world season must age players once without overwriting prior-season statistics.");

            GeneratedFootballWorld restoredWorld = FootballWorldSaveSnapshot.FromJson(
                FootballWorldSaveSnapshot.Capture(world).ToJson()).RestoreWorld();
            Require(restoredWorld.IsSeasonProcessed(1) && restoredWorld.IsSeasonProcessed(2) &&
                    restoredWorld.FreeAgents.ContainsKey(freeAgent.Id) &&
                    restoredWorld.RetiredPlayers.ContainsKey(retiringFreeAgent.Id),
                "Processed season guards and active/retired free-agent records must survive full world save/load.");
            bool restoredDuplicateSeasonRejected = false;
            try { processor.ProcessSeason(restoredWorld, 2, 9002); }
            catch (InvalidOperationException) { restoredDuplicateSeasonRejected = true; }
            Require(restoredDuplicateSeasonRejected,
                "A restored world must reject replaying a season that was already processed before saving.");
        }

        private static void ValidateDailyPlayerAndClubSystems()
        {
            Player player = CreateValidationPlayer("daily_condition_player", 24);
            int initialFitness = player.Condition.Fitness;
            PlayerMatchLoadReport load = PlayerConditionEngine.ApplyMatch(player,
                new DateTime(2026, 8, 15), 90, 85, 4455);
            Require(load.FitnessAfter < initialFitness, "A full-intensity match must reduce player fitness.");
            Require(player.Condition.MatchesPlayed == 1 && player.Condition.MinutesPlayed == 90,
                "Match load must be recorded in the player's condition history.");
            bool duplicateSameDayMatchBlocked = false;
            try { PlayerConditionEngine.ApplyMatch(player, new DateTime(2026, 8, 15), 10, 50, 4456); }
            catch (InvalidOperationException) { duplicateSameDayMatchBlocked = true; }
            Require(duplicateSameDayMatchBlocked && player.Condition.MatchesPlayed == 1 &&
                    player.Condition.MinutesPlayed == 90,
                "A player must not receive duplicate match-condition updates or minutes on the same date.");
            bool duplicateInjuredMatchBlocked = false;
            if (player.Condition.IsInjured)
            {
                try { PlayerConditionEngine.ApplyMatch(player, new DateTime(2026, 8, 18), 30, 60, 4456); }
                catch (InvalidOperationException) { duplicateInjuredMatchBlocked = true; }
                Require(duplicateInjuredMatchBlocked, "An injured player must not receive further match minutes.");
            }

            for (int day = 0; day < 14; day++)
                PlayerConditionEngine.RecoverDay(player, 15, 85);
            Require(player.Condition.Fitness > load.FitnessAfter,
                "Rest and medical recovery must restore fitness.");
            Require(player.Condition.Fitness <= 100 && player.Condition.Morale <= 100 &&
                    player.Condition.MatchSharpness <= 100,
                "Player condition values must remain within their limits.");

            var club = new Club("daily_club", "Daily FC", "valtorra",
                new[] { player, CreateValidationPlayer("daily_second", 22) });
            club.Dynamics.SetCaptain(player.Id, club.Squad);
            club.Dynamics.RecordMatchResult(2, 0);
            Require(club.Dynamics.TeamMorale > 60 && club.Dynamics.CaptainPlayerId == player.Id,
                "Match results and captaincy must update club dynamics.");
            ClubDailyReport daily = ClubDailyProcessor.ProcessDay(club,
                new DateTime(2026, 8, 16), 45, 80);
            Require(daily.PlayersProcessed == 2 && daily.Chemistry >= 0 && daily.Chemistry <= 100,
                "Daily processing must update every registered player and recalculate chemistry.");

            Player restedWithoutStaff = CreateValidationPlayer("staff_recovery_comparison", 24);
            Player restedWithStaff = CreateValidationPlayer("staff_recovery_comparison", 24);
            PlayerConditionEngine.ApplyMatch(restedWithoutStaff, new DateTime(2026, 8, 15), 90, 70, 7788);
            PlayerConditionEngine.ApplyMatch(restedWithStaff, new DateTime(2026, 8, 15), 90, 70, 7788);
            var clubWithoutStaff = new Club("recovery_without_staff", "Recovery FC", "valtorra",
                new[] { restedWithoutStaff });
            var clubWithStaff = new Club("recovery_with_staff", "Staff Recovery FC", "valtorra",
                new[] { restedWithStaff });
            clubWithStaff.Staff.Hire(new ClubStaffMember("fitness_validation", "Fitness Coach",
                StaffRole.FitnessCoach, 100, 10, 1000), clubWithStaff.Finances);
            clubWithStaff.Staff.Hire(new ClubStaffMember("physio_validation", "Physio",
                StaffRole.Physio, 100, 10, 1000), clubWithStaff.Finances);
            // Use a demanding recovery-day workload so neither player reaches the
            // 100-fitness ceiling; otherwise the coach's genuine recovery bonus can
            // be hidden by clamping when the baseline recovery exactly restores fitness.
            ClubDailyProcessor.ProcessDay(clubWithoutStaff, new DateTime(2026, 8, 16), 85, 80);
            ClubDailyProcessor.ProcessDay(clubWithStaff, new DateTime(2026, 8, 16), 85, 80);
            Require(restedWithStaff.Condition.Fitness > restedWithoutStaff.Condition.Fitness,
                "Fitness coaches must improve daily player fitness recovery.");

            Player rehabPlayer = CreateValidationPlayer("return_to_play_validation", 24);
            rehabPlayer.Condition.ApplyMatch(new DateTime(2026, 8, 15), 0, 50, 0, true, 1);
            PlayerConditionEngine.RecoverDay(rehabPlayer, 10, 75);
            Require(!rehabPlayer.Condition.IsInjured && rehabPlayer.Condition.IsInRehabilitation &&
                    rehabPlayer.Condition.ReturnToPlayDaysRemaining == 4 && !rehabPlayer.Condition.IsMatchFit,
                "Completing the injury timer must begin a separate four-day rehabilitation phase.");
            bool rehabMatchBlocked = false;
            try { PlayerConditionEngine.ApplyMatch(rehabPlayer, new DateTime(2026, 8, 16), 20, 50, 7789); }
            catch (InvalidOperationException) { rehabMatchBlocked = true; }
            Require(rehabMatchBlocked,
                "A player must not receive match minutes before completing return-to-play rehabilitation.");
            PlayerSaveSnapshot rehabSnapshot = PlayerSaveSnapshot.Capture(rehabPlayer);
            Player restoredRehabPlayer = rehabSnapshot.RestorePlayer();
            Require(restoredRehabPlayer.Condition.IsInRehabilitation &&
                    restoredRehabPlayer.Condition.ReturnToPlayDaysRemaining == 4,
                "Return-to-play rehabilitation progress must survive player save/load.");
            for (int day = 0; day < 4; day++)
                PlayerConditionEngine.RecoverDay(rehabPlayer, 10, 75);
            Require(!rehabPlayer.Condition.IsInRehabilitation && rehabPlayer.Condition.IsMatchFit,
                "A fully recovered player must become match-fit after the return-to-play phase.");
            PlayerMatchLoadReport rehabReturn = PlayerConditionEngine.ApplyMatch(rehabPlayer,
                new DateTime(2026, 8, 17), 30, 55, 7790);
            Require(rehabReturn.PlayerId == rehabPlayer.Id && rehabPlayer.Condition.MinutesPlayed == 30,
                "A player must be eligible for match minutes once rehabilitation is complete.");

            Player injuryRiskBaseline = CreateValidationPlayer("injury_risk_baseline", 24);
            Player injuryRiskFatigued = CreateValidationPlayer("injury_risk_fatigued", 24);
            Player injuryRiskVeteran = CreateValidationPlayer("injury_risk_veteran", 35);
            Player injuryRiskAthlete = new Player("injury_risk_athlete", "Athletic Player", 24,
                "Central Midfielder", new PlayerAttributes(50, 50, 50, 50, 50, 90, 90));
            PlayerConditionEngine.ApplyMatch(injuryRiskFatigued,
                new DateTime(2026, 8, 15), 90, 100, 99118);
            int baselineRisk = PlayerConditionEngine.CalculateInjuryRiskPercent(injuryRiskBaseline, 90, 85);
            int fatiguedRisk = PlayerConditionEngine.CalculateInjuryRiskPercent(injuryRiskFatigued, 90, 85);
            int veteranRisk = PlayerConditionEngine.CalculateInjuryRiskPercent(injuryRiskVeteran, 90, 85);
            int athleticRisk = PlayerConditionEngine.CalculateInjuryRiskPercent(injuryRiskAthlete, 90, 85);
            Require(fatiguedRisk > baselineRisk,
                "Low current fitness must increase injury risk under the same match load.");
            Require(veteranRisk > baselineRisk,
                "Older players must carry a higher injury risk under the same match load.");
            Require(athleticRisk < baselineRisk,
                "High stamina and physical attributes must reduce injury risk.");
            Require(PlayerConditionEngine.CalculateInjuryRiskPercent(injuryRiskBaseline, 0, 100) == 0 &&
                    PlayerConditionEngine.CalculateInjuryRiskPercent(injuryRiskBaseline, 90, 100) >= baselineRisk,
                "Injury risk must be zero without minutes and must not fall when match intensity rises.");
            int repeatedBaselineRisk = PlayerConditionEngine.CalculateInjuryRiskPercent(
                injuryRiskBaseline, 90, 85);
            Require(repeatedBaselineRisk == baselineRisk,
                "Injury risk estimation must be deterministic.");

            Player shortRestPlayer = CreateValidationPlayer("short_rest_player", 24);
            shortRestPlayer.Condition.ApplyMatch(new DateTime(2026, 8, 15), 90, 80, 10, false, 0);
            shortRestPlayer.Condition.ApplyMatch(new DateTime(2026, 8, 17), 0, 50, 0, false, 0);
            Require(shortRestPlayer.Condition.LastAppearanceDate == new DateTime(2026, 8, 15),
                "A zero-minute substitute appearance must not overwrite the date of the player's last actual appearance.");
            int fullyRestedRisk = PlayerConditionEngine.CalculateInjuryRiskPercent(
                shortRestPlayer, 90, 85, int.MaxValue);
            int shortRestRisk = PlayerConditionEngine.CalculateInjuryRiskPercent(
                shortRestPlayer, 90, 85, 3);
            Require(shortRestRisk > fullyRestedRisk,
                "A player returning after only three days must carry greater injury exposure than the same fully rested player.");
            PlayerMatchLoadReport shortRestReport = PlayerConditionEngine.ApplyMatch(shortRestPlayer,
                new DateTime(2026, 8, 18), 90, 85, 99119);
            Require(shortRestReport.InjuryRiskPercent == shortRestRisk,
                "The actual match-load pipeline must apply the short-rest injury exposure calculated from the last real appearance.");
            Player restoredAppearancePlayer = PlayerSaveSnapshot.Capture(shortRestPlayer).RestorePlayer();
            Require(restoredAppearancePlayer.Condition.LastAppearanceDate ==
                    shortRestPlayer.Condition.LastAppearanceDate,
                "The last actual appearance date must survive player save/load.");
            PlayerSaveSnapshot legacyAppearanceSnapshot = PlayerSaveSnapshot.Capture(shortRestPlayer);
            legacyAppearanceSnapshot.Condition.LastAppearanceDate = null;
            Player legacyAppearancePlayer = legacyAppearanceSnapshot.RestorePlayer();
            Require(legacyAppearancePlayer.Condition.LastAppearanceDate == DateTime.MinValue,
                "Older player saves without an appearance date must restore with a safe no-history default.");
            bool invalidInjuryExposureRejected = false;
            try { PlayerConditionEngine.CalculateInjuryRiskPercent(injuryRiskBaseline, 131, 85); }
            catch (ArgumentOutOfRangeException) { invalidInjuryExposureRejected = true; }
            Require(invalidInjuryExposureRejected,
                "Injury risk estimation must reject invalid match-minute exposure.");

            Player depletedPlayer = CreateValidationPlayer("individual_load_depleted", 24);
            Player fitPlayer = CreateValidationPlayer("individual_load_fit", 24);
            Player highStaminaPlayer = new Player("individual_load_stamina", "High Stamina Player", 24,
                "Central Midfielder", new PlayerAttributes(50, 50, 50, 50, 50, 50, 90));
            PlayerConditionEngine.ApplyMatch(depletedPlayer,
                new DateTime(2026, 8, 15), 90, 100, 99117);
            Require(depletedPlayer.Condition.Fitness < fitPlayer.Condition.Fitness &&
                    ClubDailyProcessor.CalculateIndividualTrainingLoad(depletedPlayer, 70) <
                    ClubDailyProcessor.CalculateIndividualTrainingLoad(fitPlayer, 70),
                "A player depleted by a demanding match must receive a lighter individual training load than a fully fit teammate.");
            Require(ClubDailyProcessor.CalculateIndividualTrainingLoad(highStaminaPlayer, 70) >
                    ClubDailyProcessor.CalculateIndividualTrainingLoad(fitPlayer, 70),
                "A player with exceptional stamina must be able to tolerate a slightly higher daily training load.");

            Player congestedLoadPlayer = CreateValidationPlayer("congested_load_player", 24);
            PlayerConditionEngine.ApplyMatch(congestedLoadPlayer,
                new DateTime(2026, 8, 15), 90, 80, 99118);
            int nextDayLoad = ClubDailyProcessor.CalculateIndividualTrainingLoad(
                congestedLoadPlayer, 70, new DateTime(2026, 8, 16));
            int twoDayRestLoad = ClubDailyProcessor.CalculateIndividualTrainingLoad(
                congestedLoadPlayer, 70, new DateTime(2026, 8, 17));
            int threeDayRestLoad = ClubDailyProcessor.CalculateIndividualTrainingLoad(
                congestedLoadPlayer, 70, new DateTime(2026, 8, 18));
            int fourDayRestLoad = ClubDailyProcessor.CalculateIndividualTrainingLoad(
                congestedLoadPlayer, 70, new DateTime(2026, 8, 19));
            int recoveredLoad = ClubDailyProcessor.CalculateIndividualTrainingLoad(
                congestedLoadPlayer, 70, new DateTime(2026, 8, 20));
            Require(nextDayLoad < twoDayRestLoad && twoDayRestLoad < threeDayRestLoad &&
                    threeDayRestLoad < fourDayRestLoad && fourDayRestLoad < recoveredLoad,
                "Individual training must progressively return from recovery load to normal as the player gets further from their last appearance.");
            Player zeroMinuteLoadPlayer = CreateValidationPlayer("zero_minute_load_player", 24);
            PlayerConditionEngine.ApplyMatch(zeroMinuteLoadPlayer,
                new DateTime(2026, 8, 15), 90, 80, 99120);
            PlayerConditionEngine.ApplyMatch(zeroMinuteLoadPlayer,
                new DateTime(2026, 8, 17), 0, 50, 99121);
            Require(ClubDailyProcessor.CalculateIndividualTrainingLoad(
                    zeroMinuteLoadPlayer, 70, new DateTime(2026, 8, 18)) <
                    ClubDailyProcessor.CalculateIndividualTrainingLoad(
                    zeroMinuteLoadPlayer, 70, new DateTime(2026, 8, 20)),
                "A zero-minute matchday record must not reset the player's recovery window.");
            DateTime lastRecordedAppearance = congestedLoadPlayer.Condition.LastAppearanceDate;
            Require(lastRecordedAppearance == new DateTime(2026, 8, 15),
                "The daily training validation fixture must retain its last real appearance date.");
            bool invalidRecoveryDateRejected = false;
            try
            {
                ClubDailyProcessor.CalculateIndividualTrainingLoad(congestedLoadPlayer, 70,
                    lastRecordedAppearance.AddDays(-1));
            }
            catch (ArgumentOutOfRangeException) { invalidRecoveryDateRejected = true; }
            Require(invalidRecoveryDateRejected,
                "Daily training load must reject dates earlier than the player's last recorded appearance.");

            Player frequentFixturePlayer = CreateValidationPlayer("frequent_fixture_player", 24);
            DateTime frequentFixtureDate = new DateTime(2026, 9, 1);
            bool remainedAvailableForEveryFixture = true;
            for (int matchIndex = 0; matchIndex < 18; matchIndex++)
            {
                if (matchIndex > 0)
                {
                    for (int restDay = 1; restDay <= 2; restDay++)
                    {
                        DateTime recoveryDate = frequentFixtureDate.AddDays(restDay);
                        int recoveryLoad = ClubDailyProcessor.CalculateIndividualTrainingLoad(
                            frequentFixturePlayer, 70, recoveryDate);
                        PlayerConditionEngine.RecoverDay(frequentFixturePlayer, recoveryLoad,
                            65, 0, 0, recoveryDate);
                    }
                    frequentFixtureDate = frequentFixtureDate.AddDays(3);
                }

                // Availability is assessed immediately before kickoff. The final
                // appearance must not be required to leave the player at 90+ fitness:
                // that match itself legitimately consumes fitness.
                if (frequentFixturePlayer.Condition.Fitness < 90 ||
                    !frequentFixturePlayer.Condition.IsMatchFit)
                    remainedAvailableForEveryFixture = false;

                int matchCost = PlayerConditionEngine.CalculateMatchFitnessCost(
                    frequentFixturePlayer, 90, 85);
                frequentFixturePlayer.Condition.ApplyMatch(frequentFixtureDate, 90, 85,
                    matchCost, false, 0);
            }
            Require(remainedAvailableForEveryFixture &&
                    frequentFixturePlayer.Condition.IsMatchFit,
                "A fit professional player must remain match-available before all 18 full 90-minute appearances spaced three days apart.");
            bool invalidDailyLoadRejected = false;
            try { ClubDailyProcessor.CalculateIndividualTrainingLoad(fitPlayer, 101); }
            catch (ArgumentOutOfRangeException) { invalidDailyLoadRejected = true; }
            Require(invalidDailyLoadRejected,
                "Individual daily training load must reject values outside the supported 0-100 range.");

            IReadOnlyList<Player> selected = ClubDailyProcessor.SelectBestAvailable(club,
                ClubTeamType.FirstTeam, 2);
            Require(selected.Count <= 2 && selected.All(item => item.Condition.IsMatchFit),
                "AI match selection must only return available, match-fit players.");
        }

        private static void ValidateWholeWorldDailyProcessing()
        {
            GeneratedFootballWorld world = FootballWorldGenerator.Generate(20261212);
            var processor = new WorldDailyProcessor();
            WorldDailyReport report = processor.ProcessDay(world, new DateTime(2026, 8, 1), 55, 80);
            Require(report.ClubsProcessed == 340 && report.PlayersProcessed == 16660,
                "A world day must process every club and all registered players.");
            Require(report.AverageChemistry >= 0 && report.AverageChemistry <= 100,
                "World-wide club chemistry averages must remain valid.");
            bool duplicateRejected = false;
            try { processor.ProcessDay(world, new DateTime(2026, 8, 1), 55, 80); }
            catch (InvalidOperationException) { duplicateRejected = true; }
            Require(duplicateRejected, "A world date must not be processed twice.");
        }

        private static void ValidateCareerCalendarProgression()
        {
            GeneratedFootballWorld world = FootballWorldGenerator.Generate(20261212);
            var career = new CareerState("calendar_validation", "valtorra_t1_c01",
                new DateTime(2026, 8, 1));
            var calendar = new CareerCalendarProcessor();

            Club payrollClub = world.Clubs.Values.OrderBy(item => item.Id, StringComparer.Ordinal).First();
            long expectedWeeklyPayroll = payrollClub.Squads.GetAllPlayers().Sum(player => player.Contract.WeeklyWage) +
                payrollClub.Staff.WeeklyWages;
            long startingBalance = payrollClub.Finances.Balance;
            int startingTransactionCount = payrollClub.Finances.Transactions.Count;
            IReadOnlyList<WorldDailyReport> firstMatchday =
                calendar.PrepareNextMatchday(world, career, 55, 80);
            Require(firstMatchday.Count == 1 && career.CurrentDate == new DateTime(2026, 8, 1),
                "The first matchday must process the career start date without skipping it.");
            Require(world.Clubs[career.ActiveClubId].Squads.IsBTeamUnlocked,
                "The club controlled by the user must always have a B-team, even when other AI clubs do not.");
            Require(calendar.LastPayrollReport != null && calendar.LastPayrollReport.ClubsPaid > 0 &&
                calendar.LastPayrollReport.TotalPaid > 0,
                "The first career matchday must settle weekly payroll for solvent clubs.");
            string firstPayrollId = "payroll_world_" + payrollClub.Id + "_20260801";
            FinancialTransaction firstPayroll = payrollClub.Finances.Transactions
                .SingleOrDefault(item => item.Id == firstPayrollId);
            long nonPayrollNet = payrollClub.Finances.Transactions.Skip(startingTransactionCount)
                .Where(item => item.Id != firstPayrollId)
                .Sum(item => item.Type == FinancialTransactionType.TransferIncome ||
                    item.Type == FinancialTransactionType.Sponsorship ||
                    item.Type == FinancialTransactionType.PrizeMoney ||
                    item.Type == FinancialTransactionType.OtherIncome
                    ? item.Amount : -item.Amount);
            Require(firstPayroll != null && firstPayroll.Amount == expectedWeeklyPayroll &&
                payrollClub.Finances.Transactions.Count(item => item.Id == firstPayrollId) == 1 &&
                payrollClub.Finances.Balance == startingBalance + nonPayrollNet - expectedWeeklyPayroll,
                "Weekly payroll must deduct the registered player and staff wages exactly once, independently of other daily transactions.");

            IReadOnlyList<WorldDailyReport> secondMatchday =
                calendar.PrepareNextMatchday(world, career, 55, 80);
            Require(secondMatchday.Count == 7 && career.CurrentDate == new DateTime(2026, 8, 8),
                "A subsequent matchday must advance and process exactly seven calendar days.");
            Require(payrollClub.Finances.Transactions.Count(item => item.Id == "payroll_world_" +
                payrollClub.Id + "_20260808") == 1,
                "The next weekly matchday must settle a new payroll rather than reuse the previous payment.");
            for (int day = 1; day <= 8; day++)
                Require(world.IsDayProcessed(new DateTime(2026, 8, day)),
                    "Every calendar date between consecutive matchdays must be processed exactly once.");

            var competitions = new WorldCompetitionManager(world, career.SeasonNumber);
            CareerSaveEnvelope calendarSave = CareerSaveEnvelope.FromJson(
                CareerSaveEnvelope.Capture(career, world, competitions,
                    new DateTime(2026, 12, 12, 12, 0, 0, DateTimeKind.Utc)).ToJson());
            GeneratedFootballWorld restoredWorld = calendarSave.RestoreWorld();
            CareerState restoredCareer = calendarSave.RestoreCareerState();
            calendarSave.RestoreTransferMarket(restoredWorld);
            var restoredCalendar = new CareerCalendarProcessor();
            IReadOnlyList<WorldDailyReport> resumedMatchday = restoredCalendar.PrepareNextMatchday(
                restoredWorld, restoredCareer, 55, 80);
            Require(resumedMatchday.Count == 7 &&
                    restoredCareer.CurrentDate == new DateTime(2026, 8, 15) &&
                    restoredWorld.IsDayProcessed(new DateTime(2026, 8, 8)) &&
                    Enumerable.Range(9, 7).All(day =>
                        restoredWorld.IsDayProcessed(new DateTime(2026, 8, day))) &&
                    !restoredWorld.IsDayProcessed(new DateTime(2026, 8, 16)),
                "Resuming a saved career calendar must continue with the next seven unprocessed days without repeating or skipping dates.");
        }

        private static void ValidateUnpaidPayrollPersistence()
        {
            GeneratedFootballWorld world = FootballWorldGenerator.Generate(20261213);
            Club club = world.Clubs.Values.OrderBy(item => item.Id, StringComparer.Ordinal).First();
            DateTime dueDate = new DateTime(2026, 8, 15);
            long expectedWages = club.Squads.GetAllPlayers().Sum(player => player.Contract.WeeklyWage) +
                club.Staff.WeeklyWages;
            Require(expectedWages > 0 &&
                club.Finances.WeeklyWageTotal == expectedWages,
                "Generated club finances must include every registered player's and staff member's weekly wages before payroll.");

            club.Finances.Record(new FinancialTransaction("validation_empty_club_balance",
                dueDate, FinancialTransactionType.OtherExpense, club.Finances.Balance,
                "Validation: exhaust the club balance."));
            var processor = new WorldWeeklyPayrollProcessor();
            WorldWeeklyPayrollReport first = processor.ProcessWeek(world, dueDate);
            string obligationId = "payroll_world_" + club.Id + "_" + dueDate.ToString("yyyyMMdd");
            Require(first.ClubsUnpaid > 0 &&
                club.Finances.OutstandingPayrollObligations.Count(item => item.Id == obligationId) == 1 &&
                club.Finances.OutstandingPayrollObligations.Single(item => item.Id == obligationId).Amount == expectedWages,
                "An unaffordable weekly payroll must create one dated obligation for the exact wage amount.");

            WorldWeeklyPayrollReport repeated = processor.ProcessWeek(world, dueDate);
            Require(repeated.ClubsUnpaid > 0 &&
                club.Finances.OutstandingPayrollObligations.Count(item => item.Id == obligationId) == 1,
                "Repeating the same payroll date must not duplicate an unpaid obligation.");

            FootballWorldSaveSnapshot snapshot = FootballWorldSaveSnapshot.FromJson(
                FootballWorldSaveSnapshot.Capture(world).ToJson());
            GeneratedFootballWorld restored = snapshot.RestoreWorld();
            OutstandingPayrollObligation restoredObligation =
                restored.Clubs[club.Id].Finances.OutstandingPayrollObligations.Single(item => item.Id == obligationId);
            Require(restoredObligation.Amount == expectedWages && restoredObligation.DueDate == dueDate,
                "Unpaid payroll obligations must survive a complete world save and restore.");

            Club restoredClub = restored.Clubs[club.Id];
            restoredClub.Finances.RecordIncome("validation_arrears_funding", dueDate.AddDays(1),
                FinancialTransactionType.OtherIncome, expectedWages,
                "Validation: fund overdue payroll settlement.");
            int settled = restoredClub.Finances.SettleOutstandingPayrollObligations(dueDate.AddDays(1));
            Require(settled == 1 && restoredClub.Finances.OutstandingPayrollObligations.Count == 0 &&
                restoredClub.Finances.Transactions.Count(item => item.Id == obligationId) == 1 &&
                restoredClub.Finances.Transactions.Single(item => item.Id == obligationId).Amount == expectedWages,
                "Affordable overdue payroll must be settled exactly once and removed from outstanding obligations.");
            Require(restoredClub.Finances.SettleOutstandingPayrollObligations(dueDate.AddDays(2)) == 0 &&
                restoredClub.Finances.Transactions.Count(item => item.Id == obligationId) == 1,
                "A settled payroll obligation must never be charged a second time.");

            GeneratedFootballWorld priorityWorld = snapshot.RestoreWorld();
            Club priorityClub = priorityWorld.Clubs[club.Id];
            priorityClub.Finances.RecordIncome("validation_priority_arrears_funding",
                dueDate.AddDays(1), FinancialTransactionType.OtherIncome,
                expectedWages, "Validation: fund one overdue payroll.");
            new WorldWeeklyPayrollProcessor().ProcessWeek(priorityWorld, dueDate.AddDays(7));
            string nextPayrollId = "payroll_world_" + priorityClub.Id + "_" +
                dueDate.AddDays(7).ToString("yyyyMMdd");
            Require(priorityClub.Finances.Transactions.Count(item => item.Id == obligationId) == 1 &&
                    priorityClub.Finances.OutstandingPayrollObligations.Any(item =>
                        item.Id == nextPayrollId) &&
                    !priorityClub.Finances.Transactions.Any(item => item.Id == nextPayrollId),
                "New weekly payroll must not consume cash before an older unpaid payroll obligation is settled.");
        }

        private static void ValidateLineupAvailabilityAtKickoff()
        {
            void VerifyRejected(string suffix, bool rehabilitation)
            {
                List<Player> homePlayers = Enumerable.Range(0, 11)
                    .Select(index => CreateValidationPlayer("kickoff_home_" + suffix + "_" + index, 24))
                    .ToList();
                List<Player> awayPlayers = Enumerable.Range(0, 11)
                    .Select(index => CreateValidationPlayer("kickoff_away_" + suffix + "_" + index, 24))
                    .ToList();
                var home = new Club("kickoff_home_club_" + suffix, "Kickoff Home " + suffix,
                    "valtorra", homePlayers);
                var away = new Club("kickoff_away_club_" + suffix, "Kickoff Away " + suffix,
                    "valtorra", awayPlayers);
                var homeLineup = new MatchLineup(home, ClubTeamType.FirstTeam,
                    homePlayers.Select(player => player.Id));
                var awayLineup = new MatchLineup(away, ClubTeamType.FirstTeam,
                    awayPlayers.Select(player => player.Id));

                DateTime unavailableDate = new DateTime(2026, 8, 1);
                Player unavailable = homeLineup.StartingEleven[0];
                unavailable.Condition.ApplyMatch(unavailableDate, 0, 50, 0, true,
                    rehabilitation ? 1 : 5);
                if (rehabilitation)
                    PlayerConditionEngine.RecoverDay(unavailable, 10, 75);

                var controller = new LiveMatchController(home, away, homeLineup, awayLineup,
                    MatchTacticsPresets.Balanced(), MatchTacticsPresets.Balanced(),
                    new MatchDaySettings(20261216, 1, new DateTime(2026, 8, 2), 60));
                bool rejected = false;
                try { controller.Start(); }
                catch (InvalidOperationException) { rejected = true; }

                Require(rejected && controller.State == MatchPlaybackState.Ready,
                    rehabilitation
                        ? "A player who enters rehabilitation after lineup creation must be rejected before kickoff."
                        : "A player who becomes injured after lineup creation must be rejected before kickoff.");
            }

            VerifyRejected("injury", false);
            VerifyRejected("rehab", true);
        }

        private static void ValidateDetailedMatchdaySimulation()
        {
            ValidateMatchSkillSubcategories();
            double lowMorale = MatchDaySimulator.GetTeamMoralePerformanceMultiplier(0);
            double averageMorale = MatchDaySimulator.GetTeamMoralePerformanceMultiplier(50);
            double highMorale = MatchDaySimulator.GetTeamMoralePerformanceMultiplier(100);
            Require(lowMorale < averageMorale && averageMorale == 1.0 && highMorale > averageMorale &&
                    highMorale - lowMorale <= 0.051,
                "Team morale must provide a small, bounded match-performance modifier.");
            bool invalidMoraleRejected = false;
            try { MatchDaySimulator.GetTeamMoralePerformanceMultiplier(101); }
            catch (ArgumentOutOfRangeException) { invalidMoraleRejected = true; }
            Require(invalidMoraleRejected, "Match morale modifiers must reject values outside the 0-100 range.");
            double lowPlayerMorale = MatchDaySimulator.GetPlayerMoralePerformanceMultiplier(0);
            double averagePlayerMorale = MatchDaySimulator.GetPlayerMoralePerformanceMultiplier(50);
            double highPlayerMorale = MatchDaySimulator.GetPlayerMoralePerformanceMultiplier(100);
            Require(lowPlayerMorale < averagePlayerMorale && averagePlayerMorale == 1.0 &&
                    highPlayerMorale > averagePlayerMorale &&
                    highPlayerMorale - lowPlayerMorale <= 0.061,
                "Individual player morale must have a small, bounded influence on match execution.");
            bool invalidPlayerMoraleRejected = false;
            try { MatchDaySimulator.GetPlayerMoralePerformanceMultiplier(-1); }
            catch (ArgumentOutOfRangeException) { invalidPlayerMoraleRejected = true; }
            Require(invalidPlayerMoraleRejected,
                "Individual player morale modifiers must reject values outside the 0-100 range.");

            GeneratedFootballWorld world = FootballWorldGenerator.Generate(20261213);
            Club home = world.Clubs["valtorra_t1_c01"];
            Club away = world.Clubs["castelia_t1_c01"];
            List<Player> homePlayers = home.Squad.ToList();
            List<Player> awayPlayers = away.Squad.ToList();
            var homeSubs = new[] { new PlannedSubstitution(60, homePlayers[10].Id, homePlayers[11].Id) };
            var awaySubs = new[] { new PlannedSubstitution(70, awayPlayers[10].Id, awayPlayers[11].Id) };
            var homeLineup = new MatchLineup(home, ClubTeamType.FirstTeam,
                homePlayers.Take(11).Select(player => player.Id), homePlayers.Skip(11).Take(5).Select(player => player.Id), homeSubs);
            var awayLineup = new MatchLineup(away, ClubTeamType.FirstTeam,
                awayPlayers.Take(11).Select(player => player.Id), awayPlayers.Skip(11).Take(5).Select(player => player.Id), awaySubs);
            int unusedSubstituteMoraleBefore = homePlayers[15].Condition.Morale;
            var simulator = new MatchDaySimulator();
            MatchDaySettings settings = new MatchDaySettings(20261213, 1, new DateTime(2026, 8, 15), 65, "validation_detailed_match");
            MatchDayResult result = simulator.Simulate(home, away, homeLineup, awayLineup,
                new MatchTactics(65, 60, 55, 50, 60), new MatchTactics(55, 52, 50, 48, 50),
                settings, new[] { new MatchTacticalChange(50, new MatchTactics(55, 68, 55, 50, 65)) }, null);
            bool duplicateMatchRejected = false;
            try
            {
                simulator.Simulate(home, away, homeLineup, awayLineup,
                    new MatchTactics(65, 60, 55, 50, 60), new MatchTactics(55, 52, 50, 48, 50),
                    settings);
            }
            catch (InvalidOperationException) { duplicateMatchRejected = true; }
            Require(duplicateMatchRejected, "A match simulator must reject a repeated match id before double-counting player careers.");

            Require(result.HomeClubId == home.Id && result.AwayClubId == away.Id,
                "Detailed matchday result must preserve the correct clubs.");
            Require(result.HomeGoals == result.HomeStatistics.Goals &&
                    result.AwayGoals == result.AwayStatistics.Goals,
                "Detailed match score and team statistics must agree.");

            int totalPassesAttempted = result.HomeStatistics.PassesAttempted +
                result.AwayStatistics.PassesAttempted;
            Require(totalPassesAttempted >= 450 && totalPassesAttempted <= 1080 &&
                    result.HomeStatistics.PassesAttempted > 0 &&
                    result.AwayStatistics.PassesAttempted > 0 &&
                    result.HomeStatistics.Possession + result.AwayStatistics.Possession == 100,
                "A 90-minute match must model one side in possession at a time, with realistic total passing volume and complementary possession shares.");
            Require(result.HomeStatistics.PassesCompleted <= result.HomeStatistics.PassesAttempted &&
                    result.AwayStatistics.PassesCompleted <= result.AwayStatistics.PassesAttempted &&
                    result.HomeStatistics.PassesCompleted >= result.HomeStatistics.PassesAttempted * 0.50 &&
                    result.AwayStatistics.PassesCompleted >= result.AwayStatistics.PassesAttempted * 0.50,
                "Completed passes must remain within attempted passes and avoid implausibly low team completion rates.");
            Require(result.PlayerPerformances.Sum(item => item.Goals) ==
                    result.HomeGoals + result.AwayGoals &&
                    result.PlayerPerformances.Sum(item => item.Assists) <=
                    result.HomeGoals + result.AwayGoals &&
                    result.PlayerPerformances.Select(item => item.Player.Id).Distinct().Count() ==
                    result.PlayerPerformances.Count,
                "Individual goal and assist contributions must reconcile with the score, with one performance record per player.");
            Require(result.Events.Any(item => item.Type == MatchEventType.KickOff) &&
                    result.Events.Any(item => item.Type == MatchEventType.HalfTime) &&
                    result.Events.Any(item => item.Type == MatchEventType.FullTime),
                "A match must contain kick-off, half-time and full-time events.");
            Require(result.Substitutions.Count == 2 &&
                    result.Events.Count(item => item.Type == MatchEventType.Substitution) == 2,
                "Planned substitutions must be applied and recorded.");
            Require(result.Events.Any(item => item.Type == MatchEventType.TacticalChange && item.Minute == 50),
                "A scheduled in-match tactical change must be applied and recorded.");
            Require(result.PlayerPerformances.Count == 32,
                "All starters and named substitutes must receive an individual performance record.");
            Require(result.PlayerPerformances.Sum(item => item.MinutesPlayed) > 0 &&
                    result.PlayerPerformances.Sum(item => item.MinutesPlayed) <= 1980,
                "Player minutes must remain within the 90-minute match and red-card rules.");
            Require(result.PlayerPerformances.Where(item => item.MinutesPlayed > 0)
                    .All(item => item.Rating >= 1m && item.Rating <= 10m),
                "Every appearance must receive a valid individual match rating.");
            Require(homePlayers.Take(11).All(item => item.CareerHistory.MatchesPlayed == 1) &&
                    awayPlayers.Take(11).All(item => item.CareerHistory.MatchesPlayed == 1),
                "Match appearances must be written to player career history.");
            Require(homePlayers.Take(11).All(item => item.Condition.MatchesPlayed == 1) &&
                    awayPlayers.Take(11).All(item => item.Condition.MatchesPlayed == 1),
                "Match load must be applied to all players who took part.");
            Require(homePlayers[15].Condition.Morale == Math.Max(0, unusedSubstituteMoraleBefore - 2),
                "An unused substitute must lose a small amount of morale because of limited match involvement.");

            var playback = new MatchPlaybackSession(result);
            playback.SetSpeed(2);
            playback.Start();
            playback.AdvanceFrame(45);
            Require(playback.State == MatchPlaybackState.HalfTime && playback.CurrentMinute == 45,
                "At 2x speed, the first half must last 45 real seconds and stop at half-time.");
            Require(playback.HomeGoals + playback.AwayGoals ==
                    result.Events.Count(item => item.Type == MatchEventType.Goal && item.Minute <= 45),
                "Playback score must reflect only goals already revealed on the timeline.");
            playback.ContinueAfterHalfTime();
            playback.Pause();
            int pausedMinute = playback.CurrentMinute;
            playback.AdvanceFrame(10);
            Require(playback.CurrentMinute == pausedMinute,
                "A paused match clock must not advance.");
            playback.Resume();
            playback.SetSpeed(3);
            playback.AdvanceFrame(30);
            Require(playback.State == MatchPlaybackState.FullTime && playback.CurrentMinute == 90 &&
                    playback.FinalResult == result,
                "At 3x speed, the second half must finish after 30 real seconds.");

            var postMatch = new MatchPostMatchReport(result);
            Require(postMatch.TotalShots == result.HomeStatistics.Shots + result.AwayStatistics.Shots &&
                    postMatch.PlayerOfTheMatch != null && postMatch.TopPerformers.Count > 0,
                "Post-match analysis must provide aggregate statistics and a player of the match.");
            int recordedSaves = result.HomeStatistics.Saves + result.AwayStatistics.Saves;
            Require(recordedSaves == result.Events.Count(item => item.Type == MatchEventType.Save) &&
                    recordedSaves + result.HomeGoals + result.AwayGoals ==
                    result.HomeStatistics.ShotsOnTarget + result.AwayStatistics.ShotsOnTarget,
                "Every shot on target must resolve into a goal or goalkeeper save.");
            Require(result.PlayerPerformances.Sum(item => item.Saves) ==
                    homePlayers.Concat(awayPlayers).Sum(player => player.CareerHistory.Saves),
                "Goalkeeper saves must persist in individual career statistics.");
            Require(result.Events.Any(item => item.Type == MatchEventType.KeyPass) &&
                    result.Events.Any(item => item.Type == MatchEventType.Tackle) &&
                    result.PlayerPerformances.Sum(item => item.KeyPasses + item.Tackles) > 0,
                "Key passes and tackles must be generated and credited to individual players.");
            Require(result.Events.Any(item => item.Type == MatchEventType.PossessionChange) &&
                    result.Events.Where(item => item.Type == MatchEventType.PossessionChange)
                        .All(item => item.TeamId == home.Id || item.TeamId == away.Id),
                "Every change of possession must identify the team that won the ball.");
            MatchPitchFrame pitchFrame = MatchPitchProjector.CreateFrame(homeLineup, awayLineup,
                90, result.Events, null, null, home.Id, away.Id);
            Require(pitchFrame.Players.Count >= 22 && pitchFrame.Ball.X >= 0f &&
                    pitchFrame.Ball.X <= 1f && pitchFrame.Ball.Y >= 0f && pitchFrame.Ball.Y <= 1f,
                "The 2D pitch must present both teams and a valid ball position from match possession events.");
            var kickoffSimulator = new MatchDaySimulator();
            var kickoffSettings = new MatchDaySettings(20261214, 1,
                new DateTime(2026, 8, 17), 65, "validation_kickoff_possession");
            MatchDaySimulator.LiveSession kickoffSession = kickoffSimulator.BeginLiveSession(home, away,
                homeLineup, awayLineup, new MatchTactics(), new MatchTactics(), kickoffSettings);
            MatchEvent kickoffPossession = kickoffSession.Events.Single(item =>
                item.Type == MatchEventType.PossessionChange);
            MatchPitchFrame kickoffFrame = MatchPitchProjector.CreateFrame(homeLineup, awayLineup,
                0, kickoffSession.Events, null, null, home.Id, away.Id);
            Require((kickoffPossession.TeamId == home.Id && kickoffFrame.Ball.X < 0.5f) ||
                    (kickoffPossession.TeamId == away.Id && kickoffFrame.Ball.X > 0.5f),
                "The 2D pitch must show the correct team in possession from the opening kick-off.");
            MatchPitchFrame sameMinuteShotFrame = MatchPitchProjector.CreateFrame(homeLineup, awayLineup,
                12, new[]
                {
                    new MatchEvent(12, MatchEventType.PossessionChange, away.Id, away.Name + " wins possession"),
                    new MatchEvent(12, MatchEventType.Shot, home.Id, "Home side shoots before losing the ball")
                }, null, null, home.Id, away.Id);
            Require(sameMinuteShotFrame.Ball.X > 0.5f,
                "A shot must remain on the attacking side of the 2D pitch even when possession changes in the same minute.");

            var legacySimulator = new MatchDaySimulator();
            var legacySettings = new MatchDaySettings(20261213, 1,
                new DateTime(2026, 8, 16), 65, "validation_legacy_match", 1);
            MatchDayResult legacyResult = legacySimulator.Simulate(home, away, homeLineup, awayLineup,
                new MatchTactics(65, 60, 55, 50, 60), new MatchTactics(55, 52, 50, 48, 50),
                legacySettings);
            Require(!legacyResult.Events.Any(item => item.Type == MatchEventType.PossessionChange),
                "Legacy saved matches must continue using their original simulation rules during replay.");
            Require(MatchTacticsPresets.Balanced().Tempo == 50 &&
                    MatchTacticsPresets.HighPress().Pressing > MatchTacticsPresets.Balanced().Pressing &&
                    MatchTacticsPresets.CounterAttack().Mentality < MatchTacticsPresets.Balanced().Mentality,
                "Tactical presets must expose distinct valid starting strategies.");
        }

        private static void ValidatePositionAwareMatchRatings()
        {
            Player goalkeeper = new Player("rating_keeper", "Rating Keeper", 27, "Goalkeeper",
                new PlayerAttributes(60, 60, 60, 60, 60, 60, 60));
            Player defender = new Player("rating_defender", "Rating Defender", 27, "CentreBack",
                new PlayerAttributes(60, 60, 60, 60, 60, 60, 60));
            Player striker = new Player("rating_striker", "Rating Striker", 27, "Striker",
                new PlayerAttributes(60, 60, 60, 60, 60, 60, 60));

            decimal keeperCleanSheet = MatchPlayerRatingCalculator.Calculate(goalkeeper,
                90, 0, 0, 0, 0, 0, 0, 1, 5, 1, 0);
            decimal keeperConceded = MatchPlayerRatingCalculator.Calculate(goalkeeper,
                90, 0, 0, 0, 0, 0, 0, 1, 1, 1, 3);
            decimal defenderCleanSheet = MatchPlayerRatingCalculator.Calculate(defender,
                90, 0, 0, 0, 0, 0, 0, 5, 0, 1, 0);
            decimal strikerScored = MatchPlayerRatingCalculator.Calculate(striker,
                90, 1, 0, 0, 0, 2, 0, 0, 0, 1, 0);
            decimal strikerWasteful = MatchPlayerRatingCalculator.Calculate(striker,
                90, 0, 0, 0, 0, 7, 0, 0, 0, 0, 1);
            decimal dismissed = MatchPlayerRatingCalculator.Calculate(striker,
                90, 0, 0, 0, 1, 1, 0, 0, 0, 0, 1);

            Require(keeperCleanSheet > keeperConceded,
                "A goalkeeper's rating must reflect saves and goals conceded.");
            Require(defenderCleanSheet > MatchPlayerRatingCalculator.Calculate(defender,
                90, 0, 0, 0, 0, 0, 0, 1, 0, 0, 2),
                "A defender's rating must reward clean sheets and account for goals conceded.");
            Require(strikerScored > strikerWasteful && strikerWasteful > dismissed,
                "Attacking ratings must reward goals, penalize wasteful shot volume and strongly penalize dismissals.");
            Require(MatchPlayerRatingCalculator.Calculate(striker,
                0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0) == 0m,
                "An unused substitute must not receive an appearance rating.");
            Require(keeperCleanSheet >= 1m && keeperCleanSheet <= 10m &&
                    defenderCleanSheet >= 1m && defenderCleanSheet <= 10m &&
                    strikerScored >= 1m && strikerScored <= 10m,
                "All position-aware match ratings must remain on the 1–10 scale.");
        }

        private static void ValidateMatchSkillSubcategories()
        {
            for (int index = 0; index < 30; index++)
            {
                PlayerAttributes baseline = CreateMatchSkillTestAttributes(index, 50);
                PlayerAttributes improved = CreateMatchSkillTestAttributes(index, 90);
                double baselineValue = GetMatchSkillMetric(baseline, index);
                double improvedValue = GetMatchSkillMetric(improved, index);
                Require(improvedValue > baselineValue,
                    "Every individual football subskill must influence at least one corresponding match action. Subskill index: " + index);
            }

            PlayerAttributes wingerBaseline = CreateMatchSkillTestAttributes(-1, 50);
            PlayerAttributes wingerCrossing = CreateMatchSkillTestAttributes(11, 90);
            PlayerAttributes strikerBaseline = CreateMatchSkillTestAttributes(-1, 50);
            PlayerAttributes strikerFinishing = CreateMatchSkillTestAttributes(4, 90);
            Require(MatchPlayerSkillCalculator.GetAttacking(wingerCrossing, "Winger") >
                    MatchPlayerSkillCalculator.GetAttacking(wingerBaseline, "Winger") &&
                    MatchPlayerSkillCalculator.GetShooting(strikerFinishing, "Striker") >
                    MatchPlayerSkillCalculator.GetShooting(strikerBaseline, "Striker"),
                "Match skill calculations must apply position-aware weightings to wide creators and central finishers.");
        }

        private static double GetMatchSkillMetric(PlayerAttributes attributes, int index)
        {
            if (index <= 2) return MatchPlayerSkillCalculator.GetPace(attributes);
            if (index == 3 || (index >= 22 && index <= 25))
                return MatchPlayerSkillCalculator.GetGoalkeeper(attributes);
            if (index >= 4 && index <= 8)
                return MatchPlayerSkillCalculator.GetShooting(attributes, "Striker");
            if (index == 9 || index == 10 || index == 12)
                return MatchPlayerSkillCalculator.GetPassing(attributes, "Central Midfielder");
            if (index == 11)
                return MatchPlayerSkillCalculator.GetPassing(attributes, "Winger");
            if (index >= 13 && index <= 16)
                return MatchPlayerSkillCalculator.GetBallControl(attributes);
            if (index >= 17 && index <= 21)
                return MatchPlayerSkillCalculator.GetDefending(attributes, "Centre Back");
            if (index >= 26 && index <= 29)
                return MatchPlayerSkillCalculator.GetStamina(attributes);
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        private static PlayerAttributes CreateMatchSkillTestAttributes(int changedIndex, int changedValue)
        {
            int[] values = Enumerable.Repeat(50, 30).ToArray();
            if (changedIndex >= 0) values[changedIndex] = changedValue;
            return new PlayerAttributes(
                values[0], values[1], values[2], values[3],
                values[4], values[5], values[6], values[7], values[8],
                values[9], values[10], values[11], values[12],
                values[13], values[14], values[15], values[16],
                values[17], values[18], values[19], values[20], values[21],
                values[22], values[23], values[24], values[25],
                values[26], values[27], values[28], values[29]);
        }

        /// <summary>
        /// Runs a deterministic, league-peer batch using distinct generated clubs so
        /// matchday fatigue and player-history mutations cannot contaminate later samples.
        /// </summary>
        private static void ValidateLargeBatchMatchBalance()
        {
            // Three independently generated worlds distinguish persistent balance signals
            // from a single seed's noise. The analyzer remains observational: it never tunes
            // or mutates simulation outcomes.
            int[] seeds = { 20261216, 20261217, 20261218 };
            var allResults = new List<MatchDayResult>();
            var perSeedReports = new List<MatchSimulationBalanceReport>();

            foreach (int seed in seeds)
            {
                List<MatchDayResult> seedResults = BuildMatchBalanceBatch(seed);
                Require(seedResults.Count >= 100,
                    "Every independent match-balance seed must contain at least 100 fixtures.");

                MatchSimulationBalanceReport seedReport =
                    MatchSimulationBalanceAnalyzer.Analyze(seedResults);
                perSeedReports.Add(seedReport);
                allResults.AddRange(seedResults);

                Debug.Log("[Tactiqon] Match balance seed " + seed + ": " +
                    seedReport.MatchesAnalyzed + " fixtures; avg goals " +
                    seedReport.AverageTotalGoals.ToString("0.00") +
                    "; H/D/A " + seedReport.HomeWinRate.ToString("0.0") + "/" +
                    seedReport.DrawRate.ToString("0.0") + "/" +
                    seedReport.AwayWinRate.ToString("0.0") + "%; both score " +
                    seedReport.BothTeamsScoredRate.ToString("0.0") + "%; 5+ goals " +
                    seedReport.FivePlusGoalMatchRate.ToString("0.0") + "%; shots " +
                    seedReport.AverageShots.ToString("0.0") + "; on target " +
                    seedReport.ShotOnTargetRate.ToString("0.0") + "%.");
            }

            MatchSimulationBalanceReport report =
                MatchSimulationBalanceAnalyzer.Analyze(allResults);
            decimal outcomeRateTotal = report.HomeWinRate + report.DrawRate + report.AwayWinRate;
            Require(report.MatchesAnalyzed == allResults.Count &&
                    Math.Abs(outcomeRateTotal - 100m) < 0.000001m,
                "Multi-seed match outcome percentages must account for every completed fixture exactly once.");
            Require(report.AverageTotalGoals >= 0m &&
                    report.AverageHomeGoals >= 0m && report.AverageAwayGoals >= 0m &&
                    Math.Abs(report.AverageHomeGoals + report.AverageAwayGoals -
                        report.AverageTotalGoals) < 0.000001m &&
                    Math.Abs(report.AverageGoalDifference -
                        (report.AverageHomeGoals - report.AverageAwayGoals)) < 0.000001m,
                "Multi-seed goal averages must reconcile between home, away and total scoring.");
            Require(report.AverageShots >= report.AverageShotsOnTarget &&
                    report.ShotOnTargetRate >= 0m && report.ShotOnTargetRate <= 100m &&
                    report.AveragePassAccuracy >= 0m && report.AveragePassAccuracy <= 100m,
                "Multi-seed shot and passing efficiency metrics must remain within valid statistical bounds.");
            Require(report.AverageTotalGoals >= 1.80m && report.AverageTotalGoals <= 2.50m &&
                    report.AverageShots >= 15.0m && report.AverageShots <= 21.0m,
                "The calibrated match engine must maintain a plausible combined scoring and shot-volume range across the independent world seeds.");
            Require(report.BothTeamsScoredRate >= 0m && report.BothTeamsScoredRate <= 100m &&
                    report.ScorelessMatchRate >= 0m && report.ScorelessMatchRate <= 100m &&
                    report.FivePlusGoalMatchRate >= 0m && report.FivePlusGoalMatchRate <= 100m,
                "Multi-seed scoring-distribution rates must remain bounded percentages.");

            decimal lowestGoals = perSeedReports.Min(item => item.AverageTotalGoals);
            decimal highestGoals = perSeedReports.Max(item => item.AverageTotalGoals);
            Debug.Log("[Tactiqon] Match balance multi-seed spread: " +
                perSeedReports.Count + " independent worlds; average-goal range " +
                lowestGoals.ToString("0.00") + "-" + highestGoals.ToString("0.00") +
                "; spread " + (highestGoals - lowestGoals).ToString("0.00") +
                ". Only repeatable cross-seed signals should trigger simulation tuning.");

            Debug.Log("[Tactiqon] Match balance combined: " + report.MatchesAnalyzed +
                " fixtures; avg goals " + report.AverageTotalGoals.ToString("0.00") +
                " (home " + report.AverageHomeGoals.ToString("0.00") +
                ", away " + report.AverageAwayGoals.ToString("0.00") +
                "); outcomes H/D/A " + report.HomeWinRate.ToString("0.0") + "/" +
                report.DrawRate.ToString("0.0") + "/" + report.AwayWinRate.ToString("0.0") +
                "%; home goal diff " + report.AverageGoalDifference.ToString("+0.00;-0.00;0.00") +
                "; both score " + report.BothTeamsScoredRate.ToString("0.0") +
                "%; 5+ goals " + report.FivePlusGoalMatchRate.ToString("0.0") +
                "%; shots " + report.AverageShots.ToString("0.0") +
                ", on target " + report.ShotOnTargetRate.ToString("0.0") +
                "%; pass accuracy " + report.AveragePassAccuracy.ToString("0.0") +
                "%; goals/shot " + (report.AverageShots <= 0m ? 0m :
                    100m * report.AverageTotalGoals / report.AverageShots).ToString("0.0") +
                "%; goals/on-target " + (report.AverageShotsOnTarget <= 0m ? 0m :
                    100m * report.AverageTotalGoals / report.AverageShotsOnTarget).ToString("0.0") + "%.");
        }

        private static List<MatchDayResult> BuildMatchBalanceBatch(int worldSeed)
        {
            GeneratedFootballWorld world = FootballWorldGenerator.Generate(worldSeed);
            List<MatchFormation> formations = new List<MatchFormation>
            {
                MatchFormation.Create433(),
                MatchFormation.Create4231(),
                MatchFormation.Create442(),
                MatchFormation.Create352(),
                MatchFormation.Create343(),
                MatchFormation.Create541()
            };
            var simulator = new MatchDaySimulator();
            var results = new List<MatchDayResult>();
            var sampledClubIds = new HashSet<string>(StringComparer.Ordinal);
            int matchIndex = 0;

            foreach (var division in world.Clubs.Values
                .GroupBy(club =>
                {
                    int marker = club.Id.LastIndexOf("_c", StringComparison.Ordinal);
                    return marker > 0 ? club.Id.Substring(0, marker) : club.Id;
                })
                .OrderBy(group => group.Key, StringComparer.Ordinal))
            {
                List<Club> eligibleClubs = division
                    .Where(club =>
                    {
                        IReadOnlyList<Player> squad = club.Squads.GetPlayers(ClubTeamType.FirstTeam);
                        return squad.Count(player => player.IsActive && player.Condition.IsMatchFit) >= 11 &&
                            squad.Any(player => player.IsActive && player.Condition.IsMatchFit &&
                                player.PrimaryPosition.IndexOf("Goalkeeper", StringComparison.OrdinalIgnoreCase) >= 0);
                    })
                    .OrderBy(club => club.Id, StringComparer.Ordinal)
                    .ToList();

                for (int clubIndex = 0; clubIndex + 1 < eligibleClubs.Count; clubIndex += 2)
                {
                    Club home = eligibleClubs[clubIndex];
                    Club away = eligibleClubs[clubIndex + 1];
                    Require(sampledClubIds.Add(home.Id) && sampledClubIds.Add(away.Id),
                        "A generated club must appear only once in each independent match-balance sample.");
                    MatchFormation homeFormation = formations[matchIndex % formations.Count];
                    MatchFormation awayFormation = formations[(matchIndex + 3) % formations.Count];
                    MatchSquadRecommendation homeRecommendation =
                        MatchSquadAnalyzer.RecommendFirstTeam(home, homeFormation, 5, 50);
                    MatchSquadRecommendation awayRecommendation =
                        MatchSquadAnalyzer.RecommendFirstTeam(away, awayFormation, 5, 50);
                    MatchLineup homeLineup = MatchSquadAnalyzer.CreateLineup(home, homeRecommendation);
                    MatchLineup awayLineup = MatchSquadAnalyzer.CreateLineup(away, awayRecommendation);

                    bool aggressiveHome = matchIndex % 2 == 0;
                    MatchTactics aggressive = new MatchTactics(72, 68, 62, 68, 60);
                    MatchTactics conservative = new MatchTactics(38, 42, 45, 42, 45);
                    MatchTactics homeTactics = aggressiveHome ? aggressive : conservative;
                    MatchTactics awayTactics = aggressiveHome ? conservative : aggressive;
                    DateTime matchDate = new DateTime(2026, 8, 1).AddDays(matchIndex);
                    string matchId = "balance_batch_" + worldSeed + "_" + matchIndex;
                    var settings = new MatchDaySettings(unchecked(worldSeed + matchIndex),
                        1, matchDate, 65, matchId);
                    results.Add(simulator.Simulate(home, away, homeLineup, awayLineup,
                        homeTactics, awayTactics, settings));
                    matchIndex++;
                }
            }

            Require(results.Count >= 100 && sampledClubIds.Count == results.Count * 2,
                "Each seeded match-balance batch must contain at least 100 fixtures, with every sampled club appearing exactly once.");
            return results;
        }

        private static void ValidateMatchManagementSystems()
        {
            GeneratedFootballWorld world = FootballWorldGenerator.Generate(20261215);
            Club home = world.Clubs["valtorra_t1_c01"];
            Club away = world.Clubs["castelia_t1_c01"];
            MatchFormation formation = MatchFormation.Create433();
            Require(formation.OutfieldPlayers == 10 && MatchFormation.Create4231().OutfieldPlayers == 10 &&
                    MatchFormation.Create442().OutfieldPlayers == 10 && MatchFormation.Create352().OutfieldPlayers == 10,
                "Every supplied formation must contain ten outfield players.");

            MatchLineup cueHomeLineup = MatchSquadAnalyzer.CreateLineup(home,
                MatchSquadAnalyzer.RecommendFirstTeam(home, formation));
            MatchLineup cueAwayLineup = MatchSquadAnalyzer.CreateLineup(away,
                MatchSquadAnalyzer.RecommendFirstTeam(away, formation));
            MatchPitchFrame decisiveCueFrame = MatchPitchProjector.CreateFrame(
                cueHomeLineup, cueAwayLineup, 12,
                new[]
                {
                    new MatchEvent(12, MatchEventType.Goal, home.Id, "Goal scored"),
                    new MatchEvent(12, MatchEventType.PossessionChange, away.Id, "Possession changes")
                },
                null, null, home.Id, away.Id);
            Require(decisiveCueFrame.HighlightedEvent == MatchEventType.Goal &&
                    decisiveCueFrame.HighlightedEventMinute == 12,
                "A goal highlight must take priority over a same-minute possession change so the camera can present the decisive event.");

            Club importanceTestClub = world.Clubs["germinie_t1_c01"];
            Player lessFitPlayer = importanceTestClub.Squads.GetPlayers(ClubTeamType.FirstTeam)[0];
            Player fresherPlayer = importanceTestClub.Squads.GetPlayers(ClubTeamType.FirstTeam)[1];
            lessFitPlayer.Condition.ApplyMatch(new DateTime(2026, 8, 10),
                90, 85, 50, false, 0);
            MatchSquadRecommendation routineFixture =
                MatchSquadAnalyzer.RecommendFirstTeam(importanceTestClub, formation, 9, 0);
            MatchSquadRecommendation decisiveFixture =
                MatchSquadAnalyzer.RecommendFirstTeam(importanceTestClub, formation, 9, 100);
            int routineReadinessGap =
                routineFixture.PlayerSuitability[fresherPlayer.Id] -
                routineFixture.PlayerSuitability[lessFitPlayer.Id];
            int decisiveReadinessGap =
                decisiveFixture.PlayerSuitability[fresherPlayer.Id] -
                decisiveFixture.PlayerSuitability[lessFitPlayer.Id];
            Require(routineReadinessGap > decisiveReadinessGap,
                "Routine fixtures must give more weight to freshness and rotation, while decisive fixtures must prioritize player quality without ignoring fitness.");
            bool invalidMatchImportanceRejected = false;
            try { MatchSquadAnalyzer.RecommendFirstTeam(importanceTestClub, formation, 9, 101); }
            catch (ArgumentOutOfRangeException) { invalidMatchImportanceRejected = true; }
            Require(invalidMatchImportanceRejected,
                "Squad recommendation must reject match importance outside the 0-100 range.");

            Player promisingYouth = Enumerable.Range(0, 500)
                .Select(index => CreateValidationPlayer("selection_youth_" + index, 18))
                .OrderByDescending(player =>
                    player.PotentialOverallRating - player.OverallRating)
                .First();
            int youthPotentialGap =
                promisingYouth.PotentialOverallRating - promisingYouth.OverallRating;
            int youthDevelopmentBonus =
                MatchSquadAnalyzer.GetDevelopmentOpportunityBonus(promisingYouth, 0);
            int decisiveYouthBonus =
                MatchSquadAnalyzer.GetDevelopmentOpportunityBonus(promisingYouth, 100);
            Require(youthPotentialGap >= 15 && youthDevelopmentBonus == 3 &&
                    decisiveYouthBonus == 0,
                "Routine squad selection must give a modest development opportunity to a high-potential, lightly-used young player, but remove that bonus in decisive fixtures.");

            for (int appearance = 0; appearance < 6; appearance++)
                promisingYouth.CareerHistory.RecordMatch(1,
                    new PlayerMatchContribution(90, 0, 0, 0, 0, false, 7.0m));
            Require(promisingYouth.CareerHistory.MatchesPlayed == 6 &&
                    MatchSquadAnalyzer.GetDevelopmentOpportunityBonus(
                        promisingYouth, 0) == youthDevelopmentBonus - 1,
                "A promising young player who has already received regular match experience must receive a smaller development-opportunity tie-breaker.");

            Player olderProspect = CreateValidationPlayer("selection_older_prospect", 23);
            Require(MatchSquadAnalyzer.GetDevelopmentOpportunityBonus(olderProspect, 0) == 0,
                "The youth-development selection bonus must not apply beyond age 22.");

            var importanceLeague = new LeagueSeason("importance_context_validation",
                new[] { "importance_a", "importance_b", "importance_c", "importance_d",
                    "importance_e", "importance_f", "importance_g", "importance_h" });
            for (int i = 0; i < 5; i++)
            {
                importanceLeague.Table.RecordMatch("importance_a", "importance_c", 1, 0);
                importanceLeague.Table.RecordMatch("importance_b", "importance_d", 1, 0);
            }
            List<LeagueFixture> titleFixtures = importanceLeague.Fixtures
                .Where(item => (item.HomeClubId == "importance_a" && item.AwayClubId == "importance_b") ||
                    (item.HomeClubId == "importance_b" && item.AwayClubId == "importance_a"))
                .OrderBy(item => item.Round).ToList();
            LeagueFixture earlyTitleFixture = titleFixtures.First();
            LeagueFixture lateTitleFixture = titleFixtures.Last();
            int earlyTitleImportance = MatchImportanceCalculator.CalculateLeagueFixtureImportance(
                importanceLeague, earlyTitleFixture, "importance_a");
            int lateTitleImportance = MatchImportanceCalculator.CalculateLeagueFixtureImportance(
                importanceLeague, lateTitleFixture, "importance_a");
            Require(lateTitleImportance > earlyTitleImportance &&
                    lateTitleImportance >= 80 && lateTitleImportance <= 90,
                "A late-season fixture between close title contenders must receive greater importance than the same fixture early in the season.");
            MatchSquadRecommendation homeRecommendation = MatchSquadAnalyzer.RecommendFirstTeam(home, formation);
            MatchSquadRecommendation awayRecommendation = MatchSquadAnalyzer.RecommendFirstTeam(away, MatchFormation.Create4231());
            Require(homeRecommendation.StartingEleven.Count == 11 && homeRecommendation.Bench.Count == 9 &&
                    homeRecommendation.StartingEleven.Any(player => player.PrimaryPosition == "Goalkeeper"),
                "Squad analysis must recommend a goalkeeper, a complete starting eleven and a full bench.");
            MatchLineup homeLineup = MatchSquadAnalyzer.CreateLineup(home, homeRecommendation);
            MatchLineup awayLineup = MatchSquadAnalyzer.CreateLineup(away, awayRecommendation);
            Require(homeLineup.Formation.Name == "4-3-3" && awayLineup.Formation.Name == "4-2-3-1",
                "The selected formation must be retained by the match lineup.");

            var instructedLineup = new MatchLineup(home, ClubTeamType.FirstTeam,
                homeRecommendation.StartingEleven.Select(player => player.Id),
                homeRecommendation.Bench.Select(player => player.Id), null, formation,
                new[] { new MatchPlayerInstruction(homeRecommendation.StartingEleven[10].Id,
                    MatchPlayerRole.FullBack, MatchPlayerFocus.Attack) });
            Require(instructedLineup.Instructions.Count == 1 &&
                    instructedLineup.Instructions[0].Focus == MatchPlayerFocus.Attack,
                "Individual player roles and focus instructions must be retained in the lineup.");

            var liveSettings = new MatchDaySettings(20261215, 1, new DateTime(2026, 8, 16), 65);
            var liveSimulator = new MatchDaySimulator();
            var live = new LiveMatchController(home, away, instructedLineup, awayLineup,
                MatchTacticsPresets.Balanced(), MatchTacticsPresets.Defensive(),
                liveSettings, liveSimulator);
            int appearancesBeforeLive = homeRecommendation.StartingEleven[0].CareerHistory.MatchesPlayed;
            live.Start();
            bool activeMatchDuplicateRejected = false;
            try
            {
                liveSimulator.BeginLiveSession(home, away, instructedLineup, awayLineup,
                    MatchTacticsPresets.Balanced(), MatchTacticsPresets.Defensive(), liveSettings);
            }
            catch (InvalidOperationException) { activeMatchDuplicateRejected = true; }
            Require(activeMatchDuplicateRejected,
                "A match ID must be reserved while its live simulation is in progress.");
            live.SetSpeed(3);
            live.AdvanceFrame(10);
            Require(live.CurrentMinute == 15 && live.State == MatchPlaybackState.Running &&
                    live.Snapshot.SpeedMultiplier == 3 && live.Snapshot.CanMakeDecisions,
                "The live match clock and read-only HUD snapshot must advance at three times speed.");
            IReadOnlyList<MatchPlayerPerformance> liveHomePerformances =
                live.GetLivePerformances(true);
            Require(liveHomePerformances.Count == homeLineup.StartingEleven.Count + homeLineup.Bench.Count &&
                    liveHomePerformances.Count(item => item.MinutesPlayed > 0) == 11 &&
                    liveHomePerformances.Where(item => item.MinutesPlayed > 0)
                        .All(item => item.Rating >= 1m && item.Rating <= 10m) &&
                    liveHomePerformances.Where(item => item.MinutesPlayed == 0)
                        .All(item => item.Rating == 0m),
                "Live squad data must expose provisional position-aware ratings and minutes without committing career history.");
            MatchLivePresentationSnapshot presentation = live.CreatePresentationSnapshot();
            Require(presentation.Pitch.Players.Count == 40 &&
                    presentation.Timeline.Count == live.LiveEvents.Count &&
                    presentation.Momentum.HomeMomentum >= 0 && presentation.Momentum.HomeMomentum <= 100,
                "The live presentation snapshot must include both squads, event timeline and bounded momentum.");
            MatchPitchFrame projectedPitch = live.CreatePitchFrame();
            Require(projectedPitch.Players.Count(player => player.IsOnPitch) == 22 &&
                    projectedPitch.Players.All(player => player.Position.X >= 0 && player.Position.X <= 1 &&
                        player.Position.Y >= 0 && player.Position.Y <= 1),
                "The 2D pitch projector must expose 22 active players at normalized coordinates.");
            Require(live.LiveEvents.Count > 1 && live.LiveHomeStatistics.PassesAttempted > 0 &&
                    live.LiveAwayStatistics.PassesAttempted > 0 &&
                    live.Snapshot.Events.Count == live.LiveEvents.Count &&
                    live.Snapshot.HomeGoals == live.HomeGoals && live.Snapshot.AwayGoals == live.AwayGoals &&
                    homeRecommendation.StartingEleven[0].CareerHistory.MatchesPlayed == appearancesBeforeLive,
                "Live events, score and statistics must update before full-time without prematurely committing career records.");
            live.Pause();
            live.ChangeTactics(true, MatchTacticsPresets.HighPress());
            MatchPitchPoint instructedStartingPosition = projectedPitch.Players
                .Single(player => player.PlayerId == homeRecommendation.StartingEleven[10].Id).Position;
            live.ChangePlayerInstruction(true, new MatchPlayerInstruction(
                homeRecommendation.StartingEleven[10].Id, MatchPlayerRole.Winger, MatchPlayerFocus.Press));
            MatchPitchPlayerState updatedInstructionPlayer = live.CreatePitchFrame().Players
                .Single(player => player.PlayerId == homeRecommendation.StartingEleven[10].Id);
            Require(updatedInstructionPlayer.Focus == MatchPlayerFocus.Press &&
                    updatedInstructionPlayer.Role == MatchPlayerRole.Winger &&
                    updatedInstructionPlayer.Position.X > instructedStartingPosition.X,
                "Live player role and focus changes must update the player's projected tactical position.");
            live.QueueSubstitution(true, homeRecommendation.StartingEleven[10].Id,
                homeRecommendation.Bench[0].Id);
            Require(live.HomePlannedSubstitutions.Count == 1 &&
                    live.GetPlannedSubstitutionWindowCount(true) == 1 &&
                    live.GetNextSubstitutionMinute() == live.CurrentMinute + 1 &&
                    live.CanQueueSubstitution(true),
                "A queued substitution must expose its next minute, consume one change and one stoppage window, and still allow another change in that same window.");
            LiveMatchControllerSaveSnapshot liveCheckpoint = LiveMatchControllerSaveSnapshot.FromJson(
                live.CaptureSaveSnapshot().ToJson());
            var restoredLiveSimulator = new MatchDaySimulator();
            LiveMatchController restoredLive = liveCheckpoint.Restore(world, restoredLiveSimulator);
            Require(restoredLive.CurrentMinute == live.CurrentMinute &&
                    restoredLive.State == live.State &&
                    restoredLive.HomeGoals == live.HomeGoals && restoredLive.AwayGoals == live.AwayGoals &&
                    restoredLive.LiveEvents.Count == live.LiveEvents.Count &&
                    restoredLive.LiveHomeStatistics.PassesAttempted == live.LiveHomeStatistics.PassesAttempted &&
                    restoredLive.CreatePitchFrame().Players.Count(player => player.IsOnPitch) == 22,
                "A restored live-match checkpoint must replay to the same minute, score, events, statistics and active lineup.");
            int pausedMinute = live.CurrentMinute;
            int pausedEventCount = live.LiveEvents.Count;
            live.AdvanceFrame(10);
            Require(live.CurrentMinute == pausedMinute && live.LiveEvents.Count == pausedEventCount,
                "The interactive match clock must remain still while paused.");
            live.Resume();
            live.AdvanceFrame(20);
            Require(live.CreatePitchFrame().Players.Any(player =>
                    player.PlayerId == homeRecommendation.Bench[0].Id && player.IsOnPitch),
                "A queued first-half substitution must place the incoming player on the pitch.");
            Require(live.State == MatchPlaybackState.HalfTime && live.CurrentMinute == 45,
                "The interactive controller must stop at half-time.");
            Require(live.LiveEvents.Any(item => item.Type == MatchEventType.HalfTime) &&
                    live.LiveHomeStatistics.PassesAttempted > 0,
                "Half-time must preserve the first-half event timeline and statistics.");
            live.ChangeTactics(true, MatchTacticsPresets.CounterAttack());
            live.QueueSubstitution(true, homeRecommendation.Bench[0].Id,
                homeRecommendation.Bench[2].Id);
            live.QueueSubstitution(true, homeRecommendation.StartingEleven[9].Id,
                homeRecommendation.Bench[1].Id);
            Require(live.HomePlannedSubstitutions.Count == 3 &&
                    live.GetPlannedSubstitutionWindowCount(true) == 2 &&
                    live.CanQueueSubstitution(true),
                "Multiple substitutions in one stoppage must consume only one window, while a later stoppage consumes another.");
            live.ContinueAfterHalfTime();
            live.AdvanceFrame(0.1);
            Require(live.State == MatchPlaybackState.Running && live.CurrentMinute == 45,
                "The match must not re-enter half-time while advancing through the first seconds of the second half.");
            live.AdvanceFrame(29.9);
            Require(live.IsComplete && live.Result != null && live.Result.Substitutions.Count == 3 &&
                    homeRecommendation.StartingEleven[0].CareerHistory.MatchesPlayed == appearancesBeforeLive + 1,
                "Manager-controlled substitutions and tactical changes must be applied to the final match simulation.");
            Require(live.Result.Events.Count(item => item.Type == MatchEventType.TacticalChange) == 2,
                "First-half and half-time tactical decisions must both reach the match event timeline.");
            Require(live.Result.Events.Any(item => item.Type == MatchEventType.InstructionChange) &&
                    MatchTimelineBuilder.Build(live.Result.Events, 90, true).Any(item => item.Type == MatchEventType.InstructionChange),
                "Live individual instructions must be applied and recorded in the match timeline.");
            MatchPitchFrame fullTimePitch = live.CreatePitchFrame();
            Require(fullTimePitch.Players.Any(player => player.PlayerId == homeRecommendation.Bench[0].Id && !player.IsOnPitch) &&
                    fullTimePitch.Players.Any(player => player.PlayerId == homeRecommendation.Bench[1].Id && player.IsOnPitch) &&
                    fullTimePitch.Players.Any(player => player.PlayerId == homeRecommendation.Bench[2].Id && player.IsOnPitch),
                "Live substitutions must support replacing a player who entered earlier and keep the final pitch state accurate.");
            Require(live.Snapshot.State == MatchPlaybackState.FullTime && !live.Snapshot.CanMakeDecisions,
                "The live match HUD must lock manager decisions after full-time.");

            var analysis = new MatchTeamAnalysis(live.Result);
            var report = new MatchPostMatchReport(live.Result);
            var debrief = MatchDebriefBuilder.Build(live.Result);
            var balance = MatchSimulationBalanceAnalyzer.Analyze(new[] { live.Result });
            Require(debrief.Home.ClubId == home.Id && debrief.Away.ClubId == away.Id &&
                    debrief.Home.Players.Count == live.Result.HomePlayerCount &&
                    debrief.Away.Players.Count == live.Result.AwayPlayerCount &&
                    debrief.Timeline.Count == live.Result.Events.Count &&
                    debrief.Summary.PlayerOfTheMatch != null &&
                    debrief.Summary.TopPerformers.Count > 0 &&
                    debrief.Summary.KeyEvents.Count > 0,
                "The full-time debrief must preserve team/player separation, a player of the match, top performers and key events.");
            Require(balance.MatchesAnalyzed == 1 && balance.AverageTotalGoals == live.Result.HomeGoals + live.Result.AwayGoals &&
                    balance.HomeWinRate + balance.DrawRate + balance.AwayWinRate == 100m,
                "The match balance analyzer must aggregate completed match outcomes consistently.");
            Require(analysis.HomePassAccuracy >= 0 && analysis.AwayPassAccuracy >= 0 &&
                    report.TotalSaves == live.Result.HomeStatistics.Saves + live.Result.AwayStatistics.Saves &&
                    report.TotalKeyPasses > 0 && report.TotalTackles > 0,
                "Post-match team analysis must expose valid passing, saving, key-pass and tackling metrics.");
            bool invalidFormationRejected = false;
            try { new MatchFormation("Invalid", 4, 3, 2); }
            catch (ArgumentException) { invalidFormationRejected = true; }
            Require(invalidFormationRejected, "Invalid formations must be rejected before match day.");
        }

        private static void ValidateClubFinancialForecast()
        {
            GeneratedFootballWorld world = FootballWorldGenerator.Generate(20261220);
            Club club = world.Clubs["valtorra_t1_c01"];
            int transactionCount = club.Finances.Transactions.Count;
            DateTime activeDate = new DateTime(2026, 8, 15);
            ClubFinancialForecast forecast = ClubFinancialForecast.Calculate(club, activeDate);
            var annualValueSponsor = new SponsorshipAgreement("validation_annual_value",
                "Annual Value Test", new DateTime(2026, 1, 1), new DateTime(2026, 12, 31), 1001);
            long paidAnnualValue = 0;
            for (int month = 1; month <= 12; month++)
            {
                DateTime paymentDate = new DateTime(2026, month, 15);
                long instalment = annualValueSponsor.MonthlyPayment(paymentDate);
                paidAnnualValue = checked(paidAnnualValue + instalment);
                Require(annualValueSponsor.MonthlyPayment(paymentDate.AddDays(1)) == 0,
                    "A sponsorship instalment must not be paid twice in one calendar month.");
            }
            Require(paidAnnualValue == 1001,
                "Twelve monthly sponsorship instalments must preserve the exact annual contract value.");

            // Force the stadium into the preventive-maintenance band so the forecast
            // can be checked against the same maintenance threshold used by operations.
            for (int wear = 0; wear < 5; wear++)
                club.Commercial.Stadium.RecordMatchdayWear(club.Commercial.Stadium.Capacity);
            forecast = ClubFinancialForecast.Calculate(club, activeDate);
            long expectedSponsorIncome = club.Commercial.Sponsors
                .Sum(sponsor => sponsor.GetScheduledMonthlyPayment(activeDate));
            long expectedMonthlyPayroll = (long)Math.Ceiling(
                club.Finances.WeeklyWageTotal * 52m / 12m);
            long expectedMaintenance = club.Commercial.Stadium.MaintenanceCost;

            Require(forecast.MonthlySponsorIncome == expectedSponsorIncome &&
                    forecast.MonthlyPayroll == expectedMonthlyPayroll &&
                    forecast.MonthlyStadiumCosts == club.Commercial.Stadium.MonthlyOperatingCost + expectedMaintenance &&
                    forecast.MonthlyStadiumMaintenanceCosts == expectedMaintenance,
                "The financial forecast must include exact sponsor instalments, annualized payroll, stadium operations and due preventive maintenance.");
            Require(forecast.ProjectedMonthlyNet ==
                    forecast.MonthlySponsorIncome - forecast.MonthlyPayroll - forecast.MonthlyStadiumCosts,
                "The projected monthly result must reconcile to its fixed income and expenses.");
            Require(forecast.RemainingWeeklyWageBudget == club.Finances.RemainingWeeklyWageBudget,
                "The financial forecast must expose the current remaining wage budget.");
            ClubFinancialForecast expired = ClubFinancialForecast.Calculate(club, new DateTime(2027, 7, 1));
            Require(expired.MonthlySponsorIncome == 0,
                "Expired sponsor agreements must not be included in the monthly forecast.");

            SponsorshipAgreement originalSponsor = club.Commercial.Sponsors.Single();
            DateTime renewalDate = new DateTime(2027, 7, 1);
            int renewedSponsors = club.Commercial.RenewExpiredSponsorships(renewalDate);
            SponsorshipAgreement renewedSponsor = club.Commercial.Sponsors.Single(item =>
                item.Id == originalSponsor.Id + "_renewal_2027");
            Require(renewedSponsors == 1 && renewedSponsor.IsActive(renewalDate) &&
                    renewedSponsor.SponsorName == originalSponsor.SponsorName &&
                    renewedSponsor.AnnualValue > 0 &&
                    renewedSponsor.EndDate == new DateTime(2028, 6, 30) &&
                    club.Commercial.RenewExpiredSponsorships(renewalDate) == 0,
                "Expired sponsorships must renew once for the next season with the same brand and a reputation-adjusted annual value.");
            Require(ClubFinancialForecast.Calculate(club, renewalDate).MonthlySponsorIncome > 0,
                "Renewed sponsorship agreements must restore recurring sponsor income in the next season's financial forecast.");

            DateTime secondRenewalDate = new DateTime(2028, 7, 1);
            int secondRenewals = club.Commercial.RenewExpiredSponsorships(secondRenewalDate);
            Require(secondRenewals == 1 &&
                    club.Commercial.Sponsors.Count(item => item.IsActive(secondRenewalDate)) == 1 &&
                    club.Commercial.Sponsors.Any(item =>
                        item.Id == renewedSponsor.Id + "_renewal_2028") &&
                    club.Commercial.RenewExpiredSponsorships(secondRenewalDate) == 0,
                "Multi-season sponsorship renewals must extend only the latest agreement and must not multiply duplicate active deals.");
            Require(club.Finances.Transactions.Count == transactionCount,
                "Calculating a financial forecast must not mutate the club ledger.");
        }

        private static void ValidateAiTransferInterest()
        {
            Player unproven = new Player("performance_unproven", "Unproven Player", 24,
                "Striker", new PlayerAttributes(70, 70, 70, 70, 70, 70, 70));
            Player inFormStriker = new Player("performance_striker_hot", "In Form Striker", 24,
                "Striker", new PlayerAttributes(70, 70, 70, 70, 70, 70, 70));
            Player outOfFormStriker = new Player("performance_striker_cold", "Out Of Form Striker", 24,
                "Striker", new PlayerAttributes(70, 70, 70, 70, 70, 70, 70));
            Player creativeMidfielder = new Player("performance_creator", "Creative Midfielder", 25,
                "Central Midfielder", new PlayerAttributes(70, 70, 70, 70, 70, 70, 70));
            Player quietMidfielder = new Player("performance_quiet_mid", "Quiet Midfielder", 25,
                "Central Midfielder", new PlayerAttributes(70, 70, 70, 70, 70, 70, 70));
            Player defensiveLeader = new Player("performance_defender", "Defensive Leader", 27,
                "Centre Back", new PlayerAttributes(70, 70, 70, 70, 70, 70, 70));
            Player passiveDefender = new Player("performance_passive_defender", "Passive Defender", 27,
                "Centre Back", new PlayerAttributes(70, 70, 70, 70, 70, 70, 70));
            Player topKeeper = new Player("performance_keeper", "Top Keeper", 29,
                "Goalkeeper", new PlayerAttributes(70, 70, 70, 70, 70, 70, 70));
            Player weakKeeper = new Player("performance_weak_keeper", "Weak Keeper", 29,
                "Goalkeeper", new PlayerAttributes(70, 70, 70, 70, 70, 70, 70));
            for (int i = 0; i < 12; i++)
            {
                inFormStriker.CareerHistory.RecordMatch(1,
                    new PlayerMatchContribution(90, 1, 1, 0, 0, false, 8.5m, 0, 4, 1, 0));
                outOfFormStriker.CareerHistory.RecordMatch(1,
                    new PlayerMatchContribution(90, 0, 0, 0, 0, false, 6.0m, 0, 1, 0, 0));
                creativeMidfielder.CareerHistory.RecordMatch(1,
                    new PlayerMatchContribution(90, 0, 1, 0, 0, false, 7.5m, 0, 1, 3, 1));
                quietMidfielder.CareerHistory.RecordMatch(1,
                    new PlayerMatchContribution(90, 0, 0, 0, 0, false, 7.5m, 0, 1, 0, 1));
                defensiveLeader.CareerHistory.RecordMatch(1,
                    new PlayerMatchContribution(90, 0, 0, 0, 0, false, 7.5m, 0, 0, 0, 4));
                passiveDefender.CareerHistory.RecordMatch(1,
                    new PlayerMatchContribution(90, 0, 0, 0, 0, false, 7.5m, 0, 0, 0, 0));
                topKeeper.CareerHistory.RecordMatch(1,
                    new PlayerMatchContribution(90, 0, 0, 0, 0, true, 8.0m, 5));
                weakKeeper.CareerHistory.RecordMatch(1,
                    new PlayerMatchContribution(90, 0, 0, 0, 0, false, 6.5m, 0));
            }
            Require(TransferMarket.CalculateAiPerformanceFit(unproven) == 0.0 &&
                    TransferMarket.CalculateAiPerformanceFit(inFormStriker) >
                    TransferMarket.CalculateAiPerformanceFit(outOfFormStriker),
                "AI recruitment must reward recent form and proven attacking production without penalizing players who have no recorded career data.");
            Require(TransferMarket.CalculateAiPerformanceFit(creativeMidfielder) >
                    TransferMarket.CalculateAiPerformanceFit(quietMidfielder),
                "AI recruitment must recognize key-pass production for midfielders.");
            Require(TransferMarket.CalculateAiPerformanceFit(defensiveLeader) >
                    TransferMarket.CalculateAiPerformanceFit(passiveDefender),
                "AI recruitment must recognize defensive tackle production for defenders.");
            Require(TransferMarket.CalculateAiPerformanceFit(topKeeper) >
                    TransferMarket.CalculateAiPerformanceFit(weakKeeper),
                "AI recruitment must recognize goalkeeper saves and clean-sheet records.");
            Require(new[]
                {
                    TransferMarket.CalculateAiPerformanceFit(inFormStriker),
                    TransferMarket.CalculateAiPerformanceFit(outOfFormStriker),
                    TransferMarket.CalculateAiPerformanceFit(creativeMidfielder),
                    TransferMarket.CalculateAiPerformanceFit(quietMidfielder),
                    TransferMarket.CalculateAiPerformanceFit(defensiveLeader),
                    TransferMarket.CalculateAiPerformanceFit(passiveDefender),
                    TransferMarket.CalculateAiPerformanceFit(topKeeper),
                    TransferMarket.CalculateAiPerformanceFit(weakKeeper)
                }.All(score => score >= -8.0 && score <= 8.0),
                "AI performance recruitment scores must remain bounded.");

            Player recruitmentTarget = new Player("recruitment_target", "Recruitment Target", 24,
                "Central Midfielder", new PlayerAttributes(70, 70, 70, 70, 70, 70, 70));
            var weakRolePlayers = new[]
            {
                new Player("weak_mid_1", "Weak Midfielder One", 25, "Central Midfielder",
                    new PlayerAttributes(40, 40, 40, 40, 40, 40, 40)),
                new Player("weak_mid_2", "Weak Midfielder Two", 25, "Central Midfielder",
                    new PlayerAttributes(45, 45, 45, 45, 45, 45, 45)),
                new Player("strong_def_1", "Strong Defender One", 25, "Centre Back",
                    new PlayerAttributes(95, 95, 95, 95, 95, 95, 95))
            };
            var strongRolePlayers = new[]
            {
                new Player("strong_mid_1", "Strong Midfielder One", 25, "Central Midfielder",
                    new PlayerAttributes(90, 90, 90, 90, 90, 90, 90)),
                new Player("strong_mid_2", "Strong Midfielder Two", 25, "Central Midfielder",
                    new PlayerAttributes(90, 90, 90, 90, 90, 90, 90)),
                new Player("weak_def_1", "Weak Defender One", 25, "Centre Back",
                    new PlayerAttributes(40, 40, 40, 40, 40, 40, 40))
            };
            var weakRoleClub = new Club("weak_role_recruitment", "Weak Role FC", "valtorra", weakRolePlayers);
            var strongRoleClub = new Club("strong_role_recruitment", "Strong Role FC", "valtorra", strongRolePlayers);
            Require(TransferMarket.CalculateAiRecruitmentFit(weakRoleClub, recruitmentTarget, 70) >
                    TransferMarket.CalculateAiRecruitmentFit(strongRoleClub, recruitmentTarget, 70),
                "AI recruitment must compare a target with players in the same position, not unrelated squad roles.");

            Player contractCandidate = new Player("contract_offer_candidate",
                "Contract Offer Candidate", 24, "Central Midfielder",
                new PlayerAttributes(65, 65, 65, 65, 65, 65, 65));
            DateTime contractOfferDate = new DateTime(2026, 8, 14);
            PlayerContractOfferAssessment wageDemand = TransferMarket.AssessPlayerContractOffer(
                contractCandidate, 0,
                contractOfferDate, contractOfferDate.AddYears(2), false);
            PlayerContractOfferAssessment acceptableOffer = TransferMarket.AssessPlayerContractOffer(
                contractCandidate, wageDemand.RequiredWeeklyWage,
                contractOfferDate, contractOfferDate.AddYears(wageDemand.MinimumContractYears), false);
            Require(!wageDemand.IsAcceptable && acceptableOffer.IsAcceptable &&
                    acceptableOffer.InterestScore >= 80,
                "Player contract assessments must distinguish an insufficient offer from one meeting wage and term expectations.");
            PlayerContractOfferAssessment loyalOffer = TransferMarket.AssessPlayerContractOffer(
                contractCandidate, wageDemand.RequiredWeeklyWage,
                contractOfferDate, contractOfferDate.AddYears(wageDemand.MinimumContractYears), true);
            bool loyaltyAdjustedWage = contractCandidate.MentalAttributes.Loyalty >= 50
                ? loyalOffer.RequiredWeeklyWage <= wageDemand.RequiredWeeklyWage
                : loyalOffer.RequiredWeeklyWage >= wageDemand.RequiredWeeklyWage;
            Require(loyaltyAdjustedWage && loyalOffer.InterestScore >= 0 &&
                    loyalOffer.InterestScore <= 100,
                "A player's loyalty must adjust wage expectations when assessing an offer from their current club.");
            PlayerContractOfferAssessment neutralRetentionDemand =
                TransferMarket.AssessPlayerContractOffer(contractCandidate, 0,
                    contractOfferDate, contractOfferDate.AddYears(2), true);
            long comparableRetentionWage = neutralRetentionDemand.RequiredWeeklyWage;
            PlayerContractOfferAssessment neutralRetention =
                TransferMarket.AssessPlayerContractOffer(contractCandidate, comparableRetentionWage,
                    contractOfferDate, contractOfferDate.AddYears(2), true);
            contractCandidate.Condition.AdjustMorale(-60);
            PlayerContractOfferAssessment unhappyRetention =
                TransferMarket.AssessPlayerContractOffer(contractCandidate, comparableRetentionWage,
                    contractOfferDate, contractOfferDate.AddYears(2), true);
            contractCandidate.Condition.AdjustMorale(100);
            PlayerContractOfferAssessment satisfiedRetention =
                TransferMarket.AssessPlayerContractOffer(contractCandidate, comparableRetentionWage,
                    contractOfferDate, contractOfferDate.AddYears(2), true);
            Require(unhappyRetention.RequiredWeeklyWage > neutralRetentionDemand.RequiredWeeklyWage &&
                    unhappyRetention.InterestScore < neutralRetention.InterestScore &&
                    satisfiedRetention.RequiredWeeklyWage < neutralRetentionDemand.RequiredWeeklyWage &&
                    satisfiedRetention.InterestScore > neutralRetention.InterestScore,
                "Player morale must affect both retention wage expectations and willingness to renew with the current club.");

            bool invalidContractTermRejected = false;
            try
            {
                TransferMarket.AssessPlayerContractOffer(contractCandidate, 1000,
                    contractOfferDate, contractOfferDate, false);
            }
            catch (ArgumentException) { invalidContractTermRejected = true; }
            Require(invalidContractTermRejected,
                "Player contract assessment must reject a contract that ends on or before its offer date.");

            var desireKey = new Player("desire_key", "Desire Key", 26,
                "Central Midfielder", new PlayerAttributes(92, 92, 92, 92, 92, 92, 92));
            var desireBackup = new Player("desire_backup", "Desire Backup", 25,
                "Central Midfielder", new PlayerAttributes(55, 55, 55, 55, 55, 55, 55));
            var desireClub = new Club("desire_club", "Desire FC", "valtorra",
                new[] { desireKey, desireBackup });
            DateTime desireDate = new DateTime(2026, 8, 14);
            PlayerTransferDesireAssessment underusedDesire =
                PlayerTransferDesireAssessment.Evaluate(desireClub, desireKey, desireDate);
            Require(underusedDesire.SquadRole == PlayerSquadRole.KeyPlayer &&
                underusedDesire.ActualSeasonMinutes == 0 &&
                underusedDesire.InterestScore > 0,
                "A key player with no recorded minutes must receive a transfer-desire assessment reflecting underuse.");

            for (int appearance = 0; appearance < 14; appearance++)
                desireKey.CareerHistory.RecordMatch(1,
                    new PlayerMatchContribution(90, 0, 0, 0, 0, false, 7.0m));
            PlayerTransferDesireAssessment involvedDesire =
                PlayerTransferDesireAssessment.Evaluate(desireClub, desireKey, desireDate);
            Require(involvedDesire.ActualSeasonMinutes == 1260 &&
                involvedDesire.InterestScore < underusedDesire.InterestScore,
                "Improved playing-time satisfaction must reduce transfer desire.");

            int neutralMorale = desireKey.Condition.Morale;
            desireKey.Condition.AdjustMorale(-neutralMorale);
            PlayerTransferDesireAssessment unhappyDesire =
                PlayerTransferDesireAssessment.Evaluate(desireClub, desireKey, desireDate);
            desireKey.Condition.AdjustMorale(100);
            PlayerTransferDesireAssessment happyDesire =
                PlayerTransferDesireAssessment.Evaluate(desireClub, desireKey, desireDate);
            Require(unhappyDesire.InterestScore > happyDesire.InterestScore &&
                unhappyDesire.IsOpenToMove,
                "Low morale must increase transfer openness without automatically moving the player.");
            desireKey.Condition.AdjustMorale(neutralMorale - 100);

            GeneratedFootballWorld world = FootballWorldGenerator.Generate(20261221);
            Club managedClub = world.Clubs["valtorra_t1_c01"];
            Club seller = world.Clubs["valtorra_t5_c01"];
            Player target = seller.Squad.First(player => player.Age <= 27 && player.PrimaryPosition != "Goalkeeper");
            var market = TransferMarket.ForWorld(world);
            DateTime date = new DateTime(2026, 8, 14);
            PlayerTransferDesireAssessment baselineDesire =
                market.AssessPlayerTransferDesire(target.Id, date);
            target.Condition.AdjustMorale(-20);
            PlayerTransferDesireAssessment unhappyTargetDesire =
                market.AssessPlayerTransferDesire(target.Id, date);
            target.Condition.AdjustMorale(20);
            Require(baselineDesire.PlayerId == target.Id &&
                baselineDesire.InterestScore >= 0 && baselineDesire.InterestScore <= 100 &&
                unhappyTargetDesire.InterestScore > baselineDesire.InterestScore,
                "The transfer market must expose a bounded player transfer-desire assessment that responds to morale.");

            IReadOnlyList<TransferOffer> offers = market.GenerateAiInterestOffers(
                target.Id, managedClub.Id, date, 20261221, 3);
            Require(offers.Count > 0 && offers.Count <= 3,
                "AI clubs must be able to submit a bounded number of competing offers for a transfer target.");
            Require(offers.All(offer => offer.PlayerId == target.Id &&
                    offer.SellingClubId == seller.Id && offer.BuyingClubId != managedClub.Id &&
                    offer.Status == TransferOfferStatus.Pending),
                "AI transfer interest must preserve the correct player, seller, managed-club exclusion and pending status.");
            Require(offers.Select(offer => offer.BuyingClubId).Distinct(StringComparer.Ordinal).Count() == offers.Count,
                "One AI club must not submit duplicate competing offers for the same player.");
            IReadOnlyList<TransferOffer> repeated = market.GenerateAiInterestOffers(
                target.Id, managedClub.Id, date, 20261221, 3);
            Require(repeated.Count == 0,
                "Repeated AI transfer-interest processing on the same date must not duplicate existing offers.");

            GeneratedFootballWorld reservationWorld = FootballWorldGenerator.Generate(20261222);
            Club reservationBuyer = reservationWorld.Clubs["castelia_t1_c01"];
            Club reservationSeller = reservationWorld.Clubs["valtorra_t5_c01"];
            List<Player> reservationTargets = reservationSeller.Squad
                .Where(player => player.Age <= 27).Take(2).ToList();
            Require(reservationTargets.Count == 2 && reservationBuyer.Finances.TransferBudget > 0,
                "Transfer reservation validation requires two contracted targets and an active buyer budget.");
            var reservationMarket = TransferMarket.ForWorld(reservationWorld);
            long reservationFee = Math.Max(1000,
                (long)(reservationBuyer.Finances.TransferBudget * 0.60));
            reservationMarket.MakeOffer("validation_reserved_budget_first",
                reservationTargets[0].Id, reservationBuyer.Id, reservationFee, date);
            bool secondOfferRejected = false;
            try
            {
                reservationMarket.MakeOffer("validation_reserved_budget_second",
                    reservationTargets[1].Id, reservationBuyer.Id, reservationFee, date);
            }
            catch (InvalidOperationException exception)
            {
                secondOfferRejected = exception.Message.Contains("committed");
            }
            Require(secondOfferRejected &&
                    reservationMarket.Offers.Count(offer => offer.BuyingClubId == reservationBuyer.Id &&
                        offer.Status == TransferOfferStatus.Pending) == 1,
                "A club must not commit more than its available transfer budget across simultaneous pending offers.");

            GeneratedFootballWorld wageReservationWorld = FootballWorldGenerator.Generate(20261224);
            Club wageBuyer = wageReservationWorld.Clubs["castelia_t1_c01"];
            Club wageSeller = wageReservationWorld.Clubs["valtorra_t5_c01"];
            List<Player> wageTargets = wageSeller.Squad.Where(player => player.Age <= 27)
                .Take(2).ToList();
            Require(wageTargets.Count == 2 &&
                    wageTargets.All(player => player.Contract.WeeklyWage > 0),
                "Wage reservation validation requires two contracted players with positive wages.");
            wageBuyer.Finances.SetWeeklyWageBudget(
                checked(wageBuyer.Finances.WeeklyWageTotal +
                    wageTargets[0].Contract.WeeklyWage +
                    wageTargets[1].Contract.WeeklyWage - 1));
            var wageReservationMarket = TransferMarket.ForWorld(wageReservationWorld);
            wageReservationMarket.MakeOffer("validation_reserved_wage_first",
                wageTargets[0].Id, wageBuyer.Id, 1000, date);
            bool secondWageOfferRejected = false;
            try
            {
                wageReservationMarket.MakeOffer("validation_reserved_wage_second",
                    wageTargets[1].Id, wageBuyer.Id, 1000, date);
            }
            catch (InvalidOperationException exception)
            {
                secondWageOfferRejected = exception.Message.Contains("committed");
            }
            Require(secondWageOfferRejected,
                "A club must reserve weekly wage capacity for pending incoming transfers as well as transfer fees.");

            GeneratedFootballWorld expiredReservationWorld = FootballWorldGenerator.Generate(20261225);
            Club expiredBuyer = expiredReservationWorld.Clubs["castelia_t1_c01"];
            Club expiredSeller = expiredReservationWorld.Clubs["valtorra_t5_c01"];
            List<Player> expiredTargets = expiredSeller.Squad.Where(player => player.Age <= 27)
                .Take(2).ToList();
            var expiredMarket = TransferMarket.ForWorld(expiredReservationWorld);
            long expiringFee = Math.Max(1000, (long)(expiredBuyer.Finances.TransferBudget * 0.60));
            TransferOffer expiringOffer = expiredMarket.MakeOffer("validation_expiring_reservation",
                expiredTargets[0].Id, expiredBuyer.Id, expiringFee, date);
            DateTime afterExpiry = date.AddDays(8);
            Require(expiredMarket.ProcessPendingOffers(afterExpiry, "valtorra_t1_c01") == 1 &&
                    expiringOffer.Status == TransferOfferStatus.Rejected,
                "An unanswered transfer offer must expire after its seven-day decision window.");
            TransferOffer afterExpiryOffer = expiredMarket.MakeOffer("validation_after_expiry_reservation",
                expiredTargets[1].Id, expiredBuyer.Id, expiringFee, afterExpiry);
            Require(afterExpiryOffer.Status == TransferOfferStatus.Pending &&
                    expiredMarket.Offers.Count(offer => offer.BuyingClubId == expiredBuyer.Id &&
                        offer.Status == TransferOfferStatus.Pending) == 1,
                "An expired offer must release its reserved transfer budget so the club can make a new affordable bid.");

            IReadOnlyList<TransferOffer> outsideWindow = market.GenerateAiInterestOffers(
                target.Id, managedClub.Id, new DateTime(2026, 10, 1), 20261221, 3);
            Require(outsideWindow.Count == 0,
                "AI clubs must not create transfer offers while the transfer window is closed.");

            GeneratedFootballWorld agentOutreachWorld = FootballWorldGenerator.Generate(20261236);
            string outreachManagedClubId = "valtorra_t1_c01";
            DateTime outreachDate = new DateTime(2026, 8, 14);
            TransferMarket outreachMarket = TransferMarket.ForWorld(agentOutreachWorld);
            IReadOnlyList<TransferOffer> agentOutreach = outreachMarket.GenerateAgentMarketOutreach(
                outreachManagedClubId, outreachDate, 20261236, 2, 2);
            Require(agentOutreach.Count > 0 && agentOutreach.Count <= 4 &&
                    agentOutreach.All(offer => offer.Status == TransferOfferStatus.Pending &&
                        offer.BuyingClubId != outreachManagedClubId),
                "Player representatives must proactively generate a bounded shortlist of pending approaches from AI clubs.");
            Require(agentOutreach.Select(offer => offer.PlayerId).Distinct(StringComparer.Ordinal).Count() <= 2 &&
                    agentOutreach.All(offer => agentOutreachWorld.Clubs[offer.SellingClubId].Squads
                        .GetAllPlayers().Any(player => player.Id == offer.PlayerId)),
                "Agent outreach must target real contracted players without moving them from their current clubs.");
            Require(outreachMarket.GenerateAgentMarketOutreach(
                    outreachManagedClubId, outreachDate, 20261236, 2, 2).Count == 0,
                "Agent outreach must respect the same-day cooldown and never duplicate its approaches.");
            TransferMarketSaveSnapshot outreachSnapshot = TransferMarketSaveSnapshot.FromJson(
                TransferMarketSaveSnapshot.Capture(outreachMarket).ToJson());
            TransferMarket restoredOutreachMarket = outreachSnapshot.Restore(agentOutreachWorld);
            Require(restoredOutreachMarket.GenerateAgentMarketOutreach(
                    outreachManagedClubId, outreachDate, 20261236, 2, 2).Count == 0,
                "The agent outreach cooldown must survive transfer-market save/load.");

            GeneratedFootballWorld transferWorld = FootballWorldGenerator.Generate(20261223);
            Club aiSeller = transferWorld.Clubs["valtorra_t5_c01"];
            Club aiBuyer = transferWorld.Clubs["castelia_t1_c01"];
            Player aiTarget = aiSeller.Squad.First(player => player.Age <= 27);
            DateTime aiOfferDate = new DateTime(2026, 8, 14);
            var aiMarket = TransferMarket.ForWorld(transferWorld);
            long acceptedFee = TransferMarket.EstimateMinimumAcceptedFee(
                aiTarget, aiSeller, aiBuyer, aiOfferDate) + 100000;
            TransferOffer aiOffer = aiMarket.MakeOffer("validation_ai_to_ai_transfer",
                aiTarget.Id, aiBuyer.Id, acceptedFee, aiOfferDate);
            aiMarket.ProcessPendingOffers(aiOfferDate.AddDays(3), "valtorra_t1_c01");
            Require(aiOffer.Status == TransferOfferStatus.Accepted,
                "AI selling clubs must respond to matured transfer offers.");
            Require(aiMarket.CompleteAcceptedAiTransfers(aiOfferDate.AddDays(3),
                    "valtorra_t1_c01") == 1 &&
                    aiOffer.Status == TransferOfferStatus.Completed &&
                    aiBuyer.Squad.Any(player => player.Id == aiTarget.Id) &&
                    !aiSeller.Squad.Any(player => player.Id == aiTarget.Id),
                "Accepted AI-to-AI transfers must complete automatically and move the player exactly once.");

            Club managedSeller = transferWorld.Clubs["valtorra_t1_c01"];
            Club interestedBuyer = transferWorld.Clubs["germinie_t1_c01"];
            Player managedTarget = managedSeller.Squad.First(player => player.Age <= 27);
            TransferOffer userOffer = aiMarket.MakeOffer("validation_offer_to_managed_club",
                managedTarget.Id, interestedBuyer.Id, 10000000, aiOfferDate);
            aiMarket.ProcessPendingOffers(aiOfferDate.AddDays(3), managedSeller.Id);
            Require(userOffer.Status == TransferOfferStatus.Pending &&
                    managedSeller.Squad.Any(player => player.Id == managedTarget.Id),
                "AI interest in the managed club's players must remain pending for the user to decide.");

            Club managedBuyer = transferWorld.Clubs["valtorra_t1_c01"];
            Club secondAiSeller = transferWorld.Clubs["germinie_t5_c01"];
            Player userTarget = secondAiSeller.Squad.First(player => player.Age <= 27);
            long userBid = TransferMarket.EstimateMinimumAcceptedFee(
                userTarget, secondAiSeller, managedBuyer, aiOfferDate) + 100000;
            TransferOffer outgoingUserOffer = aiMarket.MakeOffer("validation_managed_club_purchase",
                userTarget.Id, managedBuyer.Id, userBid, aiOfferDate);
            aiMarket.ProcessPendingOffers(aiOfferDate.AddDays(3), managedBuyer.Id);
            aiMarket.CompleteAcceptedAiTransfers(aiOfferDate.AddDays(3), managedBuyer.Id);
            Require(outgoingUserOffer.Status == TransferOfferStatus.Accepted &&
                    secondAiSeller.Squad.Any(player => player.Id == userTarget.Id) &&
                    !managedBuyer.Squad.Any(player => player.Id == userTarget.Id),
                "An AI club may accept the user's offer, but the transfer must remain under the user's control until manually completed.");

            GeneratedFootballWorld calendarWorld = FootballWorldGenerator.Generate(20261222);
            string activeClubId = "valtorra_t1_c01";
            var career = new CareerState("ai_interest_calendar_validation", activeClubId,
                new DateTime(2026, 8, 14));
            new CareerCalendarProcessor().PrepareNextMatchday(
                calendarWorld, career, 35, 70);
            Club calendarManagedClub = calendarWorld.Clubs[activeClubId];
            Require(calendarManagedClub.Squads.IsBTeamUnlocked &&
                    calendarManagedClub.Squads.GetPlayers(ClubTeamType.BTeam).Count ==
                        BTeamSquadGenerator.TargetSquadSize &&
                    calendarManagedClub.Squads.GetPlayers(ClubTeamType.BTeam)
                        .All(player => calendarWorld.Players.ContainsKey(player.Id)),
                "Preparing the career matchday must activate and populate the managed club's independent B-team.");
            Require(TransferMarket.ForWorld(calendarWorld).Offers.Any(offer =>
                    offer.BuyingClubId != activeClubId),
                "The career calendar must automatically create AI transfer interest during an open transfer window.");

            GeneratedFootballWorld marketCycleWorld = FootballWorldGenerator.Generate(20261237);
            const string marketCycleManagedClubId = "valtorra_t1_c01";
            TransferMarket marketCycle = TransferMarket.ForWorld(marketCycleWorld);
            DateTime[] marketWindows =
            {
                new DateTime(2026, 8, 14),
                new DateTime(2027, 1, 15),
                new DateTime(2027, 8, 14)
            };
            int generatedAcrossWindows = 0;
            int completedAcrossWindows = 0;
            for (int windowIndex = 0; windowIndex < marketWindows.Length; windowIndex++)
            {
                DateTime windowDate = marketWindows[windowIndex];
                IReadOnlyList<TransferOffer> windowOffers = marketCycle.GenerateAiMarketInterest(
                    marketCycleManagedClubId, windowDate, 20261237 + windowIndex, 3, 2);
                generatedAcrossWindows += windowOffers.Count;
                Require(windowOffers.Select(offer => offer.Id).Distinct(StringComparer.Ordinal).Count() ==
                        windowOffers.Count &&
                        windowOffers.All(offer => offer.OfferDate == windowDate.Date &&
                            offer.BuyingClubId != marketCycleManagedClubId),
                    "AI market interest must produce unique, date-bound offers without bypassing the managed club.");
                DateTime responseDate = windowDate.AddDays(3);
                marketCycle.ProcessPendingOffers(responseDate, marketCycleManagedClubId);
                completedAcrossWindows += marketCycle.CompleteAcceptedAiTransfers(
                    responseDate, marketCycleManagedClubId);
                Require(marketCycle.GenerateAiMarketInterest(
                        marketCycleManagedClubId, windowDate, 20261237 + windowIndex, 3, 2).Count == 0,
                    "Repeated AI market processing for the same transfer-window date must remain idempotent.");
                foreach (Club club in marketCycleWorld.Clubs.Values)
                {
                    Require(club.Finances.Balance >= 0 &&
                            club.Finances.TransferBudget >= 0 &&
                            club.Finances.WeeklyWageBudget >= club.Finances.WeeklyWageTotal,
                        "AI transfers must preserve cash solvency and wage-budget limits across successive windows: " +
                        club.Id + ".");
                    Require(club.Squads.GetPlayers(ClubTeamType.FirstTeam).Count <= 28,
                        "AI transfers must not grow a first-team squad beyond the configured 28-player limit.");
                }
            }
            Require(generatedAcrossWindows > 0 && completedAcrossWindows > 0,
                "The multi-window AI transfer-economy simulation must generate and complete real AI-to-AI deals.");
            foreach (IGrouping<string, Player> rosterGroup in marketCycleWorld.Clubs.Values
                .SelectMany(club => club.Squads.GetAllPlayers())
                .GroupBy(player => player.Id, StringComparer.Ordinal))
                Require(rosterGroup.Count() == 1,
                    "A player must belong to exactly one club after successive AI transfer windows.");
        }

        private static void ValidateTransfersAndClubOperations()
        {
            GeneratedFootballWorld world = FootballWorldGenerator.Generate(20261216);
            Club seller = world.Clubs["valtorra_t1_c01"];
            Club buyer = world.Clubs["castelia_t1_c01"];
            Player target = seller.Squad[0];
            DateTime transferDate = new DateTime(2026, 7, 15);
            var market = new TransferMarket(world);

            Require(target.Contract != null && target.Contract.WeeklyWage > 0 &&
                    TransferMarket.EstimateMarketValue(target) > 0,
                "Generated players must have valid contracts and market values.");
            Player eliteValuationPlayer = new Player("market_value_elite_validation",
                "Elite Valuation Player", 24, "Striker",
                new PlayerAttributes(90, 90, 90, 90, 90, 90, 90));
            long eliteValuation = TransferMarket.EstimateMarketValue(eliteValuationPlayer,
                new DateTime(2026, 7, 15));
            Player topTierValueTarget = world.Clubs["castelia_t1_c01"].Squad
                .OrderByDescending(player => TransferMarket.EstimateMarketValue(player, transferDate))
                .First();
            Player lowerTierValueTarget = world.Clubs["castelia_t5_c10"].Squad
                .OrderByDescending(player => TransferMarket.EstimateMarketValue(player, transferDate))
                .First();
            long topTierMarketValue = TransferMarket.EstimateMarketValue(topTierValueTarget, transferDate);
            long lowerTierMarketValue = TransferMarket.EstimateMarketValue(lowerTierValueTarget, transferDate);
            Require(eliteValuationPlayer.OverallRating >= 85 && eliteValuation >= 25000000 &&
                    topTierMarketValue > lowerTierMarketValue * 10,
                "Elite players must reach multi-tens-of-millions valuations, while lower-division values remain scaled to their wage environment.");
            Player worldClassYoungStar = CreateValidationPlayerWithOverall(
                "market_value_young_world_class", "Young World Class", 19, 95);
            worldClassYoungStar.TransferContract(transferDate, transferDate.AddYears(4), 18000);
            Player establishedVeteranStar = CreateValidationPlayerWithOverall(
                "market_value_veteran_star", "Established Veteran", 30, 90);
            establishedVeteranStar.TransferContract(transferDate, transferDate.AddYears(4), 18000);
            long youngWorldClassValue = TransferMarket.EstimateMarketValue(
                worldClassYoungStar, transferDate);
            long veteranStarValue = TransferMarket.EstimateMarketValue(
                establishedVeteranStar, transferDate);
            Require(worldClassYoungStar.OverallRating == 95 &&
                    establishedVeteranStar.OverallRating == 90 &&
                    youngWorldClassValue >= 200000000 &&
                    veteranStarValue >= 70000000 && veteranStarValue <= 130000000 &&
                    youngWorldClassValue > veteranStarValue * 2,
                "Transfer valuation regression requires true 19-year-old 95 OVR and 30-year-old 90 OVR players: " +
                "actual OVR " + worldClassYoungStar.OverallRating + "/" +
                establishedVeteranStar.OverallRating + ", values " +
                youngWorldClassValue + "/" + veteranStarValue + ".");
            Player valuationTestPlayer = CreateValidationPlayer("market_value_validation", 24);
            long longContractValue = TransferMarket.EstimateMarketValue(valuationTestPlayer,
                new DateTime(2026, 7, 15));
            long shortContractValue = TransferMarket.EstimateMarketValue(valuationTestPlayer,
                new DateTime(2028, 7, 15));
            Require(longContractValue > shortContractValue,
                "A longer remaining contract must increase a player's market value.");

            for (int appearance = 0; appearance < 10; appearance++)
                valuationTestPlayer.CareerHistory.RecordMatch(1,
                    new PlayerMatchContribution(90, 0, 0, 0, 0, false, 9.0m));
            long strongPerformanceValue = TransferMarket.EstimateMarketValue(valuationTestPlayer,
                new DateTime(2026, 7, 15));
            Require(strongPerformanceValue > longContractValue &&
                    valuationTestPlayer.CareerHistory.MatchesPlayed == 10,
                "A sustained run of strong match ratings must improve a player's market value.");
            var contractGuard = new PlayerContract(transferDate,
                transferDate.AddYears(1), 1200);
            bool negativeContractWageRejected = false;
            try { contractGuard.Transfer(transferDate.AddDays(1),
                transferDate.AddYears(2), -1); }
            catch (ArgumentOutOfRangeException) { negativeContractWageRejected = true; }
            Require(negativeContractWageRejected &&
                    contractGuard.WeeklyWage == 1200 &&
                    contractGuard.StartDate == transferDate &&
                    contractGuard.EndDate == transferDate.AddYears(1),
                "A rejected negative-wage contract transfer must leave the existing contract unchanged.");
            Require(market.GetContractedPlayersAvailable(transferDate).Count >= 8000,
                "The global transfer market must expose contracted active players.");
            Player expiringTarget = seller.Squad[1];
            DateTime expiryReviewDate = expiringTarget.Contract.EndDate.AddDays(-30);
            IReadOnlyList<Player> expiringPlayers =
                market.GetPlayersWithExpiringContracts(expiryReviewDate, 30);
            Require(expiringPlayers.Any(player => player.Id == expiringTarget.Id) &&
                    expiringPlayers.Select(player => player.Contract.RemainingDays(expiryReviewDate))
                        .SequenceEqual(expiringPlayers.Select(player =>
                            player.Contract.RemainingDays(expiryReviewDate)).OrderBy(days => days)),
                "The contract dashboard must include players expiring within the selected horizon, ordered by urgency.");
            Require(!market.GetPlayersWithExpiringContracts(
                    expiringTarget.Contract.EndDate.AddDays(1), 180)
                    .Any(player => player.Id == expiringTarget.Id),
                "Already expired contracts must not appear in the renewal shortlist.");
            bool invalidContractHorizonRejected = false;
            try { market.GetPlayersWithExpiringContracts(transferDate, -1); }
            catch (ArgumentOutOfRangeException) { invalidContractHorizonRejected = true; }
            Require(invalidContractHorizonRejected,
                "The contract-expiry dashboard must reject a negative planning horizon.");

            Player renewalCandidate = seller.Squad[2];
            DateTime proposedRenewalEnd = renewalCandidate.Contract.EndDate.AddYears(3);
            DateTime originalRenewalEnd = renewalCandidate.Contract.EndDate;
            long originalRenewalWage = renewalCandidate.Contract.WeeklyWage;
            PlayerContractOfferAssessment rejectedRenewal =
                market.NegotiateContractRenewal(seller.Id, renewalCandidate.Id,
                    transferDate, proposedRenewalEnd, 0);
            Require(!rejectedRenewal.IsAcceptable &&
                    renewalCandidate.Contract.EndDate == originalRenewalEnd &&
                    renewalCandidate.Contract.WeeklyWage == originalRenewalWage,
                "A rejected contract renewal must leave the player's existing contract unchanged.");
            PlayerContractOfferAssessment acceptedRenewal =
                market.NegotiateContractRenewal(seller.Id, renewalCandidate.Id,
                    transferDate, proposedRenewalEnd, rejectedRenewal.RequiredWeeklyWage);
            Require(acceptedRenewal.IsAcceptable &&
                    renewalCandidate.Contract.EndDate == proposedRenewalEnd.Date &&
                    renewalCandidate.Contract.WeeklyWage == rejectedRenewal.RequiredWeeklyWage,
                "An accepted renewal must apply the negotiated wage and extended contract term.");

            market.ReleasePlayer(seller.Id, expiringTarget.Id, transferDate);
            PlayerContractOfferAssessment rejectedFreeAgentOffer =
                market.NegotiateFreeAgentSigning(expiringTarget.Id, seller.Id,
                    ClubTeamType.FirstTeam, transferDate, transferDate.AddYears(2), 0);
            Require(!rejectedFreeAgentOffer.IsAcceptable &&
                    world.FreeAgents.ContainsKey(expiringTarget.Id),
                "A free agent must remain unsigned when the proposed wage does not meet their expectations.");
            DateTime negotiatedContractEnd = transferDate.AddYears(
                Math.Max(2, rejectedFreeAgentOffer.MinimumContractYears));
            PlayerContractOfferAssessment acceptedFreeAgentOffer =
                market.NegotiateFreeAgentSigning(expiringTarget.Id, seller.Id,
                    ClubTeamType.FirstTeam, transferDate, negotiatedContractEnd,
                    rejectedFreeAgentOffer.RequiredWeeklyWage);
            Require(acceptedFreeAgentOffer.IsAcceptable &&
                    !world.FreeAgents.ContainsKey(expiringTarget.Id) &&
                    seller.Squad.Any(player => player.Id == expiringTarget.Id) &&
                    expiringTarget.Contract.EndDate == negotiatedContractEnd.Date,
                "An accepted free-agent negotiation must register the player with the agreed wage and contract length.");

            Require(seller.Finances.TransferBudget > world.Clubs["lutavsko_t5_c01"].Finances.TransferBudget &&
                    seller.Finances.WeeklyWageBudget > world.Clubs["lutavsko_t5_c01"].Finances.WeeklyWageBudget,
                "Starting club budgets must reflect country strength and league tier.");

            var scout = new ClubStaffMember("validation_scout", "Validation Scout",
                StaffRole.Scout, 85, 12, 2000);
            buyer.Staff.Hire(scout, buyer.Finances);
            ScoutingReport report = buyer.Scouting.Scout(target, scout, transferDate);
            Require(report != null, "A scouting report must be created.");
            Require(report.PlayerId == target.Id && report.ScoutId == scout.Id &&
                    report.ScoutQuality == scout.Quality,
                "A scouting report must retain the correct player and scout identity and quality.");
            Require(report.EstimatedAbilityMin <= report.EstimatedAbilityMax &&
                    report.EstimatedDevelopmentMin <= report.EstimatedDevelopmentMax &&
                    report.EstimatedAbilityMin >= 1 && report.EstimatedAbilityMax <= 100 &&
                    report.EstimatedDevelopmentMin >= 1 && report.EstimatedDevelopmentMax <= 100,
                "Scouting reports must expose valid uncertainty ranges without requiring exact hidden observations.");
            long scoutedValue = TransferMarket.EstimateScoutedMarketValue(target, report, transferDate);
            long scoutedMinimumFee = TransferMarket.EstimateMinimumAcceptedFee(
                target, seller, buyer, transferDate, report);
            Require(scoutedValue > 0 && scoutedMinimumFee > 0,
                "A club must be able to calculate a positive player valuation and negotiation threshold from its scouting report.");

            bool mismatchedReportRejected = false;
            try
            {
                TransferMarket.EstimateScoutedMarketValue(CreateValidationPlayer("different_scouted_player", 24),
                    report, transferDate);
            }
            catch (ArgumentException) { mismatchedReportRejected = true; }
            Require(mismatchedReportRejected,
                "A scouting report must never be used to value a different player.");
            Require(buyer.Scouting.TryGetReport(target.Id, out ScoutingReport stored) &&
                    object.ReferenceEquals(stored, report),
                "Scouting reports must be retained in the club scouting archive.");
            var lowerQualityScout = new ClubStaffMember("validation_scout_low", "Junior Scout",
                StaffRole.Scout, 35, 2, 500);
            buyer.Staff.Hire(lowerQualityScout, buyer.Finances);
            ScoutingReport lowerQualityReport = buyer.Scouting.Scout(target, lowerQualityScout, transferDate);
            Require(lowerQualityReport.ScoutQuality < report.ScoutQuality &&
                    (lowerQualityReport.EstimatedAbilityMax - lowerQualityReport.EstimatedAbilityMin) >
                    (report.EstimatedAbilityMax - report.EstimatedAbilityMin),
                "Higher-quality scouts must produce more precise ability estimates.");

            var analyst = new ClubStaffMember("validation_analyst", "Senior Analyst",
                StaffRole.Analyst, 100, 10, 1000);
            buyer.Staff.Hire(analyst, buyer.Finances);
            ScoutingReport analystReviewedReport = buyer.Scouting.Scout(target, scout, transferDate);
            Require((analystReviewedReport.EstimatedAbilityMax - analystReviewedReport.EstimatedAbilityMin) <
                    (report.EstimatedAbilityMax - report.EstimatedAbilityMin) &&
                    analystReviewedReport.AnalystQuality == analyst.Quality &&
                    report.AnalystQuality == 0,
                "A high-quality analyst must improve scouting precision and be recorded in the report.");
            ScoutedMarketValueRange preciseValueRange =
                TransferMarket.EstimateScoutedMarketValueRange(target, analystReviewedReport, transferDate);
            ScoutedMarketValueRange uncertainValueRange =
                TransferMarket.EstimateScoutedMarketValueRange(target, lowerQualityReport, transferDate);
            Require(preciseValueRange.Minimum <= preciseValueRange.Estimated &&
                    preciseValueRange.Estimated <= preciseValueRange.Maximum &&
                    uncertainValueRange.Maximum - uncertainValueRange.Minimum >
                    preciseValueRange.Maximum - preciseValueRange.Minimum,
                "Better scouts and analysts must narrow the estimated transfer-value range.");
            DateTime staleValuationDate = transferDate.AddDays(180);
            ScoutedMarketValueRange staleValueRange =
                TransferMarket.EstimateScoutedMarketValueRange(target, analystReviewedReport, staleValuationDate);
            Require(analystReviewedReport.GetAgeUncertainty(staleValuationDate) == 6 &&
                    staleValueRange.Maximum - staleValueRange.Minimum >
                    preciseValueRange.Maximum - preciseValueRange.Minimum,
                "Older scouting reports must widen valuation uncertainty until the player is reassessed.");

            long baselineAskingPrice = TransferMarket.EstimateMinimumAcceptedFee(target, seller, buyer, transferDate);
            var buyerDirector = new ClubStaffMember("validation_buyer_director", "Buyer Director",
                StaffRole.DirectorOfFootball, 100, 15, 1000);
            buyer.Staff.Hire(buyerDirector, buyer.Finances);
            long buyerNegotiatedPrice = TransferMarket.EstimateMinimumAcceptedFee(target, seller, buyer, transferDate);
            Require(buyerNegotiatedPrice < baselineAskingPrice,
                "A buyer's sport director must lower the minimum fee needed to secure a transfer.");
            buyer.Staff.Fire(buyerDirector.Id, buyer.Finances);

            var sellerDirector = new ClubStaffMember("validation_seller_director", "Seller Director",
                StaffRole.DirectorOfFootball, 100, 15, 1000);
            seller.Staff.Hire(sellerDirector, seller.Finances);
            long sellerProtectedPrice = TransferMarket.EstimateMinimumAcceptedFee(target, seller, buyer, transferDate);
            Require(sellerProtectedPrice > baselineAskingPrice,
                "A seller's sport director must protect the club's asking price.");
            bool outsiderScoutRejected = false;
            try
            {
                buyer.Scouting.Scout(target, new ClubStaffMember("outsider_scout", "Outsider",
                    StaffRole.Scout, 99, 20, 1000), transferDate);
            }
            catch (InvalidOperationException) { outsiderScoutRejected = true; }
            Require(outsiderScoutRejected, "Only scouts employed by the club may create its scouting reports.");

            long buyerBalanceBefore = buyer.Finances.Balance;
            long sellerBalanceBefore = seller.Finances.Balance;
            TransferOffer offer = market.MakeOffer("validation_offer_01", target.Id, buyer.Id, 50000, transferDate, 10, 25000);
            market.AcceptOffer(offer.Id);
            market.CompleteTransfer(offer.Id, ClubTeamType.FirstTeam, transferDate);
            Require(offer.Status == TransferOfferStatus.Completed &&
                    buyer.Squad.Any(player => player.Id == target.Id) &&
                    !seller.Squads.GetAllPlayers().Any(player => player.Id == target.Id),
                "An accepted transfer must move the player between club squads exactly once.");
            Require(buyer.Finances.Balance == buyerBalanceBefore - 50000 &&
                    seller.Finances.Balance == sellerBalanceBefore + 50000 &&
                    target.TransferHistory.Count == 1 && target.TransferHistory[0].Fee == 50000 &&
                    target.TransferHistory[0].SellOnPercentage == 10 && target.TransferHistory[0].AddOnBonus == 25000,
                "Transfer fees must update both club ledgers and the player's permanent transfer history.");

            Player aiOfferPlayer = seller.Squad[3];
            var aiOfferMarket = new TransferMarket(world);
            TransferOffer staleAiOffer = aiOfferMarket.MakeOffer("validation_stale_ai_offer",
                aiOfferPlayer.Id, buyer.Id, 1000, transferDate);
            Require(aiOfferMarket.ProcessPendingOffers(transferDate.AddDays(10),
                        "another_managed_club") == 1 &&
                    staleAiOffer.Status == TransferOfferStatus.Rejected,
                "An AI transfer offer that passes its completion deadline must expire instead of becoming permanently accepted.");

            Player managedOfferPlayer = seller.Squad[4];
            var managedOfferMarket = new TransferMarket(world);
            TransferOffer staleManagedOffer = managedOfferMarket.MakeOffer("validation_stale_managed_offer",
                managedOfferPlayer.Id, buyer.Id, 1000, transferDate);
            Require(managedOfferMarket.ProcessPendingOffers(transferDate.AddDays(10),
                        seller.Id) == 1 &&
                    staleManagedOffer.Status == TransferOfferStatus.Rejected,
                "Offers received by the managed club must expire after their deadline without requiring a user decision.");

            long payrollBalance = buyer.Finances.Balance;
            long payroll = buyer.Finances.WeeklyWageTotal;
            buyer.Finances.ProcessWeeklyWages(transferDate, "validation_payroll_01");
            Require(buyer.Finances.Balance == payrollBalance - payroll,
                "Weekly payroll must debit the club balance by its player and staff wages.");

            market.ReleasePlayer(buyer.Id, target.Id, transferDate);
            Require(world.FreeAgents.ContainsKey(target.Id),
                "Released players must enter the world free-agent registry.");
            bool invalidDestinationRejected = false;
            try { market.SignFreeAgent(target.Id, seller.Id, (ClubTeamType)999, transferDate, 1500); }
            catch (ArgumentOutOfRangeException) { invalidDestinationRejected = true; }
            Require(invalidDestinationRejected && world.FreeAgents.ContainsKey(target.Id) &&
                    !seller.Squads.GetAllPlayers().Any(player => player.Id == target.Id),
                "An invalid squad destination must not remove a free agent or partially register a signing.");
            market.SignFreeAgent(target.Id, seller.Id, ClubTeamType.FirstTeam, transferDate, 1500);
            Require(!world.FreeAgents.ContainsKey(target.Id) &&
                    seller.Squad.Any(player => player.Id == target.Id) &&
                    target.TransferHistory.Count == 3 && target.Contract.WeeklyWage == 1500,
                "Free agents must be signable with a new contract and retained transfer history.");
            DateTime renewedEnd = new DateTime(2031, 6, 30);
            market.RenewContract(seller.Id, target.Id, transferDate, renewedEnd, 1800);
            Require(target.Contract.EndDate == renewedEnd && target.Contract.WeeklyWage == 1800,
                "Clubs must be able to renew player contracts within their wage budget.");
            bool expiredRenewalRejected = false;
            try
            {
                market.RenewContract(seller.Id, target.Id, new DateTime(2032, 1, 1),
                    new DateTime(2033, 6, 30), 1800);
            }
            catch (InvalidOperationException) { expiredRenewalRejected = true; }
            Require(expiredRenewalRejected && target.Contract.EndDate == renewedEnd,
                "Expired contracts must not be renewed through the standard renewal flow.");
            Player closedWindowCandidate = seller.Squad[2];
            bool closedWindowRejected = false;
            try { market.MakeOffer("validation_offer_closed", closedWindowCandidate.Id, buyer.Id, 1000, new DateTime(2026, 9, 1)); }
            catch (InvalidOperationException) { closedWindowRejected = true; }
            Require(closedWindowRejected, "The transfer market must reject offers outside official windows.");

            Player expiring = seller.Squad[1];
            IReadOnlyList<Player> expired = market.ProcessExpiredContracts(new DateTime(2030, 7, 1));
            Require(expired.Contains(expiring) && world.FreeAgents.ContainsKey(expiring.Id),
                "Expired contracts must automatically release players into the global free-agent market.");

            bool duplicatePayrollRejected = false;
            try { buyer.Finances.ProcessWeeklyWages(transferDate, "validation_payroll_01"); }
            catch (InvalidOperationException) { duplicatePayrollRejected = true; }
            Require(duplicatePayrollRejected, "A payroll batch must never be charged twice.");

            long balanceBeforeSponsorIncome = buyer.Finances.Balance;
            buyer.Finances.RecordIncome("validation_sponsor_01", transferDate,
                FinancialTransactionType.Sponsorship, 100000, "Validation sponsor");
            double expectedStaffQuality = (scout.Quality + lowerQualityScout.Quality +
                analyst.Quality) / 3.0;
            Require(buyer.Finances.Balance == balanceBeforeSponsorIncome + 100000 &&
                    buyer.Finances.Transactions.Any(item => item.Id == "validation_sponsor_01" &&
                        item.Type == FinancialTransactionType.Sponsorship && item.Amount == 100000) &&
                    buyer.Staff.Count(StaffRole.Scout) == 2 &&
                    Math.Abs(buyer.Staff.AverageQuality - expectedStaffQuality) < 0.001,
                "Club income must update the financial ledger and staff quality must reflect the currently employed staff.");
        }


        private static void ValidateMatchStaffImpact()
        {
            GeneratedFootballWorld world = FootballWorldGenerator.Generate(20261222);
            Club club = world.Clubs["valtorra_t1_c01"];
            MatchStaffImpact emptyImpact = MatchStaffImpact.Evaluate(club);
            Require(emptyImpact.AttackBonus == 0 && emptyImpact.DefenceBonus == 0 &&
                    emptyImpact.PassingBonus == 0,
                "A club without coaching or analysis staff must receive no artificial match preparation bonus.");

            club.Staff.Hire(new ClubStaffMember("match_head_validation", "Match Head Coach",
                StaffRole.HeadCoach, 90, 10, 0), club.Finances);
            club.Staff.Hire(new ClubStaffMember("match_assistant_validation", "Match Assistant",
                StaffRole.AssistantCoach, 85, 8, 0), club.Finances);
            MatchStaffImpact coachingImpact = MatchStaffImpact.Evaluate(club);
            Require(coachingImpact.AttackBonus > 0 && coachingImpact.DefenceBonus > 0 &&
                    coachingImpact.PassingBonus > 0,
                "Head and assistant coaches must contribute to match preparation and tactical execution.");

            club.Staff.Hire(new ClubStaffMember("match_analyst_validation", "Match Analyst",
                StaffRole.Analyst, 95, 12, 0), club.Finances);
            MatchStaffImpact completeImpact = MatchStaffImpact.Evaluate(club);
            Require(Math.Abs(completeImpact.AttackBonus - coachingImpact.AttackBonus) < 0.0001 &&
                    completeImpact.DefenceBonus > coachingImpact.DefenceBonus &&
                    completeImpact.PassingBonus > coachingImpact.PassingBonus &&
                    completeImpact.AttackBonus <= 2.0 &&
                    completeImpact.DefenceBonus <= 2.0 &&
                    completeImpact.PassingBonus <= 2.0,
                "Analysts must improve defensive preparation and passing decisions without directly increasing attacking coaching bonuses.");

            string json = FootballWorldSaveSnapshot.Capture(world).ToJson();
            GeneratedFootballWorld restored = FootballWorldSaveSnapshot.FromJson(json).RestoreWorld();
            MatchStaffImpact restoredImpact = MatchStaffImpact.Evaluate(restored.Clubs[club.Id]);
            Require(Math.Abs(restoredImpact.AttackBonus - completeImpact.AttackBonus) < 0.0001 &&
                    Math.Abs(restoredImpact.DefenceBonus - completeImpact.DefenceBonus) < 0.0001 &&
                    Math.Abs(restoredImpact.PassingBonus - completeImpact.PassingBonus) < 0.0001,
                "Match preparation bonuses must remain consistent after full career save/load.");
        }

        private static void ValidateStaffSeasonalDevelopment()
        {
            GeneratedFootballWorld world = FootballWorldGenerator.Generate(20261220);
            Club club = world.Clubs["valtorra_t1_c01"];
            var developingCoach = new ClubStaffMember("developing_coach_validation",
                "Developing Coach", StaffRole.HeadCoach, 70, 1, 1000);
            var eliteAnalyst = new ClubStaffMember("elite_analyst_validation",
                "Elite Analyst", StaffRole.Analyst, 95, 1, 1000);
            club.Staff.Hire(developingCoach, club.Finances);
            club.Staff.Hire(eliteAnalyst, club.Finances);

            int firstSeasonImprovements = club.Staff.AdvanceSeason();
            ClubStaffMember firstSeasonCoach = club.Staff.Members.Single(item => item.Id == developingCoach.Id);
            ClubStaffMember firstSeasonAnalyst = club.Staff.Members.Single(item => item.Id == eliteAnalyst.Id);
            Require(firstSeasonImprovements == 1 &&
                    firstSeasonCoach.ExperienceYears == 2 &&
                    firstSeasonAnalyst.ExperienceYears == 2,
                "Every employed staff member must gain exactly one year of experience after a completed season, independently of quality improvement.");
            club.Staff.AdvanceSeason();
            ClubStaffMember developedCoach = club.Staff.Members.Single(item => item.Id == developingCoach.Id);
            ClubStaffMember developedAnalyst = club.Staff.Members.Single(item => item.Id == eliteAnalyst.Id);
            Require(developedCoach.Quality == 71 && developedCoach.ExperienceYears == 3,
                "Developing staff should gain quality at a steady early-career pace.");
            Require(developedAnalyst.Quality == 95 && developedAnalyst.ExperienceYears == 3,
                "High-quality specialists should progress more slowly and retain their existing quality.");
            for (int season = 0; season < 30; season++) club.Staff.AdvanceSeason();
            Require(club.Staff.Members.All(item => item.Quality <= 100) &&
                    club.Staff.Members.All(item => item.ExperienceYears == 32 || item.ExperienceYears == 33),
                "Staff development must cap quality at 100 while continuing to track experience.");
            Require(club.Staff.WeeklyWages == 2000,
                "Seasonal staff development must preserve contracted weekly wages.");

            GeneratedFootballWorld seasonWorld = FootballWorldGenerator.Generate(20261221);
            Club seasonClub = seasonWorld.Clubs["valtorra_t1_c01"];
            var seasonCoach = new ClubStaffMember("season_processor_coach_validation",
                "Season Processor Coach", StaffRole.HeadCoach, 70, 0, 1000);
            seasonClub.Staff.Hire(seasonCoach, seasonClub.Finances);
            ClubSeasonProcessor.Process(seasonClub, 1, 20261221);
            Require(seasonClub.Staff.Members.Single(item => item.Id == seasonCoach.Id).ExperienceYears == 1,
                "Completing a club season must automatically advance the employed staff careers.");
        }

        private static void ValidateClubMediaRelations()
        {
            GeneratedFootballWorld world = FootballWorldGenerator.Generate(73132);
            Club club = world.Clubs.Values.OrderBy(item => item.Id, StringComparer.Ordinal).First();
            DateTime firstDate = new DateTime(2026, 8, 1);
            int moraleBefore = club.Dynamics.TeamMorale;
            int trustBefore = club.Dynamics.ManagementTrust;
            int supporterMoodBefore = club.Commercial.Supporters.Mood;

            Require(club.Media.CanHoldConference(firstDate),
                "A new club must be able to hold its first press conference.");
            PressConferenceRecord first = club.Media.HoldConference(firstDate,
                PressConferenceApproach.BackTheSquad, club.Dynamics, club.Commercial.Supporters);
            Require(first.ReputationAfter == first.ReputationBefore + 2 &&
                    first.TeamMoraleAfter == Math.Min(100, moraleBefore + 3) &&
                    first.ManagementTrustAfter == Math.Min(100, trustBefore + 2) &&
                    first.SupporterMoodAfter == Math.Min(100, supporterMoodBefore + 1) &&
                    club.Media.History.Count == 1,
                "Backing the squad at a press conference must improve media standing, team morale and management trust.");

            Require(!club.Media.CanHoldConference(firstDate.AddDays(6)),
                "Press conferences must observe a seven-day career cooldown.");
            bool cooldownRejected = false;
            try
            {
                club.Media.HoldConference(firstDate.AddDays(6),
                    PressConferenceApproach.DemandReaction, club.Dynamics, club.Commercial.Supporters);
            }
            catch (InvalidOperationException) { cooldownRejected = true; }
            Require(cooldownRejected && club.Media.History.Count == 1 &&
                    club.Media.Reputation == first.ReputationAfter,
                "A press conference during cooldown must not mutate club or media state.");

            Require(club.Media.CanHoldConference(firstDate.AddDays(7)),
                "A club must be able to hold another press conference after seven days.");
            club.Media.HoldConference(firstDate.AddDays(7),
                PressConferenceApproach.PraiseSupporters, club.Dynamics, club.Commercial.Supporters);
            Require(club.Commercial.Supporters.Mood >= supporterMoodBefore + 4,
                "Praising supporters must improve their actual sentiment, not only media reputation.");
            Require(club.Media.History.Count == 2 &&
                    club.Media.History[1].Date == firstDate.AddDays(7) &&
                    club.Media.Reputation == 54,
                "Press conference history must preserve dated follow-up statements and their media reputation effects.");

            FootballWorldSaveSnapshot snapshot = FootballWorldSaveSnapshot.Capture(world);
            GeneratedFootballWorld restored = FootballWorldSaveSnapshot.FromJson(snapshot.ToJson()).RestoreWorld();
            Club restoredClub = restored.Clubs[club.Id];
            Require(restoredClub.Media.Reputation == club.Media.Reputation &&
                    restoredClub.Media.History.Count == 2 &&
                    restoredClub.Media.History[0].Approach == PressConferenceApproach.BackTheSquad &&
                    restoredClub.Media.History[1].Approach == PressConferenceApproach.PraiseSupporters &&
                    restoredClub.Media.History[1].Date == firstDate.AddDays(7) &&
                    restoredClub.Media.History[1].ManagementTrustAfter == club.Media.History[1].ManagementTrustAfter,
                "Club media reputation and complete press-conference history must survive full career save/load.");
        }

        private static void ValidateClubCommercialOperations()
        {
            var atomicFinance = new ClubFinances(1000, 500, 1000);
            bool unaffordableExpenseRejected = false;
            try
            {
                atomicFinance.Record(new FinancialTransaction("atomic_expense", new DateTime(2026, 8, 1),
                    FinancialTransactionType.OtherExpense, 1500, "Unaffordable validation expense"));
            }
            catch (InvalidOperationException) { unaffordableExpenseRejected = true; }
            Require(unaffordableExpenseRejected && atomicFinance.Balance == 1000 &&
                    !atomicFinance.Transactions.Any(item => item.Id == "atomic_expense"),
                "A rejected expense must not change the balance, transaction history or reserve its ID.");
            atomicFinance.Record(new FinancialTransaction("atomic_expense", new DateTime(2026, 8, 1),
                FinancialTransactionType.OtherExpense, 500, "Affordable retry"));
            Require(atomicFinance.Balance == 500 && atomicFinance.Transactions.Count == 1,
                "A transaction ID from a rejected expense must remain available for a valid retry.");

            var stadiumExpansionFinance = new ClubFinances(2000000, 0, 100000);
            var managedStadium = new ClubStadium("Career Date Stadium", 12000, 70);
            DateTime expansionDate = new DateTime(2026, 10, 4);
            long managedStadiumExpansionCost = managedStadium.EstimateExpansionCost(1000);
            managedStadium.Expand(1000, stadiumExpansionFinance, expansionDate);
            Require(managedStadium.Capacity == 13000 &&
                    stadiumExpansionFinance.Transactions.Single().Date == expansionDate &&
                    stadiumExpansionFinance.Balance == 2000000 - managedStadiumExpansionCost,
                "A career-managed stadium expansion must use the career date and charge the exact quoted cost.");
            var unaffordableStadium = new ClubStadium("Unaffordable Stadium", 12000, 70);
            bool expansionRejected = false;
            try { unaffordableStadium.Expand(1000, new ClubFinances(100, 0, 100), expansionDate); }
            catch (InvalidOperationException) { expansionRejected = true; }
            Require(expansionRejected && unaffordableStadium.Capacity == 12000,
                "An unaffordable stadium expansion must not change capacity.");

            GeneratedFootballWorld commercialUiWorld = FootballWorldGenerator.Generate(20261220);
            Club commercialUiClub = commercialUiWorld.Clubs["valtorra_t1_c01"];
            var commercialCareer = new CareerState("commercial_ui_validation", commercialUiClub.Id,
                new DateTime(2026, 8, 15));
            var commercialCompetitions = new WorldCompetitionManager(commercialUiWorld, commercialCareer.SeasonNumber);
            var commercialDataSource = new TactiqonCareerUiDataSource(commercialUiWorld,
                commercialUiClub.Id, commercialCompetitions, commercialCareer);
            int commercialAutosaves = 0;
            commercialDataSource.CareerAdvanced += () => commercialAutosaves++;
            int originalCapacity = commercialUiClub.Commercial.Stadium.Capacity;
            long originalBalance = commercialUiClub.Finances.Balance;
            Require(commercialDataSource.SetTicketPrices(24, 48, 15) &&
                    commercialUiClub.Commercial.Stadium.GeneralTicketPrice == 24 &&
                    commercialUiClub.Commercial.Stadium.PremiumTicketPrice == 48 &&
                    commercialUiClub.Commercial.Stadium.FamilyTicketPrice == 15,
                "The career UI data source must apply valid ticket pricing to the live club.");
            Require(!commercialDataSource.SetTicketPrices(50, 40, 10) &&
                    commercialUiClub.Commercial.Stadium.GeneralTicketPrice == 24,
                "Invalid ticket prices must be rejected without changing the live stadium.");
            Require(commercialDataSource.ExpandStadium(1000) &&
                    commercialUiClub.Commercial.Stadium.Capacity == originalCapacity + 1000 &&
                    commercialUiClub.Finances.Balance < originalBalance &&
                    commercialUiClub.Finances.Transactions.Last().Date == commercialCareer.CurrentDate,
                "Career UI stadium expansion must charge the club and use the in-game career date.");
            Require(commercialDataSource.MaintainStadium() &&
                    commercialUiClub.Commercial.Stadium.Condition > 85 &&
                    commercialUiClub.Finances.Transactions.Last().Date == commercialCareer.CurrentDate,
                "Career UI stadium maintenance must improve condition and use the in-game career date.");
            var uiSponsor = new SponsorshipAgreement("commercial_ui_sponsor", "Career UI Sponsor",
                commercialCareer.CurrentDate.AddDays(-1), commercialCareer.CurrentDate.AddDays(30), 120000);
            commercialUiClub.Commercial.AddSponsor(uiSponsor);
            Require(commercialDataSource.Sponsorships.Any(item => item.Id == uiSponsor.Id) &&
                    commercialDataSource.IsSponsorshipActive(uiSponsor.Id) && commercialAutosaves == 3,
                "The commercial dashboard must expose active sponsor agreements and autosave all three management actions.");

            GeneratedFootballWorld sponsorWorld = FootballWorldGenerator.Generate(20261218);
            Club sponsorClub = sponsorWorld.Clubs["valtorra_t1_c01"];
            var monthlySponsor = new SponsorshipAgreement("monthly_independent_validation",
                "Independent Monthly Sponsor", new DateTime(2026, 8, 1),
                new DateTime(2027, 7, 31), 1200000);
            sponsorClub.Commercial.AddSponsor(monthlySponsor);
            var dailyProcessor = new WorldDailyProcessor();
            dailyProcessor.ProcessDay(sponsorWorld, new DateTime(2026, 8, 3), 35, 70);
            Require(sponsorClub.Finances.Transactions.Any(item =>
                    item.Id == "sponsor_month_monthly_independent_validation_202608" && item.Amount == 100000),
                "Monthly sponsor instalments must be paid during world-day processing without a home match.");
            dailyProcessor.ProcessDay(sponsorWorld, new DateTime(2026, 8, 4), 35, 70);
            Require(sponsorClub.Finances.Transactions.Count(item =>
                    item.Id == "sponsor_month_monthly_independent_validation_202608") == 1,
                "A sponsor must not receive a second instalment in the same calendar month.");
            dailyProcessor.ProcessDay(sponsorWorld, new DateTime(2026, 9, 1), 35, 70);
            Require(sponsorClub.Finances.Transactions.Any(item =>
                    item.Id == "sponsor_month_monthly_independent_validation_202609" && item.Amount == 100000),
                "A continuing sponsor contract must receive its next monthly instalment.");

            GeneratedFootballWorld stadiumWorld = FootballWorldGenerator.Generate(20261219);
            Club stadiumClub = stadiumWorld.Clubs["valtorra_t1_c01"];
            for (int wear = 0; wear < 5; wear++)
                stadiumClub.Commercial.Stadium.RecordMatchdayWear(stadiumClub.Commercial.Stadium.Capacity);
            var stadiumDailyProcessor = new WorldDailyProcessor();
            stadiumDailyProcessor.ProcessDay(stadiumWorld, new DateTime(2026, 8, 2), 35, 70);
            long monthlyStadiumCost = stadiumClub.Commercial.Stadium.MonthlyOperatingCost;
            Require(stadiumClub.Finances.Transactions.Any(item =>
                    item.Id == "stadium_operations_202608" && item.Amount == monthlyStadiumCost),
                "Monthly stadium operating costs must be recorded during world-day processing.");
            Require(stadiumClub.Finances.Transactions.Any(item =>
                    item.Id == "stadium_maintenance_automatic_202608") &&
                    stadiumClub.Commercial.Stadium.Condition > 80,
                "A worn stadium must receive affordable preventive maintenance.");
            stadiumDailyProcessor.ProcessDay(stadiumWorld, new DateTime(2026, 8, 3), 35, 70);
            Require(stadiumClub.Finances.Transactions.Count(item =>
                    item.Id == "stadium_operations_202608") == 1,
                "Monthly stadium operating costs must not be charged twice in one month.");
            stadiumDailyProcessor.ProcessDay(stadiumWorld, new DateTime(2026, 9, 1), 35, 70);
            Require(stadiumClub.Finances.Transactions.Any(item =>
                    item.Id == "stadium_operations_202609" && item.Amount == monthlyStadiumCost),
                "Stadium operating costs must recur in the following month.");

            GeneratedFootballWorld world = FootballWorldGenerator.Generate(20261217);
            Club home = world.Clubs["valtorra_t1_c01"];
            Club away = world.Clubs["castelia_t1_c01"];
            Require(home.Commercial.Stadium.Capacity > world.Clubs["valtorra_t5_c01"].Commercial.Stadium.Capacity,
                "Top-tier clubs must generate larger stadiums than lower-tier clubs.");
            Require(home.Commercial.Supporters.SupporterBase > world.Clubs["valtorra_t5_c01"].Commercial.Supporters.SupporterBase,
                "Top-tier clubs must generate larger supporter bases than lower-tier clubs.");
            Require(home.Commercial.Stadium.GeneralTicketPrice >
                    world.Clubs["valtorra_t2_c01"].Commercial.Stadium.GeneralTicketPrice &&
                    world.Clubs["valtorra_t2_c01"].Commercial.Stadium.GeneralTicketPrice >
                    world.Clubs["valtorra_t3_c01"].Commercial.Stadium.GeneralTicketPrice &&
                    world.Clubs["valtorra_t3_c01"].Commercial.Stadium.GeneralTicketPrice >
                    world.Clubs["valtorra_t4_c01"].Commercial.Stadium.GeneralTicketPrice &&
                    world.Clubs["valtorra_t4_c01"].Commercial.Stadium.GeneralTicketPrice >
                    world.Clubs["valtorra_t5_c01"].Commercial.Stadium.GeneralTicketPrice,
                "Ticket prices must reflect the purchasing power and level of each domestic division.");


            var sponsor = new SponsorshipAgreement("validation_sponsor_contract", "Validation Energy",
                new DateTime(2026, 7, 1), new DateTime(2028, 6, 30), 1200000, 25000, 10000);
            home.Commercial.AddSponsor(sponsor);
            long before = home.Finances.Balance;
            MatchdayFinancialReport report = home.Commercial.ProcessHomeMatch("commercial_validation_match",
                new DateTime(2026, 8, 15), home.Finances, away.Commercial.Reputation.Value,
                1.2, 0.95, 2, 0);
            Require(report.Attendance > 0 && report.Attendance <= home.Commercial.Stadium.Capacity,
                "Match attendance must respect stadium capacity.");
            long expectedSponsorBonus = home.Commercial.Sponsors.Sum(item => item.MatchBonus(
                new DateTime(2026, 8, 15), 2, 0));
            long expectedMonthlySponsorIncome = home.Commercial.Sponsors.Sum(item => item.GetScheduledMonthlyPayment(new DateTime(2026, 8, 15)));
            Require(report.TicketRevenue > 0 && report.SponsorBonus == expectedSponsorBonus &&
                    report.MonthlySponsorIncome == expectedMonthlySponsorIncome && report.TotalIncome > 0,
                "Matchday ticket sales and all active sponsor contracts must produce the expected income.");
            Require(home.Finances.Balance == before + report.TotalIncome &&
                    home.Commercial.Supporters.Mood > 60 && home.Commercial.Reputation.Value > 35,
                "Matchday income, supporter mood and club reputation must update together.");
            ClubFinancialSummary augustSummary = home.Finances.GetSummary(
                new DateTime(2026, 8, 1), new DateTime(2026, 9, 1));
            long augustIncome = home.Finances.Transactions.Where(item =>
                item.Date >= new DateTime(2026, 8, 1) && item.Date < new DateTime(2026, 9, 1) &&
                (item.Type == FinancialTransactionType.TransferIncome ||
                 item.Type == FinancialTransactionType.Sponsorship ||
                 item.Type == FinancialTransactionType.PrizeMoney ||
                 item.Type == FinancialTransactionType.OtherIncome)).Sum(item => item.Amount);
            long augustExpenses = home.Finances.Transactions.Where(item =>
                item.Date >= new DateTime(2026, 8, 1) && item.Date < new DateTime(2026, 9, 1) &&
                item.Type != FinancialTransactionType.TransferIncome &&
                item.Type != FinancialTransactionType.Sponsorship &&
                item.Type != FinancialTransactionType.PrizeMoney &&
                item.Type != FinancialTransactionType.OtherIncome).Sum(item => item.Amount);
            Require(augustSummary.Income == augustIncome && augustSummary.Expenses == augustExpenses &&
                    augustSummary.NetResult == augustIncome - augustExpenses,
                "Financial summaries must accurately aggregate income, expenses and net result for a date range.");
            int standardPriceAttendance = home.Commercial.Supporters.EstimateAttendance(
                home.Commercial.Stadium, home.Commercial.Reputation.Value, away.Commercial.Reputation.Value, 1.0, 1.0);
            home.Commercial.Stadium.SetTicketPrices(55, 95, 40);
            int highPriceAttendance = home.Commercial.Supporters.EstimateAttendance(
                home.Commercial.Stadium, home.Commercial.Reputation.Value, away.Commercial.Reputation.Value, 1.0, 1.0);
            Require(highPriceAttendance < standardPriceAttendance,
                "Higher ticket prices must reduce estimated attendance.");
            home.Commercial.Stadium.SetTicketPrices(20, 42, 13);

            bool duplicateMatchRejected = false;
            try
            {
                home.Commercial.ProcessHomeMatch("commercial_validation_match",
                    new DateTime(2026, 8, 15), home.Finances, away.Commercial.Reputation.Value,
                    1.0, 1.0, 1, 0);
            }
            catch (InvalidOperationException) { duplicateMatchRejected = true; }
            Require(duplicateMatchRejected, "A matchday commercial report must never be processed twice.");
            MatchdayFinancialReport secondMatch = home.Commercial.ProcessHomeMatch("commercial_validation_match_2",
                new DateTime(2026, 8, 22), home.Finances, away.Commercial.Reputation.Value,
                1.0, 1.0, 0, 0);
            Require(secondMatch.MonthlySponsorIncome == 0,
                "A sponsor's annual value must only be paid once per calendar month.");

            int capacityBefore = home.Commercial.Stadium.Capacity;
            long expansionCost = home.Commercial.Stadium.EstimateExpansionCost(1000);
            long balanceBeforeExpansion = home.Finances.Balance;
            home.Commercial.Stadium.Expand(1000, home.Finances);
            Require(home.Commercial.Stadium.Capacity == capacityBefore + 1000 &&
                    home.Finances.Balance == balanceBeforeExpansion - expansionCost,
                "Stadium expansion must add capacity and debit club finances.");

            int conditionBefore = home.Commercial.Stadium.Condition;
            home.Commercial.Stadium.ApplyMaintenance(home.Finances, new DateTime(2026, 8, 16), "validation_maintenance");
            Require(home.Commercial.Stadium.Condition > conditionBefore,
                "Stadium maintenance must restore condition.");

            var underdogSupporters = new ClubSupporters(15000, 65, 60, 50);
            underdogSupporters.RecordMatch(2, 0, 30, 80, 1.5);
            Require(underdogSupporters.Mood > 64 && underdogSupporters.Expectations > 50,
                "An important underdog victory must boost supporter mood and raise future expectations.");

            var favouriteSupporters = new ClubSupporters(15000, 65, 60, 50);
            favouriteSupporters.RecordMatch(0, 2, 80, 20, 1.5);
            Require(favouriteSupporters.Mood < 54 && favouriteSupporters.Expectations < 50,
                "Losing to a much weaker opponent must cause stronger supporter disappointment.");

            int moodBeforeLoss = home.Commercial.Supporters.Mood;
            home.Commercial.Supporters.RecordMatch(0, 3);
            Require(home.Commercial.Supporters.Mood < moodBeforeLoss,
                "Supporter mood must react negatively to a defeat.");
            home.Commercial.Reputation.RecordPromotion();
            Require(home.Commercial.Reputation.Value > 35,
                "Promotion must improve club reputation.");
        }

        private static void ValidateWorldCompetitionRound()
        {
            GeneratedFootballWorld world = FootballWorldGenerator.Generate(20261214);
            var competitions = new WorldCompetitionManager(world, 1);
            Require(competitions.LeagueCount == 25,
                "The world competition manager must create all 25 domestic leagues.");
            WorldCompetitionReport report = competitions.PlayRound(1,
                new DateTime(2026, 8, 15), 20261214);
            Require(report.LeaguesProcessed == 25 && report.MatchesPlayed == 170,
                "One world round must simulate every fixture across all 25 leagues.");
            Require(report.ClubsInvolved == 340 && report.PlayerAppearances >= 3740,
                "Every club and starting player must take part in the world round.");
            double quickAverageGoals = report.MatchesPlayed == 0 ? 0 :
                report.GoalsScored / (double)report.MatchesPlayed;
            Require(quickAverageGoals >= 1.5 && quickAverageGoals <= 3.0 &&
                    report.EventsGenerated >= report.MatchesPlayed * 3,
                "Quick world fixtures must produce a plausible goal average and complete event timelines.");
            Require(world.Clubs.Values.Sum(club => club.Commercial.MatchdayReports.Count) == report.MatchesPlayed,
                "Every world fixture must create exactly one home matchday financial report.");
            Require(world.Clubs.Values.Sum(club => club.Commercial.MatchdayReports.Sum(item => item.TicketRevenue)) > 0,
                "World matchdays must generate ticket income for home clubs.");

            List<MatchDayResult> quickResults = competitions.Leagues.Values
                .SelectMany(league => league.DetailedResults.Values).ToList();
            Require(quickResults.Count == 170,
                "Every non-managed senior fixture must retain a complete quick-match result.");
            foreach (MatchDayResult quick in quickResults)
            {
                int totalGoals = quick.HomeGoals + quick.AwayGoals;
                Require(quick.PlayerPerformances.Count >= 22 &&
                        quick.PlayerPerformances.Sum(item => item.Goals) == totalGoals &&
                        quick.PlayerPerformances.Sum(item => item.Assists) <= totalGoals &&
                        quick.Events.Count(item => item.Type == MatchEventType.Goal) == totalGoals,
                    "Quick fixtures must reconcile scorelines, scorers, assists and goal events.");
                Require(quick.PlayerPerformances.Where(item => item.MinutesPlayed > 0)
                        .All(item => item.Rating >= 1m && item.Rating <= 10m) &&
                        quick.PlayerPerformances.All(item => item.YellowCards <= 2 && item.RedCards <= 1) &&
                        quick.Events.Count(item => item.Type == MatchEventType.YellowCard) ==
                            quick.PlayerPerformances.Sum(item => item.YellowCards) &&
                        quick.Events.Count(item => item.Type == MatchEventType.RedCard) ==
                            quick.PlayerPerformances.Sum(item => item.RedCards) &&
                        quick.Substitutions.Count == quick.Events.Count(item =>
                            item.Type == MatchEventType.Substitution),
                    "Quick fixtures must produce valid ratings, cards and substitution event records.");
                Require(quick.HomeStatistics.Goals == quick.HomeGoals &&
                        quick.AwayStatistics.Goals == quick.AwayGoals &&
                        quick.HomeStatistics.Shots >= quick.HomeStatistics.ShotsOnTarget &&
                        quick.HomeStatistics.ShotsOnTarget >= quick.HomeGoals &&
                        quick.AwayStatistics.Shots >= quick.AwayStatistics.ShotsOnTarget &&
                        quick.AwayStatistics.ShotsOnTarget >= quick.AwayGoals &&
                        quick.HomeStatistics.Possession + quick.AwayStatistics.Possession == 100 &&
                        quick.HomeStatistics.PassesCompleted <= quick.HomeStatistics.PassesAttempted &&
                        quick.AwayStatistics.PassesCompleted <= quick.AwayStatistics.PassesAttempted,
                    "Quick fixtures must keep team score, shot, possession and passing summaries internally consistent.");
                Require(quick.PlayerPerformances.Take(quick.HomePlayerCount)
                            .Sum(item => item.MinutesPlayed) <= 990 &&
                        quick.PlayerPerformances.Take(quick.HomePlayerCount)
                            .Sum(item => item.MinutesPlayed) >= 900 &&
                        quick.PlayerPerformances.Skip(quick.HomePlayerCount)
                            .Sum(item => item.MinutesPlayed) <= 990 &&
                        quick.PlayerPerformances.Skip(quick.HomePlayerCount)
                            .Sum(item => item.MinutesPlayed) >= 900,
                    "Quick fixtures must account for eleven players' minutes and planned substitutions on both teams.");
            }

            foreach (FootballCountry country in world.World.Countries)
            foreach (LeagueDefinition definition in country.Leagues)
            {
                LeagueSeason league = competitions.GetLeague(definition.Id);
                Require(league.Table.Standings.Sum(row => row.Played) == definition.ClubIds.Count,
                    "Every club must have exactly one league match recorded after the world round.");
                Require(league.DetailedResults.Count == definition.ClubIds.Count / 2,
                    "Every fixture in the round must retain its detailed match result.");
                foreach (string clubId in definition.ClubIds)
                    Require(world.Clubs[clubId].CompetitionHistory.MatchesPlayed == 1,
                        "Every club must retain its completed match in permanent competition history.");
            }

            bool duplicateRejected = false;
            try { competitions.PlayRound(1, new DateTime(2026, 8, 15), 20261214); }
            catch (InvalidOperationException) { duplicateRejected = true; }
            Require(duplicateRejected && competitions.IsRoundPlayed(1),
                "A world competition round must not be processed twice.");
            Require(competitions.HasScheduledRound(27) &&
                    competitions.HasScheduledRound(28) &&
                    competitions.HasScheduledRound(35) &&
                    !competitions.HasScheduledRound(36),
                "All 35 world calendar weeks must remain advanceable through the final continental round.");
            DateTime lastCompetitionRecoveryDate = new DateTime(2026, 8, 15);
            for (int cupRound = 1; cupRound <= 6; cupRound++)
            {
                DateTime cupMatchDate = new DateTime(2026, 8, 18).AddDays((cupRound - 1) * 28);
                RecoverWorldPlayersUntil(world, ref lastCompetitionRecoveryDate, cupMatchDate);
                competitions.DomesticCups.PlayRound(cupRound, cupMatchDate,
                    20270220 ^ (cupRound * 7919));
                WorldCompetitionSaveSnapshot.Capture(competitions).Validate();
            }
            int expectedLateSeasonFixtures = competitions.Leagues.Values.Sum(league =>
                league.Fixtures.Count(fixture => fixture.Round == 27));
            DateTime lateSeasonDate = new DateTime(2027, 2, 13);
            RecoverWorldPlayersUntil(world, ref lastCompetitionRecoveryDate, lateSeasonDate);
            WorldCompetitionReport lateSeasonWeek = competitions.PlayRound(27,
                lateSeasonDate, 20270213);
            Require(lateSeasonWeek.MatchesPlayed == expectedLateSeasonFixtures &&
                    competitions.IsRoundPlayed(27),
                "A late-season world week must simulate exactly its scheduled senior fixtures and advance the career calendar.");
            Require(competitions.GetNextWorldRound() == 2,
                "Out-of-order completed weeks must not cause the career calendar to skip earlier unplayed rounds.");
            WorldCompetitionManager restoredLateSeasonWeek =
                WorldCompetitionSaveSnapshot.Capture(competitions).Restore(world);
            Require(restoredLateSeasonWeek.IsRoundPlayed(27) &&
                    restoredLateSeasonWeek.BTeamCompetitions.PlayedRounds.Contains(27) &&
                    restoredLateSeasonWeek.GetNextWorldRound() == 2,
                "A completed out-of-order late-season week must survive save/load without skipping earlier unplayed calendar weeks.");
            WorldCompetitionSaveSnapshot inconsistentBTeamSave =
                WorldCompetitionSaveSnapshot.Capture(competitions);
            inconsistentBTeamSave.PlayedBTeamRounds = new[] { 1 };
            bool inconsistentBTeamProgressRejected = false;
            try { inconsistentBTeamSave.Validate(); }
            catch (FormatException) { inconsistentBTeamProgressRejected = true; }
            Require(inconsistentBTeamProgressRejected,
                "A save must reject B-team calendar progress that diverges from completed world weeks.");
            WorldCompetitionSaveSnapshot invalidCupProgress =
                WorldCompetitionSaveSnapshot.Capture(competitions);
            invalidCupProgress.DomesticCups[0].CurrentRound = 2;
            bool invalidCupProgressRejected = false;
            try { invalidCupProgress.Validate(); }
            catch (FormatException) { invalidCupProgressRejected = true; }
            Require(invalidCupProgressRejected,
                "A save must reject a domestic cup whose current round skips unfinished bracket fixtures.");
            WorldCompetitionSaveSnapshot invalidLeagueSchedule =
                WorldCompetitionSaveSnapshot.Capture(competitions);
            invalidLeagueSchedule.Leagues[0].Fixtures[0].Round = 2;
            bool invalidLeagueScheduleRejected = false;
            try { invalidLeagueSchedule.Validate(); }
            catch (FormatException) { invalidLeagueScheduleRejected = true; }
            Require(invalidLeagueScheduleRejected,
                "A save must reject a league fixture whose round and matchday do not match.");
            int expectedCupWeekFixtures = competitions.Leagues.Values.Sum(league =>
                league.Fixtures.Count(fixture => fixture.Round == 28));
            DateTime finalCupDate = new DateTime(2027, 2, 20);
            RecoverWorldPlayersUntil(world, ref lastCompetitionRecoveryDate, finalCupDate);
            WorldCompetitionReport finalCupWeek = competitions.PlayRound(28,
                finalCupDate, 20270228);
            Require(finalCupWeek.MatchesPlayed == expectedCupWeekFixtures &&
                    competitions.IsRoundPlayed(28) &&
                    competitions.DomesticCups.IsComplete &&
                    competitions.DomesticCups.Cups.Values.All(cup =>
                        cup.CompletedFixtures.Count == 67),
                "The domestic cup final week must also simulate every senior league fixture scheduled in that same week.");
            WorldCompetitionManager restoredCupWeek =
                WorldCompetitionSaveSnapshot.Capture(competitions).Restore(world);
            Require(restoredCupWeek.IsRoundPlayed(28) &&
                    restoredCupWeek.DomesticCups.IsComplete &&
                    restoredCupWeek.DomesticCups.PlayedRounds.Contains(7),
                "The domestic cup final and its concurrent senior league week must survive save/load.");

            GeneratedFootballWorld calendarWorld = FootballWorldGenerator.Generate(20270229);
            var calendarCompetitions = new WorldCompetitionManager(calendarWorld, 1);
            string calendarClubId = calendarWorld.World.Countries.First().Leagues.First().ClubIds.First();
            LeagueDefinition calendarLeagueDefinition = calendarWorld.World.Countries
                .SelectMany(country => country.Leagues)
                .Single(item => item.ClubIds.Contains(calendarClubId));
            LeagueSeason completedClubLeague = calendarCompetitions.GetLeague(calendarLeagueDefinition.Id);
            for (int index = 0; index < completedClubLeague.Fixtures.Count; index++)
                completedClubLeague.PlayFixture(index, new MatchSimulationSettings(20270229 ^ index, 1.0, 1.0));
            var calendarCareer = new CareerState("calendar_after_league_validation",
                calendarClubId, new DateTime(2026, 8, 15));
            var calendarUi = new TactiqonCareerUiDataSource(calendarWorld, calendarClubId,
                calendarCompetitions, calendarCareer);
            Require(calendarUi.HasNextMatchday &&
                    calendarUi.NextMatchdayLabel.Contains("Volný týden"),
                "The match hub must allow calendar advancement when the managed club has finished its league before the world season ends.");
            int expectedRestWeekMatches = calendarCompetitions.Leagues.Values.Sum(league =>
                league.Fixtures.Where((fixture, index) =>
                    fixture.Round == 1 && !league.IsFixturePlayed(index)).Count());
            calendarUi.PlayNextMatchday();
            Require(calendarCompetitions.IsRoundPlayed(1) &&
                    calendarCompetitions.GetNextWorldRound() == 2 &&
                    !calendarUi.HasLiveMatch &&
                    calendarUi.LastMatchdayMatchCount == expectedRestWeekMatches,
                "A scheduled rest week must advance the world calendar without inventing a managed fixture or blocking later rounds.");

            GeneratedFootballWorld gapWorld = FootballWorldGenerator.Generate(20270230);
            string gapClubId = gapWorld.World.Countries.First().Leagues.First().ClubIds.First();
            var gapCompetitions = new WorldCompetitionManager(gapWorld, 1);
            LeagueDefinition gapDefinition = gapWorld.World.Countries.SelectMany(country => country.Leagues)
                .Single(item => item.ClubIds.Contains(gapClubId));
            LeagueSeason gapLeague = gapCompetitions.GetLeague(gapDefinition.Id);
            int playedEarlierFixtureIndex = gapLeague.Fixtures
                .Select((fixture, index) => new { fixture, index })
                .Where(item => item.fixture.Round == 1 &&
                    (item.fixture.HomeClubId == gapClubId || item.fixture.AwayClubId == gapClubId))
                .Select(item => item.index).Single();
            gapLeague.PlayFixture(playedEarlierFixtureIndex,
                new MatchSimulationSettings(20270230 ^ playedEarlierFixtureIndex, 1.0, 1.0));
            var gapCareer = new CareerState("career_rest_week_gap_validation",
                gapClubId, new DateTime(2026, 8, 15));
            var gapUi = new TactiqonCareerUiDataSource(gapWorld, gapClubId,
                gapCompetitions, gapCareer);
            Require(gapUi.NextMatchdayLabel.Contains("Volný týden"),
                "A future managed fixture must not be pulled forward into an earlier scheduled rest week.");
            int expectedGapWeekMatches = gapCompetitions.Leagues.Values.Sum(league =>
                league.Fixtures.Where((fixture, index) =>
                    fixture.Round == 1 && !league.IsFixturePlayed(index)).Count());
            gapUi.PlayNextMatchday();
            Require(gapCompetitions.IsRoundPlayed(1) &&
                    gapCompetitions.GetNextWorldRound() == 2 &&
                    !gapUi.HasLiveMatch &&
                    gapUi.LastMatchdayMatchCount == expectedGapWeekMatches,
                "The career calendar must finish a rest week before opening the managed club's later fixture.");
        }

        private static void ValidateDeferredLiveWorldRound()
        {
            GeneratedFootballWorld world = FootballWorldGenerator.Generate(20261215);
            var competitions = new WorldCompetitionManager(world, 1);
            LeagueDefinition leagueDefinition = world.World.Countries
                .SelectMany(country => country.Leagues).First();
            LeagueSeason league = competitions.GetLeague(leagueDefinition.Id);
            int fixtureIndex = Enumerable.Range(0, league.Fixtures.Count)
                .First(index => league.Fixtures[index].Round == 1);
            LeagueFixture fixture = league.Fixtures[fixtureIndex];
            Club home = world.Clubs[fixture.HomeClubId];
            Club away = world.Clubs[fixture.AwayClubId];
            MatchFormation formation = MatchFormation.Create433();
            MatchLineup homeLineup = MatchSquadAnalyzer.CreateLineup(home,
                MatchSquadAnalyzer.RecommendFirstTeam(home, formation));
            MatchLineup awayLineup = MatchSquadAnalyzer.CreateLineup(away,
                MatchSquadAnalyzer.RecommendFirstTeam(away, formation));
            var tactics = new MatchTactics(pressing: 55, tempo: 52, width: 50,
                defensiveLine: 50, mentality: 54);
            Player trackedHomePlayer = homeLineup.StartingEleven[0];
            int homePlayerMatchesBefore = trackedHomePlayer.CareerHistory.MatchesPlayed;

            WorldCompetitionReport partial = competitions.PlayRound(1,
                new DateTime(2026, 8, 15), 20261215, home.Id, homeLineup, tactics,
                deferManagedMatch: true);
            Require(partial.MatchesPlayed == 169 && !competitions.IsRoundPlayed(1) &&
                    !competitions.IsReadyToFinalize && !competitions.IsSeasonReadyToFinalize,
                "A deferred live fixture must leave exactly one match uncommitted and prevent season finalization.");
            Require(!league.IsFixturePlayed(fixtureIndex),
                "The managed fixture must not enter the league table before live full-time.");

            var live = new LiveMatchController(home, away, homeLineup, awayLineup,
                tactics, new MatchTactics(48, 50, 50, 48, 50),
                competitions.GetDeferredManagedMatchSettings());
            live.Start();
            int safety = 0;
            while (!live.IsComplete && safety++ < 100)
            {
                if (live.State == MatchPlaybackState.HalfTime) live.ContinueAfterHalfTime();
                else live.AdvanceFrame(2.0);
            }
            Require(live.IsComplete && live.Result != null,
                "The managed match must reach full-time through the live controller.");
            Require(live.Result.PlayerPerformances.Any(item =>
                    item.Player.Id == trackedHomePlayer.Id && item.MinutesPlayed > 0),
                "The tracked first-team player must have a recorded appearance in the live match result.");

            WorldCompetitionReport completed = competitions.CompleteDeferredManagedMatch(live.Result);
            Require(completed.MatchesPlayed == 170 && competitions.IsRoundPlayed(1),
                "Full-time must commit the managed result and complete the world round.");
            Require(league.IsFixturePlayed(fixtureIndex) && league.DetailedResults.ContainsKey(fixtureIndex),
                "The managed live result must be recorded exactly once in the league season.");
            Require(home.CompetitionHistory.MatchesPlayed == 1 && away.CompetitionHistory.MatchesPlayed == 1,
                "The live result must be recorded in both clubs' permanent histories.");
            Require(home.Commercial.MatchdayReports.Count == 1,
                "The managed home club must receive one matchday financial report after full-time.");
            Require(trackedHomePlayer.Condition.LastMatchDate.Date == new DateTime(2026, 8, 15),
                "The live match must persist the tracked player's actual appearance date.");
            bool trackedPlayerReusedByBTeam = competitions.BTeamCompetitions.Leagues.Values
                .SelectMany(item => item.DetailedResults.Values)
                .SelectMany(item => item.PlayerPerformances)
                .Any(item => item.Player.Id == trackedHomePlayer.Id && item.MinutesPlayed > 0);
            Require(!trackedPlayerReusedByBTeam,
                "A first-team player who completed the managed match must not be reused in a B-team fixture two days later.");
            Require(trackedHomePlayer.CareerHistory.MatchesPlayed == homePlayerMatchesBefore + 1,
                "The live match must record player career statistics exactly once at full-time.");
        }

        private static void ValidateManagedCupAndChampionsLeagueFixtures()
        {
            GeneratedFootballWorld world = FootballWorldGenerator.Generate(20261220);
            DateTime worldDate = new DateTime(2026, 8, 15);
            MatchFormation formation = MatchFormation.Create433();
            var tactics = new MatchTactics(pressing: 55, tempo: 52, width: 50,
                defensiveLine: 50, mentality: 54);

            var cupCompetitions = new WorldCompetitionManager(world, 1);
            KnockoutCompetitionSeason casteliaCup = cupCompetitions.DomesticCups.GetCup("castelia");
            string cupManagedClubId = casteliaCup.CurrentFixtures[0].HomeClubId;
            Club cupManagedClub = world.Clubs[cupManagedClubId];
            MatchLineup cupLineup = MatchSquadAnalyzer.CreateLineup(cupManagedClub,
                MatchSquadAnalyzer.RecommendFirstTeam(cupManagedClub, formation));
            cupCompetitions.PlayRound(4, worldDate, 20261220, cupManagedClubId,
                cupLineup, tactics, deferManagedMatch: true);
            Require(cupCompetitions.HasDeferredManagedMatch &&
                    cupCompetitions.DeferredMatchKind == 0,
                "The managed senior league match must be the first live fixture in a multi-competition week.");
            LiveMatchController leagueController = StartDeferredValidationMatch(cupCompetitions);
            CompleteDeferredValidationMatch(leagueController);
            cupCompetitions.CompleteDeferredManagedMatch(leagueController.Result);
            Require(cupCompetitions.HasDeferredManagedMatch &&
                    cupCompetitions.DeferredMatchKind == 3,
                "After the league match, the managed club's domestic cup tie must be queued as a live match.");

            LiveMatchController cupController = StartDeferredValidationMatch(cupCompetitions);
            WorldCompetitionSaveSnapshot cupSnapshot = WorldCompetitionSaveSnapshot.FromJson(
                WorldCompetitionSaveSnapshot.Capture(cupCompetitions).ToJson());
            cupCompetitions = cupSnapshot.Restore(world);
            cupController = cupCompetitions.DeferredLiveController;
            Require(cupController != null && cupCompetitions.DeferredMatchKind == 3,
                "A pending domestic cup match must survive a complete save and restore.");
            CompleteDeferredValidationMatch(cupController);
            cupCompetitions.CompleteDeferredManagedMatch(cupController.Result);
            Require(cupCompetitions.IsRoundPlayed(4) &&
                    cupCompetitions.DomesticCups.PlayedRounds.Contains(1),
                "The world round and domestic cup round must commit only after the managed cup tie reaches full-time.");

            GeneratedFootballWorld championsWorld = FootballWorldGenerator.Generate(20261221);
            var championsCompetitions = new WorldCompetitionManager(championsWorld, 1);
            string championsManagedClubId = championsCompetitions.ChampionsLeague.Participants[0];
            Club championsManagedClub = championsWorld.Clubs[championsManagedClubId];
            MatchLineup championsLineup = MatchSquadAnalyzer.CreateLineup(championsManagedClub,
                MatchSquadAnalyzer.RecommendFirstTeam(championsManagedClub, formation));
            championsCompetitions.PlayRound(2, worldDate, 20261221,
                championsManagedClubId, championsLineup, tactics, deferManagedMatch: true);
            Require(championsCompetitions.HasDeferredManagedMatch &&
                    championsCompetitions.DeferredMatchKind == 0,
                "The Champions League week must first defer the managed domestic league fixture.");
            LiveMatchController championsLeagueController = StartDeferredValidationMatch(championsCompetitions);
            CompleteDeferredValidationMatch(championsLeagueController);
            championsCompetitions.CompleteDeferredManagedMatch(championsLeagueController.Result);
            Require(championsCompetitions.HasDeferredManagedMatch &&
                    championsCompetitions.DeferredMatchKind == 4,
                "The managed Champions League league-phase fixture must follow the domestic league match.");

            LiveMatchController europeanController = StartDeferredValidationMatch(championsCompetitions);
            europeanController.AdvanceFrame(0.5);
            europeanController.Pause();
            Require(europeanController.HomeLineup.Bench.Count > 0 &&
                    europeanController.HomeLineup.StartingEleven.Count == 11,
                "The managed Champions League lineup must provide a valid starter and substitute for the decision-journal test.");
            string playerOffId = europeanController.HomeLineup.StartingEleven[10].Id;
            string instructedPlayerId = europeanController.HomeLineup.StartingEleven[9].Id;
            string playerOnId = europeanController.HomeLineup.Bench[0].Id;
            var changedHomeTactics = new MatchTactics(72, 66, 58, 61, 74);
            var playerInstruction = new MatchPlayerInstruction(instructedPlayerId,
                MatchPlayerRole.CentralMidfielder, MatchPlayerFocus.Press);
            europeanController.QueueSubstitution(true, playerOffId, playerOnId);
            europeanController.ChangeTactics(true, changedHomeTactics);
            europeanController.ChangePlayerInstruction(true, playerInstruction);
            LiveMatchControllerSaveSnapshot decisionCheckpoint = europeanController.CaptureSaveSnapshot();
            Require(decisionCheckpoint.Decisions.Length == 3 &&
                    decisionCheckpoint.Decisions.Any(item => item.Kind == (int)LiveMatchDecisionKind.Substitution &&
                        item.PlayerOffId == playerOffId && item.PlayerOnId == playerOnId) &&
                    decisionCheckpoint.Decisions.Any(item => item.Kind == (int)LiveMatchDecisionKind.Tactics &&
                        item.Tactics != null && item.Tactics.Pressing == 72) &&
                    decisionCheckpoint.Decisions.Any(item => item.Kind == (int)LiveMatchDecisionKind.Instruction &&
                        item.Instruction != null && item.Instruction.PlayerId == instructedPlayerId &&
                        item.Instruction.Focus == (int)MatchPlayerFocus.Press),
                "The live-match checkpoint must contain the scheduled substitution and tactical change before saving.");
            double savedEuropeanProgress = europeanController.MinuteProgress;
            int savedEuropeanMinute = europeanController.CurrentMinute;
            string saveDirectory = Path.Combine(Path.GetTempPath(),
                "TactiqonChampionsLiveSave_" + Guid.NewGuid().ToString("N"));
            try
            {
                var career = new CareerState("champions_live_save_validation",
                    championsManagedClubId, 1, worldDate);
                var saveStore = new CareerSaveStore(saveDirectory);
                saveStore.SaveFull(career, championsWorld, championsCompetitions,
                    "champions_live", new DateTime(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc));
                CareerSaveEnvelope loadedCareer = saveStore.LoadFull("champions_live");
                GeneratedFootballWorld restoredWorld = loadedCareer.RestoreWorld();
                championsCompetitions = loadedCareer.RestoreCompetitions(restoredWorld);
                europeanController = championsCompetitions.DeferredLiveController;
                LiveMatchControllerSaveSnapshot restoredDecisionCheckpoint =
                    europeanController == null ? null : europeanController.CaptureSaveSnapshot();
                Require(loadedCareer.RestoreCareerState().ActiveClubId == championsManagedClubId &&
                        europeanController != null && championsCompetitions.DeferredMatchKind == 4 &&
                        europeanController.State == MatchPlaybackState.Paused &&
                        europeanController.CurrentMinute == savedEuropeanMinute &&
                        Math.Abs(europeanController.MinuteProgress - savedEuropeanProgress) < 0.000001 &&
                        restoredDecisionCheckpoint != null &&
                        restoredDecisionCheckpoint.Decisions.Length == 3 &&
                        restoredDecisionCheckpoint.Decisions.Any(item =>
                            item.Kind == (int)LiveMatchDecisionKind.Substitution &&
                            item.PlayerOffId == playerOffId && item.PlayerOnId == playerOnId) &&
                        restoredDecisionCheckpoint.Decisions.Any(item =>
                            item.Kind == (int)LiveMatchDecisionKind.Tactics &&
                            item.Tactics != null && item.Tactics.Pressing == 72) &&
                        europeanController.HomePlannedSubstitutions.Any(item =>
                            item.PlayerOffId == playerOffId && item.PlayerOnId == playerOnId) &&
                        europeanController.HomeTactics.Pressing == 72 &&
                        restoredDecisionCheckpoint.Decisions.Any(item =>
                            item.Kind == (int)LiveMatchDecisionKind.Instruction &&
                            item.Instruction != null && item.Instruction.PlayerId == instructedPlayerId &&
                            item.Instruction.Focus == (int)MatchPlayerFocus.Press) &&
                        europeanController.GetPlayerInstruction(true, instructedPlayerId) != null &&
                        europeanController.GetPlayerInstruction(true, instructedPlayerId).Focus == MatchPlayerFocus.Press,
                    "A full career restore must replay the manager's substitution, tactical change and individual player instruction as well as the live match clock.");
                CompleteDeferredValidationMatch(europeanController);
                championsCompetitions.CompleteDeferredManagedMatch(europeanController.Result);
                Require(championsCompetitions.IsRoundPlayed(2) &&
                        championsCompetitions.ChampionsLeague.PlayedLeagueRounds.Contains(1) &&
                        championsCompetitions.ChampionsLeague.LeagueResults.Count == 12,
                    "A restored live Champions League match must finish and commit its world round exactly once.");
            }
            finally
            {
                if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
            }
            Require(championsCompetitions.IsRoundPlayed(2) &&
                    championsCompetitions.ChampionsLeague.PlayedLeagueRounds.Contains(1) &&
                    championsCompetitions.ChampionsLeague.LeagueResults.Count == 12,
                "The Champions League round and world calendar must commit after the managed European match reaches full-time.");

            // Exercise the later European phases independently: the playoff must
            // produce the round-of-16 bracket before a managed knockout tie can defer.
            var europeanPhases = new ChampionsLeagueSeason(championsWorld, 1, 20261222);
            DateTime lastEuropeanRecoveryDate = worldDate;
            for (int round = 1; round <= ChampionsLeagueSeason.LeaguePhaseRounds; round++)
            {
                DateTime europeanMatchDate = worldDate.AddDays(round * 7);
                RecoverWorldPlayersUntil(championsWorld, ref lastEuropeanRecoveryDate, europeanMatchDate);
                europeanPhases.PlayLeagueRound(round, europeanMatchDate, 20261222 ^ round);
            }
            Require(europeanPhases.IsLeaguePhaseComplete &&
                    europeanPhases.Standings.Count == 24,
                "The Champions League league phase must be complete before testing later live phases.");

            string playoffManagedClubId = europeanPhases.Standings[8].ClubId;
            DateTime playoffMatchDate = worldDate.AddDays(70);
            RecoverWorldPlayersUntil(championsWorld, ref lastEuropeanRecoveryDate, playoffMatchDate);
            KnockoutFixture playoffFixture = europeanPhases.PlayPlayoffWithDeferredManagedFixture(
                playoffMatchDate, 20261223, playoffManagedClubId);
            Require(playoffFixture != null &&
                    (playoffFixture.HomeClubId == playoffManagedClubId ||
                     playoffFixture.AwayClubId == playoffManagedClubId),
                "A managed club in playoff places must receive a deferred live Champions League playoff tie.");
            Club playoffHome = championsWorld.Clubs[playoffFixture.HomeClubId];
            Club playoffAway = championsWorld.Clubs[playoffFixture.AwayClubId];
            MatchLineup playoffHomeLineup = MatchSquadAnalyzer.CreateLineup(playoffHome,
                MatchSquadAnalyzer.RecommendFirstTeam(playoffHome, formation));
            MatchLineup playoffAwayLineup = MatchSquadAnalyzer.CreateLineup(playoffAway,
                MatchSquadAnalyzer.RecommendFirstTeam(playoffAway, formation));
            var playoffLive = new LiveMatchController(playoffHome, playoffAway,
                playoffHomeLineup, playoffAwayLineup, tactics, tactics,
                new MatchDaySettings(20261223, 1, worldDate.AddDays(70), 65,
                    "validation_champions_playoff"));
            playoffLive.Start();
            CompleteDeferredValidationMatch(playoffLive);
            europeanPhases.CompleteDeferredPlayoffFixture(playoffLive.Result);
            Require(europeanPhases.IsPlayoffComplete &&
                    europeanPhases.PlayoffQualifiers.Count == 12 &&
                    europeanPhases.Knockout != null,
                "Completing the managed playoff tie must create the twelve playoff qualifiers and round-of-16 bracket.");

            WorldCompetitionSaveSnapshot.ChampionsLeagueData playoffSave =
                WorldCompetitionSaveSnapshot.ChampionsLeagueData.Capture(europeanPhases);
            WorldCompetitionSaveSnapshot.ChampionsLeagueData restoredPlayoffSave =
                JsonUtility.FromJson<WorldCompetitionSaveSnapshot.ChampionsLeagueData>(
                    JsonUtility.ToJson(playoffSave));
            restoredPlayoffSave.Validate(europeanPhases.SeasonNumber);
            europeanPhases = restoredPlayoffSave.Restore(championsWorld);
            Require(europeanPhases.IsPlayoffComplete &&
                    europeanPhases.PlayoffQualifiers.Count == 12 &&
                    europeanPhases.Knockout != null &&
                    europeanPhases.Knockout.CurrentFixtures.Count == 8,
                "Saving and restoring the completed Champions League playoff must preserve all qualifiers and the round-of-16 bracket.");

            string knockoutManagedClubId = europeanPhases.Knockout.CurrentFixtures[0].HomeClubId;
            DateTime knockoutMatchDate = worldDate.AddDays(84);
            RecoverWorldPlayersUntil(championsWorld, ref lastEuropeanRecoveryDate, knockoutMatchDate);
            KnockoutFixture knockoutFixture = europeanPhases.PlayKnockoutRoundWithDeferredManagedFixture(
                knockoutMatchDate, 20261224, knockoutManagedClubId);
            Require(knockoutFixture != null &&
                    (knockoutFixture.HomeClubId == knockoutManagedClubId ||
                     knockoutFixture.AwayClubId == knockoutManagedClubId),
                "A managed club in the Champions League knockout bracket must receive a deferred live tie.");
            Club knockoutHome = championsWorld.Clubs[knockoutFixture.HomeClubId];
            Club knockoutAway = championsWorld.Clubs[knockoutFixture.AwayClubId];
            MatchLineup knockoutHomeLineup = MatchSquadAnalyzer.CreateLineup(knockoutHome,
                MatchSquadAnalyzer.RecommendFirstTeam(knockoutHome, formation));
            MatchLineup knockoutAwayLineup = MatchSquadAnalyzer.CreateLineup(knockoutAway,
                MatchSquadAnalyzer.RecommendFirstTeam(knockoutAway, formation));
            var knockoutLive = new LiveMatchController(knockoutHome, knockoutAway,
                knockoutHomeLineup, knockoutAwayLineup, tactics, tactics,
                new MatchDaySettings(20261224, 1, worldDate.AddDays(84), 65,
                    "validation_champions_knockout"));
            knockoutLive.Start();
            CompleteDeferredValidationMatch(knockoutLive);
            europeanPhases.CompleteDeferredKnockoutFixture(knockoutLive.Result);
            Require(europeanPhases.Knockout.CompletedFixtures.Any(item =>
                    item.Round == knockoutFixture.Round && item.Index == knockoutFixture.Index &&
                    item.Result != null && item.WinnerClubId != null),
                "The managed Champions League knockout tie must be recorded after its live match reaches full-time.");

            WorldCompetitionSaveSnapshot.ChampionsLeagueData knockoutSave =
                WorldCompetitionSaveSnapshot.ChampionsLeagueData.Capture(europeanPhases);
            WorldCompetitionSaveSnapshot.ChampionsLeagueData restoredKnockoutSave =
                JsonUtility.FromJson<WorldCompetitionSaveSnapshot.ChampionsLeagueData>(
                    JsonUtility.ToJson(knockoutSave));
            restoredKnockoutSave.Validate(europeanPhases.SeasonNumber);
            ChampionsLeagueSeason restoredKnockoutSeason = restoredKnockoutSave.Restore(championsWorld);
            Require(restoredKnockoutSeason.IsPlayoffComplete &&
                    restoredKnockoutSeason.PlayoffQualifiers.Count == 12 &&
                    restoredKnockoutSeason.Knockout != null &&
                    restoredKnockoutSeason.Knockout.CompletedFixtures.Any(item =>
                        item.Round == knockoutFixture.Round && item.Index == knockoutFixture.Index &&
                        item.Result != null && item.WinnerClubId != null),
                "Saving and restoring the Champions League knockout phase must preserve completed live ties and the active bracket.");
        }

        private static LiveMatchController StartDeferredValidationMatch(
            WorldCompetitionManager competitions)
        {
            var controller = new LiveMatchController(
                competitions.DeferredHomeClub, competitions.DeferredAwayClub,
                competitions.DeferredHomeLineup, competitions.DeferredAwayLineup,
                competitions.DeferredHomeTactics, competitions.DeferredAwayTactics,
                competitions.GetDeferredManagedMatchSettings());
            controller.Start();
            competitions.RegisterDeferredLiveController(controller);
            return controller;
        }

        private static void CompleteDeferredValidationMatch(LiveMatchController controller)
        {
            int safety = 0;
            while (!controller.IsComplete && safety++ < 100)
            {
                if (controller.State == MatchPlaybackState.Paused)
                    controller.Resume();
                else if (controller.State == MatchPlaybackState.HalfTime)
                    controller.ContinueAfterHalfTime();
                else if (controller.State == MatchPlaybackState.Running)
                    controller.AdvanceFrame(2.0);
                else
                    break;
            }
            Require(controller.IsComplete && controller.Result != null,
                "A managed competition fixture must reach full-time through the live match controller.");
        }

        private static void ValidateOptionalLiveYouthMatches()
        {
            GeneratedFootballWorld world = FootballWorldGenerator.Generate(20261216);
            var competitions = new WorldCompetitionManager(world, 1);
            Club managedClub = world.Clubs.Values.First(club =>
                !string.IsNullOrWhiteSpace(club.BTeamLeagueId));
            DateTime worldRoundDate = new DateTime(2026, 8, 15);

            competitions.BTeamCompetitions.PrepareForMatchDate(worldRoundDate.AddDays(2));
            LeagueSeason bTeamLeague = competitions.BTeamCompetitions.GetLeague(managedClub.BTeamLeagueId);
            int bTeamFixtureIndex = Enumerable.Range(0, bTeamLeague.Fixtures.Count)
                .First(index => bTeamLeague.Fixtures[index].Round == 1 &&
                    (bTeamLeague.Fixtures[index].HomeClubId == managedClub.Id ||
                     bTeamLeague.Fixtures[index].AwayClubId == managedClub.Id));
            competitions = PlayOptionalLiveFixture(competitions, world, ClubTeamType.BTeam,
                bTeamLeague.LeagueId, bTeamFixtureIndex, managedClub.Id, worldRoundDate.AddDays(2),
                20261216, true);

            LeagueSeason u19League = competitions.AcademyCompetitions.Leagues.Values
                .Where(item => item.LeagueId.IndexOf("u19", StringComparison.OrdinalIgnoreCase) >= 0)
                .First(item => item.Fixtures.Any(fixture => fixture.Round == 1 &&
                    (fixture.HomeClubId == managedClub.Id || fixture.AwayClubId == managedClub.Id)));
            int u19FixtureIndex = Enumerable.Range(0, u19League.Fixtures.Count)
                .First(index => u19League.Fixtures[index].Round == 1 &&
                    (u19League.Fixtures[index].HomeClubId == managedClub.Id ||
                     u19League.Fixtures[index].AwayClubId == managedClub.Id));
            competitions = PlayOptionalLiveFixture(competitions, world, ClubTeamType.U19,
                u19League.LeagueId, u19FixtureIndex, managedClub.Id, worldRoundDate, 20261217, true);

            LeagueSeason u15League = competitions.AcademyCompetitions.Leagues.Values
                .Where(item => item.LeagueId.IndexOf("u15", StringComparison.OrdinalIgnoreCase) >= 0)
                .First(item => item.Fixtures.Any(fixture => fixture.Round == 1 &&
                    (fixture.HomeClubId == managedClub.Id || fixture.AwayClubId == managedClub.Id)));
            int u15FixtureIndex = Enumerable.Range(0, u15League.Fixtures.Count)
                .First(index => u15League.Fixtures[index].Round == 1 &&
                    (u15League.Fixtures[index].HomeClubId == managedClub.Id ||
                     u15League.Fixtures[index].AwayClubId == managedClub.Id));
            competitions = PlayOptionalLiveFixture(competitions, world, ClubTeamType.U15,
                u15League.LeagueId, u15FixtureIndex, managedClub.Id, worldRoundDate, 20261218, false);

            WorldCompetitionReport report = competitions.PlayRound(1, worldRoundDate, 20261219);
            Require(report.MatchesPlayed == 170 && competitions.IsRoundPlayed(1) &&
                    competitions.BTeamCompetitions.PlayedRounds.Contains(1),
                "A world round must simulate every remaining AI fixture after optional B-team and academy live matches.");
            Require(competitions.BTeamCompetitions.GetLeague(managedClub.BTeamLeagueId)
                        .DetailedResults.ContainsKey(bTeamFixtureIndex) &&
                    competitions.AcademyCompetitions.GetLeague(u19League.LeagueId)
                        .DetailedResults.ContainsKey(u19FixtureIndex) &&
                    competitions.AcademyCompetitions.GetLeague(u15League.LeagueId)
                        .DetailedResults.ContainsKey(u15FixtureIndex),
                "Manually played B-team, U19 and U15 fixtures must remain recorded exactly once when their world round is simulated.");
        }

        private static WorldCompetitionManager PlayOptionalLiveFixture(
            WorldCompetitionManager competitions, GeneratedFootballWorld world,
            ClubTeamType team, string leagueId, int fixtureIndex, string managedClubId,
            DateTime matchDate, int seed, bool verifySaveRestore)
        {
            competitions.PrepareOptionalManagedMatch(leagueId, fixtureIndex,
                team, matchDate, seed, managedClubId);
            var controller = new LiveMatchController(
                world.Clubs[GetFixtureClubId(competitions, team, leagueId, fixtureIndex, true)],
                world.Clubs[GetFixtureClubId(competitions, team, leagueId, fixtureIndex, false)],
                competitions.DeferredHomeLineup, competitions.DeferredAwayLineup,
                competitions.DeferredHomeTactics, competitions.DeferredAwayTactics,
                competitions.GetDeferredManagedMatchSettings());
            controller.Start();
            competitions.RegisterDeferredLiveController(controller);

            if (verifySaveRestore)
            {
                WorldCompetitionSaveSnapshot snapshot = WorldCompetitionSaveSnapshot.FromJson(
                    WorldCompetitionSaveSnapshot.Capture(competitions).ToJson());
                competitions = snapshot.Restore(world);
                controller = competitions.DeferredLiveController;
                Require(controller != null && !controller.IsComplete,
                    "An active optional youth match must restore its live controller from a career competition save.");
            }

            int safety = 0;
            while (!controller.IsComplete && safety++ < 100)
            {
                if (controller.State == MatchPlaybackState.HalfTime)
                    controller.ContinueAfterHalfTime();
                else
                    controller.AdvanceFrame(2.0);
            }
            Require(controller.IsComplete && controller.Result != null,
                "An optional B-team or academy match must reach full-time through the shared live controller.");
            competitions.CompleteDeferredManagedMatch(controller.Result);

            LeagueSeason league = team == ClubTeamType.BTeam
                ? competitions.BTeamCompetitions.GetLeague(leagueId)
                : competitions.AcademyCompetitions.GetLeague(leagueId);
            Require(league.IsFixturePlayed(fixtureIndex) &&
                    league.DetailedResults.ContainsKey(fixtureIndex),
                "The optional live match result must be committed to its original youth competition.");
            return competitions;
        }

        private static string GetFixtureClubId(WorldCompetitionManager competitions,
            ClubTeamType team, string leagueId, int fixtureIndex, bool home)
        {
            LeagueSeason league = team == ClubTeamType.BTeam
                ? competitions.BTeamCompetitions.GetLeague(leagueId)
                : competitions.AcademyCompetitions.GetLeague(leagueId);
            LeagueFixture fixture = league.Fixtures[fixtureIndex];
            return home ? fixture.HomeClubId : fixture.AwayClubId;
        }

        private static void ValidatePlayerClubRequests()
        {
            GeneratedFootballWorld transferWorld = FootballWorldGenerator.Generate(20261222);
            Club transferClub = transferWorld.Clubs["valtorra_t1_c01"];
            foreach (Player player in transferClub.Squads.GetAllPlayers())
                player.Condition.AdjustMorale(40);
            DateTime requestDate = new DateTime(2029, 1, 15);
            Player transferTarget = transferClub.Squad.OrderByDescending(item => item.OverallRating).First();
            transferTarget.TransferContract(requestDate, requestDate.AddDays(90),
                transferTarget.Contract.WeeklyWage);
            transferTarget.Condition.AdjustMorale(-100);
            int highestTransferDesire = PlayerTransferDesireAssessment.Evaluate(
                transferClub, transferTarget, requestDate).InterestScore;
            Require(highestTransferDesire >= 70,
                "A key player with low morale and a short contract must reach the transfer-request threshold.");

            TransferMarket transferMarket = TransferMarket.ForWorld(transferWorld);
            IReadOnlyList<PlayerClubRequest> transferRequests =
                transferMarket.ReviewPlayerRequests(requestDate);
            PlayerClubRequest transferRequest = transferRequests.FirstOrDefault(item =>
                item.PlayerId == transferTarget.Id &&
                item.Type == PlayerClubRequestType.Transfer);
            Require(transferRequest != null &&
                    transferRequest.Status == PlayerClubRequestStatus.Pending,
                "A severely dissatisfied key player must be able to submit a pending transfer request.");

            int squadCountBeforeApproval = transferClub.Squads.GetAllPlayers().Count;
            transferMarket.RespondToPlayerRequest(transferRequest.Id,
                PlayerClubRequestResponse.ApproveTransfer, requestDate);
            Require(transferRequest.Status == PlayerClubRequestStatus.Accepted &&
                    transferMarket.HasApprovedTransferRequest(transferTarget.Id, requestDate) &&
                    transferClub.Squads.GetAllPlayers().Count == squadCountBeforeApproval,
                "Approving a transfer request must authorize negotiations without automatically moving the player.");
            Require(transferClub.Dynamics.ManagementTrust == 48 &&
                    transferClub.Dynamics.TeamMorale == 59,
                "Approving a departure request must have a modest, persistent effect on club trust and team morale.");

            PlayerContractOfferAssessment pressuredRenewal = transferMarket.NegotiateContractRenewal(
                transferClub.Id, transferTarget.Id, requestDate,
                transferTarget.Contract.EndDate.AddYears(2), 0);
            PlayerContractOfferAssessment neutralRenewal = PlayerContractOfferAssessment.Evaluate(
                transferTarget, 0, requestDate, transferTarget.Contract.EndDate.AddYears(2),
                true, 0, false);
            Require(pressuredRenewal.HasApprovedTransferRequest &&
                    pressuredRenewal.TransferDesirePressure >= 70 &&
                    pressuredRenewal.RequiredWeeklyWage > neutralRenewal.RequiredWeeklyWage &&
                    pressuredRenewal.InterestScore < neutralRenewal.InterestScore,
                "A player who formally requested a transfer must demand stronger retention terms than in a neutral renewal.");

            GeneratedFootballWorld promiseWorld = FootballWorldGenerator.Generate(20261223);
            Club promiseClub = promiseWorld.Clubs["valtorra_t1_c01"];
            foreach (Player player in promiseClub.Squads.GetAllPlayers())
                player.Condition.AdjustMorale(40);
            Player promiseTarget = null;
            foreach (Player candidate in promiseClub.Squad.OrderByDescending(item => item.OverallRating))
            {
                for (int morale = 0; morale <= 100; morale++)
                {
                    candidate.Condition.AdjustMorale(morale - candidate.Condition.Morale);
                    PlayerTransferDesireAssessment assessment =
                        PlayerTransferDesireAssessment.Evaluate(promiseClub, candidate, requestDate);
                    if (assessment.SquadRole != PlayerSquadRole.Prospect &&
                        assessment.ExpectedSeasonMinutes > 0 &&
                        assessment.InterestScore >= 40 && assessment.InterestScore < 70)
                    {
                        promiseTarget = candidate;
                        break;
                    }
                }
                if (promiseTarget != null) break;
                candidate.Condition.AdjustMorale(100 - candidate.Condition.Morale);
            }
            Require(promiseTarget != null,
                "The validation world must contain an underused player who requests more involvement without immediately requesting a transfer.");

            TransferMarket promiseMarket = TransferMarket.ForWorld(promiseWorld);
            IReadOnlyList<PlayerClubRequest> playingTimeRequests =
                promiseMarket.ReviewPlayerRequests(requestDate);
            PlayerClubRequest playingTimeRequest = playingTimeRequests.FirstOrDefault(item =>
                item.PlayerId == promiseTarget.Id &&
                item.Type == PlayerClubRequestType.MorePlayingTime);
            Require(playingTimeRequest != null,
                "An underused first-team player must be able to request more involvement or a higher squad role.");

            promiseMarket.RespondToPlayerRequest(playingTimeRequest.Id,
                PlayerClubRequestResponse.PromiseMoreMinutes, requestDate);
            Require(promiseClub.Dynamics.ManagementTrust == 52 &&
                    promiseClub.Dynamics.TeamMorale == 61,
                "Making a credible playing-time promise must improve management trust and team morale.");
            Require(playingTimeRequest.Status == PlayerClubRequestStatus.PromiseActive &&
                    playingTimeRequest.PromiseDeadline == requestDate.AddDays(90),
                "A management response must create a dated, measurable playing-time promise.");

            TransferMarketSaveSnapshot saved = TransferMarketSaveSnapshot.FromJson(
                TransferMarketSaveSnapshot.Capture(promiseMarket).ToJson());
            TransferMarket restoredMarket = saved.Restore(promiseWorld);
            PlayerClubRequest restoredRequest = restoredMarket.PlayerRequests.Single(item =>
                item.Id == playingTimeRequest.Id);
            Require(restoredRequest.Status == PlayerClubRequestStatus.PromiseActive &&
                    restoredRequest.TargetMinutes == playingTimeRequest.TargetMinutes &&
                    restoredRequest.PromiseSeasonNumber == playingTimeRequest.PromiseSeasonNumber,
                "Active player promises must survive transfer-market save/load.");

            for (int appearance = 0; appearance < 8; appearance++)
                promiseTarget.CareerHistory.RecordMatch(1,
                    new PlayerMatchContribution(90, 0, 0, 0, 0, false, 7.0m));
            int processed = restoredMarket.ProcessPlayerRequestPromises(requestDate.AddDays(90));
            Require(processed == 1 &&
                    restoredRequest.Status == PlayerClubRequestStatus.Fulfilled &&
                    promiseClub.Dynamics.ManagementTrust >= 54,
                "A promise must be fulfilled when the player receives the promised additional minutes and restore management trust.");

            bool duplicateResponseRejected = false;
            try
            {
                restoredMarket.RespondToPlayerRequest(restoredRequest.Id,
                    PlayerClubRequestResponse.Reject, requestDate.AddDays(91));
            }
            catch (InvalidOperationException) { duplicateResponseRejected = true; }
            Require(duplicateResponseRejected,
                "A player request must not be answered more than once.");

            GeneratedFootballWorld roleWorld = FootballWorldGenerator.Generate(20261224);
            Club roleClub = null;
            Player roleTarget = null;
            foreach (Club candidateClub in roleWorld.Clubs.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
            {
                foreach (Player player in candidateClub.Squads.GetAllPlayers())
                    player.Condition.AdjustMorale(40);
                foreach (Player candidate in candidateClub.Squad.OrderByDescending(item => item.OverallRating))
                {
                    for (int morale = 0; morale < 55; morale++)
                    {
                        candidate.Condition.AdjustMorale(morale - candidate.Condition.Morale);
                        PlayerTransferDesireAssessment assessment =
                            PlayerTransferDesireAssessment.Evaluate(candidateClub, candidate, requestDate);
                        if (assessment.SquadRole == PlayerSquadRole.Backup &&
                            candidate.MentalAttributes.Ambition >= 65 &&
                            assessment.InterestScore >= 45 && assessment.InterestScore < 70)
                        {
                            roleClub = candidateClub;
                            roleTarget = candidate;
                            break;
                        }
                    }
                    if (roleTarget != null) break;
                    candidate.Condition.AdjustMorale(100 - candidate.Condition.Morale);
                }
                if (roleTarget != null) break;
            }
            Require(roleTarget != null && roleClub != null,
                "The validation world must contain an ambitious backup who wants a higher squad role.");

            TransferMarket roleMarket = TransferMarket.ForWorld(roleWorld);
            PlayerClubRequest roleRequest = roleMarket.ReviewPlayerRequests(requestDate)
                .FirstOrDefault(item => item.PlayerId == roleTarget.Id &&
                    item.Type == PlayerClubRequestType.HigherSquadRole);
            Require(roleRequest != null,
                "An ambitious backup must be able to request a higher squad role.");
            roleMarket.RespondToPlayerRequest(roleRequest.Id,
                PlayerClubRequestResponse.PromiseHigherRole, requestDate);
            TransferMarket roleRestoredMarket = TransferMarketSaveSnapshot.FromJson(
                TransferMarketSaveSnapshot.Capture(roleMarket).ToJson()).Restore(roleWorld);
            PlayerClubRequest restoredRoleRequest = roleRestoredMarket.PlayerRequests.Single(item =>
                item.Id == roleRequest.Id);
            Require(restoredRoleRequest.PromisedRole == PlayerSquadRole.Rotation,
                "A higher-role promise must retain its specific target role in career saves.");

            while (PlayerSquadExpectationEngine.Evaluate(roleClub, roleTarget,
                ClubTeamType.FirstTeam, 1).Role == PlayerSquadRole.Backup)
            {
                Player displaced = roleClub.Squad.OrderByDescending(item => item.OverallRating)
                    .ThenBy(item => item.Id, StringComparer.Ordinal)
                    .First(item => item.Id != roleTarget.Id);
                roleClub.Squads.RemovePlayer(displaced.Id);
            }
            int rolePromisesProcessed = roleRestoredMarket.ProcessPlayerRequestPromises(
                requestDate.AddDays(90));
            Require(rolePromisesProcessed == 1 &&
                    restoredRoleRequest.Status == PlayerClubRequestStatus.Fulfilled,
                "A higher-role promise must be fulfilled when the player's squad standing improves before its deadline.");
        }

        private static void ValidateContingentTransferPayments()
        {
            GeneratedFootballWorld world = FootballWorldGenerator.Generate(20261241);
            Club seller = world.Clubs["valtorra_t1_c01"];
            Club buyer = world.Clubs["castelia_t1_c01"];
            Player player = seller.Squad[0];
            DateTime transferDate = new DateTime(2026, 7, 15);
            TransferMarket market = TransferMarket.ForWorld(world);
            TransferOffer offer = market.MakeOffer("validation_addon_offer", player.Id,
                buyer.Id, 100000, transferDate, 0, 250000);
            market.AcceptOffer(offer.Id);
            market.CompleteTransfer(offer.Id, ClubTeamType.FirstTeam, transferDate);

            Require(market.ContingentPayments.Count == 1 &&
                    market.ContingentPayments[0].BaselineAppearances == player.CareerHistory.MatchesPlayed &&
                    market.ContingentPayments[0].RequiredAdditionalAppearances == 20,
                "A completed transfer with an add-on must create a 20-appearance contingent payment based on the player's transfer-date baseline.");

            TransferMarketSaveSnapshot pendingSave = TransferMarketSaveSnapshot.FromJson(
                TransferMarketSaveSnapshot.Capture(market).ToJson());
            TransferMarket restored = pendingSave.Restore(world);
            Require(restored.ContingentPayments.Count == 1 &&
                    restored.ContingentPayments[0].Status == ContingentTransferPaymentStatus.Pending,
                "Pending contingent transfer payments must survive career save/load.");

            long buyerBalanceBefore = buyer.Finances.Balance;
            long sellerBalanceBefore = seller.Finances.Balance;
            int baseline = player.CareerHistory.MatchesPlayed;
            for (int i = 0; i < 19; i++)
                player.CareerHistory.RecordMatch(1,
                    new PlayerMatchContribution(90, 0, 0, 0, 0, false, 6.5m));
            Require(restored.ProcessContingentTransferPayments(transferDate.AddDays(60)) == 0 &&
                    buyer.Finances.Balance == buyerBalanceBefore &&
                    seller.Finances.Balance == sellerBalanceBefore,
                "A contingent add-on must not be paid before its full post-transfer appearance milestone.");

            player.CareerHistory.RecordMatch(1,
                new PlayerMatchContribution(90, 0, 0, 0, 0, false, 7.0m));
            Require(restored.ProcessContingentTransferPayments(transferDate.AddDays(63)) == 1 &&
                    restored.ContingentPayments.Single().Status == ContingentTransferPaymentStatus.Paid &&
                    buyer.Finances.Balance == buyerBalanceBefore - 250000 &&
                    seller.Finances.Balance == sellerBalanceBefore + 250000,
                "Reaching 20 post-transfer appearances must settle the add-on exactly once between the two clubs.");

            TransferMarketSaveSnapshot paidSave = TransferMarketSaveSnapshot.FromJson(
                TransferMarketSaveSnapshot.Capture(restored).ToJson());
            TransferMarket paidRestored = paidSave.Restore(world);
            Require(paidRestored.ContingentPayments.Single().Status == ContingentTransferPaymentStatus.Paid &&
                    paidRestored.ProcessContingentTransferPayments(transferDate.AddDays(64)) == 0,
                "Paid contingent transfer add-ons must remain settled after save/load and never be charged twice.");
            Require(baseline == market.ContingentPayments.Single().BaselineAppearances,
                "The contingent payment baseline must remain fixed at the transfer date.");

            GeneratedFootballWorld overflowWorld = FootballWorldGenerator.Generate(20261242);
            Club overflowSeller = overflowWorld.Clubs["valtorra_t1_c01"];
            Club overflowBuyer = overflowWorld.Clubs["castelia_t1_c01"];
            Player overflowPlayer = overflowSeller.Squad[0];
            TransferMarket overflowMarket = TransferMarket.ForWorld(overflowWorld);
            TransferOffer overflowOffer = overflowMarket.MakeOffer("validation_addon_overflow",
                overflowPlayer.Id, overflowBuyer.Id, 100000, transferDate, 0, 250000);
            overflowMarket.AcceptOffer(overflowOffer.Id);
            overflowMarket.CompleteTransfer(overflowOffer.Id, ClubTeamType.FirstTeam, transferDate);
            overflowSeller.Finances.Record(new FinancialTransaction("validation_fill_balance",
                transferDate, FinancialTransactionType.OtherIncome,
                long.MaxValue - overflowSeller.Finances.Balance, "Validation balance ceiling"));
            long overflowBuyerBalance = overflowBuyer.Finances.Balance;
            for (int i = 0; i < 20; i++)
                overflowPlayer.CareerHistory.RecordMatch(1,
                    new PlayerMatchContribution(90, 0, 0, 0, 0, false, 6.5m));
            Require(overflowMarket.ProcessContingentTransferPayments(transferDate.AddDays(60)) == 0 &&
                    overflowBuyer.Finances.Balance == overflowBuyerBalance &&
                    overflowSeller.Finances.Balance == long.MaxValue &&
                    overflowMarket.ContingentPayments.Single().Status == ContingentTransferPaymentStatus.Pending,
                "A contingent payment must remain pending without charging the buyer when the seller ledger cannot safely accept the matching income.");
        }

        private static void ValidateSellOnTransferPayments()
        {
            GeneratedFootballWorld world = FootballWorldGenerator.Generate(20261243);
            Club originalSeller = world.Clubs["valtorra_t1_c01"];
            Club currentOwner = world.Clubs["castelia_t1_c01"];
            Club nextBuyer = world.Clubs["germinie_t1_c01"];
            Player player = originalSeller.Squad[0];
            DateTime transferDate = new DateTime(2026, 7, 15);
            TransferMarket market = TransferMarket.ForWorld(world);

            TransferOffer firstOffer = market.MakeOffer("validation_sellon_first", player.Id,
                currentOwner.Id, 100000, transferDate, 15, 0);
            market.AcceptOffer(firstOffer.Id);
            market.CompleteTransfer(firstOffer.Id, ClubTeamType.FirstTeam, transferDate);
            Require(player.TransferHistory.Last().SellOnPercentage == 15,
                "The first transfer must retain the negotiated sell-on percentage in player history.");

            long originalSellerBefore = originalSeller.Finances.Balance;
            long currentOwnerBefore = currentOwner.Finances.Balance;
            long nextBuyerBefore = nextBuyer.Finances.Balance;
            TransferOffer secondOffer = market.MakeOffer("validation_sellon_second", player.Id,
                nextBuyer.Id, 200000, transferDate, 0, 0);
            market.AcceptOffer(secondOffer.Id);
            market.CompleteTransfer(secondOffer.Id, ClubTeamType.FirstTeam, transferDate);

            Require(originalSeller.Finances.Balance == originalSellerBefore + 30000 &&
                    currentOwner.Finances.Balance == currentOwnerBefore + 200000 &&
                    nextBuyer.Finances.Balance == nextBuyerBefore - 230000,
                "A 15% sell-on clause must pay the original seller 15% of the next transfer fee, with the buyer covering both payments.");

            TransferMarketSaveSnapshot snapshot = TransferMarketSaveSnapshot.FromJson(
                TransferMarketSaveSnapshot.Capture(market).ToJson());
            GeneratedFootballWorld restoredWorld = FootballWorldSaveSnapshot.FromJson(
                FootballWorldSaveSnapshot.Capture(world).ToJson()).RestoreWorld();
            Player restoredPlayer = restoredWorld.Players[player.Id];
            TransferMarket restoredMarket = snapshot.Restore(restoredWorld);
            Require(restoredPlayer.TransferHistory.Count == 2 &&
                    restoredPlayer.TransferHistory[0].SellOnPercentage == 15 &&
                    restoredPlayer.TransferHistory[1].FromClubId == currentOwner.Id &&
                    restoredPlayer.TransferHistory[1].ToClubId == nextBuyer.Id &&
                    restoredMarket.Offers.Count == 2 &&
                    restoredWorld.Clubs[originalSeller.Id].Finances.Balance == originalSeller.Finances.Balance,
                "Sell-on clauses, completed transfer records, offers and financial settlements must remain available after a full career save/load.");
        }

        private static void ValidatePlayerLoans()
        {
            GeneratedFootballWorld world = FootballWorldGenerator.Generate(20261217);
            Club parent = world.Clubs["valtorra_t1_c01"];
            Club borrower = world.Clubs["castelia_t1_c01"];
            Player player = parent.Squad[0];
            DateTime start = new DateTime(2026, 7, 15);
            DateTime end = start.AddDays(30);
            TransferMarket market = TransferMarket.ForWorld(world);
            int parentPlayersBefore = parent.Squads.GetAllPlayers().Count;
            int borrowerPlayersBefore = borrower.Squads.GetAllPlayers().Count;
            long parentWagesBefore = parent.Finances.WeeklyPlayerWages;
            long borrowerWagesBefore = borrower.Finances.WeeklyPlayerWages;
            int permanentHistoryBefore = player.TransferHistory.Count;

            LoanAgreement loan = market.ArrangeLoan("validation_loan_01", player.Id,
                borrower.Id, start, end, 5000, ClubTeamType.FirstTeam);
            DateTime extendedEnd = end.AddDays(10);
            market.ExtendLoan(loan.Id, start.AddDays(5), extendedEnd);
            Require(loan.EndDate == extendedEnd.Date,
                "A loan may be extended before its current end date, but never beyond the parent contract or 365-day limit.");
            Require(loan.Status == LoanAgreementStatus.Active &&
                    borrower.Squads.GetAllPlayers().Any(item => item.Id == player.Id) &&
                    !parent.Squads.GetAllPlayers().Any(item => item.Id == player.Id) &&
                    parent.Squads.GetAllPlayers().Count == parentPlayersBefore - 1 &&
                    borrower.Squads.GetAllPlayers().Count == borrowerPlayersBefore + 1,
                "A loan must temporarily register the player at the borrowing club only.");
            Require(parent.Finances.WeeklyPlayerWages == parentWagesBefore - player.Contract.WeeklyWage &&
                    borrower.Finances.WeeklyPlayerWages == borrowerWagesBefore + player.Contract.WeeklyWage &&
                    player.TransferHistory.Count == permanentHistoryBefore,
                "The borrowing club must assume the player's wage without altering permanent transfer history.");

            bool permanentOfferBlocked = false;
            try { market.MakeOffer("validation_loan_conflict", player.Id, parent.Id, 1000, start); }
            catch (InvalidOperationException) { permanentOfferBlocked = true; }
            bool borrowerReleaseBlocked = false;
            try { market.ReleasePlayer(borrower.Id, player.Id, start); }
            catch (InvalidOperationException) { borrowerReleaseBlocked = true; }
            Require(permanentOfferBlocked && borrowerReleaseBlocked,
                "A temporary loan must not be treated as permanent ownership for transfers or releases.");

            TransferMarketSaveSnapshot snapshot = TransferMarketSaveSnapshot.Capture(market);
            TransferMarketSaveSnapshot restoredSnapshot =
                TransferMarketSaveSnapshot.FromJson(snapshot.ToJson());
            TransferMarket restoredMarket = restoredSnapshot.Restore(world);
            Require(restoredMarket.Loans.Count == 1 &&
                    restoredMarket.Loans.Single().Status == LoanAgreementStatus.Active &&
                    restoredMarket.Loans.Single().PlayerId == player.Id,
                "Active loan agreements must survive transfer-market save/load.");

            TransferMarketSaveSnapshot extendedSnapshot = TransferMarketSaveSnapshot.FromJson(
                TransferMarketSaveSnapshot.Capture(restoredMarket).ToJson());
            restoredMarket = extendedSnapshot.Restore(world);
            Require(restoredMarket.Loans.Single().EndDate == extendedEnd.Date,
                "An agreed loan extension must survive transfer-market save/load.");

            new WorldDailyProcessor().ProcessDay(world, extendedEnd, 50, 50, parent.Id);
            Require(restoredMarket.Loans.Single().Status == LoanAgreementStatus.Returned &&
                    parent.Squads.GetAllPlayers().Any(item => item.Id == player.Id) &&
                    !borrower.Squads.GetAllPlayers().Any(item => item.Id == player.Id),
                "A due loan must return the player to the parent club exactly once.");
            Require(parent.Finances.WeeklyPlayerWages == parentWagesBefore &&
                    borrower.Finances.WeeklyPlayerWages == borrowerWagesBefore &&
                    player.TransferHistory.Count == permanentHistoryBefore,
                "Returning a loan must restore wage totals without creating a permanent transfer.");

            GeneratedFootballWorld atomicWorld = FootballWorldGenerator.Generate(20261236);
            Club atomicParent = atomicWorld.Clubs["valtorra_t1_c01"];
            Club atomicBorrower = atomicWorld.Clubs["castelia_t1_c01"];
            Player atomicPlayer = atomicParent.Squad[0];
            var atomicMarket = TransferMarket.ForWorld(atomicWorld);
            DateTime atomicStart = new DateTime(2026, 7, 15);
            atomicParent.Finances.Record(new FinancialTransaction(
                "loan_validation_atomic_in", atomicStart,
                FinancialTransactionType.OtherIncome, 0, "Reserved duplicate transaction ID"));
            long borrowerBalanceBeforeFailure = atomicBorrower.Finances.Balance;
            long borrowerBudgetBeforeFailure = atomicBorrower.Finances.TransferBudget;
            int borrowerTransactionsBeforeFailure = atomicBorrower.Finances.Transactions.Count;
            int parentPlayersBeforeFailure = atomicParent.Squads.GetAllPlayers().Count;
            bool duplicateTransactionRejected = false;
            try
            {
                atomicMarket.ArrangeLoan("validation_atomic", atomicPlayer.Id,
                    atomicBorrower.Id, atomicStart, atomicStart.AddDays(30), 5000,
                    ClubTeamType.FirstTeam);
            }
            catch (InvalidOperationException) { duplicateTransactionRejected = true; }
            Require(duplicateTransactionRejected &&
                    atomicParent.Squads.GetAllPlayers().Any(item => item.Id == atomicPlayer.Id) &&
                    atomicParent.Squads.GetAllPlayers().Count == parentPlayersBeforeFailure &&
                    !atomicBorrower.Squads.GetAllPlayers().Any(item => item.Id == atomicPlayer.Id) &&
                    atomicBorrower.Finances.Balance == borrowerBalanceBeforeFailure &&
                    atomicBorrower.Finances.TransferBudget == borrowerBudgetBeforeFailure &&
                    atomicBorrower.Finances.Transactions.Count == borrowerTransactionsBeforeFailure &&
                    atomicMarket.Loans.Count == 0,
                "A loan must reject duplicate financial transaction IDs before changing squads or charging the borrowing club.");

            bool negativeLoanFeeRejected = false;
            try
            {
                atomicMarket.ArrangeLoan("validation_negative_fee", atomicPlayer.Id,
                    atomicBorrower.Id, atomicStart, atomicStart.AddDays(30), -1,
                    ClubTeamType.FirstTeam);
            }
            catch (ArgumentOutOfRangeException) { negativeLoanFeeRejected = true; }
            Require(negativeLoanFeeRejected &&
                    atomicParent.Squads.GetAllPlayers().Any(item => item.Id == atomicPlayer.Id) &&
                    atomicBorrower.Finances.Balance == borrowerBalanceBeforeFailure,
                "Loan agreements must reject negative fees before any financial or squad mutation.");
        }

        private static void ValidatePlayerRelationships()
        {
            GeneratedFootballWorld world = FootballWorldGenerator.Generate(20261230);
            Club club = world.Clubs["valtorra_t1_c01"];
            List<Player> participants = club.Squad.Take(4).ToList();
            club.Dynamics.RecordSharedMatch(participants);
            PlayerRelationship bond = club.Dynamics.GetRelationship(
                participants[0].Id, participants[1].Id);
            Require(bond != null && bond.SharedAppearances == 1,
                "A shared match appearance must create a persistent teammate bond.");
            int affinityBefore = bond.Affinity;
            club.Dynamics.RecordSharedMatch(participants);
            Require(bond.SharedAppearances == 2 && Math.Abs(bond.Affinity - affinityBefore) <= 2,
                "Repeated shared appearances must update teammate bonds gradually without abrupt swings.");
            string json = FootballWorldSaveSnapshot.Capture(world).ToJson();
            GeneratedFootballWorld restored = FootballWorldSaveSnapshot.FromJson(json).RestoreWorld();
            PlayerRelationship restoredBond = restored.Clubs[club.Id].Dynamics.GetRelationship(
                participants[0].Id, participants[1].Id);
            Require(restoredBond != null && restoredBond.Affinity == bond.Affinity &&
                    restoredBond.SharedAppearances == bond.SharedAppearances,
                "Player relationships must survive full career save/load.");

            Player departingPlayer = participants[2];
            int relationshipsBeforeDeparture = club.Dynamics.PlayerRelationships.Count;
            TransferMarket.ForWorld(world).ReleasePlayer(club.Id, departingPlayer.Id,
                new DateTime(2026, 8, 14));
            FootballWorldSaveSnapshot afterDeparture = FootballWorldSaveSnapshot.Capture(world);
            FootballWorldSaveSnapshot.ClubData departedClubData =
                afterDeparture.Clubs.Single(item => item.Id == club.Id);
            Require(departedClubData.PlayerRelationships.All(item =>
                    item.FirstPlayerId != departingPlayer.Id && item.SecondPlayerId != departingPlayer.Id) &&
                    departedClubData.PlayerRelationships.Length < relationshipsBeforeDeparture,
                "A released player's old teammate bonds must not remain in the former club's saved relationship graph.");
            GeneratedFootballWorld departedRestored = FootballWorldSaveSnapshot.FromJson(
                afterDeparture.ToJson()).RestoreWorld();
            Require(departedRestored.FreeAgents.ContainsKey(departingPlayer.Id) &&
                    departedRestored.Clubs[club.Id].Dynamics.PlayerRelationships.All(item =>
                        item.FirstPlayerId != departingPlayer.Id && item.SecondPlayerId != departingPlayer.Id),
                "A career save must retain a released player as a free agent while removing their former club relationships.");
        }

        private static void ValidatePlayerAgentNegotiations()
        {
            GeneratedFootballWorld world = FootballWorldGenerator.Generate(20261232);
            Player player = world.Clubs["valtorra_t1_c01"].Squad[0];
            PlayerAgentProfile first = PlayerAgentProfile.CreateFor(player);
            PlayerAgentProfile second = PlayerAgentProfile.CreateFor(player);
            Require(first.PlayerId == player.Id &&
                    first.NegotiationSkill >= 35 && first.NegotiationSkill <= 90 &&
                    first.PlayerAdvocacy >= 35 && first.PlayerAdvocacy <= 90 &&
                    first.Loyalty >= 25 && first.Loyalty <= 90 &&
                    first.NegotiationSkill == second.NegotiationSkill &&
                    first.PlayerAdvocacy == second.PlayerAdvocacy &&
                    first.Loyalty == second.Loyalty,
                "A player's representative profile must be valid and deterministic across save/load boundaries.");
            PlayerContractOfferAssessment assessment = PlayerContractOfferAssessment.Evaluate(
                player, player.Contract.WeeklyWage, new DateTime(2026, 8, 1),
                new DateTime(2029, 8, 1), false);
            Require(assessment.AgentProfile != null &&
                    assessment.AgentProfile.PlayerId == player.Id &&
                    assessment.AgentWageDemandPressure == first.WageDemandPressure &&
                    assessment.RequiredWeeklyWage >= 0,
                "A player's agent must participate in contract assessment and expose their negotiation influence.");
        }

        private static void ValidateAgentNegotiationPackages()
        {
            GeneratedFootballWorld world = FootballWorldGenerator.Generate(20261235);
            Club currentClub = world.Clubs["valtorra_t1_c01"];
            Player player = currentClub.Squad[0];
            TransferMarket market = TransferMarket.ForWorld(world);

            PlayerAgentNegotiationAssessment assessment = market.AssessPlayerAgentNegotiation(
                player.Id, Math.Max(1, player.Contract.WeeklyWage * 2), 5,
                10000000, 1000000, AgentPreferredSquadRole.KeyPlayer);
            Require(assessment.Agent != null && assessment.Agent.PlayerId == player.Id &&
                    assessment.RequiredContractYears >= 1 && assessment.RequiredContractYears <= 4 &&
                    assessment.RequiredSigningBonus > 0 && assessment.RequiredAgentFee >= 0 &&
                    assessment.OfferScore >= 0 && assessment.OfferScore <= 100 &&
                    assessment.IsAcceptable,
                "A strong complete contract package must satisfy the representative's wage, term, bonus, commission and role demands.");

            IReadOnlyList<PlayerAgentClubRecommendation> recommendations =
                market.RecommendAlternativeClubs(player.Id, currentClub.Id, 5);
            Require(recommendations.All(item => item.Club.Id != currentClub.Id &&
                    item.SuitabilityScore >= 0 && item.SuitabilityScore <= 100) &&
                    recommendations.Select(item => item.Club.Id).Distinct(StringComparer.Ordinal).Count() ==
                    recommendations.Count,
                "Agent club recommendations must be unique alternatives with valid suitability scores.");

            Require(world.Clubs[currentClub.Id].Squad.Any(item => item.Id == player.Id) &&
                    player.TransferHistory.Count == 0,
                "Agent assessments and recommendations must never move a player or alter transfer history.");
        }

        private static void ValidateClubTransferRelationships()
        {
            GeneratedFootballWorld world = FootballWorldGenerator.Generate(20261234);
            Club seller = world.Clubs["valtorra_t1_c01"];
            Club buyer = world.Clubs["castelia_t1_c01"];
            DateTime date = new DateTime(2026, 8, 14);
            TransferMarket market = TransferMarket.ForWorld(world);
            ClubTransferRelationship relationship = market.GetClubRelationship(seller.Id, buyer.Id);
            Require(relationship.Trust == 50 && relationship.Rivalry == 0,
                "A new club relationship must begin neutral.");
            relationship.SetRivalry(80);

            TransferOffer rejected = market.MakeOffer("relationship_rejected",
                seller.Squad[0].Id, buyer.Id, 1000, date);
            market.RejectOffer(rejected.Id);
            Require(relationship.Trust == 49 && relationship.RejectedOffers == 1,
                "Rejecting an offer must modestly reduce trust between the clubs.");

            TransferOffer accepted = market.MakeOffer("relationship_accepted",
                seller.Squad[1].Id, buyer.Id, 1000, date);
            market.AcceptOffer(accepted.Id);
            market.CompleteTransfer(accepted.Id, ClubTeamType.FirstTeam, date);
            Require(relationship.Trust == 54 && relationship.AcceptedOffers == 1 &&
                    relationship.CompletedTransfers == 1 && relationship.Rivalry == 80,
                "A completed transfer must improve negotiating trust while preserving rivalry.");

            TransferMarketSaveSnapshot snapshot = TransferMarketSaveSnapshot.FromJson(
                TransferMarketSaveSnapshot.Capture(market).ToJson());
            TransferMarket restored = snapshot.Restore(world);
            ClubTransferRelationship restoredRelationship = restored.GetClubRelationship(seller.Id, buyer.Id);
            Require(restoredRelationship.Trust == relationship.Trust &&
                    restoredRelationship.Rivalry == relationship.Rivalry &&
                    restoredRelationship.AcceptedOffers == 1 &&
                    restoredRelationship.RejectedOffers == 1 &&
                    restoredRelationship.CompletedTransfers == 1,
                "Club trust, rivalry and transfer history must survive transfer-market save/load.");
        }

        private static void ValidateClubLeadershipHierarchy()
        {
            GeneratedFootballWorld world = FootballWorldGenerator.Generate(20261231);
            Club club = world.Clubs["valtorra_t1_c01"];
            List<Player> squad = club.Squad.Where(player => player.IsActive).ToList();
            List<Player> leaders = squad.OrderByDescending(player => player.MentalAttributes.Leadership)
                .ThenBy(player => player.Id, StringComparer.Ordinal).Take(5).ToList();
            Require(leaders.Count == 5, "A full senior leadership group requires five available players.");
            club.Dynamics.SetCaptain(leaders[0].Id, squad);
            club.Dynamics.SetViceCaptain(leaders[1].Id, squad);
            club.Dynamics.SetLeadershipGroup(leaders.Select(player => player.Id), squad);
            Require(club.Dynamics.CaptainPlayerId == leaders[0].Id &&
                    club.Dynamics.ViceCaptainPlayerId == leaders[1].Id &&
                    club.Dynamics.LeadershipGroupPlayerIds.Count == 5 &&
                    club.Dynamics.LeadershipStrength >= 1,
                "Captain, vice-captain and the five-player leadership group must be assigned consistently.");
            int moraleBefore = club.Dynamics.TeamMorale;
            club.Dynamics.RecordMatchResult(0, 1, squad);
            int expectedChange = club.Dynamics.LeadershipStrength >= 75 ? -2 : -3;
            Require(club.Dynamics.TeamMorale == Math.Max(0, moraleBefore + expectedChange),
                "A strong leadership group must help the squad respond to a defeat.");
            string json = FootballWorldSaveSnapshot.Capture(world).ToJson();
            GeneratedFootballWorld restored = FootballWorldSaveSnapshot.FromJson(json).RestoreWorld();
            Club restoredClub = restored.Clubs[club.Id];
            Require(restoredClub.Dynamics.CaptainPlayerId == leaders[0].Id &&
                    restoredClub.Dynamics.ViceCaptainPlayerId == leaders[1].Id &&
                    restoredClub.Dynamics.LeadershipGroupPlayerIds.Count == 5,
                "The full club leadership hierarchy must survive career save/load.");
            FootballWorldSaveSnapshot legacySnapshot = FootballWorldSaveSnapshot.Capture(world);
            FootballWorldSaveSnapshot.ClubData legacyClubData =
                legacySnapshot.Clubs.Single(item => item.Id == club.Id);
            legacyClubData.ViceCaptainPlayerId = null;
            legacyClubData.LeadershipGroupPlayerIds = null;
            Club legacyRestoredClub = legacySnapshot.RestoreWorld().Clubs[club.Id];
            Require(legacyRestoredClub.Dynamics.CaptainPlayerId == leaders[0].Id &&
                    legacyRestoredClub.Dynamics.LeadershipGroupPlayerIds.Count == 1,
                "Legacy career saves with captaincy but no leadership-group fields must remain loadable.");
        }

        private static void RecoverWorldPlayersUntil(GeneratedFootballWorld world,
            ref DateTime lastRecoveryDate, DateTime targetDate)
        {
            while (lastRecoveryDate.Date < targetDate.Date)
            {
                lastRecoveryDate = lastRecoveryDate.Date.AddDays(1);
                foreach (Player player in world.Players.Values)
                    PlayerConditionEngine.RecoverDay(player, 35, 75);
            }
        }

        private static Player CreateValidationPlayer(string id, int age)
        {
            return new Player(id, "Validation Player " + id, age, "Central Midfielder",
                new PlayerAttributes(50, 50, 50, 50, 50, 50, 50));
        }

        private static Player CreateValidationPlayerWithOverall(string idPrefix,
            string name, int age, int targetOverall)
        {
            // Player OVR combines detailed technical attributes with a generated mental
            // profile. Supplying seven identical category values alone does not guarantee
            // the requested OVR, so choose a deterministic profile that really matches it.
            for (int baseRating = 100; baseRating >= 70; baseRating--)
            {
                for (int candidate = 0; candidate < 4096; candidate++)
                {
                    string id = idPrefix + "_" + baseRating + "_" + candidate;
                    var player = new Player(id, name, age, "Winger",
                        new PlayerAttributes(baseRating, baseRating, baseRating,
                            baseRating, baseRating, baseRating, baseRating));
                    if (player.OverallRating == targetOverall)
                        return player;
                }
            }

            throw new InvalidOperationException("Could not create a validation player with OVR " +
                targetOverall + " for " + idPrefix + ".");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
#endif