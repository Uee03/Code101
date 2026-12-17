using System.Collections;
using UnityEngine;

namespace Code101.Coroutines
{
    /// <summary>
    /// A trigger zone that slides a door panel open when something on the trigger layers enters and closes it
    /// after the last one leaves. Every change of direction restarts the movement from where the panel is now.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class SlidingDoor : MonoBehaviour
    {
        [Tooltip("The part that moves. It must not be the object holding the trigger collider.")]
        [SerializeField] private Transform _panel;
        [SerializeField] private LayerMask _triggerLayers = ~0;
        [SerializeField] private Vector3 _openOffset = new Vector3(0f, 3f, 0f);
        [SerializeField, Min(0.01f)] private float _speed = 4f;
        [SerializeField, Min(0f)] private float _closeDelay = 0.5f;

        private CoroutineSlot _slot;
        private Vector3 _closedPosition;
        private Vector3 _openPosition;
        private int _occupants;

        private void Awake()
        {
            _closedPosition = _panel.localPosition;
            _openPosition = _closedPosition + _openOffset;
            _slot = new CoroutineSlot(this);
        }

        private void OnDisable()
        {
            _slot.Stop();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsOnTriggerLayer(other))
            {
                return;
            }

            _occupants++;
            _slot.Restart(MoveRoutine(_openPosition, 0f));
        }

        private void OnTriggerExit(Collider other)
        {
            if (!IsOnTriggerLayer(other))
            {
                return;
            }

            _occupants = Mathf.Max(0, _occupants - 1);
            if (_occupants == 0)
            {
                _slot.Restart(MoveRoutine(_closedPosition, _closeDelay));
            }
        }

        private bool IsOnTriggerLayer(Collider other)
        {
            return (_triggerLayers.value & (1 << other.gameObject.layer)) != 0;
        }

        private IEnumerator MoveRoutine(Vector3 target, float delay)
        {
            if (delay > 0f)
            {
                yield return Waits.Seconds(delay);
            }

            while (_panel.localPosition != target)
            {
                float step = _speed * Time.deltaTime;
                _panel.localPosition = Vector3.MoveTowards(_panel.localPosition, target, step);
                yield return null;
            }
        }
    }
}
