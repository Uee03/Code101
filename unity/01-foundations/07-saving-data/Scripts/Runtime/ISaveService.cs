using System.Threading;
using UnityEngine;

namespace Code101.Saving
{
    /// <summary>
    /// What game code depends on. It hides the store (files, memory, cloud later) and turns a missing save into
    /// a fresh object, but never hides an unreadable one.
    /// </summary>
    public interface ISaveService
    {
        /// <summary>
        /// Returns the saved object, or a new <typeparamref name="T"/> on a first run (nothing saved yet).
        /// </summary>
        /// <exception cref="SaveCorruptException">A save exists but cannot be used. The file is left as it is.</exception>
        Awaitable<T> LoadOrCreateAsync<T>(SaveKey key, CancellationToken cancellationToken = default)
            where T : class, new();

        /// <summary>Serializes on the calling thread, writes in the background.</summary>
        Awaitable SaveAsync<T>(SaveKey key, T value, CancellationToken cancellationToken = default) where T : class;

        /// <summary>Blocking save for pause and quit.</summary>
        void Save<T>(SaveKey key, T value) where T : class;

        Awaitable<bool> ExistsAsync(SaveKey key, CancellationToken cancellationToken = default);

        Awaitable DeleteAsync(SaveKey key, CancellationToken cancellationToken = default);
    }
}
