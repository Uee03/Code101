using UnityEngine;

namespace Code101.Tweening
{
    /// <summary>Methods the demo panel buttons call: replay, switch the row to unscaled time, pause with timeScale.</summary>
    public sealed class TweenDemoControls : MonoBehaviour
    {
        [SerializeField] private TweenEaseRow _row;
        [SerializeField] private TweenDemo _demo;
        [SerializeField] private TweenDemoPanel _panel;

        private bool _paused;

        private void Start()
        {
            UpdateStatus();
        }

        private void OnDestroy()
        {
            // timeScale is global and survives leaving Play mode only if it is not left at 0.
            if (_paused)
            {
                Time.timeScale = 1f;
            }
        }

        /// <summary>Restarts the ease row and pops the button.</summary>
        public async void Replay()
        {
            if (_row != null)
            {
                _row.Replay();
            }

            if (_demo != null)
            {
                await _demo.PopAsync();
            }
        }

        /// <summary>Switches the ease row between scaled and unscaled time.</summary>
        public void ToggleUnscaledTime()
        {
            if (_row != null)
            {
                _row.ToggleUnscaledTime();
            }

            UpdateStatus();
        }

        /// <summary>Sets Time.timeScale to 0 or back to 1.</summary>
        public void TogglePause()
        {
            _paused = !_paused;
            Time.timeScale = _paused ? 0f : 1f;
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            if (_panel == null)
            {
                return;
            }

            bool unscaled = _row != null && _row.UnscaledTime;
            _panel.Status = "timeScale " + (_paused ? "0" : "1") + ", ease row " + (unscaled ? "unscaled" : "scaled");
        }
    }
}
