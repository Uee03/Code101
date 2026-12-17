using System.Collections.Generic;
using UnityEngine;

namespace Code101.Serialization
{
    /// <summary>Inventory whose items are serialized data inside this one component.</summary>
    public sealed class ItemRecordInventory : MonoBehaviour
    {
        [SerializeField] private List<ItemRecord> _items = new();

        public IReadOnlyList<ItemRecord> Items => _items;

        public void Add(ItemRecord item)
        {
            if (item != null)
            {
                _items.Add(item);
            }
        }

        public int TotalValue()
        {
            int total = 0;
            for (int i = 0; i < _items.Count; i++)
            {
                total += _items[i].Value;
            }

            return total;
        }

        [ContextMenu("Log Total Value")]
        private void LogTotalValue()
        {
            Debug.Log($"{name}: {_items.Count} records, total value {TotalValue()}", this);
        }
    }
}
