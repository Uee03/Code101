namespace Code101.Saving
{
    /// <summary>
    /// What a load found. Expected failures are values, not exceptions, so the caller must decide what a
    /// missing or unreadable save means instead of silently getting defaults.
    /// </summary>
    public sealed class LoadResult<T> where T : class
    {
        private LoadResult(
            LoadStatus status,
            T value,
            string error,
            SaveErrorKind errorKind,
            bool recoveredFromBackup,
            bool wasMigrated)
        {
            Status = status;
            Value = value;
            Error = error;
            ErrorKind = errorKind;
            RecoveredFromBackup = recoveredFromBackup;
            WasMigrated = wasMigrated;
        }

        public LoadStatus Status { get; }

        /// <summary>The loaded object when <see cref="Status"/> is Ok, otherwise null.</summary>
        public T Value { get; }

        /// <summary>Human-readable reason when <see cref="Status"/> is Corrupt, otherwise null.</summary>
        public string Error { get; }

        public SaveErrorKind ErrorKind { get; }

        /// <summary>True when the primary file was unusable and the .bak file supplied the value.</summary>
        public bool RecoveredFromBackup { get; }

        /// <summary>True when migrations ran. Save once so the file is stored in the current schema.</summary>
        public bool WasMigrated { get; }

        public bool IsOk => Status == LoadStatus.Ok;

        public static LoadResult<T> Ok(T value, bool wasMigrated = false)
        {
            return new LoadResult<T>(LoadStatus.Ok, value, null, SaveErrorKind.None, false, wasMigrated);
        }

        public static LoadResult<T> NotFound()
        {
            return new LoadResult<T>(LoadStatus.NotFound, null, null, SaveErrorKind.None, false, false);
        }

        public static LoadResult<T> Corrupt(SaveErrorKind errorKind, string error)
        {
            return new LoadResult<T>(LoadStatus.Corrupt, null, error, errorKind, false, false);
        }

        /// <summary>Copy of an Ok result that records the value came from the backup file.</summary>
        public LoadResult<T> AsRecoveredFromBackup()
        {
            return new LoadResult<T>(Status, Value, Error, ErrorKind, true, WasMigrated);
        }
    }
}
