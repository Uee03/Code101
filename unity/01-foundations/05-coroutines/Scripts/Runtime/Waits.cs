using System.Collections.Generic;
using UnityEngine;

namespace Code101.Coroutines
{
    /// <summary>
    /// Shared yield instructions so a coroutine loop does not allocate a new wait object per iteration.
    /// All of them follow scaled time (<c>WaitForSeconds</c>) or are stateless (fixed update, end of frame).
    /// </summary>
    public static class Waits
    {
        /// <summary>Cache size limit. Beyond it, <see cref="Seconds"/> allocates a new object per call.</summary>
        public const int MaxCachedDurations = 32;

        private static readonly Dictionary<float, WaitForSeconds> _seconds = new();
        private static readonly WaitForFixedUpdate _fixedUpdate = new();
        private static readonly WaitForEndOfFrame _endOfFrame = new();

        /// <summary>Shared instruction that resumes after the next physics step.</summary>
        public static WaitForFixedUpdate FixedUpdate => _fixedUpdate;

        /// <summary>Shared instruction that resumes after the frame has been rendered.</summary>
        public static WaitForEndOfFrame EndOfFrame => _endOfFrame;

        /// <summary>
        /// Returns a shared <see cref="WaitForSeconds"/> for the duration. Only use fixed or rarely changing
        /// durations: every distinct value takes one of the <see cref="MaxCachedDurations"/> slots.
        /// </summary>
        public static WaitForSeconds Seconds(float duration)
        {
            float clamped = Mathf.Max(0f, duration);
            if (_seconds.TryGetValue(clamped, out WaitForSeconds cached))
            {
                return cached;
            }

            WaitForSeconds created = new(clamped);
            if (_seconds.Count < MaxCachedDurations)
            {
                _seconds.Add(clamped, created);
            }

            return created;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _seconds.Clear();
        }
    }
}
