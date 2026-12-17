using System;

namespace Code101.Saving
{
    /// <summary>
    /// Marks the current schema version of a save model. Raise it whenever a saved field is renamed, removed or
    /// changes meaning, and register a migration from the previous version. A model without it is version 1.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public sealed class SaveSchemaVersionAttribute : Attribute
    {
        public const int DefaultVersion = 1;

        public SaveSchemaVersionAttribute(int version)
        {
            if (version < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(version), "Schema versions start at 1.");
            }

            Version = version;
        }

        public int Version { get; }

        /// <summary>Reads the attribute with reflection (cold path: once per save or load).</summary>
        public static int GetVersion(Type modelType)
        {
            SaveSchemaVersionAttribute attribute =
                GetCustomAttribute(modelType, typeof(SaveSchemaVersionAttribute), false) as SaveSchemaVersionAttribute;
            return attribute == null ? DefaultVersion : attribute.Version;
        }
    }
}
