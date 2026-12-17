using System;
using UnityEngine;

namespace Code101.Serialization
{
    /// <summary>Inspector data for one character, grouped into small serializable classes.</summary>
    [Serializable]
    public sealed class CharacterSettings
    {
        [SerializeField] private HealthSettings _health = new();
        [SerializeField] private MovementSettings _movement = new();

        public HealthSettings Health => _health;

        public MovementSettings Movement => _movement;

        /// <summary>Builds the plain C# model from these values. Call it at runtime, not from a constructor.</summary>
        public CharacterStats CreateStats()
        {
            return new CharacterStats(
                _health.MaxHealth,
                _health.Armor,
                _movement.WalkSpeed,
                _movement.SprintMultiplier);
        }

        [Serializable]
        public sealed class HealthSettings
        {
            [Header("Health")]
            [Tooltip("Hit points at full health.")]
            [Min(1f)]
            [SerializeField] private float _maxHealth = 100f;

            [Tooltip("Fraction of incoming damage that is ignored. 0.9 is the highest value the rules accept.")]
            [Range(0f, 0.9f)]
            [SerializeField] private float _armor = 0.1f;

            public float MaxHealth => _maxHealth;

            public float Armor => _armor;
        }

        [Serializable]
        public sealed class MovementSettings
        {
            [Header("Movement")]
            [Tooltip("Units per second while walking.")]
            [Min(0f)]
            [SerializeField] private float _walkSpeed = 4f;

            [Tooltip("Walk speed is multiplied by this while sprinting.")]
            [Range(1f, 3f)]
            [SerializeField] private float _sprintMultiplier = 1.5f;

            public float WalkSpeed => _walkSpeed;

            public float SprintMultiplier => _sprintMultiplier;
        }
    }
}
