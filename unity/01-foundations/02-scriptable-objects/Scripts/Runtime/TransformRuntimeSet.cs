using UnityEngine;

namespace Code101.ScriptableObjects
{
    /// <summary>A runtime set of Transforms, for example every active enemy.</summary>
    [CreateAssetMenu(fileName = "NewTransformRuntimeSet", menuName = "Code101/Runtime Sets/Transform Runtime Set")]
    public sealed class TransformRuntimeSet : RuntimeSet<Transform>
    {
    }
}
