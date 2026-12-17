using System;
using System.Threading;
using UnityEngine;

namespace Code101.Tweening
{
    /// <summary>
    /// Demo with no Editor code: a world-space button that pops (scale with a back ease), a CanvasGroup panel that
    /// fades, and two followers chasing a moving target, one with ExpDecay and one with SpringDamper.
    /// </summary>
    public sealed class TweenDemo : MonoBehaviour
    {
        [Header("Pop button")]
        [SerializeField] private Transform _button;
        [SerializeField] private float _popScale = 1.3f;
        [SerializeField] private float _popUpSeconds = 0.25f;
        [SerializeField] private float _popDownSeconds = 0.12f;

        [Header("Panel")]
        [SerializeField] private CanvasGroup _panel;
        [SerializeField] private float _fadeSeconds = 0.3f;

        [Header("Followers")]
        [SerializeField] private Transform _target;
        [SerializeField] private Transform _decayFollower;
        [SerializeField] private Transform _springFollower;
        [SerializeField] private float _decayRate = 8f;
        [SerializeField] private float _springSmoothTime = 0.3f;
        [SerializeField] private float _orbitRadius = 3f;
        [SerializeField] private float _orbitSpeed = 1.5f;

        [Header("Auto play")]
        [SerializeField] private bool _autoPlay = true;
        [SerializeField] private float _autoPlayIntervalSeconds = 1.5f;

        private TweenSlot _popSlot;
        private TweenSlot _fadeSlot;
        private SpringDamper _springX;
        private SpringDamper _springY;
        private Vector3 _restScale = Vector3.one;
        private Vector3 _orbitCenter;

        private void Awake()
        {
            // The token must be read now: after the component is destroyed it can no longer be read.
            CancellationToken destroyToken = destroyCancellationToken;
            _popSlot = new TweenSlot(destroyToken);
            _fadeSlot = new TweenSlot(destroyToken);
            if (_button != null)
            {
                _restScale = _button.localScale;
            }

            if (_target != null)
            {
                _orbitCenter = _target.position;
            }

            Vector3 springStart = _springFollower != null ? _springFollower.position : Vector3.zero;
            _springX = new SpringDamper(springStart.x, _springSmoothTime);
            _springY = new SpringDamper(springStart.y, _springSmoothTime);
        }

        private async void Start()
        {
            if (!_autoPlay)
            {
                return;
            }

            try
            {
                await AutoPlayAsync(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                // The component was destroyed while a wait was pending: nothing left to do.
            }
        }

        private void Update()
        {
            if (_target == null)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            if (_orbitRadius > 0f)
            {
                float angle = Time.time * _orbitSpeed;
                _target.position = _orbitCenter + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * _orbitRadius;
            }

            Vector3 goal = _target.position;
            if (_decayFollower != null)
            {
                _decayFollower.position = Smoothing.ExpDecay(_decayFollower.position, goal, _decayRate, deltaTime);
            }

            if (_springFollower != null)
            {
                _springX.SmoothTime = _springSmoothTime;
                _springY.SmoothTime = _springSmoothTime;
                float z = _springFollower.position.z;
                float x = _springX.Update(goal.x, deltaTime);
                float y = _springY.Update(goal.y, deltaTime);
                _springFollower.position = new Vector3(x, y, z);
            }
        }

        /// <summary>Pops the button; calling it mid-pop cancels the old pop and restarts from the current scale.</summary>
        public async Awaitable<bool> PopAsync()
        {
            if (_button == null)
            {
                return false;
            }

            return await _popSlot.RunAsync(PopSequenceAsync);
        }

        /// <summary>Fades the panel in. The fade ignores Time.timeScale, so it also works while paused.</summary>
        public async Awaitable<bool> ShowPanelAsync()
        {
            if (_panel == null)
            {
                return false;
            }

            return await _fadeSlot.RunAsync(token => _panel.FadeToAsync(1f, _fadeSeconds, Ease.InOutSine, token, true));
        }

        /// <summary>Fades the panel out. The fade ignores Time.timeScale, so it also works while paused.</summary>
        public async Awaitable<bool> HidePanelAsync()
        {
            if (_panel == null)
            {
                return false;
            }

            return await _fadeSlot.RunAsync(token => _panel.FadeToAsync(0f, _fadeSeconds, Ease.InOutSine, token, true));
        }

        [ContextMenu("Pop")]
        private async void PopFromMenu()
        {
            await PopAsync();
        }

        [ContextMenu("Show panel")]
        private async void ShowPanelFromMenu()
        {
            await ShowPanelAsync();
        }

        [ContextMenu("Hide panel")]
        private async void HidePanelFromMenu()
        {
            await HidePanelAsync();
        }

        private async Awaitable AutoPlayAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                await ShowPanelAsync();
                await Awaitable.WaitForSecondsAsync(_autoPlayIntervalSeconds, cancellationToken);
                await PopAsync();
                await Awaitable.WaitForSecondsAsync(_autoPlayIntervalSeconds, cancellationToken);
                await HidePanelAsync();
                await Awaitable.WaitForSecondsAsync(_autoPlayIntervalSeconds, cancellationToken);
            }
        }

        private async Awaitable PopSequenceAsync(CancellationToken cancellationToken)
        {
            await _button.ScaleToAsync(_restScale * _popScale, _popUpSeconds, Ease.OutBack, cancellationToken);
            if (_button == null)
            {
                return;
            }

            await _button.ScaleToAsync(_restScale, _popDownSeconds, Ease.OutQuad, cancellationToken);
        }
    }
}
