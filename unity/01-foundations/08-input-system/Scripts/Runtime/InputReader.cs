using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Code101.Inputs
{
    /// <summary>
    /// Thin adapter between the Input System and game code. Builds the actions in code, enables the map of the
    /// current context, and re-broadcasts input as C# events and polled properties. Gameplay events stop while any
    /// blocker reason is active.
    /// </summary>
    public class InputReader : MonoBehaviour
    {
        [SerializeField] private string _overridesFileName = "input-bindings.json";
        [SerializeField] private bool _loadSavedBindings = true;

        private GameInputActions _actions;
        private InputContextStack _contexts;
        private InputBlockers _blockers;
        private RebindService _rebinding;
        private bool _isJumpDown;
        private bool _isDestroyed;

        /// <summary>The actions built by this reader. Use it for rebinding UI or to read other actions.</summary>
        public GameInputActions Actions
        {
            get
            {
                EnsureCreated();
                return _actions;
            }
        }

        /// <summary>The stack that decides which action map is enabled.</summary>
        public InputContextStack Contexts
        {
            get
            {
                EnsureCreated();
                return _contexts;
            }
        }

        /// <summary>Reasons that currently block gameplay input.</summary>
        public InputBlockers Blockers
        {
            get
            {
                EnsureCreated();
                return _blockers;
            }
        }

        /// <summary>Interactive rebinding and saved overrides for this reader's actions.</summary>
        public RebindService Rebinding
        {
            get
            {
                EnsureCreated();
                return _rebinding;
            }
        }

        /// <summary>Current move direction. Zero while blocked or when the Gameplay map is not enabled.</summary>
        public Vector2 MoveValue
        {
            get
            {
                EnsureCreated();
                return IsGameplayActive() ? _actions.Move.ReadValue<Vector2>() : Vector2.zero;
            }
        }

        /// <summary>Current look delta or stick value. Zero while blocked or when Gameplay is not enabled.</summary>
        public Vector2 LookValue
        {
            get
            {
                EnsureCreated();
                return IsGameplayActive() ? _actions.Look.ReadValue<Vector2>() : Vector2.zero;
            }
        }

        /// <summary>True while the jump control is held. False while blocked.</summary>
        public bool JumpHeld
        {
            get
            {
                EnsureCreated();
                return IsGameplayActive() && _actions.Jump.IsPressed();
            }
        }

        /// <summary>Raised with the new move direction whenever it changes. Zero means stopped.</summary>
        public event Action<Vector2> Moved;

        /// <summary>Raised once when jump goes down.</summary>
        public event Action JumpPressed;

        /// <summary>Raised once when jump goes up, also if input is blocked or the map is disabled mid-hold.</summary>
        public event Action JumpReleased;

        /// <summary>Raised once when dash goes down.</summary>
        public event Action DashPressed;

        /// <summary>Raised once when interact goes down.</summary>
        public event Action InteractPressed;

        private void OnEnable()
        {
            EnsureCreated();
            _actions.Move.performed += OnMovePerformed;
            _actions.Move.canceled += OnMoveCanceled;
            _actions.Jump.performed += OnJumpPerformed;
            _actions.Jump.canceled += OnJumpCanceled;
            _actions.Dash.performed += OnDashPerformed;
            _actions.Interact.performed += OnInteractPerformed;
            _contexts.Changed += OnContextChanged;
            _blockers.Changed += OnBlockedChanged;
            ApplyContext(_contexts.Current);
        }

        private void OnDisable()
        {
            if (_actions == null)
            {
                return;
            }

            _contexts.Changed -= OnContextChanged;
            _blockers.Changed -= OnBlockedChanged;
            _actions.Move.performed -= OnMovePerformed;
            _actions.Move.canceled -= OnMoveCanceled;
            _actions.Jump.performed -= OnJumpPerformed;
            _actions.Jump.canceled -= OnJumpCanceled;
            _actions.Dash.performed -= OnDashPerformed;
            _actions.Interact.performed -= OnInteractPerformed;
            _rebinding.Cancel();
            _actions.DisableAll();
            _isJumpDown = false;
        }

        private void OnDestroy()
        {
            _isDestroyed = true;
            _rebinding?.Dispose();
            _actions?.Dispose();
            _actions = null;
        }

        private void EnsureCreated()
        {
            if (_actions != null || _isDestroyed)
            {
                return;
            }

            _actions = new GameInputActions();
            _contexts = new InputContextStack();
            _blockers = new InputBlockers();
            _rebinding = new RebindService(_actions, new BindingOverrideStore(_overridesFileName));
            if (_loadSavedBindings)
            {
                _rebinding.LoadOverrides();
            }
        }

        private bool IsGameplayActive()
        {
            return !_isDestroyed && !_blockers.IsBlocked && _actions.Gameplay.enabled;
        }

        private void ApplyContext(string context)
        {
            // Every context except Gameplay (Menu, Dialogue) uses the UI map.
            bool isGameplay = string.Equals(context, InputContextStack.GameplayContext, StringComparison.Ordinal);
            _actions.EnableOnly(isGameplay ? GameInputActions.GameplayMapName : GameInputActions.UIMapName);
        }

        private void OnContextChanged(string previous, string current)
        {
            ApplyContext(current);
            if (_actions.Gameplay.enabled)
            {
                return;
            }

            // Disabling a map cancels in-progress actions, but make sure a held jump is always released.
            Moved?.Invoke(Vector2.zero);
            if (_isJumpDown)
            {
                _isJumpDown = false;
                JumpReleased?.Invoke();
            }
        }

        private void OnBlockedChanged(bool isBlocked)
        {
            if (isBlocked && _isJumpDown)
            {
                _isJumpDown = false;
                JumpReleased?.Invoke();
            }

            Moved?.Invoke(MoveValue);
        }

        private void OnMovePerformed(InputAction.CallbackContext context)
        {
            if (!_blockers.IsBlocked)
            {
                Moved?.Invoke(context.ReadValue<Vector2>());
            }
        }

        private void OnMoveCanceled(InputAction.CallbackContext context)
        {
            Moved?.Invoke(Vector2.zero);
        }

        private void OnJumpPerformed(InputAction.CallbackContext context)
        {
            if (_blockers.IsBlocked)
            {
                return;
            }

            _isJumpDown = true;
            JumpPressed?.Invoke();
        }

        private void OnJumpCanceled(InputAction.CallbackContext context)
        {
            if (!_isJumpDown)
            {
                return;
            }

            _isJumpDown = false;
            JumpReleased?.Invoke();
        }

        private void OnDashPerformed(InputAction.CallbackContext context)
        {
            if (!_blockers.IsBlocked)
            {
                DashPressed?.Invoke();
            }
        }

        private void OnInteractPerformed(InputAction.CallbackContext context)
        {
            if (!_blockers.IsBlocked)
            {
                InteractPressed?.Invoke();
            }
        }
    }
}
