using System.Collections.Generic;
using UnityEngine;

namespace Code101.Serialization
{
    /// <summary>
    /// Inventory whose items are components on other GameObjects. The list stores references only; the item data lives
    /// on each item's own object.
    /// </summary>
    public sealed class ItemComponentInventory : MonoBehaviour
    {
        [SerializeField] private List<ItemComponent> _items = new();

        public IReadOnlyList<ItemComponent> Items => _items;

        public int TotalValue()
        {
            int total = 0;
            for (int i = 0; i < _items.Count; i++)
            {
                ItemComponent item = _items[i];
                if (item != null)
                {
                    total += item.Value;
                }
            }

            return total;
        }

        [ContextMenu("Collect Child Items")]
        private void CollectChildItems()
        {
            _items.Clear();
            GetComponentsInChildren(true, _items);
            Debug.Log($"{name}: collected {_items.Count} item components", this);
        }

        [ContextMenu("Log Total Value")]
        private void LogTotalValue()
        {
            Debug.Log($"{name}: {_items.Count} components, total value {TotalValue()}", this);
        }
    }
}
