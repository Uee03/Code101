using UnityEngine;

namespace Code101.ScriptableObjects
{
    /// <summary>
    /// Base for ScriptableObjects that hold state created while the game runs (subscribers, lists, live values).
    /// That state is cleared when the asset loads and again when Play mode starts, so it cannot leak from one
    /// Play session into the next when Domain Reload is disabled.
    /// </summary>
    public abstract class RuntimeStateScriptableObject : ScriptableObject
    {
        // Unity also calls OnEnable after a script recompile; derived classes override ResetRuntimeState.
        protected virtual void OnEnable()
        {
            ResetRuntimeState();
        }

        /// <summary>Puts every runtime-only field back to its starting value. Must not touch serialized fields.</summary>
        protected abstract void ResetRuntimeState();

        // With Domain Reload disabled, loaded assets and statics survive between Play sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLoadedInstances()
        {
            RuntimeStateScriptableObject[] loaded =
                Resources.FindObjectsOfTypeAll<RuntimeStateScriptableObject>();
            for (int i = 0; i < loaded.Length; i++)
            {
                loaded[i].ResetRuntimeState();
            }
        }
    }
}
