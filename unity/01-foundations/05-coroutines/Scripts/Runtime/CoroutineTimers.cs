using System;
using System.Collections;
using UnityEngine;

namespace Code101.Coroutines
{
    /// <summary>
    /// Iterator methods for common timing jobs. Start them with <c>StartCoroutine</c>, a <see cref="CoroutineSlot"/>
    /// or <see cref="CoroutineRunner"/>. Each call allocates one iterator (plus the delegates you pass in);
    /// waiting itself does not allocate per frame.
    /// </summary>
    public static class CoroutineTimers
    {
        /// <summary>Waits <paramref name="seconds"/>, then invokes <paramref name="onDone"/> once.</summary>
        public static IEnumerator DelayRoutine(float seconds, Action onDone, TimeMode timeMode = TimeMode.Scaled)
        {
            if (timeMode == TimeMode.Scaled)
            {
                yield return Waits.Seconds(seconds);
            }
            else
            {
                float end = Time.unscaledTime + seconds;
                while (Time.unscaledTime < end)
                {
                    yield return null;
                }
            }

            onDone?.Invoke();
        }

        /// <summary>
        /// Invokes <paramref name="onTick"/> every <paramref name="interval"/> seconds until
        /// <paramref name="shouldStop"/> returns true. The condition is checked before every wait and after it,
        /// so the routine always ends; pass a condition that eventually becomes true (or stop the routine yourself).
        /// </summary>
        public static IEnumerator RepeatRoutine(
            float interval,
            Action onTick,
            Func<bool> shouldStop,
            TimeMode timeMode = TimeMode.Scaled)
        {
            while (!IsStopped(shouldStop))
            {
                if (timeMode == TimeMode.Scaled)
                {
                    yield return Waits.Seconds(interval);
                }
                else
                {
                    float end = Time.unscaledTime + interval;
                    while (Time.unscaledTime < end)
                    {
                        yield return null;
                    }
                }

                if (IsStopped(shouldStop))
                {
                    yield break;
                }

                onTick?.Invoke();
            }
        }

        /// <summary>
        /// Polls <paramref name="condition"/> once per frame (after Update) until it is true or
        /// <paramref name="timeoutSeconds"/> pass, then calls <paramref name="onDone"/> with true (condition met)
        /// or false (timed out). Prefer an event over polling when the thing you wait for can tell you itself.
        /// </summary>
        public static IEnumerator WaitUntilOrTimeout(
            Func<bool> condition,
            float timeoutSeconds,
            Action<bool> onDone,
            TimeMode timeMode = TimeMode.Scaled)
        {
            float end = Now(timeMode) + timeoutSeconds;
            while (!condition())
            {
                if (Now(timeMode) >= end)
                {
                    onDone?.Invoke(false);
                    yield break;
                }

                yield return null;
            }

            onDone?.Invoke(true);
        }

        private static bool IsStopped(Func<bool> shouldStop)
        {
            return shouldStop != null && shouldStop();
        }

        private static float Now(TimeMode timeMode)
        {
            return timeMode == TimeMode.Scaled ? Time.time : Time.unscaledTime;
        }
    }
}
