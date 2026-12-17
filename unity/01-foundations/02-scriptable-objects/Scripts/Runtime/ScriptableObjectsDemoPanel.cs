using System;
using System.Collections.Generic;
using UnityEngine;

namespace Code101.ScriptableObjects
{
    /// <summary>
    /// Tiny IMGUI overlay for the demo scene: a title, instruction lines, a status text and buttons added from code.
    /// IMGUI needs no EventSystem and works with the Input System package.
    /// </summary>
    public sealed class ScriptableObjectsDemoPanel : MonoBehaviour
    {
        private const float PanelWidth = 440f;
        private const float Margin = 10f;

        [SerializeField] private string _title = "Demo";
        [SerializeField] private string[] _instructions = Array.Empty<string>();

        private readonly List<ButtonEntry> _buttons = new();
        private string _status = string.Empty;
        private GUIStyle _titleStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _buttonStyle;

        private void OnGUI()
        {
            EnsureStyles();
            GUILayout.BeginArea(new Rect(Margin, Margin, PanelWidth, Screen.height - (2f * Margin)), GUI.skin.box);
            GUILayout.Label(_title, _titleStyle);
            for (int i = 0; i < _instructions.Length; i++)
            {
                GUILayout.Label(_instructions[i], _bodyStyle);
            }

            GUILayout.Space(6f);
            for (int i = 0; i < _buttons.Count; i++)
            {
                if (GUILayout.Button(_buttons[i].Label, _buttonStyle))
                {
                    _buttons[i].OnClick();
                }
            }

            GUILayout.Space(6f);
            GUILayout.Label(_status, _bodyStyle);
            GUILayout.EndArea();
        }

        /// <summary>Adds a button below the instructions. Call from Start, not per frame.</summary>
        public void AddButton(string label, Action onClick)
        {
            _buttons.Add(new ButtonEntry(label, onClick));
        }

        /// <summary>Replaces the status text. Build the string when something changes, not every frame.</summary>
        public void SetStatus(string status)
        {
            _status = status;
        }

        private void EnsureStyles()
        {
            if (_titleStyle != null)
            {
                return;
            }

            _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
            _bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
            _buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 14 };
        }

        private sealed class ButtonEntry
        {
            public readonly string Label;
            public readonly Action OnClick;

            public ButtonEntry(string label, Action onClick)
            {
                Label = label;
                OnClick = onClick;
            }
        }
    }
}
