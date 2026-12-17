using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Code101.Tweening
{
    /// <summary>Tiny IMGUI overlay for the demo scene: a title, a few instruction lines, a status line and buttons.</summary>
    public sealed class TweenDemoPanel : MonoBehaviour
    {
        private const float PanelWidth = 360f;
        private const float Margin = 12f;

        [SerializeField] private string _title = "Tweening demo";
        [SerializeField] private string[] _lines = Array.Empty<string>();
        [SerializeField] private List<DemoButton> _buttons = new();

        private string _status = string.Empty;
        private GUIStyle _boxStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _lineStyle;
        private GUIStyle _buttonStyle;

        /// <summary>One line under the instructions; set it when something changes, not every frame.</summary>
        public string Status
        {
            get { return _status; }
            set { _status = value ?? string.Empty; }
        }

        private void OnGUI()
        {
            EnsureStyles();
            GUILayout.BeginArea(new Rect(Margin, Margin, PanelWidth, Screen.height - 2f * Margin));
            GUILayout.BeginVertical(_boxStyle);
            GUILayout.Label(_title, _titleStyle);
            for (int i = 0; i < _lines.Length; i++)
            {
                GUILayout.Label(_lines[i], _lineStyle);
            }

            if (_status.Length > 0)
            {
                GUILayout.Label(_status, _lineStyle);
            }

            for (int i = 0; i < _buttons.Count; i++)
            {
                if (GUILayout.Button(_buttons[i].Label, _buttonStyle))
                {
                    _buttons[i].Clicked.Invoke();
                }
            }

            GUILayout.EndVertical();
            GUILayout.EndArea();
        }

        /// <summary>Sets the title and the instruction lines (about 2 to 6).</summary>
        public void Configure(string title, string[] lines)
        {
            _title = title ?? string.Empty;
            _lines = lines ?? Array.Empty<string>();
        }

        /// <summary>Adds a button and returns the event it raises, so the caller can add listeners.</summary>
        public UnityEvent AddButton(string label)
        {
            DemoButton button = new(label);
            _buttons.Add(button);
            return button.Clicked;
        }

        private void EnsureStyles()
        {
            if (_boxStyle != null)
            {
                return;
            }

            _boxStyle = new GUIStyle(GUI.skin.box);
            _boxStyle.padding = new RectOffset(10, 10, 8, 8);
            _titleStyle = new GUIStyle(GUI.skin.label);
            _titleStyle.fontStyle = FontStyle.Bold;
            _titleStyle.fontSize = 16;
            _lineStyle = new GUIStyle(GUI.skin.label);
            _lineStyle.wordWrap = true;
            _lineStyle.fontSize = 12;
            _buttonStyle = new GUIStyle(GUI.skin.button);
            _buttonStyle.fontSize = 13;
        }

        [Serializable]
        private sealed class DemoButton
        {
            [SerializeField] private string _label;
            [SerializeField] private UnityEvent _clicked = new();

            public DemoButton(string label)
            {
                _label = label;
            }

            public string Label
            {
                get { return _label; }
            }

            public UnityEvent Clicked
            {
                get { return _clicked; }
            }
        }
    }
}
