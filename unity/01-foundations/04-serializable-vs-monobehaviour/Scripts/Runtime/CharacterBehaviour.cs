using UnityEngine;

namespace Code101.Serialization
{
    /// <summary>
    /// Thin adapter: it owns the scene presence and the Inspector data, and delegates every rule to
    /// <see cref="CharacterStats"/>.
    /// </summary>
    public sealed class CharacterBehaviour : MonoBehaviour
    {
        [SerializeField] private CharacterSettings _settings = new();
        [SerializeField] private float _debugAmount = 10f;

        private CharacterStats _stats;

        /// <summary>The runtime model. It is null until Awake has run.</summary>
        public CharacterStats Stats => _stats;

        private void Awake()
        {
            _stats = _settings.CreateStats();
        }

        /// <summary>Forwards damage to the model and returns what was really removed.</summary>
        public float ApplyDamage(float amount)
        {
            return _stats.TakeDamage(amount);
        }

        /// <summary>Forwards healing to the model and returns what was really added.</summary>
        public float ApplyHeal(float amount)
        {
            return _stats.Heal(amount);
        }

        [ContextMenu("Debug/Apply Debug Damage")]
        private void ApplyDebugDamage()
        {
            if (_stats == null)
            {
                Debug.LogWarning("Enter Play Mode first: the stats are built in Awake.", this);
                return;
            }

            float applied = _stats.TakeDamage(_debugAmount);
            Debug.Log($"{name}: took {applied}, health {_stats.Health}/{_stats.MaxHealth}", this);
        }

        [ContextMenu("Debug/Apply Debug Heal")]
        private void ApplyDebugHeal()
        {
            if (_stats == null)
            {
                Debug.LogWarning("Enter Play Mode first: the stats are built in Awake.", this);
                return;
            }

            float applied = _stats.Heal(_debugAmount);
            Debug.Log($"{name}: healed {applied}, health {_stats.Health}/{_stats.MaxHealth}", this);
        }
    }
}
