using System;
using UnityEngine;

namespace Code101.ScriptableObjects
{
    /// <summary>
    /// Mutable runtime state of one item. It points at a shared <see cref="ItemDefinition"/> and never writes to it.
    /// A plain C# class: it is not saved by Unity, and many instances can share one definition.
    /// </summary>
    public sealed class ItemInstance
    {
        private readonly ItemDefinition _definition;
        private int _durability;
        private int _stackCount;

        /// <summary>Creates a fresh item at full durability.</summary>
        /// <param name="definition">The shared definition. Must not be null.</param>
        /// <param name="stackCount">Starting stack size, clamped to the definition's maximum.</param>
        public ItemInstance(ItemDefinition definition, int stackCount = 1)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            _definition = definition;
            _durability = definition.MaxDurability;
            _stackCount = Mathf.Clamp(stackCount, 1, definition.MaxStack);
        }

        /// <summary>The shared, read-only configuration.</summary>
        public ItemDefinition Definition => _definition;

        /// <summary>Remaining durability, from 0 to the definition's maximum.</summary>
        public int Durability => _durability;

        /// <summary>Number of items in this stack.</summary>
        public int StackCount => _stackCount;

        /// <summary>True when durability has reached zero.</summary>
        public bool IsBroken => _durability <= 0;

        /// <summary>Sell value of the whole stack, scaled by remaining durability.</summary>
        public int CurrentValue
        {
            get
            {
                float condition = (float)_durability / Mathf.Max(1, _definition.MaxDurability);
                return Mathf.RoundToInt(_definition.BaseValue * _stackCount * condition);
            }
        }

        /// <summary>Removes durability. Returns true if this call broke the item.</summary>
        public bool Damage(int amount)
        {
            if (amount <= 0 || IsBroken)
            {
                return false;
            }

            _durability = Mathf.Max(0, _durability - amount);
            return IsBroken;
        }

        /// <summary>Adds to the stack and returns how many did not fit.</summary>
        public int AddToStack(int amount)
        {
            if (amount <= 0)
            {
                return 0;
            }

            int space = _definition.MaxStack - _stackCount;
            int added = Mathf.Min(amount, space);
            _stackCount += added;
            return amount - added;
        }
    }
}
