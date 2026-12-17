using UnityEngine;
using UnityEngine.InputSystem;

namespace Code101.Inputs
{
    /// <summary>
    /// Small IMGUI overlay for the input demo scene: title, instructions, a readout of the input state and buttons
    /// for contexts, blockers and rebinding. IMGUI works with the Input System package, so no EventSystem is needed.
    /// </summary>
    public class InputsDemoPanel : MonoBehaviour
    {
        private const string BlockReason = "SceneLoad";
        private const string RebindPrompt = "Press a keyboard key for Jump... (Escape cancels)";
        private const float RefreshSeconds = 0.25f;
        private const float PanelWidth = 440f;
        private const float Padding = 10f;
        private const float TitleHeight = 26f;
        private const float LineHeight = 18f;
        private const float ButtonHeight = 26f;
        private const float Gap = 4f;
        private const int ReadoutLines = 7;
        private const int ButtonRows = 4;

        [SerializeField] private string _title = "Input System demo";
        [SerializeField] private string[] _instructions =
        {
            "Needs Active Input Handling: Input System Package (New) or Both.",
            "WASD, arrows or left stick move. Space jumps, Left Shift dashes, E interacts.",
            "Tap jump just before landing: the press is buffered (window below).",
            "Hotkeys of InputDemo: Tab toggles Menu, R rebinds Jump, T resets Jump.",
            "Escape cancels a rebind. Only keyboard keys can be chosen.",
            "In the Menu context or while blocked, the square ignores input.",
        };

        [SerializeField] private InputReader _reader;
        [SerializeField] private InputDemo _demo;

        private GUIStyle _labelStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _promptStyle;
        private string _mapLine = string.Empty;
        private string _contextLine = string.Empty;
        private string _blockedLine = string.Empty;
        private string _bindingLine = string.Empty;
        private string _bufferLine = string.Empty;
        private string _lastEventLine = "Last event: none";
        private bool _isDirty = true;
        private float _nextRefreshTime;
        private int _jumpCount;
        private int _bufferedCount;
        private float _lastWait;

        private void OnEnable()
        {
            if (_reader == null || _demo == null)
            {
                Debug.LogError("InputsDemoPanel needs an InputReader and an InputDemo reference.", this);
                enabled = false;
                return;
            }

            _reader.JumpPressed += OnJumpPressed;
            _reader.JumpReleased += OnJumpReleased;
            _reader.DashPressed += OnDashPressed;
            _reader.InteractPressed += OnInteractPressed;
            _reader.Contexts.Changed += OnContextChanged;
            _reader.Blockers.Changed += OnBlockedChanged;
            _reader.Rebinding.RebindCompleted += OnRebindCompleted;
            _reader.Rebinding.RebindCanceled += OnRebindCanceled;
            _demo.Jumped += OnJumped;
            _isDirty = true;
        }

        private void OnDisable()
        {
            if (_reader == null || _demo == null)
            {
                return;
            }

            _reader.JumpPressed -= OnJumpPressed;
            _reader.JumpReleased -= OnJumpReleased;
            _reader.DashPressed -= OnDashPressed;
            _reader.InteractPressed -= OnInteractPressed;
            _reader.Contexts.Changed -= OnContextChanged;
            _reader.Blockers.Changed -= OnBlockedChanged;
            _reader.Rebinding.RebindCompleted -= OnRebindCompleted;
            _reader.Rebinding.RebindCanceled -= OnRebindCanceled;
            _demo.Jumped -= OnJumped;
        }

        private void Update()
        {
            // Refreshing in Update (after every handler ran) avoids depending on subscriber order; the timer
            // also catches changes that raise no event, such as the T hotkey of InputDemo.
            float now = Time.unscaledTime;
            if (_isDirty || now >= _nextRefreshTime)
            {
                RefreshReadouts();
                _isDirty = false;
                _nextRefreshTime = now + RefreshSeconds;
            }
        }

        private void OnGUI()
        {
            EnsureStyles();
            int lineCount = _instructions != null ? _instructions.Length : 0;
            float height = (Padding * 2f) + TitleHeight + (lineCount * LineHeight) + (Gap * 4f)
                + (ReadoutLines * LineHeight) + (ButtonRows * (ButtonHeight + Gap));
            GUI.Box(new Rect(Padding, Padding, PanelWidth, height), GUIContent.none);

            float x = Padding * 2f;
            float y = Padding * 2f;
            float width = PanelWidth - (Padding * 2f);
            GUI.Label(new Rect(x, y, width, TitleHeight), _title, _titleStyle);
            y += TitleHeight;
            for (int i = 0; i < lineCount; i++)
            {
                GUI.Label(new Rect(x, y, width, LineHeight), _instructions[i], _labelStyle);
                y += LineHeight;
            }

            y += Gap * 2f;
            y = DrawReadouts(x, y, width);
            y += Gap * 2f;
            DrawButtons(x, y, width);
        }

        private float DrawReadouts(float x, float y, float width)
        {
            y = DrawLine(x, y, width, _mapLine);
            y = DrawLine(x, y, width, _contextLine);
            y = DrawLine(x, y, width, _blockedLine);
            y = DrawLine(x, y, width, _bindingLine);
            y = DrawLine(x, y, width, _bufferLine);
            y = DrawLine(x, y, width, _lastEventLine);
            bool isRebinding = _reader.Rebinding.IsRebinding;
            GUI.Label(new Rect(x, y, width, LineHeight), isRebinding ? RebindPrompt : string.Empty, _promptStyle);
            return y + LineHeight;
        }

        private float DrawLine(float x, float y, float width, string text)
        {
            GUI.Label(new Rect(x, y, width, LineHeight), text, _labelStyle);
            return y + LineHeight;
        }

        private void DrawButtons(float x, float y, float width)
        {
            GUI.enabled = !_reader.Rebinding.IsRebinding;
            float half = (width - Gap) * 0.5f;
            float third = (width - (Gap * 2f)) / 3f;

            if (GUI.Button(new Rect(x, y, half, ButtonHeight), "Push Menu context"))
            {
                _reader.Contexts.Push(InputContextStack.MenuContext);
            }

            if (GUI.Button(new Rect(x + half + Gap, y, half, ButtonHeight), "Pop context"))
            {
                _reader.Contexts.Pop();
            }

            y += ButtonHeight + Gap;
            bool isBlocked = _reader.Blockers.IsBlockedBy(BlockReason);
            string blockLabel = isBlocked ? "Unblock input: scene load" : "Block input: scene load";
            if (GUI.Button(new Rect(x, y, width, ButtonHeight), blockLabel))
            {
                ToggleBlock(isBlocked);
            }

            y += ButtonHeight + Gap;
            if (GUI.Button(new Rect(x, y, half, ButtonHeight), "Rebind Jump"))
            {
                StartJumpRebind();
            }

            if (GUI.Button(new Rect(x + half + Gap, y, half, ButtonHeight), "Reset binding"))
            {
                _reader.Rebinding.ResetToDefault(_reader.Actions.Jump);
                SetLastEvent("Last event: Jump binding reset and saved");
            }

            y += ButtonHeight + Gap;
            if (GUI.Button(new Rect(x, y, third, ButtonHeight), "Save overrides"))
            {
                bool isSaved = _reader.Rebinding.SaveOverrides();
                SetLastEvent(isSaved ? "Last event: overrides saved" : "Last event: saving overrides failed");
            }

            if (GUI.Button(new Rect(x + third + Gap, y, third, ButtonHeight), "Load overrides"))
            {
                int applied = _reader.Rebinding.LoadOverrides();
                SetLastEvent("Last event: loaded overrides: " + applied);
            }

            if (GUI.Button(new Rect(x + ((third + Gap) * 2f), y, third, ButtonHeight), "Clear in memory"))
            {
                _reader.Actions.Jump.RemoveAllBindingOverrides();
                SetLastEvent("Last event: Jump override cleared in memory only");
            }

            GUI.enabled = true;
        }

        private void ToggleBlock(bool isBlocked)
        {
            if (isBlocked)
            {
                _reader.Blockers.Unblock(BlockReason);
            }
            else
            {
                _reader.Blockers.Block(BlockReason);
            }
        }

        private void StartJumpRebind()
        {
            InputAction jump = _reader.Actions.Jump;
            int index = jump.GetBindingIndex(GameInputActions.KeyboardMouseGroup);
            if (_reader.Rebinding.StartRebind(jump, index, "<Keyboard>"))
            {
                SetLastEvent("Last event: rebind of Jump started");
            }
        }

        private void RefreshReadouts()
        {
            string map = "none";
            if (_reader.Actions.Gameplay.enabled)
            {
                map = GameInputActions.GameplayMapName;
            }
            else if (_reader.Actions.UI.enabled)
            {
                map = GameInputActions.UIMapName;
            }

            _mapLine = "Enabled map: " + map;
            _contextLine = "Context stack: " + string.Join(" > ", _reader.Contexts.Contexts);
            _blockedLine = "Blocked by: "
                + (_reader.Blockers.IsBlocked ? string.Join(", ", _reader.Blockers.Reasons) : "nothing");
            _bindingLine = "Jump binding (keyboard): "
                + _reader.Rebinding.GetDisplayString(_reader.Actions.Jump, GameInputActions.KeyboardMouseGroup);
            _bufferLine = "Buffer window " + _demo.JumpBuffer.WindowSeconds.ToString("0.000") + " s | jumps "
                + _jumpCount + " | buffered " + _bufferedCount + " | last wait " + _lastWait.ToString("0.000") + " s";
        }

        private void EnsureStyles()
        {
            if (_labelStyle != null)
            {
                return;
            }

            _labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = false };
            _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold };
            _promptStyle = new GUIStyle(_labelStyle) { fontStyle = FontStyle.Bold };
            _promptStyle.normal.textColor = new Color(1f, 0.9f, 0.2f, 1f);
        }

        private void SetLastEvent(string line)
        {
            _lastEventLine = line;
            _isDirty = true;
        }

        private void OnJumpPressed()
        {
            SetLastEvent("Last event: jump pressed");
        }

        private void OnJumpReleased()
        {
            SetLastEvent("Last event: jump released");
        }

        private void OnDashPressed()
        {
            SetLastEvent("Last event: dash pressed");
        }

        private void OnInteractPressed()
        {
            SetLastEvent("Last event: interact pressed");
        }

        private void OnContextChanged(string previous, string current)
        {
            SetLastEvent("Last event: context " + previous + " > " + current);
        }

        private void OnBlockedChanged(bool isBlocked)
        {
            SetLastEvent(isBlocked ? "Last event: input blocked" : "Last event: input unblocked");
        }

        private void OnRebindCompleted(InputAction action)
        {
            SetLastEvent("Last event: " + action.name + " rebound and saved");
        }

        private void OnRebindCanceled(InputAction action)
        {
            SetLastEvent("Last event: rebind of " + action.name + " canceled");
        }

        private void OnJumped(float waitedSeconds)
        {
            _jumpCount++;
            if (waitedSeconds > 0f)
            {
                _bufferedCount++;
                _lastWait = waitedSeconds;
            }

            SetLastEvent(waitedSeconds > 0f ? "Last event: buffered jump" : "Last event: jump");
        }
    }
}
