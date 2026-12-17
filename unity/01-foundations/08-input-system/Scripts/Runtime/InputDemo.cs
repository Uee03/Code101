using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Code101.Inputs
{
    /// <summary>
    /// Try-it sample: moves this transform with <see cref="InputReader"/>, jumps with a buffered press, and rebinds
    /// Jump at runtime. Keys: R rebinds Jump (Escape cancels), T resets Jump, Tab toggles the Menu context.
    /// </summary>
    public class InputDemo : MonoBehaviour
    {
        [SerializeField] private InputReader _reader;
        [SerializeField, Min(0f)] private float _moveSpeed = 5f;
        [SerializeField, Min(0f)] private float _jumpSpeed = 7f;
        [SerializeField, Min(0f)] private float _gravity = 20f;
        [SerializeField, Range(0f, 1f)] private float _jumpCut = 0.5f;

        private readonly InputBuffer _jumpBuffer = new();
        private float _groundY;
        private float _verticalSpeed;
        private float _lastJumpPressTime = float.NegativeInfinity;

        /// <summary>The buffer that holds the jump press, for example to show its window.</summary>
        public InputBuffer JumpBuffer => _jumpBuffer;

        /// <summary>
        /// Raised when a jump starts. The argument is how many seconds before landing the press happened, or 0
        /// when the jump was not buffered.
        /// </summary>
        public event Action<float> Jumped;

        private void OnEnable()
        {
            if (_reader == null)
            {
                Debug.LogError("InputDemo needs an InputReader reference.", this);
                enabled = false;
                return;
            }

            _groundY = transform.position.y;
            _reader.JumpPressed += OnJumpPressed;
            _reader.JumpReleased += OnJumpReleased;
            _reader.DashPressed += OnDashPressed;
            _reader.Rebinding.RebindCompleted += OnRebindCompleted;
            _reader.Rebinding.RebindCanceled += OnRebindCanceled;
        }

        private void OnDisable()
        {
            if (_reader == null)
            {
                return;
            }

            _reader.JumpPressed -= OnJumpPressed;
            _reader.JumpReleased -= OnJumpReleased;
            _reader.DashPressed -= OnDashPressed;
            _reader.Rebinding.RebindCompleted -= OnRebindCompleted;
            _reader.Rebinding.RebindCanceled -= OnRebindCanceled;
            _jumpBuffer.Clear();
        }

        private void Update()
        {
            Vector2 move = _reader.MoveValue;
            Vector3 position = transform.position;
            position += new Vector3(move.x, 0f, move.y) * (_moveSpeed * Time.deltaTime);
            position = ApplyVertical(position, Time.time, Time.deltaTime);
            transform.position = position;

            HandleDebugKeys();
        }

        private Vector3 ApplyVertical(Vector3 position, float now, float deltaTime)
        {
            bool isGrounded = position.y <= _groundY && _verticalSpeed <= 0f;
            if (isGrounded)
            {
                position.y = _groundY;
                _verticalSpeed = 0f;
                if (_jumpBuffer.Consume(now))
                {
                    _verticalSpeed = _jumpSpeed;
                    LogJump(now);
                }

                return position;
            }

            _verticalSpeed -= _gravity * deltaTime;
            position.y += _verticalSpeed * deltaTime;
            return position;
        }

        private void LogJump(float now)
        {
            float waited = now - _lastJumpPressTime;
            bool isBuffered = waited > Time.deltaTime;
            if (isBuffered)
            {
                Debug.Log($"Buffered jump: pressed {waited:0.000}s before landing.", this);
            }
            else
            {
                Debug.Log("Jump.", this);
            }

            Jumped?.Invoke(isBuffered ? waited : 0f);
        }

        private void HandleDebugKeys()
        {
            // Direct device reads keep the sample's own hotkeys out of the rebindable action set.
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.rKey.wasPressedThisFrame)
            {
                StartJumpRebind();
            }
            else if (keyboard.tKey.wasPressedThisFrame)
            {
                _reader.Rebinding.ResetToDefault(_reader.Actions.Jump);
                Debug.Log($"Jump reset to: {JumpKeyText()}", this);
            }
            else if (keyboard.tabKey.wasPressedThisFrame)
            {
                ToggleMenu();
            }
        }

        private void StartJumpRebind()
        {
            InputAction jump = _reader.Actions.Jump;
            int index = jump.GetBindingIndex(GameInputActions.KeyboardMouseGroup);
            if (_reader.Rebinding.StartRebind(jump, index, "<Keyboard>"))
            {
                Debug.Log("Press a key for Jump (Escape cancels).", this);
            }
        }

        private void ToggleMenu()
        {
            if (!_reader.Contexts.Pop())
            {
                _reader.Contexts.Push(InputContextStack.MenuContext);
            }

            Debug.Log($"Input context: {_reader.Contexts.Current}", this);
        }

        private string JumpKeyText()
        {
            return _reader.Rebinding.GetDisplayString(_reader.Actions.Jump, GameInputActions.KeyboardMouseGroup);
        }

        private void OnJumpPressed()
        {
            _lastJumpPressTime = Time.time;
            _jumpBuffer.Press(Time.time);
        }

        private void OnJumpReleased()
        {
            if (_verticalSpeed > 0f)
            {
                _verticalSpeed *= _jumpCut;
            }
        }

        private void OnDashPressed()
        {
            Debug.Log("Dash pressed.", this);
        }

        private void OnRebindCompleted(InputAction action)
        {
            Debug.Log($"{action.name} is now: {JumpKeyText()}", this);
        }

        private void OnRebindCanceled(InputAction action)
        {
            Debug.Log($"Rebind of {action.name} canceled.", this);
        }
    }
}
