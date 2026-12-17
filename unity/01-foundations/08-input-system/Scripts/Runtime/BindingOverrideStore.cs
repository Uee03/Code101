using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Code101.Inputs
{
    /// <summary>
    /// Saves and loads binding overrides as a small JSON file in <c>Application.persistentDataPath</c>.
    /// Overrides are stored by map name, action name and binding index, not by binding id: bindings built in code
    /// get a new random id on every run, so <c>LoadBindingOverridesFromJson</c> could not find them again.
    /// </summary>
    public sealed class BindingOverrideStore
    {
        private readonly string _filePath;

        /// <summary>Creates a store for <c>persistentDataPath/fileName</c>. Call from the main thread.</summary>
        public BindingOverrideStore(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                throw new ArgumentException("A file name is required.", nameof(fileName));
            }

            _filePath = Path.Combine(Application.persistentDataPath, fileName);
        }

        /// <summary>Full path of the file.</summary>
        public string FilePath => _filePath;

        /// <summary>Writes every override found on the given maps. Returns false when writing failed.</summary>
        public bool Save(IReadOnlyList<InputActionMap> maps)
        {
            OverrideFile data = new();
            for (int m = 0; m < maps.Count; m++)
            {
                CollectOverrides(maps[m], data.Entries);
            }

            string tempPath = _filePath + ".tmp";
            try
            {
                File.WriteAllText(tempPath, JsonUtility.ToJson(data, true));
                if (File.Exists(_filePath))
                {
                    File.Delete(_filePath);
                }

                File.Move(tempPath, _filePath);
                return true;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not save input bindings to '{_filePath}': {exception.Message}");
                return false;
            }
        }

        /// <summary>
        /// Clears the overrides on the given maps, then applies the saved ones. Returns how many were applied.
        /// Call it before enabling the maps. A missing or unreadable file applies nothing.
        /// </summary>
        public int Load(IReadOnlyList<InputActionMap> maps)
        {
            for (int m = 0; m < maps.Count; m++)
            {
                maps[m].RemoveAllBindingOverrides();
            }

            if (!File.Exists(_filePath))
            {
                return 0;
            }

            OverrideFile data;
            try
            {
                data = JsonUtility.FromJson<OverrideFile>(File.ReadAllText(_filePath));
            }
            catch (Exception exception) when (exception is IOException || exception is ArgumentException)
            {
                Debug.LogWarning($"Could not read input bindings from '{_filePath}': {exception.Message}");
                return 0;
            }

            if (data == null || data.Entries == null)
            {
                return 0;
            }

            int applied = 0;
            for (int i = 0; i < data.Entries.Count; i++)
            {
                if (TryApply(maps, data.Entries[i]))
                {
                    applied++;
                }
            }

            return applied;
        }

        /// <summary>Deletes the file if it exists.</summary>
        public void Delete()
        {
            try
            {
                File.Delete(_filePath);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not delete '{_filePath}': {exception.Message}");
            }
        }

        private static void CollectOverrides(InputActionMap map, List<Entry> entries)
        {
            for (int a = 0; a < map.actions.Count; a++)
            {
                InputAction action = map.actions[a];
                for (int b = 0; b < action.bindings.Count; b++)
                {
                    InputBinding binding = action.bindings[b];
                    if (string.IsNullOrEmpty(binding.overridePath))
                    {
                        continue;
                    }

                    entries.Add(new Entry
                    {
                        Map = map.name,
                        Action = action.name,
                        BindingIndex = b,
                        OverridePath = binding.overridePath,
                    });
                }
            }
        }

        private static bool TryApply(IReadOnlyList<InputActionMap> maps, Entry entry)
        {
            for (int m = 0; m < maps.Count; m++)
            {
                if (!string.Equals(maps[m].name, entry.Map, StringComparison.Ordinal))
                {
                    continue;
                }

                InputAction action = maps[m].FindAction(entry.Action);
                if (action == null || entry.BindingIndex < 0 || entry.BindingIndex >= action.bindings.Count)
                {
                    return false;
                }

                action.ApplyBindingOverride(entry.BindingIndex, entry.OverridePath);
                return true;
            }

            return false;
        }

        [Serializable]
        private sealed class OverrideFile
        {
            public List<Entry> Entries = new();
        }

        [Serializable]
        private sealed class Entry
        {
            public string Map;
            public string Action;
            public int BindingIndex;
            public string OverridePath;
        }
    }
}
