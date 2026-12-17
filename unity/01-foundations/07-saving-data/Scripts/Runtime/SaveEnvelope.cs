using System;

namespace Code101.Saving
{
    /// <summary>
    /// The outer JSON object of every file. JsonUtility cannot read a root object whose shape changes, so the
    /// model travels as a JSON string in <see cref="Payload"/> next to the schema version. The field names are
    /// the file keys: renaming one makes every existing save unreadable.
    /// </summary>
    [Serializable]
    public sealed class SaveEnvelope
    {
        public int SchemaVersion;
        public string Payload;
        public string SavedAtUtc;
    }
}
