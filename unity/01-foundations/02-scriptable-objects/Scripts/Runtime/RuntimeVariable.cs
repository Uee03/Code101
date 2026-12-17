using System;
using System.Collections.Generic;
using UnityEngine;

namespace Code101.ScriptableObjects
{
    /// <summary>
    /// A shared value with an authored starting value and a separate runtime value. Code reads and writes
    /// <see cref="Value"/>; the asset's <see cref="InitialValue"/> is never changed at runtime, and the runtime value
    /// is reset on load and when Play mode starts. The runtime value is lost when the game exits: this is not a save.
    /// </summary>
    /// <typeparam name="T">The value type.</typeparam>
    public abstract class RuntimeVariable<T> : RuntimeStateScriptableObject
    {
        [SerializeField] private T _initialValue;

        [NonSerialized] private T _runtimeValue;

        /// <summary>The designer-authored starting value.</summary>
        public T InitialValue => _initialValue;

        /// <summary>The live value. Setting it raises <see cref="Changed"/> when the value differs.</summary>
        public T Value
        {
            get => _runtimeValue;
            set
            {
                if (EqualityComparer<T>.Default.Equals(_runtimeValue, value))
                {
                    return;
                }

                _runtimeValue = value;
                Changed?.Invoke(value);
            }
        }

        /// <summary>Raised with the new value after <see cref="Value"/> changed.</summary>
        public event Action<T> Changed;

        protected override void ResetRuntimeState()
        {
            _runtimeValue = _initialValue;
            Changed = null;
        }
    }
}
