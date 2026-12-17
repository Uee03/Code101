using System.Collections;
using UnityEngine;

namespace Code101.Tweening
{
    /// <summary>Coroutine flavour of the tween helpers, for projects that prefer coroutines to Awaitable.</summary>
    public static class TweenCoroutines
    {
        /// <summary>
        /// Moves <paramref name="target"/> to a world position and ends on exactly that position. Start it with
        /// StartCoroutine and keep the returned Coroutine so you can StopCoroutine it before starting a new one.
        /// The coroutine ends quietly if the target is destroyed. It waits at least one frame, even for duration 0.
        /// </summary>
        public static IEnumerator MoveTo(
            Transform target,
            Vector3 to,
            float duration,
            Ease ease,
            bool unscaledTime = false)
        {
            Vector3 from = target.position;
            FloatTween tween = new(0f, 1f, duration, ease);
            do
            {
                yield return null;
                if (target == null)
                {
                    yield break;
                }

                float deltaTime = unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                float t = tween.Advance(deltaTime);
                target.position = t >= 1f ? to : Vector3.LerpUnclamped(from, to, t);
            }
            while (!tween.IsDone);
        }
    }
}
