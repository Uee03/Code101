using System;
using UnityEngine;

namespace Code101.ScriptableObjects
{
    /// <summary>
    /// A parameterless notification asset. Senders call <see cref="Raise"/>; listeners subscribe to
    /// <see cref="Raised"/>. Neither side knows the other, they only share this asset.
    /// </summary>
    [CreateAssetMenu(fileName = "NewGameEventChannel", menuName = "Code101/Events/Game Event Channel")]
    public sealed class GameEventChannel : RuntimeStateScriptableObject
    {
        [SerializeField, TextArea] private string _description;

        /// <summary>Designer note: who raises this and who should listen.</summary>
        public string Description => _description;

        /// <summary>Raised every time <see cref="Raise"/> is called. Unsubscribe in OnDisable.</summary>
        public event Action Raised;

        /// <summary>Notifies every subscriber, in subscription order.</summary>
        public void Raise()
        {
            Raised?.Invoke();
        }

        protected override void ResetRuntimeState()
        {
            Raised = null;
        }
    }
}
