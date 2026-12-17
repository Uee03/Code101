using UnityEngine;

namespace Code101.ScriptableObjects
{
    /// <summary>
    /// Remembers whether a <see cref="Door"/> is open and flips it. <see cref="Door"/> only has Open and Close, so a
    /// single "toggle" channel needs this one-line adapter as the listener's response target.
    /// </summary>
    public sealed class DemoDoorToggle : MonoBehaviour
    {
        [SerializeField] private Door _door;

        private bool _isOpen;

        /// <summary>True after the last <see cref="Toggle"/> asked the door to open.</summary>
        public bool IsOpen => _isOpen;

        /// <summary>Opens a closed door and closes an open one. Public so a UnityEvent can call it.</summary>
        public void Toggle()
        {
            if (_door == null)
            {
                return;
            }

            _isOpen = !_isOpen;
            if (_isOpen)
            {
                _door.Open();
            }
            else
            {
                _door.Close();
            }
        }
    }
}
