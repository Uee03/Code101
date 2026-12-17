using System.Collections;
using UnityEngine;

namespace Code101.Coroutines
{
    /// <summary>
    /// Wires the demo scene: moves a player in and out of the <see cref="SlidingDoor"/> zone, flashes the hit-flash
    /// sprites and switches <c>Time.timeScale</c>, all from the buttons of a <see cref="CoroutinesDemoPanel"/>.
    /// </summary>
    public sealed class CoroutinesDemoController : MonoBehaviour
    {
        [SerializeField] private CoroutinesDemoPanel _panel;
        [SerializeField] private Transform _player;
        [SerializeField] private Vector3 _outsidePosition;
        [SerializeField] private Vector3 _insidePosition;
        [SerializeField, Min(0.05f)] private float _toggleInterval = 0.35f;
        [SerializeField, Min(2)] private int _toggleCount = 6;
        [SerializeField, Min(1)] private int _burstCount = 5;
        [SerializeField] private HitFlashCoroutine _scaledCoroutineFlash;
        [SerializeField] private HitFlashAwaitable _scaledAwaitableFlash;
        [SerializeField] private HitFlashCoroutine _unscaledCoroutineFlash;
        [SerializeField] private HitFlashAwaitable _unscaledAwaitableFlash;

        private CoroutineSlot _toggleSlot;
        private CoroutineSlot _burstSlot;
        private bool _isInside;
        private bool _flashUnscaledRow;

        private void Awake()
        {
            _toggleSlot = new CoroutineSlot(this);
            _burstSlot = new CoroutineSlot(this);
        }

        private void Start()
        {
            if (_panel == null)
            {
                return;
            }

            _panel.AddButton("Walk in (door opens)", WalkIn);
            _panel.AddButton("Walk out (door closes)", WalkOut);
            _panel.AddButton("Rapid toggle in/out", RapidToggle);
            _panel.AddButton("Flash both", FlashBoth);
            _panel.AddButton("Flash both 5x quickly", FlashBothQuickly);
            _panel.AddButton(RowLabel, SwitchRow);
            _panel.AddButton(TimeScaleLabel, ToggleTimeScale);
        }

        private void OnDisable()
        {
            _toggleSlot.Stop();
            _burstSlot.Stop();
        }

        // Leaves the Editor running at normal speed after Play mode, even if the demo ended in hit stop.
        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        private void WalkIn()
        {
            _toggleSlot.Stop();
            SetInside(true);
        }

        private void WalkOut()
        {
            _toggleSlot.Stop();
            SetInside(false);
        }

        private void RapidToggle()
        {
            _toggleSlot.Restart(RapidToggleRoutine());
        }

        private void FlashBoth()
        {
            _burstSlot.Stop();
            FlashSelectedRow();
        }

        private void FlashBothQuickly()
        {
            _burstSlot.Restart(BurstRoutine());
        }

        private void SwitchRow()
        {
            _flashUnscaledRow = !_flashUnscaledRow;
        }

        private void ToggleTimeScale()
        {
            Time.timeScale = Mathf.Approximately(Time.timeScale, 0f) ? 1f : 0f;
        }

        private string RowLabel()
        {
            return _flashUnscaledRow
                ? "Flash row: UNSCALED time (click for scaled)"
                : "Flash row: SCALED time (click for unscaled)";
        }

        private string TimeScaleLabel()
        {
            return Mathf.Approximately(Time.timeScale, 0f)
                ? "Time.timeScale: set to 1 (resume)"
                : "Time.timeScale: set to 0 (hit stop)";
        }

        private void SetInside(bool inside)
        {
            _isInside = inside;
            _player.position = inside ? _insidePosition : _outsidePosition;
        }

        private void FlashSelectedRow()
        {
            if (_flashUnscaledRow)
            {
                _unscaledCoroutineFlash.Flash();
                _unscaledAwaitableFlash.Flash();
            }
            else
            {
                _scaledCoroutineFlash.Flash();
                _scaledAwaitableFlash.Flash();
            }
        }

        // The gap is longer than a few physics steps so each move is seen as its own enter or exit.
        private IEnumerator RapidToggleRoutine()
        {
            for (int i = 0; i < _toggleCount; i++)
            {
                SetInside(!_isInside);
                yield return Waits.Seconds(_toggleInterval);
            }
        }

        // One flash per frame, so every flash lands inside the previous one's duration at normal frame rates.
        private IEnumerator BurstRoutine()
        {
            for (int i = 0; i < _burstCount; i++)
            {
                FlashSelectedRow();
                yield return null;
            }
        }
    }
}
