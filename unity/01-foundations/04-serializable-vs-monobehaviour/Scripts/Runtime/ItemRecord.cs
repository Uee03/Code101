using System;
using UnityEngine;

namespace Code101.Serialization
{
    /// <summary>
    /// One inventory item stored as plain serialized data inside its owner. It has no GameObject, no Transform and no
    /// lifecycle messages.
    /// </summary>
    [Serializable]
    public sealed class ItemRecord
    {
        [SerializeField] private string _id = "item";
        [Min(0f)]
        [SerializeField] private float _weight = 1f;
        [Min(0)]
        [SerializeField] private int _value = 1;

        /// <summary>Parameterless constructor for Unity and for the Inspector's "add element" button.</summary>
        public ItemRecord()
        {
        }

        /// <summary>Only game code calls this one; Unity never does when it loads saved data.</summary>
        public ItemRecord(string id, float weight, int value)
        {
            _id = id;
            _weight = weight;
            _value = value;
        }

        public string Id => _id;

        public float Weight => _weight;

        public int Value => _value;
    }
}
