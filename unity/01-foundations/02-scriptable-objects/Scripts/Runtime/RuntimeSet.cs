using System;
using System.Collections.Generic;

namespace Code101.ScriptableObjects
{
    /// <summary>
    /// A shared list that objects join in OnEnable and leave in OnDisable. Readers get the current members without
    /// FindObjectsByType and without a singleton. The list is runtime-only and starts empty every Play session.
    /// </summary>
    /// <typeparam name="T">The member type. Scene objects are fine because the list is never serialized.</typeparam>
    public abstract class RuntimeSet<T> : RuntimeStateScriptableObject
    {
        [NonSerialized] private readonly List<T> _items = new();

        /// <summary>The current members. Do not cache the list across scene loads.</summary>
        public IReadOnlyList<T> Items => _items;

        /// <summary>Number of current members.</summary>
        public int Count => _items.Count;

        /// <summary>Raised after a member joined or left.</summary>
        public event Action Changed;

        /// <summary>Adds a member. Returns false if it was already in the set.</summary>
        public bool Add(T item)
        {
            if (_items.Contains(item))
            {
                return false;
            }

            _items.Add(item);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Removes a member. Returns false if it was not in the set.</summary>
        public bool Remove(T item)
        {
            if (!_items.Remove(item))
            {
                return false;
            }

            Changed?.Invoke();
            return true;
        }

        protected override void ResetRuntimeState()
        {
            _items.Clear();
            Changed = null;
        }
    }
}
