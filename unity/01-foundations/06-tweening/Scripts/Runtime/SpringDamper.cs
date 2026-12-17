using System;

namespace Code101.Tweening
{
    /// <summary>
    /// A critically damped spring on one float: it chases a target without oscillating and keeps its velocity, so a
    /// moving target gives smooth acceleration. Alternative to Mathf.SmoothDamp, with readable state and no ref
    /// parameter. Uses semi-implicit Euler, split into small sub-steps so a long frame cannot make it unstable.
    /// </summary>
    public sealed class SpringDamper
    {
        /// <summary>Smallest smooth time accepted; it keeps the number of sub-steps bounded.</summary>
        public const float MinSmoothTime = 0.01f;

        private const float MaxDeltaTime = 0.25f;
        private const float MaxOmegaStep = 0.5f;

        private float _smoothTime;
        private float _value;
        private float _velocity;

        /// <summary>Creates a spring at rest on <paramref name="initialValue"/>.</summary>
        public SpringDamper(float initialValue, float smoothTime)
        {
            _value = initialValue;
            SmoothTime = smoothTime;
        }

        /// <summary>Current value.</summary>
        public float Value
        {
            get { return _value; }
        }

        /// <summary>Current velocity in units per second.</summary>
        public float Velocity
        {
            get { return _velocity; }
        }

        /// <summary>
        /// Rough time in seconds to settle on a target, like the smoothTime of Mathf.SmoothDamp. The spring uses an
        /// angular frequency of 2 / SmoothTime. Values below <see cref="MinSmoothTime"/> are raised to it.
        /// </summary>
        public float SmoothTime
        {
            get { return _smoothTime; }
            set { _smoothTime = MathF.Max(MinSmoothTime, value); }
        }

        /// <summary>Jumps to <paramref name="value"/> and stops.</summary>
        public void Reset(float value)
        {
            _value = value;
            _velocity = 0f;
        }

        /// <summary>
        /// Advances the spring by <paramref name="deltaTime"/> seconds towards <paramref name="target"/> and returns
        /// the new value. Frames longer than 0.25 s are treated as 0.25 s.
        /// </summary>
        public float Update(float target, float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return _value;
            }

            float elapsed = MathF.Min(deltaTime, MaxDeltaTime);
            float omega = 2f / _smoothTime;
            int steps = (int)MathF.Ceiling(elapsed * omega / MaxOmegaStep);
            float step = elapsed / steps;
            float value = _value;
            float velocity = _velocity;
            for (int i = 0; i < steps; i++)
            {
                float acceleration = omega * omega * (target - value) - 2f * omega * velocity;
                velocity += acceleration * step;
                value += velocity * step;
            }

            _value = value;
            _velocity = velocity;
            return _value;
        }
    }
}
