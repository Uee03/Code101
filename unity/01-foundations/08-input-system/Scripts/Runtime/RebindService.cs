using System;
using UnityEngine.InputSystem;

namespace Code101.Inputs
{
    /// <summary>
    /// Interactive rebinding for a <see cref="GameInputActions"/>: starts a rebind, restores the action afterwards,
    /// shows display strings, resets bindings and persists overrides through a <see cref="BindingOverrideStore"/>.
    /// </summary>
    public sealed class RebindService : IDisposable
    {
        private readonly GameInputActions _actions;
        private readonly BindingOverrideStore _store;
        private InputActionRebindingExtensions.RebindingOperation _operation;
        private InputAction _rebindingAction;
        private bool _actionWasEnabled;

        /// <summary>Creates a service for the given actions. Overrides go to and come from the store.</summary>
        public RebindService(GameInputActions actions, BindingOverrideStore store)
        {
            _actions = actions ?? throw new ArgumentNullException(nameof(actions));
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }

        /// <summary>True while a rebind waits for the player to press something.</summary>
        public bool IsRebinding => _operation != null;

        /// <summary>Raised after a new binding was applied and saved.</summary>
        public event Action<InputAction> RebindCompleted;

        /// <summary>Raised when the player cancelled (Escape) or <see cref="Cancel"/> was called.</summary>
        public event Action<InputAction> RebindCanceled;

        /// <summary>
        /// Starts listening for the next control. <paramref name="bindingIndex"/> is an index into
        /// <c>action.bindings</c> and must not be a composite header. <paramref name="requiredDevicePath"/>, for
        /// example <c>&lt;Keyboard&gt;</c>, limits which device may be chosen. Returns false if it could not start.
        /// </summary>
        public bool StartRebind(InputAction action, int bindingIndex, string requiredDevicePath = null)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            if (_operation != null || bindingIndex < 0 || bindingIndex >= action.bindings.Count)
            {
                return false;
            }

            if (action.bindings[bindingIndex].isComposite)
            {
                return false;
            }

            _rebindingAction = action;
            _actionWasEnabled = action.enabled;
            action.Disable();

            _operation = action.PerformInteractiveRebinding(bindingIndex)
                .WithControlsExcluding("<Pointer>/position")
                .WithControlsExcluding("<Pointer>/delta")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnMatchWaitForAnother(0.1f)
                .OnComplete(OnOperationCompleted)
                .OnCancel(OnOperationCanceled);
            if (!string.IsNullOrEmpty(requiredDevicePath))
            {
                _operation.WithControlsHavingToMatchPath(requiredDevicePath);
            }

            _operation.Start();
            return true;
        }

        /// <summary>Cancels a running rebind. Does nothing when none is running.</summary>
        public void Cancel()
        {
            _operation?.Cancel();
        }

        /// <summary>Text for one binding of an action, for example "Space" or "Button South".</summary>
        public string GetDisplayString(InputAction action, int bindingIndex)
        {
            return action.GetBindingDisplayString(bindingIndex);
        }

        /// <summary>Text for the binding of one group (for example <c>GameInputActions.GamepadGroup</c>).</summary>
        public string GetDisplayString(InputAction action, string bindingGroup)
        {
            return action.GetBindingDisplayString((InputBinding.DisplayStringOptions)0, bindingGroup);
        }

        /// <summary>Removes the overrides of one action and saves.</summary>
        public void ResetToDefault(InputAction action)
        {
            action.RemoveAllBindingOverrides();
            _store.Save(_actions.Maps);
        }

        /// <summary>Removes every override on every map and deletes the saved file.</summary>
        public void ResetAllToDefault()
        {
            for (int i = 0; i < _actions.Maps.Count; i++)
            {
                _actions.Maps[i].RemoveAllBindingOverrides();
            }

            _store.Delete();
        }

        /// <summary>Applies the saved overrides. Call before enabling the maps. Returns how many were applied.</summary>
        public int LoadOverrides()
        {
            return _store.Load(_actions.Maps);
        }

        /// <summary>Writes the current overrides to disk. Returns false when writing failed.</summary>
        public bool SaveOverrides()
        {
            return _store.Save(_actions.Maps);
        }

        /// <summary>Stops any running rebind and releases it. Safe to call more than once.</summary>
        public void Dispose()
        {
            InputActionRebindingExtensions.RebindingOperation operation = _operation;
            if (operation == null)
            {
                return;
            }

            _operation = null;
            RestoreAction();
            operation.Dispose();
        }

        private void OnOperationCompleted(InputActionRebindingExtensions.RebindingOperation operation)
        {
            InputAction action = FinishOperation();
            if (action == null)
            {
                return;
            }

            _store.Save(_actions.Maps);
            RebindCompleted?.Invoke(action);
        }

        private void OnOperationCanceled(InputActionRebindingExtensions.RebindingOperation operation)
        {
            InputAction action = FinishOperation();
            if (action != null)
            {
                RebindCanceled?.Invoke(action);
            }
        }

        private InputAction FinishOperation()
        {
            InputActionRebindingExtensions.RebindingOperation operation = _operation;
            if (operation == null)
            {
                return null;
            }

            InputAction action = _rebindingAction;
            _operation = null;
            RestoreAction();
            operation.Dispose();
            return action;
        }

        private void RestoreAction()
        {
            InputAction action = _rebindingAction;
            _rebindingAction = null;
            if (action == null || !_actionWasEnabled)
            {
                return;
            }

            // A context switch during the rebind may have disabled the whole map; do not turn the action back on then.
            if (action.actionMap != null && action.actionMap.enabled)
            {
                action.Enable();
            }
        }
    }
}
