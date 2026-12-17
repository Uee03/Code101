using System;
using System.Threading;
using UnityEngine;

namespace Code101.Tweening
{
    /// <summary>Drives a <see cref="FloatTween"/> from Unity's frame loop with <see cref="Awaitable"/>.</summary>
    public static class TweenRunner
    {
        /// <summary>
        /// Plays a tween and calls <paramref name="onValue"/> once per frame with the eased value, ending with exactly
        /// <paramref name="to"/>. It always waits at least one frame, so a duration of 0 delivers <paramref name="to"/>
        /// on the next frame. Cancellation throws <see cref="OperationCanceledException"/> and delivers no final value:
        /// the caller decides whether to snap, leave the value where it is, or restart. A tween plays on the main
        /// thread and must be started from it.
        /// </summary>
        public static Awaitable TweenAsync(
            float from,
            float to,
            float duration,
            Ease ease,
            Action<float> onValue,
            bool unscaledTime,
            CancellationToken cancellationToken)
        {
            return TweenAsync(from, to, duration, ease, onValue, unscaledTime, null, cancellationToken);
        }

        /// <summary>
        /// Same as the shorter overload, and also stops quietly (no exception, no final value) when
        /// <paramref name="lifetimeOwner"/> was a live Unity object at the start and has been destroyed since.
        /// Pass null to skip that check.
        /// </summary>
        public static async Awaitable TweenAsync(
            float from,
            float to,
            float duration,
            Ease ease,
            Action<float> onValue,
            bool unscaledTime,
            UnityEngine.Object lifetimeOwner,
            CancellationToken cancellationToken)
        {
            if (onValue == null)
            {
                throw new ArgumentNullException(nameof(onValue));
            }

            // A destroyed Unity object compares equal to null, so remember whether there was an owner at all.
            bool tracksOwner = !ReferenceEquals(lifetimeOwner, null);
            cancellationToken.ThrowIfCancellationRequested();
            FloatTween tween = new(from, to, duration, ease);
            do
            {
                await Awaitable.NextFrameAsync(cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                if (tracksOwner && lifetimeOwner == null)
                {
                    return;
                }

                float deltaTime = unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                onValue(tween.Advance(deltaTime));
            }
            while (!tween.IsDone);
        }
    }
}
