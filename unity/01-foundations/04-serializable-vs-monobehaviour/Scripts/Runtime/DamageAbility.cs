using System;
using UnityEngine;

namespace Code101.Serialization
{
    /// <summary>An ability that hurts the target for an amount between two values.</summary>
    [Serializable]
    public sealed class DamageAbility : IAbility
    {
        [SerializeField] private string _displayName = "Strike";
        [SerializeField] private FloatRange _damage = new(5f, 10f);

        public string DisplayName => _displayName;

        public float Activate(CharacterStats target, float roll)
        {
            return target.TakeDamage(_damage.Lerp(roll));
        }
    }
}
