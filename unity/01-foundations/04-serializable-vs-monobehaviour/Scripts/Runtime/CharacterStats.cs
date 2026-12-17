using System;

namespace Code101.Serialization
{
    /// <summary>
    /// Plain C# rules for a character's health and speed. It has no Unity types, so it can be tested without a scene.
    /// </summary>
    public sealed class CharacterStats
    {
        private readonly float _walkSpeed;
        private readonly float _sprintMultiplier;
        private readonly float _armor;
        private float _health;

        /// <summary>Creates stats at full health. Armor is a 0 to 1 fraction of damage that is ignored.</summary>
        public CharacterStats(float maxHealth, float armor, float walkSpeed, float sprintMultiplier)
        {
            MaxHealth = Math.Max(1f, maxHealth);
            _armor = Math.Min(Math.Max(0f, armor), 0.9f);
            _walkSpeed = Math.Max(0f, walkSpeed);
            _sprintMultiplier = Math.Max(1f, sprintMultiplier);
            _health = MaxHealth;
        }

        public float MaxHealth { get; }

        public float Health => _health;

        public float HealthFraction => _health / MaxHealth;

        public bool IsDead => _health <= 0f;

        public event Action HealthChanged;

        /// <summary>Applies damage after armor and returns the amount that was really removed.</summary>
        public float TakeDamage(float amount)
        {
            if (IsDead || amount <= 0f)
            {
                return 0f;
            }

            float applied = Math.Min(_health, amount * (1f - _armor));
            _health -= applied;
            HealthChanged?.Invoke();
            return applied;
        }

        /// <summary>Restores health up to the maximum and returns the amount that was really added.</summary>
        public float Heal(float amount)
        {
            if (IsDead || amount <= 0f || _health >= MaxHealth)
            {
                return 0f;
            }

            float applied = Math.Min(MaxHealth - _health, amount);
            _health += applied;
            HealthChanged?.Invoke();
            return applied;
        }

        public float SpeedFor(bool isSprinting)
        {
            return isSprinting ? _walkSpeed * _sprintMultiplier : _walkSpeed;
        }
    }
}
