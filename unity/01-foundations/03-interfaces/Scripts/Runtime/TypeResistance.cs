using System;
using UnityEngine;

namespace Code101.Interfaces
{
    /// <summary>Scales hits of one damage type, for example 0.5 for half fire damage.</summary>
    [Serializable]
    public sealed class TypeResistance : IDamageModifier
    {
        [SerializeField] private DamageType _type = DamageType.Fire;
        [SerializeField, Min(0f)] private float _multiplier = 0.5f;

        public TypeResistance()
        {
        }

        public TypeResistance(DamageType type, float multiplier)
        {
            _type = type;
            _multiplier = Mathf.Max(0f, multiplier);
        }

        public float Modify(DamageInfo info, float amount)
        {
            return info.Type == _type ? amount * _multiplier : amount;
        }
    }
}
