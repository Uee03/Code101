namespace Code101.Saving
{
    /// <summary>
    /// Optional bytes-to-bytes step applied to the whole file after serialization (and undone before parsing).
    /// Use it for compression or obfuscation. A client-side transform is never anti-cheat: the key ships with
    /// the game. Implementations must be safe to call from any thread and must not touch Unity objects.
    /// </summary>
    public interface IDataTransform
    {
        byte[] Encode(byte[] data);

        /// <summary>Must throw (for example <see cref="System.FormatException"/>) when the data is not valid.</summary>
        byte[] Decode(byte[] data);
    }
}
