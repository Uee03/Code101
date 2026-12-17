using System;

namespace Code101.Interfaces
{
    /// <summary>Role: a read-only view of a health value, for HUDs, AI and score code.</summary>
    public interface IHealth
    {
        float Current { get; }

        float Max { get; }

        bool IsDead { get; }

        /// <summary>Raised after the value changed (damage, healing or reset).</summary>
        event Action Changed;

        /// <summary>Raised once, when the value reaches zero. Carries the killing hit.</summary>
        event Action<DamageInfo> Died;
    }
}
