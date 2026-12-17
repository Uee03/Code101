using System;
using System.Collections.Generic;
using UnityEngine;

namespace Code101.ProjectSetup
{
    /// <summary>Tiny IMGUI overlay for the demo scene: title, instructions, a status line and buttons.</summary>
    public sealed class ProjectSetupDemoPanel : MonoBehaviour
    {
        private const float PanelWidth = 520f;
        private const float Margin = 16f;

        [SerializeField] private string _title = "Demo";
        [SerializeField] private string[] _instructions = Array.Empty<string>();

        private readonly List<ButtonEntry> _buttons = new();
        private string _status = string.Empty;
        private GUIStyle _titleStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _statusStyle;

        private void OnGUI()
        {
            EnsureStyles();
            Rect area = new(Margin, Margin, PanelWidth, Screen.height - (Margin * 2f));
            GUILayout.BeginArea(area, GUI.skin.box);
            GUILayout.Label(_title, _titleStyle);
            for (int i = 0; i < _instructions.Length; i++)
            {
                GUILayout.Label(_instructions[i], _bodyStyle);
            }

            if (_status.Length > 0)
            {
                GUILayout.Space(6f);
                GUILayout.Label(_status, _statusStyle);
            }

            GUILayout.Space(6f);
            for (int i = 0; i < _buttons.Count; i++)
            {
                if (GUILayout.Button(_buttons[i].Label))
                {
                    _buttons[i].OnClick.Invoke();
                }
            }

            GUILayout.EndArea();
        }

        /// <summary>Sets the title and the instruction lines (2 to 6 short lines read best).</summary>
        /// <param name="title">Demo title.</param>
        /// <param name="instructions">One entry per line.</param>
        public void Configure(string title, string[] instructions)
        {
            _title = title;
            _instructions = instructions;
        }

        /// <summary>Sets the status line. Pass a string that is built only when the value changes.</summary>
        /// <param name="status">Text to show under the instructions.</param>
        public void SetStatus(string status)
        {
            _status = status ?? string.Empty;
        }

        /// <summary>Adds a button that runs <paramref name="onClick"/> when pressed.</summary>
        /// <param name="label">Button text.</param>
        /// <param name="onClick">Callback to run.</param>
        public void AddButton(string label, Action onClick)
        {
            if (onClick == null)
            {
                throw new ArgumentNullException(nameof(onClick));
            }

            _buttons.Add(new ButtonEntry(label, onClick));
        }

        private void EnsureStyles()
        {
            if (_titleStyle != null)
            {
                return;
            }

            _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, wordWrap = true };
            _bodyStyle = new GUIStyle(GUI.skin.label) { wordWrap = true };
            _statusStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, wordWrap = true };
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
