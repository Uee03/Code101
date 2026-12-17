using System;
using UnityEngine;

namespace Code101.ScriptableObjects
{
    /// <summary>
    /// Base for notification assets that carry one value. Derive a small concrete class per payload type,
    /// because Unity can only create assets from concrete, non-generic classes.
    /// </summary>
    /// <typeparam name="T">The payload type.</typeparam>
    public abstract class GameEventChannel<T> : RuntimeStateScriptableObject
    {
        [SerializeField, TextArea] private string _description;

        /// <summary>Designer note: who raises this and who should listen.</summary>
        public string Description => _description;

        /// <summary>Raised every time <see cref="Raise"/> is called. Unsubscribe in OnDisable.</summary>
        public event Action<T> Raised;

        /// <summary>Notifies every subscriber with <paramref name="value"/>, in subscription order.</summary>
        public void Raise(T value)
        {
            Raised?.Invoke(value);
        }

        protected override void ResetRuntimeState()
        {
            Raised = null;
        }
    }
}
