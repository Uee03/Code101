using System;

namespace Code101.Tweening
{
    /// <summary>
    /// A fixed-length tween with no Unity types, so it runs in a plain unit test. The caller feeds it time with
    /// <see cref="Advance"/>; it never reads a clock. The value is From + (To - From) * eased t, not clamped, so
    /// Back and Elastic eases overshoot. On the frame that finishes it returns To exactly.
    /// </summary>
    public sealed class FloatTween
    {
        /// <summary>Creates a tween. A duration of 0 or less is finished at once and holds <paramref name="to"/>.</summary>
        public FloatTween(float from, float to, float duration, Ease ease)
        {
            From = from;
            To = to;
            Duration = MathF.Max(0f, duration);
            Ease = ease;
            Value = Duration > 0f ? from : to;
        }

        /// <summary>Value at normalized time 0.</summary>
        public float From { get; }

        /// <summary>Value at normalized time 1.</summary>
        public float To { get; }

        /// <summary>Length in seconds (never negative).</summary>
        public float Duration { get; }

        /// <summary>Easing applied to the normalized time.</summary>
        public Ease Ease { get; }

        /// <summary>Seconds advanced so far, never more than <see cref="Duration"/>.</summary>
        public float Elapsed { get; private set; }

        /// <summary>The value returned by the last <see cref="Advance"/> (From before the first call).</summary>
        public float Value { get; private set; }

        /// <summary>True once <see cref="Elapsed"/> has reached <see cref="Duration"/>.</summary>
        public bool IsDone
        {
            get { return Elapsed >= Duration; }
        }

        /// <summary>Adds <paramref name="deltaTime"/> seconds (negative counts as 0) and returns the value.</summary>
        public float Advance(float deltaTime)
        {
            if (IsDone)
            {
                Value = To;
                return Value;
            }

            Elapsed = MathF.Min(Duration, Elapsed + MathF.Max(0f, deltaTime));
            if (IsDone)
            {
                Value = To;
                return Value;
            }

            float t = Easing.Evaluate(Ease, Elapsed / Duration);
            Value = From + (To - From) * t;
            return Value;
        }

        /// <summary>Rewinds to the start so the same tween can play again.</summary>
        public void Restart()
        {
            Elapsed = 0f;
            Value = Duration > 0f ? From : To;
        }
    }
}
