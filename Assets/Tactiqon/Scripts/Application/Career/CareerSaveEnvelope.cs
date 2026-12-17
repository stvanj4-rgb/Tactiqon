using System;
using System.Linq;
using UnityEngine;
using Tactiqon.Application.Competitions;
using Tactiqon.Application.Seasons;
using Tactiqon.Application.Transfers;
using Tactiqon.Domain;

namespace Tactiqon.Application.Career
{
    /// <summary>One versioned file containing career metadata, the football world and domestic competitions.</summary>
    [Serializable]
    public sealed class CareerSaveEnvelope
    {
        public const int CurrentSchemaVersion = 1;
        public int SchemaVersion = CurrentSchemaVersion;
        public CareerSaveMetadata Career;
        public FootballWorldSaveSnapshot World;
        public WorldCompetitionSaveSnapshot Competitions;
        public TransferMarketSaveSnapshot Transfers;
        // Optional in schema v1: older saves have no academy season review.
        public ClubSeasonReportSaveSnapshot LastClubSeasonReport;

        public static CareerSaveEnvelope Capture(CareerState career, GeneratedFootballWorld world,
            WorldCompetitionManager competitions, DateTime savedAtUtc,
            ClubSeasonReport lastClubSeasonReport = null)
        {
            if (career == null) throw new ArgumentNullException(nameof(career));
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (competitions == null) throw new ArgumentNullException(nameof(competitions));
            if (competitions.SeasonNumber != career.SeasonNumber)
                throw new InvalidOperationException("Career and competition season numbers do not match.");
            if (!world.Clubs.ContainsKey(career.ActiveClubId))
                throw new InvalidOperationException("The active career club does not exist in the generated world.");

            var envelope = new CareerSaveEnvelope
            {
                Career = CareerSaveMetadata.Capture(career, savedAtUtc),
                World = FootballWorldSaveSnapshot.Capture(world),
                Competitions = WorldCompetitionSaveSnapshot.Capture(competitions),
                Transfers = TransferMarketSaveSnapshot.Capture(TransferMarket.ForWorld(world)),
                LastClubSeasonReport = lastClubSeasonReport == null
                    ? null : ClubSeasonReportSaveSnapshot.Capture(lastClubSeasonReport)
            };
            envelope.Validate();
            return envelope;
        }

        public string ToJson()
        {
            Validate();
            return JsonUtility.ToJson(this, false);
        }

        public static CareerSaveEnvelope FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException("Career save JSON is empty.", nameof(json));
            CareerSaveEnvelope envelope;
            try { envelope = JsonUtility.FromJson<CareerSaveEnvelope>(json); }
            catch (Exception exception) { throw new FormatException("Career save JSON is invalid.", exception); }
            if (envelope == null) throw new FormatException("Career save envelope is empty.");
            envelope.Validate();
            return envelope;
        }

        public void Validate()
        {
            if (SchemaVersion != CurrentSchemaVersion)
                throw new NotSupportedException("Unsupported full career save schema version: " + SchemaVersion);
            if (Career == null || World == null || Competitions == null)
                throw new FormatException("Full career save is missing one or more required sections.");
            // Older schema-v1 career files predate transfer snapshots; keep them loadable.
            if (Transfers == null)
                Transfers = new TransferMarketSaveSnapshot { Offers = Array.Empty<TransferMarketSaveSnapshot.OfferData>() };
            Career.Validate();
            World.Validate();
            Competitions.Validate();
            Transfers.Validate(World);
            // Older saves and saves created without an active-club season report may
            // deserialize the optional null field as an empty DTO under JsonUtility.
            if (LastClubSeasonReport != null && LastClubSeasonReport.IsUninitialized())
                LastClubSeasonReport = null;
            LastClubSeasonReport?.Validate();
            if (LastClubSeasonReport != null && LastClubSeasonReport.ClubId != Career.ActiveClubId)
                throw new FormatException("Saved club season report does not belong to the active career club.");
            if (Career.SeasonNumber != Competitions.SeasonNumber)
                throw new FormatException("Career metadata and competition snapshot use different seasons.");
            if (Competitions.HasDeferredRound && Competitions.DeferredRound != null &&
                !string.IsNullOrWhiteSpace(Competitions.DeferredRound.ManagedClubId) &&
                Competitions.DeferredRound.ManagedClubId != Career.ActiveClubId)
                throw new FormatException("Deferred live fixture does not belong to the active career club.");
            if (!World.Clubs.Any(club => club.Id == Career.ActiveClubId))
                throw new FormatException("Active career club is missing from the saved football world.");
            var savedLeagueIds = World.Countries.SelectMany(country => country.Leagues)
                .Select(league => league.Id).ToArray();
            if (savedLeagueIds.Length != Competitions.Leagues.Length ||
                !new System.Collections.Generic.HashSet<string>(savedLeagueIds, StringComparer.Ordinal)
                    .SetEquals(Competitions.Leagues.Select(league => league.LeagueId)))
                throw new FormatException("Career world and competition snapshots contain different leagues.");
        }

        public CareerState RestoreCareerState()
        {
            Validate();
            return Career.RestoreCareerState();
        }

        public GeneratedFootballWorld RestoreWorld()
        {
            Validate();
            return World.RestoreWorld();
        }

        public WorldCompetitionManager RestoreCompetitions(GeneratedFootballWorld restoredWorld)
        {
            Validate();
            return Competitions.Restore(restoredWorld, Career.ActiveClubId);
        }

        public ClubSeasonReport RestoreLastClubSeasonReport()
        {
            Validate();
            return LastClubSeasonReport?.Restore();
        }

        public TransferMarket RestoreTransferMarket(GeneratedFootballWorld restoredWorld)
        {
            Validate();
            if (restoredWorld == null) throw new ArgumentNullException(nameof(restoredWorld));
            return Transfers.Restore(restoredWorld);
        }
    }
}