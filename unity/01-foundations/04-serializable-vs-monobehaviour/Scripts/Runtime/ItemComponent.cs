using UnityEngine;

namespace Code101.Serialization
{
    /// <summary>
    /// The same item data as <see cref="ItemRecord"/>, but as a component: every item needs its own GameObject.
    /// Use this only when the item must exist in the scene (transform, collider, lifecycle messages).
    /// </summary>
    public sealed class ItemComponent : MonoBehaviour
    {
        [SerializeField] private string _id = "item";
        [Min(0f)]
        [SerializeField] private float _weight = 1f;
        [Min(0)]
        [SerializeField] private int _value = 1;

        public string Id => _id;

        public float Weight => _weight;

        public int Value => _value;
    }
}
