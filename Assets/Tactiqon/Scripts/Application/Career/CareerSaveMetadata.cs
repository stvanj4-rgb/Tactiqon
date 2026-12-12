using System;
using System.Globalization;
using UnityEngine;

namespace Tactiqon.Application.Career
{
    /// <summary>
    /// Versioned career header used to identify and validate save files.
    /// This header deliberately does not claim to contain the generated world.
    /// </summary>
    [Serializable]
    public sealed class CareerSaveMetadata
    {
        public const int CurrentSchemaVersion = 1;

        public int SchemaVersion;
        public string CareerId;
        public string ActiveClubId;
        public int SeasonNumber;
        public string CurrentDate;
        public string SavedAtUtc;

        public static CareerSaveMetadata Capture(CareerState career, DateTime savedAtUtc)
        {
            if (career == null) throw new ArgumentNullException(nameof(career));
            return new CareerSaveMetadata
            {
                SchemaVersion = CurrentSchemaVersion,
                CareerId = career.CareerId,
                ActiveClubId = career.ActiveClubId,
                SeasonNumber = career.SeasonNumber,
                CurrentDate = career.CurrentDate.ToString("O", CultureInfo.InvariantCulture),
                SavedAtUtc = savedAtUtc.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)
            };
        }

        public string ToJson()
        {
            Validate();
            return JsonUtility.ToJson(this, true);
        }

        public static CareerSaveMetadata FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException("Save metadata JSON is empty.", nameof(json));

            CareerSaveMetadata metadata;
            try
            {
                metadata = JsonUtility.FromJson<CareerSaveMetadata>(json);
            }
            catch (Exception exception)
            {
                throw new FormatException("Save metadata JSON is invalid.", exception);
            }

            if (metadata == null)
                throw new FormatException("Save metadata JSON does not contain a metadata object.");
            metadata.Validate();
            return metadata;
        }

        public CareerState RestoreCareerState()
        {
            Validate();
            DateTime date = DateTime.Parse(CurrentDate, CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind);
            return new CareerState(CareerId, ActiveClubId, SeasonNumber, date);
        }

        public void Validate()
        {
            if (SchemaVersion != CurrentSchemaVersion)
                throw new NotSupportedException("Unsupported career save schema version: " + SchemaVersion);
            if (string.IsNullOrWhiteSpace(CareerId))
                throw new FormatException("Save metadata is missing the career id.");
            if (string.IsNullOrWhiteSpace(ActiveClubId))
                throw new FormatException("Save metadata is missing the active club id.");
            if (SeasonNumber < 1)
                throw new FormatException("Save metadata contains an invalid season number.");

            DateTime parsedDate;
            if (!DateTime.TryParse(CurrentDate, CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out parsedDate))
                throw new FormatException("Save metadata contains an invalid career date.");

            DateTime savedAt;
            if (!DateTime.TryParse(SavedAtUtc, CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out savedAt))
                throw new FormatException("Save metadata contains an invalid save timestamp.");
        }
    }
}
