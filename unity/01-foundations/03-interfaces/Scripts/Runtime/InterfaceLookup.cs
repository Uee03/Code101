using UnityEngine;

namespace Code101.Interfaces
{
    /// <summary>Finds a role interface on whatever a physics callback hands you.</summary>
    public static class InterfaceLookup
    {
        /// <summary>
        /// Looks on the collider's GameObject first, then on the GameObject of its attached Rigidbody, which covers
        /// child colliders under a Rigidbody root. Each call is a component search: do not run it every frame,
        /// cache the result where the same collider is hit repeatedly.
        /// </summary>
        public static bool TryGetOnCollider<T>(Collider collider, out T result) where T : class
        {
            if (collider == null)
            {
                result = null;
                return false;
            }

            if (collider.TryGetComponent<T>(out result))
            {
                return true;
            }

            Rigidbody body = collider.attachedRigidbody;
            if (body != null && body.TryGetComponent<T>(out result))
            {
                return true;
            }

            result = null;
            return false;
        }
    }
}
