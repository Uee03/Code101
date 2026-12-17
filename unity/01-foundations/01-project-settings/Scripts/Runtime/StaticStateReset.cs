using System;
using System.Collections.Generic;
using UnityEngine;

namespace Code101.ProjectSetup
{
    /// <summary>
    /// Central list of "reset my statics" callbacks that runs at the start of every Play Mode session.
    /// With Domain Reload disabled, static fields and static event subscribers survive between sessions.
    /// </summary>
    public static class StaticStateReset
    {
        private static readonly List<Action> _resetActions = new();

        /// <summary>Number of callbacks registered so far in this scripting domain.</summary>
        public static int RegisteredCount => _resetActions.Count;

        /// <summary>
        /// Registers a callback that puts a class's static state back to its start values.
        /// Registering the same method twice has no effect.
        /// </summary>
        /// <param name="resetAction">Callback to run before each Play Mode session.</param>
        public static void Register(Action resetAction)
        {
            if (resetAction == null)
            {
                throw new ArgumentNullException(nameof(resetAction));
            }

            if (!_resetActions.Contains(resetAction))
            {
                _resetActions.Add(resetAction);
            }
        }

        /// <summary>Runs every registered callback. An exception in one callback does not stop the others.</summary>
        public static void ResetAll()
        {
            for (int i = 0; i < _resetActions.Count; i++)
            {
                try
                {
                    _resetActions[i].Invoke();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }

        // SubsystemRegistration is the earliest runtime hook, so it runs before any scene object wakes up.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnEnterPlayMode()
        {
            ResetAll();
        }
    }
}
