using System;

namespace Code101.Interfaces
{
    /// <summary>
    /// Plain C# health rules: clamping, a one-time death event and an optional invulnerability window.
    /// Time comes from an <see cref="IClock"/>, so the class runs in a unit test without a scene.
    /// </summary>
    public sealed class Health : IHealth, IDamageable
    {
        private readonly IClock _clock;
        private readonly float _invulnerableSeconds;
        private double _invulnerableUntil = double.NegativeInfinity;
        private float _current;

        /// <param name="max">Maximum health. Must be above zero. The health starts full.</param>
        /// <param name="clock">Time source used for the invulnerability window.</param>
        /// <param name="invulnerableSeconds">Seconds after an accepted hit during which hits are ignored.</param>
        public Health(float max, IClock clock, float invulnerableSeconds = 0f)
        {
            if (max <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(max), "Max health must be above zero.");
            }

            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }

            Max = max;
            _clock = clock;
            _invulnerableSeconds = Math.Max(0f, invulnerableSeconds);
            _current = max;
        }

        public float Current => _current;

        public float Max { get; }

        public bool IsDead => _current <= 0f;

        public event Action Changed;

        public event Action<DamageInfo> Died;

        public void TakeDamage(DamageInfo info)
        {
            if (info == null)
            {
                throw new ArgumentNullException(nameof(info));
            }

            if (IsDead || info.Amount <= 0f)
            {
                return;
            }

            double now = _clock.Now;
            if (now < _invulnerableUntil)
            {
                return;
            }

            _invulnerableUntil = now + _invulnerableSeconds;
            _current = Math.Max(0f, _current - info.Amount);
            Changed?.Invoke();

            if (IsDead)
            {
                Died?.Invoke(info);
            }
        }

        /// <summary>Adds health up to <see cref="Max"/>. Does nothing when dead; use <see cref="ResetToFull"/>.</summary>
        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f || _current >= Max)
            {
                return;
            }

            _current = Math.Min(Max, _current + amount);
            Changed?.Invoke();
        }

        /// <summary>Brings a dead or hurt entity back to full health and clears the invulnerability window.</summary>
        public void ResetToFull()
        {
            _current = Max;
            _invulnerableUntil = double.NegativeInfinity;
            Changed?.Invoke();
        }
    }
}
