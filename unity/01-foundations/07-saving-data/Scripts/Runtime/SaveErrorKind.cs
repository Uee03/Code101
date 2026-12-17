namespace Code101.Saving
{
    /// <summary>Why a load ended as <see cref="LoadStatus.Corrupt"/>.</summary>
    public enum SaveErrorKind
    {
        None,

        /// <summary>The text is empty, not JSON, or lacks the envelope fields. The backup may help.</summary>
        InvalidData,

        /// <summary>The <see cref="IDataTransform"/> could not decode the bytes. The backup may help.</summary>
        TransformFailed,

        /// <summary>The save was written by a newer build. Never replaced by an older backup.</summary>
        UnsupportedSchema,

        /// <summary>A migration step is missing or threw. The file itself may be fine.</summary>
        MigrationFailed,

        /// <summary>The file exists but could not be read (permissions, locked, disk error).</summary>
        IoFailure,
    }
}
