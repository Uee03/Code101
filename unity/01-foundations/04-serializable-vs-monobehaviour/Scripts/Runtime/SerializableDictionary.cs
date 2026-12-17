using System;
using System.Collections.Generic;
using UnityEngine;

namespace Code101.Serialization
{
    /// <summary>
    /// A dictionary that Unity can serialize. Unity stores two parallel lists; the dictionary is rebuilt from them
    /// after loading. If two entries share a key, the first one wins and the others are reported in
    /// <see cref="RejectedKeys"/> instead of throwing.
    /// </summary>
    /// <typeparam name="TKey">Key type. It must be a type Unity can serialize.</typeparam>
    /// <typeparam name="TValue">Value type. It must be a type Unity can serialize.</typeparam>
    [Serializable]
    public sealed class SerializableDictionary<TKey, TValue> : ISerializationCallbackReceiver
    {
        [SerializeField] private List<TKey> _keys = new();
        [SerializeField] private List<TValue> _values = new();

        [NonSerialized] private Dictionary<TKey, TValue> _map = new();
        [NonSerialized] private List<TKey> _rejectedKeys = new();

        public int Count => _map.Count;

        /// <summary>The live entries. Change them through <see cref="Set"/> and <see cref="Remove"/>.</summary>
        public IReadOnlyDictionary<TKey, TValue> Items => _map;

        /// <summary>Keys of serialized entries that were not loaded because they were null or repeated.</summary>
        public IReadOnlyList<TKey> RejectedKeys => _rejectedKeys;

        public bool HasRejectedKeys => _rejectedKeys.Count > 0;

        public void OnBeforeSerialize()
        {
            // While rejected entries exist the lists stay as the author typed them, so the mistake stays visible.
            if (_map == null || _rejectedKeys == null || _keys == null || _values == null || _rejectedKeys.Count > 0)
            {
                return;
            }

            _keys.Clear();
            _values.Clear();
            foreach (KeyValuePair<TKey, TValue> pair in _map)
            {
                _keys.Add(pair.Key);
                _values.Add(pair.Value);
            }
        }

        public void OnAfterDeserialize()
        {
            Rebuild();
        }

        public bool ContainsKey(TKey key)
        {
            return _map.ContainsKey(key);
        }

        public bool TryGetValue(TKey key, out TValue value)
        {
            return _map.TryGetValue(key, out value);
        }

        public void Set(TKey key, TValue value)
        {
            _map[key] = value;
        }

        public bool Remove(TKey key)
        {
            return _map.Remove(key);
        }

        /// <summary>Replaces all entries from two parallel lists, applying the same duplicate rule as a load.</summary>
        public void LoadEntries(IReadOnlyList<TKey> keys, IReadOnlyList<TValue> values)
        {
            _keys.Clear();
            _values.Clear();
            int count = Math.Min(keys.Count, values.Count);
            for (int i = 0; i < count; i++)
            {
                _keys.Add(keys[i]);
                _values.Add(values[i]);
            }

            Rebuild();
        }

        private void Rebuild()
        {
            // The lists can be null on an object that was never saved.
            _map = new Dictionary<TKey, TValue>();
            _rejectedKeys = new List<TKey>();
            if (_keys == null || _values == null)
            {
                return;
            }

            int count = Math.Min(_keys.Count, _values.Count);
            for (int i = 0; i < count; i++)
            {
                TKey key = _keys[i];
                if (key == null || !_map.TryAdd(key, _values[i]))
                {
                    _rejectedKeys.Add(key);
                }
            }
        }
    }
}
