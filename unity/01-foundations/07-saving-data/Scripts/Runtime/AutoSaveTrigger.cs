using System;
using UnityEngine;
using UnityEngine.Events;

namespace Code101.Saving
{
    /// <summary>
    /// Decides WHEN to save; your code decides WHAT. Raises a request every interval (unscaled time, so a
    /// paused game still saves) and when the app pauses, loses focus or quits. Listeners get the reason: for
    /// <see cref="MustFinishSynchronously"/> reasons they must use the blocking save.
    /// </summary>
    public sealed class AutoSaveTrigger : MonoBehaviour
    {
        // Pause and focus loss usually arrive together; one blocking save is enough.
        private const float LifecycleDedupeSeconds = 0.25f;

        [SerializeField, Min(1f)] private float _intervalSeconds = 60f;
        [SerializeField, Min(0f)] private float _minimumGapSeconds = 5f;
        [SerializeField] private bool _saveOnPause = true;
        [SerializeField] private bool _saveOnFocusLoss = true;
        [SerializeField] private bool _saveOnQuit = true;
        [SerializeField] private UnityEvent _saveRequested = new();

        private float _nextIntervalTime;
        private float _lastRequestTime = float.NegativeInfinity;
        private float _lastLifecycleTime = float.NegativeInfinity;

        public float IntervalSeconds => _intervalSeconds;

        public float MinimumGapSeconds => _minimumGapSeconds;

        /// <summary>The reason of the latest request, readable from UnityEvent listeners.</summary>
        public SaveReason LastReason { get; private set; }

        /// <summary>Raised on the main thread for every request. Subscribe in OnEnable, leave in OnDisable.</summary>
        public event Action<SaveReason> SaveRequested;

        private void OnEnable()
        {
            _nextIntervalTime = Time.unscaledTime + _intervalSeconds;
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            if (now < _nextIntervalTime)
            {
                return;
            }

            _nextIntervalTime = now + _intervalSeconds;
            TryRaise(SaveReason.Interval, now);
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && _saveOnPause)
            {
                RaiseLifecycle(SaveReason.Pause);
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && _saveOnFocusLoss)
            {
                RaiseLifecycle(SaveReason.FocusLost);
            }
        }

        private void OnApplicationQuit()
        {
            if (_saveOnQuit)
            {
                RaiseLifecycle(SaveReason.Quit);
            }
        }

        /// <summary>True for reasons after which the process may stop before an async save finishes.</summary>
        public static bool MustFinishSynchronously(SaveReason reason)
        {
            return reason == SaveReason.Pause || reason == SaveReason.FocusLost || reason == SaveReason.Quit;
        }

        /// <summary>Asks for a save unless one was requested within the minimum gap.</summary>
        public bool TryRequestSave()
        {
            return TryRaise(SaveReason.Manual, Time.unscaledTime);
        }

        /// <summary>Asks for a save even inside the minimum gap, for example at a checkpoint.</summary>
        public void RequestSaveNow()
        {
            Raise(SaveReason.Manual, Time.unscaledTime);
        }

        private bool TryRaise(SaveReason reason, float now)
        {
            if (now - _lastRequestTime < _minimumGapSeconds)
            {
                return false;
            }

            Raise(reason, now);
            return true;
        }

        private void RaiseLifecycle(SaveReason reason)
        {
            float now = Time.unscaledTime;
            if (now - _lastLifecycleTime < LifecycleDedupeSeconds)
            {
                return;
            }

            _lastLifecycleTime = now;
            Raise(reason, now);
        }

        private void Raise(SaveReason reason, float now)
        {
            _lastRequestTime = now;
            LastReason = reason;
            SaveRequested?.Invoke(reason);
            _saveRequested.Invoke();
        }
    }
}
