using UnityEngine;

namespace Code101.ScriptableObjects
{
    /// <summary>
    /// Shared, read-only designer data for one kind of item (a flyweight).
    /// Anything that changes while the game runs belongs in a plain runtime class such as <c>ItemInstance</c>.
    /// </summary>
    [CreateAssetMenu(fileName = "NewItemDefinition", menuName = "Code101/Items/Item Definition")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [SerializeField] private string _displayName = "New Item";
        [SerializeField] private int _maxStack = 1;
        [SerializeField] private int _maxDurability = 100;
        [SerializeField] private int _baseValue = 10;
        [SerializeField] private float _weight = 1f;

        /// <summary>Name shown to the player.</summary>
        public string DisplayName => _displayName;

        /// <summary>Largest number of this item that fit in one stack. Always at least 1.</summary>
        public int MaxStack => _maxStack;

        /// <summary>Durability of a fresh item. Always at least 1.</summary>
        public int MaxDurability => _maxDurability;

        /// <summary>Sell value of one undamaged item. Never negative.</summary>
        public int BaseValue => _baseValue;

        /// <summary>Weight of one item. Never negative.</summary>
        public float Weight => _weight;

        // Runs when the asset loads and when a value changes in the Inspector (Editor only).
        private void OnValidate()
        {
            _maxStack = Mathf.Max(1, _maxStack);
            _maxDurability = Mathf.Max(1, _maxDurability);
            _baseValue = Mathf.Max(0, _baseValue);
            _weight = Mathf.Max(0f, _weight);
        }
    }
}
