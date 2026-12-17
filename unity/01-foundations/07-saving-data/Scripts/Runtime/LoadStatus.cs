namespace Code101.Saving
{
    /// <summary>Outcome of a load. A missing save and an unreadable save are different things.</summary>
    public enum LoadStatus
    {
        /// <summary>A value was read (possibly from the backup or after a migration).</summary>
        Ok,

        /// <summary>Nothing was saved under this key yet: a first run.</summary>
        NotFound,

        /// <summary>Data exists but cannot be used. Keep the file and ask the player what to do.</summary>
        Corrupt,
    }
}
