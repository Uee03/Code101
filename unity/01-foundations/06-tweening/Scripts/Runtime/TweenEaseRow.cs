using System;
using System.Threading;
using UnityEngine;

namespace Code101.Tweening
{
    /// <summary>
    /// Moves a row of squares down by the same distance in the same time, each with its own <see cref="Ease"/>, and
    /// draws the ease name above each square. One tween drives all squares through <see cref="Easing.Evaluate"/>.
    /// The cycle (drop, hold, reset) repeats; <see cref="Replay"/> restarts it.
    /// </summary>
    public sealed class TweenEaseRow : MonoBehaviour
    {
        private const float LabelWidth = 90f;
        private const float LabelHeight = 20f;

        [SerializeField] private Transform[] _squares = Array.Empty<Transform>();
        [SerializeField] private Ease[] _eases = Array.Empty<Ease>();
        [SerializeField] private float _topY = 1.8f;
        [SerializeField] private float _bottomY = -0.6f;
        [SerializeField] private float _labelY = 2.6f;
        [SerializeField] private float _durationSeconds = 1.6f;
        [SerializeField] private float _holdSeconds = 0.8f;
        [SerializeField] private bool _unscaledTime;

        private TweenSlot _slot;
        private Action<float> _applyProgress;
        private Action<float> _ignoreProgress;
        private string[] _labels;
        private Camera _camera;
        private GUIStyle _labelStyle;

        /// <summary>True when the row ignores Time.timeScale. It takes effect when the cycle restarts.</summary>
        public bool UnscaledTime
        {
            get { return _unscaledTime; }
        }

        private void Awake()
        {
            _slot = new TweenSlot(destroyCancellationToken);
            _applyProgress = ApplyProgress;
            _ignoreProgress = IgnoreProgress;
            _camera = Camera.main;
            int count = Mathf.Min(_squares.Length, _eases.Length);
            _labels = new string[count];
            for (int i = 0; i < count; i++)
            {
                _labels[i] = _eases[i].ToString();
            }
        }

        private async void Start()
        {
            try
            {
                await LoopAsync(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                // The component was destroyed while a wait was pending: nothing left to do.
            }
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || _camera == null)
            {
                return;
            }

            if (_labelStyle == null)
            {
                _labelStyle = new GUIStyle(GUI.skin.label);
                _labelStyle.alignment = TextAnchor.MiddleCenter;
                _labelStyle.fontSize = 12;
            }

            for (int i = 0; i < _labels.Length; i++)
            {
                if (_squares[i] == null)
                {
                    continue;
                }

                Vector3 screen = _camera.WorldToScreenPoint(new Vector3(_squares[i].position.x, _labelY, 0f));
                float left = screen.x - LabelWidth * 0.5f;
                float top = Screen.height - screen.y - LabelHeight * 0.5f;
                GUI.Label(new Rect(left, top, LabelWidth, LabelHeight), _labels[i], _labelStyle);
            }
        }

        /// <summary>Restarts the drop from the top.</summary>
        public void Replay()
        {
            _slot.Cancel();
        }

        /// <summary>Switches between scaled and unscaled time and restarts the drop.</summary>
        public void ToggleUnscaledTime()
        {
            _unscaledTime = !_unscaledTime;
            Replay();
        }

        private async Awaitable LoopAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                await _slot.RunAsync(PlayOnceAsync);
            }
        }

        private async Awaitable PlayOnceAsync(CancellationToken cancellationToken)
        {
            bool unscaled = _unscaledTime;
            ApplyProgress(0f);
            await TweenRunner.TweenAsync(
                0f, 1f, _durationSeconds, Ease.Linear, _applyProgress, unscaled, cancellationToken);
            await TweenRunner.TweenAsync(
                0f, 1f, _holdSeconds, Ease.Linear, _ignoreProgress, unscaled, cancellationToken);
        }

        private void ApplyProgress(float progress)
        {
            for (int i = 0; i < _labels.Length; i++)
            {
                Transform square = _squares[i];
                if (square == null)
                {
                    continue;
                }

                float eased = Easing.Evaluate(_eases[i], progress);
                Vector3 position = square.position;
                position.y = Mathf.LerpUnclamped(_topY, _bottomY, eased);
                square.position = position;
            }
        }

        private static void IgnoreProgress(float progress)
        {
        }
    }
}
