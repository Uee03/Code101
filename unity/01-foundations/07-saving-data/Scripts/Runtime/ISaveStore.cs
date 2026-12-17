using System.Threading;
using UnityEngine;

namespace Code101.Saving
{
    /// <summary>
    /// Typed storage for save models. Models are plain [Serializable] classes; the same T must be used to save
    /// and to load. All token parameters stop work that has not started yet; a write in progress finishes.
    /// </summary>
    public interface ISaveStore
    {
        /// <summary>Serializes on the calling (main) thread, then writes on a background thread.</summary>
        Awaitable SaveAsync<T>(SaveKey key, T value, CancellationToken cancellationToken = default) where T : class;

        /// <summary>Reads, falls back to the backup when allowed, migrates, and reports what happened.</summary>
        Awaitable<LoadResult<T>> LoadAsync<T>(SaveKey key, CancellationToken cancellationToken = default)
            where T : class;

        /// <summary>True when a primary save file exists, whether or not it is readable.</summary>
        Awaitable<bool> ExistsAsync(SaveKey key, CancellationToken cancellationToken = default);

        /// <summary>Removes the save and its backup.</summary>
        Awaitable DeleteAsync(SaveKey key, CancellationToken cancellationToken = default);

        /// <summary>Blocks until the file is written. For pause and quit, where an async save may never finish.</summary>
        void Save<T>(SaveKey key, T value) where T : class;
    }
}
