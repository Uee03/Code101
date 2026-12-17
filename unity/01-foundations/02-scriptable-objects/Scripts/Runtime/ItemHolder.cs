using UnityEngine;

namespace Code101.ScriptableObjects
{
    /// <summary>
    /// Thin adapter: puts one <see cref="ItemInstance"/> on a GameObject. The instance is created from the shared
    /// definition at Awake, so every holder has its own durability while all share the definition asset.
    /// </summary>
    public sealed class ItemHolder : MonoBehaviour
    {
        [SerializeField] private ItemDefinition _definition;

        private ItemInstance _instance;

        /// <summary>The runtime state, or null if no definition was assigned.</summary>
        public ItemInstance Instance => _instance;

        private void Awake()
        {
            if (_definition == null)
            {
                Debug.LogError("ItemHolder needs an ItemDefinition.", this);
                return;
            }

            _instance = new ItemInstance(_definition);
        }

        /// <summary>Damages the item. Public so a UnityEvent (such as an event listener) can call it.</summary>
        public void Damage(int amount)
        {
            if (_instance == null)
            {
                return;
            }

            string itemName = _definition.DisplayName;
            bool broke = _instance.Damage(amount);
            Debug.Log($"{itemName}: durability {_instance.Durability}/{_definition.MaxDurability}", this);
            if (broke)
            {
                Debug.Log($"{itemName} broke.", this);
            }
        }
    }
}
