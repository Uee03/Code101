using UnityEngine;

namespace Code101.ScriptableObjects
{
    /// <summary>Adds this GameObject's Transform to a <see cref="TransformRuntimeSet"/> while it is enabled.</summary>
    public sealed class TransformSetMember : MonoBehaviour
    {
        [SerializeField] private TransformRuntimeSet _set;

        private void OnEnable()
        {
            if (_set != null)
            {
                _set.Add(transform);
            }
        }

        private void OnDisable()
        {
            if (_set != null)
            {
                _set.Remove(transform);
            }
        }
    }
}
