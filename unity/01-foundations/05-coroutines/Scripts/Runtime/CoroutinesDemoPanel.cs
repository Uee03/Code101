using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Code101.Coroutines
{
    /// <summary>
    /// A small IMGUI overlay for the demo scene: a title, a few instruction lines, optional buttons registered from
    /// code with <see cref="AddButton(string, Action)"/>, and the current <c>Time.timeScale</c>.
    /// </summary>
    public sealed class CoroutinesDemoPanel : MonoBehaviour
    {
        private const float PanelWidth = 400f;
        private const float PanelMaxHeight = 560f;
        private const float ButtonHeight = 28f;

        [SerializeField] private string _title = "Coroutines demo";
        [SerializeField] private string[] _lines = Array.Empty<string>();
        [SerializeField] private bool _showTimeScale = true;

        private readonly List<ButtonEntry> _buttons = new();
        private GUIStyle _titleStyle;
        private GUIStyle _lineStyle;
        private GUILayoutOption[] _buttonOptions;
        private string _timeScaleText = string.Empty;
        private float _shownTimeScale;

        private void OnGUI()
        {
            EnsureStyles();
            float height = Mathf.Min(PanelMaxHeight, Screen.height - 20f);
            GUILayout.BeginArea(new Rect(10f, 10f, PanelWidth, height), GUI.skin.box);
            GUILayout.Label(_title, _titleStyle);
            for (int i = 0; i < _lines.Length; i++)
            {
                GUILayout.Label(_lines[i], _lineStyle);
            }

            if (_showTimeScale)
            {
                RefreshTimeScaleText();
                GUILayout.Label(_timeScaleText, _titleStyle);
            }

            for (int i = 0; i < _buttons.Count; i++)
            {
                ButtonEntry entry = _buttons[i];
                if (GUILayout.Button(entry.Label(), _buttonOptions))
                {
                    entry.OnClick();
                }
            }

            GUILayout.EndArea();
        }

        /// <summary>Adds a button with a fixed label.</summary>
        public void AddButton(string label, Action onClick)
        {
            AddButton(() => label, onClick);
        }

        /// <summary>Adds a button whose label is read every frame, for toggles. Return cached strings.</summary>
        public void AddButton(Func<string> label, Action onClick)
        {
            _buttons.Add(new ButtonEntry(label, onClick));
        }

        // GUI.skin can only be read inside OnGUI, so the styles are created lazily here.
        private void EnsureStyles()
        {
            if (_titleStyle != null)
            {
                return;
            }

            _titleStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, wordWrap = true };
            _lineStyle = new GUIStyle(GUI.skin.label) { wordWrap = true };
            _buttonOptions = new[] { GUILayout.Height(ButtonHeight) };
        }

        private void RefreshTimeScaleText()
        {
            float scale = Time.timeScale;
            if (_timeScaleText.Length > 0 && Mathf.Approximately(scale, _shownTimeScale))
            {
                return;
            }

            _shownTimeScale = scale;
            _timeScaleText = string.Concat("Time.timeScale = ", scale.ToString("0.##", CultureInfo.InvariantCulture));
        }

        private sealed class ButtonEntry
        {
            public readonly Func<string> Label;
            public readonly Action OnClick;

            public ButtonEntry(Func<string> label, Action onClick)
            {
                Label = label;
                OnClick = onClick;
            }
        }
    }
}
