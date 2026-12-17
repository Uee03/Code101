using UnityEngine;
using UnityEngine.Events;

namespace Code101.ScriptableObjects
{
    /// <summary>
    /// Listens to a <see cref="GameEventChannel"/> and invokes a UnityEvent, so a designer can wire the response
    /// in the Inspector. The UnityEvent is shown in the Inspector; a plain UnityAction field would not be.
    /// </summary>
    public sealed class GameEventListener : MonoBehaviour
    {
        [SerializeField] private GameEventChannel _channel;
        [SerializeField] private UnityEvent _response = new();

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

        private void OnRaised()
        {
            _response.Invoke();
        }
    }
}
