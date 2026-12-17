using System;
using UnityEngine;

namespace Code101.Interfaces
{
    /// <summary>Immutable description of one hit: how much, who caused it and what kind.</summary>
    public sealed class DamageInfo
    {
        /// <param name="amount">Damage before modifiers. Negative values are treated as zero.</param>
        /// <param name="source">The object that caused the hit. May be null and may be destroyed later.</param>
        /// <param name="type">The kind of damage.</param>
        public DamageInfo(float amount, GameObject source, DamageType type)
        {
            Amount = Math.Max(0f, amount);
            Source = source;
            Type = type;
        }

        public float Amount { get; }

        public GameObject Source { get; }

        public DamageType Type { get; }

        /// <summary>Returns a copy with a different amount, for modifiers such as armor.</summary>
        public DamageInfo WithAmount(float amount)
        {
            return new DamageInfo(amount, Source, Type);
        }
    }
}
