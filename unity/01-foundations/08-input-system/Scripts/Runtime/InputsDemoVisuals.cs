using UnityEngine;

namespace Code101.Inputs
{
    /// <summary>
    /// Demo scene visuals for <see cref="InputDemo"/> seen from above: the body lifts and grows while the rig is
    /// above its ground height, a ring flashes on dash, an indicator lights on interact, and the rig stays in a box.
    /// </summary>
    public class InputsDemoVisuals : MonoBehaviour
    {
        private static readonly Color _activeColor = new(0.35f, 0.85f, 1f, 1f);
        private static readonly Color _inactiveColor = new(0.35f, 0.4f, 0.45f, 1f);
        private static readonly Color _dashColor = new(1f, 0.55f, 0.15f, 1f);
        private static readonly Color _interactIdleColor = new(0.3f, 0.3f, 0.3f, 1f);
        private static readonly Color _interactActiveColor = new(1f, 0.9f, 0.2f, 1f);

        [SerializeField] private InputReader _reader;
        [SerializeField] private Transform _body;
        [SerializeField] private Transform _shadow;
        [SerializeField] private SpriteRenderer _bodyRenderer;
        [SerializeField] private Transform _dashRing;
        [SerializeField] private SpriteRenderer _dashRingRenderer;
        [SerializeField] private SpriteRenderer _interactIndicator;
        [SerializeField] private Vector2 _arenaHalfExtents = new(7.5f, 3.5f);
        [SerializeField, Min(0f)] private float _liftPerUnit = 0.6f;
        [SerializeField, Min(0f)] private float _growPerUnit = 0.15f;
        [SerializeField, Min(0.01f)] private float _dashFlashSeconds = 0.25f;
        [SerializeField, Min(0.01f)] private float _interactFlashSeconds = 0.5f;

        private float _groundY;
        private float _dashTimer;
        private float _interactTimer;
        private bool _wasActive = true;

        private void OnEnable()
        {
            if (_reader == null)
            {
                Debug.LogError("InputsDemoVisuals needs an InputReader reference.", this);
                enabled = false;
                return;
            }

            _groundY = transform.position.y;
            _reader.DashPressed += OnDashPressed;
            _reader.InteractPressed += OnInteractPressed;
            _wasActive = true;
            _bodyRenderer.color = _activeColor;
            _dashRingRenderer.color = new Color(_dashColor.r, _dashColor.g, _dashColor.b, 0f);
            _interactIndicator.color = _interactIdleColor;
        }

        private void OnDisable()
        {
            if (_reader == null)
            {
                return;
            }

            _reader.DashPressed -= OnDashPressed;
            _reader.InteractPressed -= OnInteractPressed;
        }

        private void LateUpdate()
        {
            ClampToArena();
            ApplyHeight();
            ApplyActiveTint();
            ApplyDashFlash(Time.deltaTime);
            ApplyInteractFlash(Time.deltaTime);
        }

        private void ClampToArena()
        {
            Vector3 position = transform.position;
            float x = Mathf.Clamp(position.x, -_arenaHalfExtents.x, _arenaHalfExtents.x);
            float z = Mathf.Clamp(position.z, -_arenaHalfExtents.y, _arenaHalfExtents.y);
            if (!Mathf.Approximately(x, position.x) || !Mathf.Approximately(z, position.z))
            {
                transform.position = new Vector3(x, position.y, z);
            }
        }

        private void ApplyHeight()
        {
            float height = Mathf.Max(0f, transform.position.y - _groundY);
            float grow = 1f + (height * _growPerUnit);
            _body.localPosition = new Vector3(0f, 0f, height * _liftPerUnit);
            _body.localScale = new Vector3(grow, grow, 1f);
            float shrink = Mathf.Max(0.3f, 1f - (height * _growPerUnit));
            _shadow.localScale = new Vector3(shrink, shrink, 1f);
        }

        private void ApplyActiveTint()
        {
            bool isActive = !_reader.Blockers.IsBlocked && _reader.Actions.Gameplay.enabled;
            if (isActive == _wasActive)
            {
                return;
            }

            _wasActive = isActive;
            _bodyRenderer.color = isActive ? _activeColor : _inactiveColor;
        }

        private void ApplyDashFlash(float deltaTime)
        {
            if (_dashTimer <= 0f)
            {
                return;
            }

            _dashTimer -= deltaTime;
            float t = Mathf.Max(0f, _dashTimer) / _dashFlashSeconds;
            _dashRingRenderer.color = new Color(_dashColor.r, _dashColor.g, _dashColor.b, t);
            float size = 1.2f + ((1f - t) * 0.8f);
            _dashRing.localScale = new Vector3(size, size, 1f);
        }

        private void ApplyInteractFlash(float deltaTime)
        {
            if (_interactTimer <= 0f)
            {
                return;
            }

            _interactTimer -= deltaTime;
            float t = Mathf.Max(0f, _interactTimer) / _interactFlashSeconds;
            _interactIndicator.color = Color.Lerp(_interactIdleColor, _interactActiveColor, t);
        }

        private void OnDashPressed()
        {
            _dashTimer = _dashFlashSeconds;
        }

        private void OnInteractPressed()
        {
            _interactTimer = _interactFlashSeconds;
        }
    }
}
