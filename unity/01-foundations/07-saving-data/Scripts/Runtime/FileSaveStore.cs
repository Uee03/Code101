using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.ExceptionServices;
using System.Threading;
using UnityEngine;

namespace Code101.Saving
{
    /// <summary>
    /// JSON files under one root directory. Writes go to a temp file first, then replace the real file, and the
    /// previous good file is kept as <c>.bak</c>. Ordering per key: every call takes a ticket on the calling
    /// thread and a per-key <see cref="SemaphoreSlim"/> lets one file operation run at a time; a write whose
    /// ticket is older than one already written is dropped, so the newest snapshot always wins even if the
    /// semaphore wakes waiters in a different order. Locking is per store instance, not across processes.
    /// Not a power-loss guarantee: a flush asks the OS to write through, nothing more.
    /// </summary>
    public sealed class FileSaveStore : ISaveStore
    {
        private const string BackupSuffix = ".bak";
        private const string TempSuffix = ".tmp";

        private readonly string _rootDirectory;
        private readonly string _extension;
        private readonly IDataTransform _transform;
        private readonly SaveMigrations _migrations;
        private readonly Dictionary<string, KeyState> _states = new(StringComparer.Ordinal);
        private readonly object _statesLock = new();

        /// <param name="rootDirectory">Absolute folder, usually under Application.persistentDataPath.</param>
        /// <param name="migrations">Registered upgrade steps; null means none.</param>
        /// <param name="transform">Optional byte transform; changing it makes old files unreadable.</param>
        /// <param name="fileExtension">Including the dot. Keep one extension per folder.</param>
        public FileSaveStore(
            string rootDirectory,
            SaveMigrations migrations = null,
            IDataTransform transform = null,
            string fileExtension = ".json")
        {
            if (string.IsNullOrWhiteSpace(rootDirectory))
            {
                throw new ArgumentException("A root directory is required.", nameof(rootDirectory));
            }

            if (string.IsNullOrEmpty(fileExtension) || fileExtension[0] != '.')
            {
                throw new ArgumentException("The extension must start with a dot.", nameof(fileExtension));
            }

            _rootDirectory = rootDirectory;
            _extension = fileExtension;
            _transform = transform;
            _migrations = migrations ?? new SaveMigrations();
        }

        public string RootDirectory => _rootDirectory;

        public async Awaitable SaveAsync<T>(SaveKey key, T value, CancellationToken cancellationToken = default)
            where T : class
        {
            cancellationToken.ThrowIfCancellationRequested();
            byte[] bytes = Serialize(value);
            string path = GetFilePath(key);
            KeyState state = GetState(key);
            long ticket = Interlocked.Increment(ref state.LatestTicket);

            Exception failure = null;
            await Awaitable.BackgroundThreadAsync();
            try
            {
                WriteLocked(path, bytes, state, ticket, cancellationToken);
            }
            catch (Exception ex)
            {
                failure = ex;
            }

            await Awaitable.MainThreadAsync();
            Rethrow(failure);
        }

        public void Save<T>(SaveKey key, T value) where T : class
        {
            byte[] bytes = Serialize(value);
            string path = GetFilePath(key);
            KeyState state = GetState(key);
            long ticket = Interlocked.Increment(ref state.LatestTicket);
            WriteLocked(path, bytes, state, ticket, CancellationToken.None);
        }

        public async Awaitable<LoadResult<T>> LoadAsync<T>(SaveKey key, CancellationToken cancellationToken = default)
            where T : class
        {
            cancellationToken.ThrowIfCancellationRequested();
            string path = GetFilePath(key);
            KeyState state = GetState(key);

            FileRead primaryRead = await ReadAsync(path, state, cancellationToken);
            if (primaryRead.Error != null)
            {
                return LoadResult<T>.Corrupt(
                    SaveErrorKind.IoFailure, "Could not read '" + path + "': " + primaryRead.Error.Message);
            }

            LoadResult<T> primary = null;
            if (primaryRead.Bytes != null)
            {
                primary = SaveCodec.DecodeBytes<T>(primaryRead.Bytes, _transform, _migrations);
                if (primary.IsOk || !SaveCodec.CanFallBackToBackup(primary.ErrorKind))
                {
                    return primary;
                }
            }

            string backupPath = path + BackupSuffix;
            FileRead backupRead = await ReadAsync(backupPath, state, cancellationToken);
            if (backupRead.Error != null)
            {
                return primary ?? LoadResult<T>.Corrupt(
                    SaveErrorKind.IoFailure, "Could not read '" + backupPath + "': " + backupRead.Error.Message);
            }

            LoadResult<T> backup = backupRead.Bytes == null
                ? null
                : SaveCodec.DecodeBytes<T>(backupRead.Bytes, _transform, _migrations);
            return SaveCodec.Combine(primary, backup);
        }

        public async Awaitable<bool> ExistsAsync(SaveKey key, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string path = GetFilePath(key);
            await Awaitable.BackgroundThreadAsync();
            bool exists = File.Exists(path);
            await Awaitable.MainThreadAsync();
            return exists;
        }

        public async Awaitable DeleteAsync(SaveKey key, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string path = GetFilePath(key);
            KeyState state = GetState(key);
            long ticket = Interlocked.Increment(ref state.LatestTicket);

            Exception failure = null;
            await Awaitable.BackgroundThreadAsync();
            try
            {
                DeleteLocked(path, state, ticket, cancellationToken);
            }
            catch (Exception ex)
            {
                failure = ex;
            }

            await Awaitable.MainThreadAsync();
            Rethrow(failure);
        }

        /// <summary>Full path of the primary file for a key, for logging and for tests that edit files.</summary>
        public string GetFilePath(SaveKey key)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            string relative = key.Id.Replace('/', Path.DirectorySeparatorChar);
            return Path.Combine(_rootDirectory, relative + _extension);
        }

        private static void Rethrow(Exception failure)
        {
            if (failure != null)
            {
                ExceptionDispatchInfo.Capture(failure).Throw();
            }
        }

        private static FileRead ReadLocked(string path, KeyState state, CancellationToken cancellationToken)
        {
            try
            {
                state.Gate.Wait(cancellationToken);
                try
                {
                    return File.Exists(path) ? new FileRead { Bytes = File.ReadAllBytes(path) } : new FileRead();
                }
                finally
                {
                    state.Gate.Release();
                }
            }
            catch (Exception ex)
            {
                return new FileRead { Error = ex };
            }
        }

        private static async Awaitable<FileRead> ReadAsync(
            string path,
            KeyState state,
            CancellationToken cancellationToken)
        {
            await Awaitable.BackgroundThreadAsync();
            FileRead result = ReadLocked(path, state, cancellationToken);
            await Awaitable.MainThreadAsync();
            if (result.Error is OperationCanceledException)
            {
                Rethrow(result.Error);
            }

            return result;
        }

        private static void DeleteLocked(string path, KeyState state, long ticket, CancellationToken cancellationToken)
        {
            state.Gate.Wait(cancellationToken);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (ticket < state.WrittenTicket)
                {
                    return;
                }

                DeleteIfExists(path);
                DeleteIfExists(path + BackupSuffix);
                DeleteIfExists(path + TempSuffix);
                state.WrittenTicket = ticket;
            }
            finally
            {
                state.Gate.Release();
            }
        }

        private static void DeleteIfExists(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        private static void DeleteQuietly(string path)
        {
            try
            {
                DeleteIfExists(path);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // A leftover temp file is overwritten by the next save.
            }
        }

        private byte[] Serialize<T>(T value) where T : class
        {
            string text = SaveCodec.Encode(value, SaveCodec.NowUtcText());
            return SaveCodec.ToBytes(text, _transform);
        }

        private KeyState GetState(SaveKey key)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            lock (_statesLock)
            {
                if (!_states.TryGetValue(key.Id, out KeyState state))
                {
                    state = new KeyState();
                    _states.Add(key.Id, state);
                }

                return state;
            }
        }

        private void WriteLocked(
            string path,
            byte[] bytes,
            KeyState state,
            long ticket,
            CancellationToken cancellationToken)
        {
            state.Gate.Wait(cancellationToken);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (ticket < state.WrittenTicket)
                {
                    return;
                }

                WriteAtomically(path, bytes);
                state.WrittenTicket = ticket;
            }
            finally
            {
                state.Gate.Release();
            }
        }

        private void WriteAtomically(string path, byte[] bytes)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tempPath = path + TempSuffix;
            string backupPath = path + BackupSuffix;

            using (FileStream stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }

            try
            {
                if (!File.Exists(path))
                {
                    File.Move(tempPath, path);
                    return;
                }

                // A corrupt primary must never overwrite a good backup.
                bool keepBackup = IsPrimaryReadable(path);
                try
                {
                    File.Replace(tempPath, path, keepBackup ? backupPath : null);
                }
                catch (Exception ex) when (ex is IOException || ex is NotSupportedException)
                {
                    // Fallback for platforms where Replace is unavailable. Not atomic.
                    if (keepBackup)
                    {
                        File.Copy(path, backupPath, true);
                    }

                    File.Copy(tempPath, path, true);
                }
            }
            finally
            {
                DeleteQuietly(tempPath);
            }
        }

        private bool IsPrimaryReadable(string path)
        {
            try
            {
                return SaveCodec.IsReadableEnvelope(File.ReadAllBytes(path), _transform);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return false;
            }
        }

        private sealed class FileRead
        {
            public byte[] Bytes;
            public Exception Error;
        }

        private sealed class KeyState
        {
            public readonly SemaphoreSlim Gate = new(1, 1);
            public long LatestTicket;
            public long WrittenTicket;
        }
    }
}
