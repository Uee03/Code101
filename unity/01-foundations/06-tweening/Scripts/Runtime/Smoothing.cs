using System;
using UnityEngine;

namespace Code101.Tweening
{
    /// <summary>
    /// Frame-rate independent exponential smoothing: move a fraction of the remaining gap each frame, where the
    /// fraction is derived from the frame time. Use it for "keep following that value", not for fixed-length tweens.
    /// </summary>
    public static class Smoothing
    {
        /// <summary>
        /// Fraction of the remaining gap to close in <paramref name="deltaTime"/> seconds: 1 - e^(-rate * deltaTime).
        /// Returns 0 for a rate or time that is zero or negative.
        /// </summary>
        public static float DecayFactor(float rate, float deltaTime)
        {
            if (rate <= 0f || deltaTime <= 0f)
            {
                return 0f;
            }

            return 1f - MathF.Exp(-rate * deltaTime);
        }

        /// <summary>
        /// Moves <paramref name="current"/> towards <paramref name="target"/>. The rate is per second: the gap
        /// shrinks by about 63 percent after 1 / rate seconds and about 95 percent after 3 / rate seconds.
        /// It never reaches the target exactly; snap when the gap is below a threshold you choose.
        /// </summary>
        public static float ExpDecay(float current, float target, float rate, float deltaTime)
        {
            return current + (target - current) * DecayFactor(rate, deltaTime);
        }

        /// <summary>Vector2 version of <see cref="ExpDecay(float, float, float, float)"/>.</summary>
        public static Vector2 ExpDecay(Vector2 current, Vector2 target, float rate, float deltaTime)
        {
            return Vector2.Lerp(current, target, DecayFactor(rate, deltaTime));
        }

        /// <summary>Vector3 version of <see cref="ExpDecay(float, float, float, float)"/>.</summary>
        public static Vector3 ExpDecay(Vector3 current, Vector3 target, float rate, float deltaTime)
        {
            return Vector3.Lerp(current, target, DecayFactor(rate, deltaTime));
        }

        /// <summary>Color version of <see cref="ExpDecay(float, float, float, float)"/>; all channels blend.</summary>
        public static Color ExpDecay(Color current, Color target, float rate, float deltaTime)
        {
            return Color.Lerp(current, target, DecayFactor(rate, deltaTime));
        }
    }
}
