using UnityEngine;

namespace Code101.Interfaces
{
    /// <summary>
    /// Demo launcher: copies an inactive projectile template and aims it at one of three targets. It never looks at
    /// what the targets are; the projectile only meets <see cref="IDamageable"/>. Also hides dead crates and
    /// enemies and restores everything on <see cref="ResetAll"/>.
    /// </summary>
    public sealed class InterfacesDemoLauncher : MonoBehaviour
    {
        [Tooltip("Inactive scene object with Rigidbody, Projectile and DamageOnTouch. Its position is the muzzle.")]
        [SerializeField] private GameObject _projectileTemplate;
        [SerializeField] private HealthBehaviour _crate;
        [SerializeField] private HealthBehaviour _enemy;
        [SerializeField] private HealthBehaviour _player;
        [SerializeField] private InterfacesDemoPanel _panel;

        private void OnEnable()
        {
            if (_crate != null)
            {
                _crate.Died += OnCrateDied;
            }

            if (_enemy != null)
            {
                _enemy.Died += OnEnemyDied;
            }
        }

        private void OnDisable()
        {
            if (_crate != null)
            {
                _crate.Died -= OnCrateDied;
            }

            if (_enemy != null)
            {
                _enemy.Died -= OnEnemyDied;
            }
        }

        private void Start()
        {
            if (_panel == null)
            {
                return;
            }

            _panel.AddButton("Fire at crate", FireAtCrate);
            _panel.AddButton("Fire at enemy", FireAtEnemy);
            _panel.AddButton("Fire at player", FireAtPlayer);
            _panel.AddButton("Reset", ResetAll);
        }

        public void FireAtCrate()
        {
            Fire(_crate);
        }

        public void FireAtEnemy()
        {
            Fire(_enemy);
        }

        public void FireAtPlayer()
        {
            Fire(_player);
        }

        /// <summary>Brings every target back to full health and shows hidden ones again.</summary>
        public void ResetAll()
        {
            Restore(_crate);
            Restore(_enemy);
            Restore(_player);
        }

        private static void Restore(HealthBehaviour target)
        {
            if (target == null)
            {
                return;
            }

            target.gameObject.SetActive(true);
            target.Model.ResetToFull();
        }

        private void Fire(HealthBehaviour target)
        {
            if (target == null || _projectileTemplate == null)
            {
                return;
            }

            Vector3 origin = _projectileTemplate.transform.position;
            Vector3 direction = target.transform.position - origin;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
            {
                return;
            }

            GameObject projectile = Instantiate(_projectileTemplate, origin, Quaternion.LookRotation(direction));
            projectile.SetActive(true);
        }

        private void OnCrateDied(DamageInfo info)
        {
            _crate.gameObject.SetActive(false);
        }

        private void OnEnemyDied(DamageInfo info)
        {
            _enemy.gameObject.SetActive(false);
        }
    }
}
