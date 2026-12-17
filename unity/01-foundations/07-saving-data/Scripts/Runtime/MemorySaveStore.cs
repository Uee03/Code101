using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace Code101.Saving
{
    /// <summary>
    /// In-memory store for tests and tools. Uses the same envelope, schema and backup rules as
    /// <see cref="FileSaveStore"/> but nothing touches the disk. Not thread-safe: call it from the main thread.
    /// </summary>
    public sealed class MemorySaveStore : ISaveStore
    {
        private readonly Dictionary<string, string> _primary = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _backup = new(StringComparer.Ordinal);
        private readonly SaveMigrations _migrations;

        public MemorySaveStore(SaveMigrations migrations = null)
        {
            _migrations = migrations ?? new SaveMigrations();
        }

#pragma warning disable CS1998 // Nothing is awaited: every call completes synchronously, like a test double should.
        public async Awaitable SaveAsync<T>(SaveKey key, T value, CancellationToken cancellationToken = default)
            where T : class
        {
            cancellationToken.ThrowIfCancellationRequested();
            Save(key, value);
        }

        public async Awaitable<LoadResult<T>> LoadAsync<T>(SaveKey key, CancellationToken cancellationToken = default)
            where T : class
        {
            cancellationToken.ThrowIfCancellationRequested();
            LoadResult<T> primary = null;
            if (_primary.TryGetValue(key.Id, out string primaryText))
            {
                primary = SaveCodec.Decode<T>(primaryText, _migrations);
                if (primary.IsOk || !SaveCodec.CanFallBackToBackup(primary.ErrorKind))
                {
                    return primary;
                }
            }

            LoadResult<T> backup = _backup.TryGetValue(key.Id, out string backupText)
                ? SaveCodec.Decode<T>(backupText, _migrations)
                : null;
            return SaveCodec.Combine(primary, backup);
        }

        public async Awaitable<bool> ExistsAsync(SaveKey key, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return _primary.ContainsKey(key.Id);
        }

        public async Awaitable DeleteAsync(SaveKey key, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _primary.Remove(key.Id);
            _backup.Remove(key.Id);
        }
#pragma warning restore CS1998

        public void Save<T>(SaveKey key, T value) where T : class
        {
            string text = SaveCodec.Encode(value, SaveCodec.NowUtcText());
            if (_primary.TryGetValue(key.Id, out string existing)
                && SaveCodec.TryParseEnvelope(existing, out SaveEnvelope _, out string _))
            {
                _backup[key.Id] = existing;
            }

            _primary[key.Id] = text;
        }

        /// <summary>Replaces the stored text with anything, for example truncated JSON, to test corruption.</summary>
        public void SetRawText(SaveKey key, string text)
        {
            _primary[key.Id] = text;
        }

        public void SetRawBackupText(SaveKey key, string text)
        {
            _backup[key.Id] = text;
        }

        public bool TryGetRawText(SaveKey key, out string text)
        {
            return _primary.TryGetValue(key.Id, out text);
        }
    }
}
