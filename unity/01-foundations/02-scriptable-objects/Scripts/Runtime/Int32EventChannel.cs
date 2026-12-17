using UnityEngine;

namespace Code101.ScriptableObjects
{
    /// <summary>A notification asset that carries an <see cref="int"/>, for example damage or score.</summary>
    [CreateAssetMenu(fileName = "NewInt32EventChannel", menuName = "Code101/Events/Int32 Event Channel")]
    public sealed class Int32EventChannel : GameEventChannel<int>
    {
    }
}
