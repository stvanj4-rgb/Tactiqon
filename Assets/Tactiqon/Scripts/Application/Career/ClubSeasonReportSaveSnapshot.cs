using System;
using System.Linq;
using Tactiqon.Application.Seasons;
using Tactiqon.Domain.Players;

namespace Tactiqon.Application.Career
{
    /// <summary>Optional save DTO for the active club's latest completed season review.</summary>
    [Serializable]
    public sealed class ClubSeasonReportSaveSnapshot
    {
        public string ClubId;
        public int PlayersDeveloped, PlayersPromoted, PlayersReleased;
        public PlayerSaveSnapshot[] RetiredPlayers;
        public PlayerSaveSnapshot[] ReleasedPlayers;
        public PlayerSaveSnapshot[] NewAcademyPlayers;
        public ExpectationData[] PlayerExpectations;

        public static ClubSeasonReportSaveSnapshot Capture(ClubSeasonReport report)
        {
            if (report == null) throw new ArgumentNullException(nameof(report));
            var snapshot = new ClubSeasonReportSaveSnapshot
            {
                ClubId = report.ClubId,
                PlayersDeveloped = report.PlayersDeveloped,
                PlayersPromoted = report.PlayersPromoted,
                PlayersReleased = report.PlayersReleased,
                RetiredPlayers = report.RetiredPlayers.Select(PlayerSaveSnapshot.Capture).ToArray(),
                ReleasedPlayers = report.ReleasedPlayers.Select(PlayerSaveSnapshot.Capture).ToArray(),
                NewAcademyPlayers = report.NewAcademyPlayers.Select(PlayerSaveSnapshot.Capture).ToArray(),
                PlayerExpectations = report.PlayerExpectations.Select(ExpectationData.Capture).ToArray()
            };
            snapshot.Validate();
            return snapshot;
        }

        public string ToJson()
        {
            Validate();
            return UnityEngine.JsonUtility.ToJson(this, false);
        }

        public static ClubSeasonReportSaveSnapshot FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException("Club season report JSON is empty.", nameof(json));
            ClubSeasonReportSaveSnapshot snapshot;
            try { snapshot = UnityEngine.JsonUtility.FromJson<ClubSeasonReportSaveSnapshot>(json); }
            catch (Exception exception) { throw new FormatException("Club season report JSON is invalid.", exception); }
            if (snapshot == null) throw new FormatException("Club season report is empty.");
            snapshot.Validate();
            return snapshot;
        }

        // Unity JsonUtility may materialize an empty object for an absent optional
        // reference field. Treat only a completely uninitialized DTO as "no report".
        public bool IsUninitialized() =>
            string.IsNullOrWhiteSpace(ClubId) && PlayersDeveloped == 0 &&
            PlayersPromoted == 0 && PlayersReleased == 0 &&
            (RetiredPlayers == null || RetiredPlayers.Length == 0) &&
            (ReleasedPlayers == null || ReleasedPlayers.Length == 0) &&
            (NewAcademyPlayers == null || NewAcademyPlayers.Length == 0) &&
            (PlayerExpectations == null || PlayerExpectations.Length == 0);

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(ClubId) || PlayersDeveloped < 0 ||
                PlayersPromoted < 0 || PlayersReleased < 0 ||
                RetiredPlayers == null || ReleasedPlayers == null ||
                NewAcademyPlayers == null || PlayerExpectations == null)
                throw new FormatException("Club season report data is incomplete or invalid.");
            if (PlayersPromoted > PlayersDeveloped || PlayersReleased > PlayersDeveloped)
                throw new FormatException("Club season report movement counts are inconsistent.");
            foreach (PlayerSaveSnapshot player in RetiredPlayers.Concat(ReleasedPlayers).Concat(NewAcademyPlayers))
            {
                if (player == null) throw new FormatException("Club season report contains an empty player record.");
                player.Validate();
            }
            foreach (ExpectationData expectation in PlayerExpectations)
            {
                if (expectation == null) throw new FormatException("Club season report contains an empty expectation record.");
                expectation.Validate();
            }
        }

        public ClubSeasonReport Restore()
        {
            Validate();
            return new ClubSeasonReport(ClubId, PlayersDeveloped, PlayersPromoted, PlayersReleased,
                RetiredPlayers.Select(player => player.RestorePlayer()).ToList(),
                ReleasedPlayers.Select(player => player.RestorePlayer()).ToList(),
                NewAcademyPlayers.Select(player => player.RestorePlayer()).ToList(),
                PlayerExpectations.Select(item => item.Restore()).ToList().AsReadOnly());
        }

        [Serializable]
        public sealed class ExpectationData
        {
            public int Role, ExpectedSeasonMinutes, ActualSeasonMinutes, MoraleAdjustment;
            public string Reason;

            public static ExpectationData Capture(PlayerSquadExpectationAssessment value) =>
                new ExpectationData
                {
                    Role = (int)value.Role,
                    ExpectedSeasonMinutes = value.ExpectedSeasonMinutes,
                    ActualSeasonMinutes = value.ActualSeasonMinutes,
                    MoraleAdjustment = value.MoraleAdjustment,
                    Reason = value.Reason
                };

            public void Validate()
            {
                if (!Enum.IsDefined(typeof(PlayerSquadRole), Role) ||
                    ExpectedSeasonMinutes < 0 || ActualSeasonMinutes < 0 ||
                    MoraleAdjustment < -10 || MoraleAdjustment > 10 ||
                    string.IsNullOrWhiteSpace(Reason))
                    throw new FormatException("Club season expectation assessment is invalid.");
            }

            public PlayerSquadExpectationAssessment Restore()
            {
                Validate();
                return new PlayerSquadExpectationAssessment((PlayerSquadRole)Role,
                    ExpectedSeasonMinutes, ActualSeasonMinutes, MoraleAdjustment, Reason);
            }
        }
    }
}
