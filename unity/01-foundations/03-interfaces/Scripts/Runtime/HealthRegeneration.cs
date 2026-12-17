using System;

namespace Code101.Interfaces
{
    /// <summary>
    /// A small <see cref="ITickable"/>: heals a <see cref="Health"/> over time. It takes the concrete class on purpose,
    /// because healing is not part of the read-only <see cref="IHealth"/> role.
    /// </summary>
    public sealed class HealthRegeneration : ITickable
    {
        private readonly Health _health;
        private readonly float _perSecond;

        public HealthRegeneration(Health health, float perSecond)
        {
            _health = health ?? throw new ArgumentNullException(nameof(health));
            _perSecond = Math.Max(0f, perSecond);
        }

        public void Tick(float deltaTime)
        {
            if (_perSecond > 0f && deltaTime > 0f)
            {
                _health.Heal(_perSecond * deltaTime);
            }
        }
    }
}
