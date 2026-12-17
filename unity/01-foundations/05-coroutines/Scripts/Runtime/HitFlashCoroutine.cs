using System.Collections;
using UnityEngine;

namespace Code101.Coroutines
{
    /// <summary>
    /// Flashes a sprite and restores its original colour. Hitting again restarts the flash instead of stacking
    /// a second coroutine, and the colour captured in <c>Awake</c> is what always comes back.
    /// </summary>
    public sealed class HitFlashCoroutine : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private Color _flashColor = Color.red;
        [SerializeField, Min(0f)] private float _duration = 0.1f;
        [Tooltip("Keep flashing while Time.timeScale is 0, for example during hit stop.")]
        [SerializeField] private bool _useUnscaledTime;

        private CoroutineSlot _slot;
        private Color _originalColor;

        private void Awake()
        {
            if (_renderer == null)
            {
                TryGetComponent(out _renderer);
            }

            _slot = new CoroutineSlot(this);
            if (_renderer != null)
            {
                _originalColor = _renderer.color;
            }
        }

        // Deactivating the GameObject kills the coroutine silently, so restore here instead of at its end.
        private void OnDisable()
        {
            _slot?.Stop();
            RestoreColor();
        }

        /// <summary>Starts a flash, or restarts it if one is already running.</summary>
        public void Flash()
        {
            if (_renderer == null || !isActiveAndEnabled)
            {
                return;
            }

            _slot.Restart(FlashRoutine());
        }

        private IEnumerator FlashRoutine()
        {
            _renderer.color = _flashColor;
            if (_useUnscaledTime)
            {
                yield return new WaitForSecondsRealtime(_duration);
            }
            else
            {
                yield return Waits.Seconds(_duration);
            }

            RestoreColor();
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
