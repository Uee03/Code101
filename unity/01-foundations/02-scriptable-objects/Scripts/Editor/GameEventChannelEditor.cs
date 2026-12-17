using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Code101.ScriptableObjects
{
    /// <summary>Inspector for <see cref="GameEventChannel"/>; the Raise button shows only in Play mode.</summary>
    [CustomEditor(typeof(GameEventChannel))]
    public sealed class GameEventChannelEditor : Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            VisualElement root = new();
            InspectorElement.FillDefaultInspector(root, serializedObject, this);

            Button raiseButton = new(RaiseChannel) { text = "Raise" };
            HelpBox hint = new("Enter Play mode to raise this channel.", HelpBoxMessageType.Info);
            root.Add(raiseButton);
            root.Add(hint);
            PlayModeVisibility.Bind(raiseButton, hint);
            return root;
        }

        private void RaiseChannel()
        {
            ((GameEventChannel)target).Raise();
        }
    }
}
