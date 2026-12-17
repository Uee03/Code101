using System;
using UnityEngine;

namespace Code101.Serialization
{
    /// <summary>An ability that restores a fixed amount of health.</summary>
    [Serializable]
    public sealed class HealAbility : IAbility
    {
        [SerializeField] private string _displayName = "Mend";
        [Min(0f)]
        [SerializeField] private float _amount = 15f;

        public string DisplayName => _displayName;

        public float Activate(CharacterStats target, float roll)
        {
            return target.Heal(_amount);
        }
    }
}
