using System;
using System.Threading;
using UnityEngine;

namespace Code101.Saving
{
    /// <summary>The only class that talks to an <see cref="ISaveStore"/>. Create it at your composition root.</summary>
    public sealed class SaveService : ISaveService
    {
        private readonly ISaveStore _store;

        public SaveService(ISaveStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }

        public async Awaitable<T> LoadOrCreateAsync<T>(SaveKey key, CancellationToken cancellationToken = default)
            where T : class, new()
        {
            LoadResult<T> result = await _store.LoadAsync<T>(key, cancellationToken);
            switch (result.Status)
            {
                case LoadStatus.Ok:
                    if (result.RecoveredFromBackup)
                    {
                        Debug.LogWarning(
                            "Save '" + key + "' was unreadable; the backup was used. Recent progress may be lost.");
                    }

                    if (result.WasMigrated)
                    {
                        Debug.Log("Save '" + key + "' was migrated to the current schema. Save to store it that way.");
                    }

                    return result.Value;
                case LoadStatus.NotFound:
                    return new T();
                default:
                    throw new SaveCorruptException(key, result.ErrorKind, result.Error);
            }
        }

        public Awaitable SaveAsync<T>(SaveKey key, T value, CancellationToken cancellationToken = default)
            where T : class
        {
            return _store.SaveAsync(key, value, cancellationToken);
        }

        public void Save<T>(SaveKey key, T value) where T : class
        {
            _store.Save(key, value);
        }

        public Awaitable<bool> ExistsAsync(SaveKey key, CancellationToken cancellationToken = default)
        {
            return _store.ExistsAsync(key, cancellationToken);
        }

        public Awaitable DeleteAsync(SaveKey key, CancellationToken cancellationToken = default)
        {
            return _store.DeleteAsync(key, cancellationToken);
        }
    }
}
