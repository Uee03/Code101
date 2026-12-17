using System;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Code101.Saving
{
    // Shared by FileSaveStore and MemorySaveStore so both behave the same way.
    internal static class SaveCodec
    {
        public static string NowUtcText()
        {
            return DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        }

        public static string Encode<T>(T value, string savedAtUtc) where T : class
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            SaveEnvelope envelope = new()
            {
                SchemaVersion = SaveSchemaVersionAttribute.GetVersion(typeof(T)),
                Payload = JsonUtility.ToJson(value),
                SavedAtUtc = savedAtUtc,
            };
            return JsonUtility.ToJson(envelope);
        }

        public static byte[] ToBytes(string text, IDataTransform transform)
        {
            byte[] plain = Encoding.UTF8.GetBytes(text);
            return transform == null ? plain : transform.Encode(plain);
        }

        public static bool TryParseEnvelope(string text, out SaveEnvelope envelope, out string error)
        {
            envelope = null;
            error = null;
            if (string.IsNullOrWhiteSpace(text))
            {
                error = "The save data is empty.";
                return false;
            }

            SaveEnvelope parsed;
            try
            {
                parsed = JsonUtility.FromJson<SaveEnvelope>(text);
            }
            catch (Exception ex)
            {
                // The docs name no exception type for malformed JSON, so any failure counts as invalid data.
                error = "The save data is not valid JSON: " + ex.Message;
                return false;
            }

            if (parsed == null || parsed.SchemaVersion < 1 || string.IsNullOrEmpty(parsed.Payload))
            {
                error = "The save data is JSON but not a save envelope (SchemaVersion or Payload missing).";
                return false;
            }

            envelope = parsed;
            return true;
        }

        public static bool IsReadableEnvelope(byte[] bytes, IDataTransform transform)
        {
            try
            {
                byte[] plain = transform == null ? bytes : transform.Decode(bytes);
                return TryParseEnvelope(Encoding.UTF8.GetString(plain), out SaveEnvelope _, out string _);
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static LoadResult<T> DecodeBytes<T>(byte[] bytes, IDataTransform transform, SaveMigrations migrations)
            where T : class
        {
            string text;
            try
            {
                byte[] plain = transform == null ? bytes : transform.Decode(bytes);
                text = Encoding.UTF8.GetString(plain);
            }
            catch (Exception ex)
            {
                return LoadResult<T>.Corrupt(SaveErrorKind.TransformFailed, "The data transform failed: " + ex.Message);
            }

            return Decode<T>(text, migrations);
        }

        public static LoadResult<T> Decode<T>(string text, SaveMigrations migrations) where T : class
        {
            if (!TryParseEnvelope(text, out SaveEnvelope envelope, out string parseError))
            {
                return LoadResult<T>.Corrupt(SaveErrorKind.InvalidData, parseError);
            }

            int currentVersion = SaveSchemaVersionAttribute.GetVersion(typeof(T));
            if (envelope.SchemaVersion > currentVersion)
            {
                return LoadResult<T>.Corrupt(
                    SaveErrorKind.UnsupportedSchema,
                    "The save uses schema " + envelope.SchemaVersion + " but this build of " + typeof(T).Name
                    + " supports up to " + currentVersion + ". It was written by a newer version of the game.");
            }

            string payload = envelope.Payload;
            bool wasMigrated = false;
            if (envelope.SchemaVersion < currentVersion)
            {
                if (!migrations.TryMigrate(
                        typeof(T),
                        payload,
                        envelope.SchemaVersion,
                        currentVersion,
                        out string migratedPayload,
                        out string migrationError))
                {
                    return LoadResult<T>.Corrupt(SaveErrorKind.MigrationFailed, migrationError);
                }

                payload = migratedPayload;
                wasMigrated = true;
            }

            T value;
            try
            {
                value = JsonUtility.FromJson<T>(payload);
            }
            catch (Exception ex)
            {
                return LoadResult<T>.Corrupt(SaveErrorKind.InvalidData, "The payload is not valid JSON: " + ex.Message);
            }

            if (value == null)
            {
                return LoadResult<T>.Corrupt(SaveErrorKind.InvalidData, "The payload produced no object.");
            }

            return LoadResult<T>.Ok(value, wasMigrated);
        }

        // Only "malformed" failures may fall back to the backup. A newer-schema primary is reported as it is.
        public static bool CanFallBackToBackup(SaveErrorKind kind)
        {
            return kind == SaveErrorKind.InvalidData || kind == SaveErrorKind.TransformFailed;
        }

        public static LoadResult<T> Combine<T>(LoadResult<T> primary, LoadResult<T> backup) where T : class
        {
            if (backup != null && backup.IsOk)
            {
                return backup.AsRecoveredFromBackup();
            }

            if (primary != null)
            {
                return primary;
            }

            return backup ?? LoadResult<T>.NotFound();
        }
    }
}
