using UnityEngine;

namespace Code101.ScriptableObjects
{
    /// <summary>A shared integer, for example a score or a coin count, shared by unrelated scripts.</summary>
    [CreateAssetMenu(fileName = "NewInt32Variable", menuName = "Code101/Variables/Int32 Variable")]
    public sealed class Int32Variable : RuntimeVariable<int>
    {
        /// <summary>Adds to <see cref="RuntimeVariable{T}.Value"/>. Public so a UnityEvent can call it.</summary>
        public void Add(int amount)
        {
            Value += amount;
        }
    }
}
