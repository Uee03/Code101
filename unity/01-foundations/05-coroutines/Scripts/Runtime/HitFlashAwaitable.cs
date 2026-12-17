using System;
using System.Threading;
using UnityEngine;

namespace Code101.Coroutines
{
    /// <summary>
    /// The same hit flash as <see cref="HitFlashCoroutine"/>, written with Awaitable. A newer flash makes an older
    /// one stop touching the colour, and destroying the object cancels the wait through
    /// <c>destroyCancellationToken</c>.
    /// </summary>
    public sealed class HitFlashAwaitable : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private Color _flashColor = Color.red;
        [SerializeField, Min(0f)] private float _duration = 0.1f;
        [Tooltip("Keep flashing while Time.timeScale is 0, for example during hit stop.")]
        [SerializeField] private bool _useUnscaledTime;

        private Color _originalColor;
        private int _flashVersion;

        private void Awake()
        {
            if (_renderer == null)
            {
                TryGetComponent(out _renderer);
            }

            if (_renderer != null)
            {
                _originalColor = _renderer.color;
            }
        }

        // Invalidates a running flash: it sees a newer version on its next frame and exits.
        private void OnDisable()
        {
            _flashVersion++;
            RestoreColor();
        }

        /// <summary>Starts a flash, or restarts it if one is already running. Safe to call from game events.</summary>
        public void Flash()
        {
            if (_renderer == null || !isActiveAndEnabled)
            {
                return;
            }

            // Event boundary: RunFlashAsync observes every exception, so discarding the task leaves nothing unobserved.
            _ = RunFlashAsync(destroyCancellationToken);
        }

        /// <summary>
        /// Flashes once and completes when the flash is over. Cancelling the token restores the colour and throws
        /// <see cref="OperationCanceledException"/> to the caller. Starting another flash on this component makes
        /// this one end early without touching the colour.
        /// </summary>
        public async Awaitable FlashAsync(CancellationToken cancellationToken)
        {
            int version = ++_flashVersion;
            _renderer.color = _flashColor;
            try
            {
                float end = Now() + _duration;
                while (version == _flashVersion && Now() < end)
                {
                    await Awaitable.NextFrameAsync(cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                RestoreIfCurrent(version);
                throw;
            }

            RestoreIfCurrent(version);
        }

        private async Awaitable RunFlashAsync(CancellationToken cancellationToken)
        {
            try
            {
                await FlashAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                // The object was destroyed while flashing; there is nothing left to do.
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        private float Now()
        {
            return _useUnscaledTime ? Time.unscaledTime : Time.time;
        }

        private void RestoreIfCurrent(int version)
        {
            if (version == _flashVersion)
            {
                RestoreColor();
            }
        }

        private void RestoreColor()
        {
            if (_renderer != null)
            {
                _renderer.color = _originalColor;
            }
        }
    }
}
