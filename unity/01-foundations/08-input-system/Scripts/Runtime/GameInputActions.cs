using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace Code101.Inputs
{
    /// <summary>
    /// Builds the game's input actions in code: a "Gameplay" map and a "UI" map. Nothing is loaded from an asset.
    /// Actions start disabled; enable a map before reading it. Dispose releases the unmanaged action state.
    /// </summary>
    public sealed class GameInputActions : IDisposable
    {
        /// <summary>Name of the gameplay action map.</summary>
        public const string GameplayMapName = "Gameplay";

        /// <summary>Name of the UI action map.</summary>
        public const string UIMapName = "UI";

        /// <summary>Binding group of the keyboard and mouse bindings (the template's scheme name).</summary>
        public const string KeyboardMouseGroup = "Keyboard&Mouse";

        /// <summary>Binding group used by gamepad bindings.</summary>
        public const string GamepadGroup = "Gamepad";

        private readonly List<InputActionMap> _maps = new();
        private bool _isDisposed;

        /// <summary>Creates both maps and all their bindings. Every action starts disabled.</summary>
        public GameInputActions()
        {
            Gameplay = new InputActionMap(GameplayMapName);
            Move = Gameplay.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            AddMoveBindings(Move);
            Jump = Gameplay.AddAction("Jump", InputActionType.Button, expectedControlLayout: "Button");
            Jump.AddBinding("<Keyboard>/space", groups: KeyboardMouseGroup);
            Jump.AddBinding("<Gamepad>/buttonSouth", groups: GamepadGroup);
            Dash = Gameplay.AddAction("Dash", InputActionType.Button, expectedControlLayout: "Button");
            Dash.AddBinding("<Keyboard>/leftShift", groups: KeyboardMouseGroup);
            Dash.AddBinding("<Gamepad>/buttonEast", groups: GamepadGroup);
            Interact = Gameplay.AddAction("Interact", InputActionType.Button, expectedControlLayout: "Button");
            Interact.AddBinding("<Keyboard>/e", groups: KeyboardMouseGroup);
            Interact.AddBinding("<Gamepad>/buttonWest", groups: GamepadGroup);
            Look = Gameplay.AddAction("Look", InputActionType.Value, expectedControlLayout: "Vector2");
            Look.AddBinding("<Mouse>/delta", groups: KeyboardMouseGroup);
            Look.AddBinding("<Gamepad>/rightStick", groups: GamepadGroup);

            UI = new InputActionMap(UIMapName);
            Navigate = UI.AddAction("Navigate", InputActionType.Value, expectedControlLayout: "Vector2");
            AddMoveBindings(Navigate);
            Navigate.AddBinding("<Gamepad>/dpad", groups: GamepadGroup);
            Submit = UI.AddAction("Submit", InputActionType.Button, expectedControlLayout: "Button");
            Submit.AddBinding("<Keyboard>/enter", groups: KeyboardMouseGroup);
            Submit.AddBinding("<Gamepad>/buttonSouth", groups: GamepadGroup);
            Cancel = UI.AddAction("Cancel", InputActionType.Button, expectedControlLayout: "Button");
            Cancel.AddBinding("<Keyboard>/escape", groups: KeyboardMouseGroup);
            Cancel.AddBinding("<Gamepad>/buttonEast", groups: GamepadGroup);

            _maps.Add(Gameplay);
            _maps.Add(UI);
        }

        /// <summary>The in-game map.</summary>
        public InputActionMap Gameplay { get; }

        /// <summary>The menu map.</summary>
        public InputActionMap UI { get; }

        /// <summary>Move, Vector2: WASD, arrow keys, gamepad left stick.</summary>
        public InputAction Move { get; }

        /// <summary>Jump, Button: Space, gamepad south.</summary>
        public InputAction Jump { get; }

        /// <summary>Dash, Button: Left Shift, gamepad east.</summary>
        public InputAction Dash { get; }

        /// <summary>Interact, Button: E, gamepad west.</summary>
        public InputAction Interact { get; }

        /// <summary>Look, Vector2: mouse delta, gamepad right stick.</summary>
        public InputAction Look { get; }

        /// <summary>Navigate, Vector2: WASD, arrow keys, gamepad left stick and d-pad.</summary>
        public InputAction Navigate { get; }

        /// <summary>Submit, Button: Enter, gamepad south.</summary>
        public InputAction Submit { get; }

        /// <summary>Cancel, Button: Escape, gamepad east.</summary>
        public InputAction Cancel { get; }

        /// <summary>Both maps, for code that saves or resets bindings across all of them.</summary>
        public IReadOnlyList<InputActionMap> Maps => _maps;

        /// <summary>Enables one map by name. Returns false when no map has that name.</summary>
        public bool Enable(string mapName)
        {
            InputActionMap map = FindMap(mapName);
            if (map == null)
            {
                return false;
            }

            map.Enable();
            return true;
        }

        /// <summary>Disables one map by name. Returns false when no map has that name.</summary>
        public bool Disable(string mapName)
        {
            InputActionMap map = FindMap(mapName);
            if (map == null)
            {
                return false;
            }

            map.Disable();
            return true;
        }

        /// <summary>Enables the named map and disables the others. Returns false when no map has that name.</summary>
        public bool EnableOnly(string mapName)
        {
            InputActionMap target = FindMap(mapName);
            if (target == null)
            {
                return false;
            }

            for (int i = 0; i < _maps.Count; i++)
            {
                if (_maps[i] != target)
                {
                    _maps[i].Disable();
                }
            }

            target.Enable();
            return true;
        }

        /// <summary>Disables every map.</summary>
        public void DisableAll()
        {
            for (int i = 0; i < _maps.Count; i++)
            {
                _maps[i].Disable();
            }
        }

        /// <summary>Limits every map to the bindings of one group, for example <see cref="GamepadGroup"/>.</summary>
        public void UseBindingGroup(string group)
        {
            InputBinding mask = InputBinding.MaskByGroup(group);
            for (int i = 0; i < _maps.Count; i++)
            {
                _maps[i].bindingMask = mask;
            }
        }

        /// <summary>Lets every binding of every group feed the actions again.</summary>
        public void UseAllBindingGroups()
        {
            for (int i = 0; i < _maps.Count; i++)
            {
                _maps[i].bindingMask = null;
            }
        }

        /// <summary>Disables and disposes both maps. Safe to call more than once.</summary>
        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            for (int i = 0; i < _maps.Count; i++)
            {
                _maps[i].Disable();
                _maps[i].Dispose();
            }
        }

        private InputActionMap FindMap(string mapName)
        {
            for (int i = 0; i < _maps.Count; i++)
            {
                if (string.Equals(_maps[i].name, mapName, StringComparison.Ordinal))
                {
                    return _maps[i];
                }
            }

            return null;
        }

        private static void AddMoveBindings(InputAction action)
        {
            action.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w", KeyboardMouseGroup)
                .With("Down", "<Keyboard>/s", KeyboardMouseGroup)
                .With("Left", "<Keyboard>/a", KeyboardMouseGroup)
                .With("Right", "<Keyboard>/d", KeyboardMouseGroup);
            action.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow", KeyboardMouseGroup)
                .With("Down", "<Keyboard>/downArrow", KeyboardMouseGroup)
                .With("Left", "<Keyboard>/leftArrow", KeyboardMouseGroup)
                .With("Right", "<Keyboard>/rightArrow", KeyboardMouseGroup);
            action.AddBinding("<Gamepad>/leftStick", groups: GamepadGroup);
        }
    }
}
