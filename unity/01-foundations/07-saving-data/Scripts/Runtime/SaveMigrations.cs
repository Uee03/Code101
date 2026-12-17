using System;
using System.Collections.Generic;

namespace Code101.Saving
{
    /// <summary>Registry of migration steps, kept per model type so two models can both have a "1 to 2" step.</summary>
    public sealed class SaveMigrations
    {
        private readonly Dictionary<Type, Dictionary<int, ISaveMigration>> _steps = new();

        /// <summary>Registers one step for model <typeparamref name="T"/>. Register every step; skip none.</summary>
        public SaveMigrations Add<T>(ISaveMigration migration) where T : class
        {
            if (migration == null)
            {
                throw new ArgumentNullException(nameof(migration));
            }

            if (migration.To != migration.From + 1)
            {
                throw new ArgumentException("A migration moves one version: To must be From + 1.", nameof(migration));
            }

            Type modelType = typeof(T);
            if (!_steps.TryGetValue(modelType, out Dictionary<int, ISaveMigration> byFrom))
            {
                byFrom = new Dictionary<int, ISaveMigration>();
                _steps.Add(modelType, byFrom);
            }

            if (byFrom.ContainsKey(migration.From))
            {
                throw new InvalidOperationException(
                    "A migration from schema " + migration.From + " is already registered for " + modelType.Name + ".");
            }

            byFrom.Add(migration.From, migration);
            return this;
        }

        /// <summary>Runs the chain from <paramref name="fromVersion"/> up to <paramref name="toVersion"/>.</summary>
        public bool TryMigrate(
            Type modelType,
            string payloadJson,
            int fromVersion,
            int toVersion,
            out string migratedJson,
            out string error)
        {
            migratedJson = payloadJson;
            error = null;
            int version = fromVersion;
            while (version < toVersion)
            {
                ISaveMigration step = Find(modelType, version);
                if (step == null)
                {
                    error = "No migration registered from schema " + version + " to " + (version + 1)
                        + " for " + modelType.Name + ".";
                    return false;
                }

                try
                {
                    migratedJson = step.Migrate(migratedJson);
                }
                catch (Exception ex)
                {
                    error = "Migration " + step.From + " to " + step.To + " for " + modelType.Name
                        + " failed: " + ex.Message;
                    return false;
                }

                if (string.IsNullOrEmpty(migratedJson))
                {
                    error = "Migration " + step.From + " to " + step.To + " for " + modelType.Name + " returned no JSON.";
                    return false;
                }

                version = step.To;
            }

            return true;
        }

        private ISaveMigration Find(Type modelType, int fromVersion)
        {
            if (_steps.TryGetValue(modelType, out Dictionary<int, ISaveMigration> byFrom)
                && byFrom.TryGetValue(fromVersion, out ISaveMigration step))
            {
                return step;
            }

            return null;
        }
    }
}
