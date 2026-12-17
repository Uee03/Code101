using System;
using System.Collections.Generic;
using UnityEngine;

namespace Code101.Interfaces
{
    /// <summary>
    /// Tiny IMGUI overlay for the demo scene: a title, a few instruction lines, one live line per
    /// <see cref="IHealth"/> and buttons that other scripts register with <see cref="AddButton"/>.
    /// </summary>
    public sealed class InterfacesDemoPanel : MonoBehaviour
    {
        private const float PanelWidth = 340f;
        private const float Margin = 10f;
        private const int FontSize = 14;

        [SerializeField] private string _title = "Interfaces demo";
        [SerializeField] private string[] _lines;
        [SerializeField] private List<HealthRow> _rows = new();

        private readonly List<ButtonEntry> _buttons = new();
        private GUIStyle _boxStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _buttonStyle;

        private void OnEnable()
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                _rows[i].Bind();
            }
        }

        private void OnDisable()
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                _rows[i].Unbind();
            }
        }

        private void OnGUI()
        {
            EnsureStyles();
            GUILayout.BeginArea(new Rect(Margin, Margin, PanelWidth, Screen.height - 2f * Margin));
            GUILayout.BeginVertical(_boxStyle);
            GUILayout.Label(_title, _titleStyle);

            if (_lines != null)
            {
                for (int i = 0; i < _lines.Length; i++)
                {
                    GUILayout.Label(_lines[i], _bodyStyle);
                }
            }

            GUILayout.Space(6f);
            for (int i = 0; i < _rows.Count; i++)
            {
                GUILayout.Label(_rows[i].Text, _titleStyle);
            }

            GUILayout.Space(6f);
            for (int i = 0; i < _buttons.Count; i++)
            {
                if (GUILayout.Button(_buttons[i].Label, _buttonStyle))
                {
                    _buttons[i].OnClick();
                }
            }

            GUILayout.EndVertical();
            GUILayout.EndArea();
        }

        /// <summary>Adds a button below the health lines. Call it once, for example from Start.</summary>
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
            if (_boxStyle != null)
            {
                return;
            }

            _boxStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(12, 12, 10, 12),
                alignment = TextAnchor.UpperLeft
            };
            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = FontSize + 2,
                fontStyle = FontStyle.Bold,
                wordWrap = true
            };
            _bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = FontSize,
                wordWrap = true
            };
            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = FontSize,
                fixedHeight = 30f
            };
        }

        private sealed class ButtonEntry
        {
            public ButtonEntry(string label, Action onClick)
            {
                Label = label;
                OnClick = onClick;
            }

            public string Label { get; }

            public Action OnClick { get; }
        }

        [Serializable]
        private sealed class HealthRow
        {
            [SerializeField] private string _label;
            [SerializeField] private InterfaceReference<IHealth> _health;

            private IHealth _subscribed;
            private string _text = string.Empty;

            public string Text => _text;

            public void Bind()
            {
                if (_health != null && _health.TryGetValue(out IHealth health))
                {
                    _subscribed = health;
                    _subscribed.Changed += Refresh;
                    Refresh();
                }
            }

            public void Unbind()
            {
                if (!UnityNullCheck.IsNull(_subscribed))
                {
                    _subscribed.Changed -= Refresh;
                }

                _subscribed = null;
            }

            // Rebuilt only when the health changes, not every frame.
            private void Refresh()
            {
                _text = _subscribed.IsDead
                    ? $"{_label}: dead"
                    : $"{_label}: {_subscribed.Current:0.#} / {_subscribed.Max:0.#}";
            }
        }
    }
}
