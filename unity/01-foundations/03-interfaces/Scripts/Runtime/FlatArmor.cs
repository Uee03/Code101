using System;
using UnityEngine;

namespace Code101.Interfaces
{
    /// <summary>Subtracts a flat amount from every hit.</summary>
    [Serializable]
    public sealed class FlatArmor : IDamageModifier
    {
        [SerializeField, Min(0f)] private float _reduction;

        public float Reduction => _reduction;

        public float Modify(DamageInfo info, float amount)
        {
            return Mathf.Max(0f, amount - _reduction);
        }
    }
}
