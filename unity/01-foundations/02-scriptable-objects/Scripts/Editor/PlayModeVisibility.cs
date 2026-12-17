using UnityEditor;
using UnityEngine.UIElements;

namespace Code101.ScriptableObjects
{
    /// <summary>
    /// Keeps a play-mode-only element visible only while the Editor is in Play mode, and an edit-mode hint
    /// visible only otherwise. Subscribes while the element is attached to a panel so nothing leaks.
    /// </summary>
    internal sealed class PlayModeVisibility
    {
        private readonly VisualElement _playModeOnly;
        private readonly VisualElement _editModeOnly;

        private PlayModeVisibility(VisualElement playModeOnly, VisualElement editModeOnly)
        {
            _playModeOnly = playModeOnly;
            _editModeOnly = editModeOnly;
        }

        public static void Bind(VisualElement playModeOnly, VisualElement editModeOnly)
        {
            PlayModeVisibility binding = new(playModeOnly, editModeOnly);
            playModeOnly.RegisterCallback<AttachToPanelEvent>(binding.OnAttached);
            playModeOnly.RegisterCallback<DetachFromPanelEvent>(binding.OnDetached);
            binding.Apply(EditorApplication.isPlaying);
        }

        private void OnAttached(AttachToPanelEvent evt)
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            Apply(EditorApplication.isPlaying);
        }

        private void OnDetached(DetachFromPanelEvent evt)
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        }

        private void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            Apply(state == PlayModeStateChange.EnteredPlayMode);
        }

        private void Apply(bool isPlaying)
        {
            _playModeOnly.style.display = isPlaying ? DisplayStyle.Flex : DisplayStyle.None;
            _editModeOnly.style.display = isPlaying ? DisplayStyle.None : DisplayStyle.Flex;
        }
    }
}
