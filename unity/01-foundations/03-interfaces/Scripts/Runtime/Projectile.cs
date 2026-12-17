using UnityEngine;

namespace Code101.Interfaces
{
    /// <summary>Flies straight along its forward axis and removes itself after a lifetime.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Projectile : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float _speed = 12f;
        [SerializeField, Min(0.1f)] private float _lifetimeSeconds = 5f;

        private void Start()
        {
            if (TryGetComponent(out Rigidbody body))
            {
                body.linearVelocity = transform.forward * _speed;
            }

            Destroy(gameObject, _lifetimeSeconds);
        }
    }
}
