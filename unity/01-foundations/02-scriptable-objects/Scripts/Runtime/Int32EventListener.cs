using UnityEngine;

namespace Code101.ScriptableObjects
{
    /// <summary>
    /// Listens to an <see cref="Int32EventChannel"/> and forwards the value to a UnityEvent. Pick a method with a
    /// dynamic int parameter (for example ItemHolder.Damage) in the Inspector to receive the raised value.
    /// </summary>
    public sealed class Int32EventListener : MonoBehaviour
    {
        [SerializeField] private Int32EventChannel _channel;
        [SerializeField] private Int32UnityEvent _response = new();

        private void OnEnable()
        {
            if (_channel != null)
            {
                _channel.Raised += OnRaised;
            }
        }

        private void OnDisable()
        {
            if (_channel != null)
            {
                _channel.Raised -= OnRaised;
            }
        }

        private void OnRaised(int value)
        {
            _response.Invoke(value);
        }
    }
}
