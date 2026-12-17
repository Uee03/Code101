using UnityEngine;
using UnityEngine.Events;

namespace Code101.Interfaces
{
    /// <summary>
    /// Listens to any <see cref="IHealth"/> chosen in the Inspector and raises a UnityEvent when it dies.
    /// Shows the event side of the design: the watcher never learns who owns the health.
    /// </summary>
    public sealed class HealthWatcher : MonoBehaviour
    {
        [SerializeField] private InterfaceReference<IHealth> _health;
        [SerializeField] private UnityEvent _died;

        private IHealth _subscribed;

        private void OnEnable()
        {
            if (_health != null && _health.TryGetValue(out IHealth health))
            {
                _subscribed = health;
                _subscribed.Died += OnDied;
            }
        }

        private void OnDisable()
        {
            // A destroyed owner takes its event with it, and calling through a dead reference is pointless.
            if (!UnityNullCheck.IsNull(_subscribed))
            {
                _subscribed.Died -= OnDied;
            }

            _subscribed = null;
        }

        private void OnDied(DamageInfo info)
        {
            Debug.Log($"{name} saw a death caused by {info.Type} damage.", this);
            if (_died != null)
            {
                _died.Invoke();
            }
        }
    }
}
