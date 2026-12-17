using System.Threading;
using UnityEngine;

namespace Code101.Tweening
{
    /// <summary>
    /// Tween helpers for common components. Each one reads the start value once when it is called, stops quietly if
    /// the target is destroyed, throws OperationCanceledException on cancellation, and ends on exactly the target
    /// value. Each call allocates a closure and a delegate once at the start, nothing per frame.
    /// </summary>
    public static class TweenExtensions
    {
        /// <summary>Moves <paramref name="target"/> to a world position. Overshooting eases are allowed.</summary>
        public static Awaitable MoveToAsync(
            this Transform target,
            Vector3 to,
            float duration,
            Ease ease,
            CancellationToken cancellationToken,
            bool unscaledTime = false)
        {
            Vector3 from = target.position;
            return TweenRunner.TweenAsync(
                0f,
                1f,
                duration,
                ease,
                t => target.position = Blend(from, to, t),
                unscaledTime,
                target,
                cancellationToken);
        }

        /// <summary>Scales <paramref name="target"/> to a local scale. Overshooting eases are allowed.</summary>
        public static Awaitable ScaleToAsync(
            this Transform target,
            Vector3 to,
            float duration,
            Ease ease,
            CancellationToken cancellationToken,
            bool unscaledTime = false)
        {
            Vector3 from = target.localScale;
            return TweenRunner.TweenAsync(
                0f,
                1f,
                duration,
                ease,
                t => target.localScale = Blend(from, to, t),
                unscaledTime,
                target,
                cancellationToken);
        }

        /// <summary>Fades a CanvasGroup to an alpha. The alpha is clamped to 0..1, so no overshoot.</summary>
        public static Awaitable FadeToAsync(
            this CanvasGroup group,
            float to,
            float duration,
            Ease ease,
            CancellationToken cancellationToken,
            bool unscaledTime = false)
        {
            float from = group.alpha;
            return TweenRunner.TweenAsync(
                0f,
                1f,
                duration,
                ease,
                t => group.alpha = t >= 1f ? to : Mathf.Lerp(from, to, t),
                unscaledTime,
                group,
                cancellationToken);
        }

        /// <summary>Blends a SpriteRenderer colour (all channels). Channels are clamped, so no overshoot.</summary>
        public static Awaitable ColorToAsync(
            this SpriteRenderer renderer,
            Color to,
            float duration,
            Ease ease,
            CancellationToken cancellationToken,
            bool unscaledTime = false)
        {
            Color from = renderer.color;
            return TweenRunner.TweenAsync(
                0f,
                1f,
                duration,
                ease,
                t => renderer.color = t >= 1f ? to : Color.Lerp(from, to, t),
                unscaledTime,
                renderer,
                cancellationToken);
        }

        // LerpUnclamped lets t leave 0..1; the t >= 1 branch removes float rounding at the end.
        private static Vector3 Blend(Vector3 from, Vector3 to, float t)
        {
            return t >= 1f ? to : Vector3.LerpUnclamped(from, to, t);
        }
    }
}
