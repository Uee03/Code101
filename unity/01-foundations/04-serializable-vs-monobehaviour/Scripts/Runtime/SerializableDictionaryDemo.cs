using System;
using System.Collections.Generic;
using UnityEngine;

namespace Code101.Serialization
{
    /// <summary>
    /// Holds a serialized dictionary in the Inspector and runs a small duplicate key check from the context menu.
    /// </summary>
    public sealed class SerializableDictionaryDemo : MonoBehaviour
    {
        [Tooltip("Keys and values are edited as two parallel lists. A repeated key is rejected on load.")]
        [SerializeField] private SerializableDictionary<string, int> _scores = new();

        public SerializableDictionary<string, int> Scores => _scores;

        private void OnValidate()
        {
            if (_scores.HasRejectedKeys)
            {
                int rejected = _scores.RejectedKeys.Count;
                Debug.LogWarning($"{name}: {rejected} score entries have a null or repeated key.", this);
            }
        }

        [ContextMenu("Run Duplicate Key Check")]
        private void RunDuplicateKeyCheck()
        {
            SerializableDictionary<string, int> dictionary = new();
            List<string> keys = new() { "a", "b", "a", null };
            List<int> values = new() { 1, 2, 3, 4 };
            dictionary.LoadEntries(keys, values);

            bool isPassing = true;
            isPassing &= Expect(dictionary.Count == 2, "two unique keys are kept");
            isPassing &= Expect(
                dictionary.TryGetValue("a", out int first) && first == 1,
                "the first entry for a repeated key wins");
            isPassing &= Expect(dictionary.RejectedKeys.Count == 2, "the repeated key and the null key are rejected");
            bool isRejectedKeyReported = dictionary.RejectedKeys.Count > 0
                && string.Equals(dictionary.RejectedKeys[0], "a", StringComparison.Ordinal);
            isPassing &= Expect(isRejectedKeyReported, "the rejected repeated key is reported");

            dictionary.LoadEntries(new List<string> { "x" }, new List<int> { 7 });
            isPassing &= Expect(!dictionary.HasRejectedKeys, "a clean load has no rejected keys");

            Debug.Log(isPassing ? "Duplicate key check: PASS" : "Duplicate key check: FAIL", this);
        }

        private bool Expect(bool condition, string description)
        {
            if (!condition)
            {
                Debug.LogError($"Duplicate key check failed: {description}", this);
            }

            return condition;
        }
    }
}
