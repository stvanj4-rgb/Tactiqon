using System;
using System.IO;
using System.Text;
using Tactiqon.Application.Competitions;
using Tactiqon.Domain;

namespace Tactiqon.Application.Career
{
    /// <summary>
    /// Disk storage for versioned career metadata and complete career save envelopes.
    /// </summary>
    public sealed class CareerSaveStore
    {
        private readonly string _directoryPath;

        public CareerSaveStore(string directoryPath)
        {
            if (string.IsNullOrWhiteSpace(directoryPath))
                throw new ArgumentException("Save directory is required.", nameof(directoryPath));
            _directoryPath = directoryPath;
        }

        public string Save(CareerState career, string slotId, DateTime savedAtUtc)
        {
            if (career == null) throw new ArgumentNullException(nameof(career));
            string path = GetMetadataSlotPath(slotId);
            Directory.CreateDirectory(_directoryPath);

            string json = CareerSaveMetadata.Capture(career, savedAtUtc).ToJson();
            string temporaryPath = path + ".tmp";
            string backupPath = path + ".bak";

            try
            {
                File.WriteAllText(temporaryPath, json, new UTF8Encoding(false));
                if (File.Exists(path))
                {
                    if (File.Exists(backupPath)) File.Delete(backupPath);
                    File.Move(path, backupPath);
                }

                try
                {
                    // Keep the previous valid save as the recovery copy until the next successful save.
                    File.Move(temporaryPath, path);
                }
                catch
                {
                    if (File.Exists(path)) File.Delete(path);
                    if (File.Exists(backupPath)) File.Move(backupPath, path);
                    throw;
                }
            }
            finally
            {
                if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
            }

            return path;
        }

        public string SaveFull(CareerState career, GeneratedFootballWorld world,
            WorldCompetitionManager competitions, string slotId, DateTime savedAtUtc,
            Tactiqon.Application.Seasons.ClubSeasonReport lastClubSeasonReport = null)
        {
            string path = GetSlotPath(slotId);
            string json = CareerSaveEnvelope.Capture(career, world, competitions, savedAtUtc,
                lastClubSeasonReport).ToJson();
            Directory.CreateDirectory(_directoryPath);
            WriteAtomically(path, json);
            return path;
        }

        public CareerSaveEnvelope LoadFull(string slotId)
        {
            string path = GetSlotPath(slotId);
            string backupPath = path + ".bak";
            if (!File.Exists(path) && !File.Exists(backupPath))
                throw new FileNotFoundException("Career save slot does not exist.", path);

            Exception primaryFailure = null;
            if (File.Exists(path))
            {
                try { return CareerSaveEnvelope.FromJson(File.ReadAllText(path, Encoding.UTF8)); }
                catch (Exception exception) { primaryFailure = exception; }
            }

            if (!File.Exists(backupPath))
                throw new FormatException("The full career save is unreadable and no backup is available.", primaryFailure);

            string backupJson;
            CareerSaveEnvelope restored;
            try
            {
                backupJson = File.ReadAllText(backupPath, Encoding.UTF8);
                restored = CareerSaveEnvelope.FromJson(backupJson);
            }
            catch (Exception backupFailure)
            {
                throw new FormatException("The full career save and its backup are both unreadable.",
                    primaryFailure == null ? backupFailure :
                    new AggregateException(primaryFailure, backupFailure));
            }

            string recoveryPath = path + ".recover";
            try
            {
                File.WriteAllText(recoveryPath, backupJson, new UTF8Encoding(false));
                if (File.Exists(path)) File.Delete(path);
                File.Move(recoveryPath, path);
            }
            finally
            {
                if (File.Exists(recoveryPath)) File.Delete(recoveryPath);
            }
            return restored;
        }

        private static void WriteAtomically(string path, string json)
        {
            string temporaryPath = path + ".tmp";
            string backupPath = path + ".bak";
            try
            {
                File.WriteAllText(temporaryPath, json, new UTF8Encoding(false));
                if (File.Exists(path))
                {
                    if (File.Exists(backupPath)) File.Delete(backupPath);
                    File.Move(path, backupPath);
                }
                try
                {
                    // Keep the previous valid save as the recovery copy until the next successful save.
                    File.Move(temporaryPath, path);
                }
                catch
                {
                    if (File.Exists(path)) File.Delete(path);
                    if (File.Exists(backupPath)) File.Move(backupPath, path);
                    throw;
                }
            }
            finally
            {
                if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
            }
        }

        public CareerState Load(string slotId)
        {
            string path = GetMetadataSlotPath(slotId);
            string legacyPath = GetSlotPath(slotId);
            // Migrate old metadata-only slots that used the same filename as full saves.
            if (!File.Exists(path) && (File.Exists(legacyPath) || File.Exists(legacyPath + ".bak")))
            {
                string legacySource = File.Exists(legacyPath) ? legacyPath : legacyPath + ".bak";
                try
                {
                    string legacyJson = File.ReadAllText(legacySource, Encoding.UTF8);
                    CareerSaveMetadata legacy = CareerSaveMetadata.FromJson(legacyJson);
                    CareerState restoredLegacy = legacy.RestoreCareerState();
                    Directory.CreateDirectory(_directoryPath);
                    string legacyRecoveryPath = path + ".recover";
                    try
                    {
                        File.WriteAllText(legacyRecoveryPath, legacyJson, new UTF8Encoding(false));
                        if (File.Exists(path)) File.Delete(path);
                        File.Move(legacyRecoveryPath, path);
                    }
                    finally
                    {
                        if (File.Exists(legacyRecoveryPath)) File.Delete(legacyRecoveryPath);
                    }
                    return restoredLegacy;
                }
                catch (Exception exception)
                {
                    throw new FormatException("The requested slot contains a full career save or an unreadable legacy metadata save. Use LoadFull for full saves.", exception);
                }
            }
            string backupPath = path + ".bak";
            if (!File.Exists(path) && !File.Exists(backupPath))
                throw new FileNotFoundException("Career save slot does not exist.", path);

            Exception primaryFailure = null;
            if (File.Exists(path))
            {
                try
                {
                    string json = File.ReadAllText(path, Encoding.UTF8);
                    return CareerSaveMetadata.FromJson(json).RestoreCareerState();
                }
                catch (Exception exception)
                {
                    primaryFailure = exception;
                }
            }

            if (!File.Exists(backupPath))
                throw new FormatException("The career save is unreadable and no backup is available.", primaryFailure);

            string backupJson;
            CareerState restored;
            try
            {
                backupJson = File.ReadAllText(backupPath, Encoding.UTF8);
                restored = CareerSaveMetadata.FromJson(backupJson).RestoreCareerState();
            }
            catch (Exception backupFailure)
            {
                throw new FormatException("The career save and its backup are both unreadable.",
                    primaryFailure == null ? backupFailure :
                    new AggregateException(primaryFailure, backupFailure));
            }

            // Repair the primary slot only after the backup has passed full validation.
            string recoveryPath = path + ".recover";
            try
            {
                File.WriteAllText(recoveryPath, backupJson, new UTF8Encoding(false));
                if (File.Exists(path)) File.Delete(path);
                File.Move(recoveryPath, path);
            }
            finally
            {
                if (File.Exists(recoveryPath)) File.Delete(recoveryPath);
            }

            return restored;
        }

        public bool Exists(string slotId)
        {
            string fullPath = GetSlotPath(slotId);
            string metadataPath = GetMetadataSlotPath(slotId);
            return SlotArtifactsExist(fullPath) || SlotArtifactsExist(metadataPath);
        }

        public bool ExistsFull(string slotId)
        {
            string path = GetSlotPath(slotId);
            return File.Exists(path) || File.Exists(path + ".bak");
        }

        public bool Delete(string slotId)
        {
            string fullPath = GetSlotPath(slotId);
            string metadataPath = GetMetadataSlotPath(slotId);
            bool existed = SlotArtifactsExist(fullPath) || SlotArtifactsExist(metadataPath);
            DeleteSlotArtifacts(fullPath);
            DeleteSlotArtifacts(metadataPath);
            return existed;
        }

        private static bool SlotArtifactsExist(string path) =>
            File.Exists(path) || File.Exists(path + ".bak") ||
            File.Exists(path + ".tmp") || File.Exists(path + ".recover");

        private static void DeleteSlotArtifacts(string path)
        {
            string[] paths = { path, path + ".bak", path + ".tmp", path + ".recover" };
            foreach (string candidate in paths)
                if (File.Exists(candidate)) File.Delete(candidate);
        }

        private string GetMetadataSlotPath(string slotId) =>
            GetSlotPath(slotId) + ".metadata";

        private string GetSlotPath(string slotId)
        {
            if (string.IsNullOrWhiteSpace(slotId))
                throw new ArgumentException("Save slot id is required.", nameof(slotId));

            for (int i = 0; i < slotId.Length; i++)
            {
                char character = slotId[i];
                bool valid = (character >= 'a' && character <= 'z') ||
                    (character >= 'A' && character <= 'Z') ||
                    (character >= '0' && character <= '9') ||
                    character == '-' || character == '_';
                if (!valid)
                    throw new ArgumentException("Save slot id may contain only letters, numbers, hyphens and underscores.", nameof(slotId));
            }

            return Path.Combine(_directoryPath, slotId + ".json");
        }
    }
}
