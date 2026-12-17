using UnityEngine;

namespace Code101.Interfaces
{
    /// <summary>
    /// Damages whatever it touches, if the other object is on a target layer and exposes <see cref="IDamageable"/>.
    /// Works for triggers and for solid collisions. It never looks at concrete types such as Enemy or Crate.
    /// </summary>
    public sealed class DamageOnTouch : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float _amount = 10f;
        [SerializeField] private DamageType _damageType;
        [Tooltip("Only objects on these layers are affected. Include walls so the projectile stops on them.")]
        [SerializeField] private LayerMask _targetLayers = ~0;
        [Tooltip("Optional. Leave empty to use layers only. When set, the other object must also have this tag.")]
        [SerializeField] private string _requiredTag;
        [SerializeField] private bool _destroyOnHit = true;

        private bool _hasHit;

        private void OnCollisionEnter(Collision collision)
        {
            Apply(collision.collider);
        }

        private void OnTriggerEnter(Collider other)
        {
            Apply(other);
        }

        private void Apply(Collider other)
        {
            if (_hasHit || !IsTarget(other))
            {
                return;
            }

            _hasHit = true;
            if (InterfaceLookup.TryGetOnCollider(other, out IDamageable target))
            {
                target.TakeDamage(new DamageInfo(_amount, gameObject, _damageType));
            }

            if (_destroyOnHit)
            {
                Destroy(gameObject);
            }
        }

        private bool IsTarget(Collider other)
        {
            int layerBit = 1 << other.gameObject.layer;
            if ((_targetLayers.value & layerBit) == 0)
            {
                return false;
            }

            return string.IsNullOrEmpty(_requiredTag) || other.CompareTag(_requiredTag);
        }
    }
}
