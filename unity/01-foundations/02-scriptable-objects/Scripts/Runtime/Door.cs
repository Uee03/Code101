using UnityEngine;

namespace Code101.ScriptableObjects
{
    /// <summary>Slides a door between closed and an open offset. Open and Close are UnityEvent targets.</summary>
    public sealed class Door : MonoBehaviour
    {
        [SerializeField] private Vector3 _openOffset = new(0f, 3f, 0f);
        [SerializeField] private float _speed = 2f;

        private Vector3 _closedPosition;
        private Vector3 _targetPosition;

        private void Awake()
        {
            _closedPosition = transform.localPosition;
            _targetPosition = _closedPosition;
        }

        private void Update()
        {
            transform.localPosition = Vector3.MoveTowards(
                transform.localPosition,
                _targetPosition,
                _speed * Time.deltaTime);
        }

        private void OnValidate()
        {
            _speed = Mathf.Max(0.01f, _speed);
        }

        /// <summary>Starts sliding to the open position.</summary>
        public void Open()
        {
            _targetPosition = _closedPosition + _openOffset;
        }

        /// <summary>Starts sliding back to the closed position.</summary>
        public void Close()
        {
            _targetPosition = _closedPosition;
        }
    }
}
