using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Code101.ScriptableObjects
{
    /// <summary>Inspector for <see cref="Int32EventChannel"/>: a value field and a Raise button in Play mode.</summary>
    [CustomEditor(typeof(Int32EventChannel))]
    public sealed class Int32EventChannelEditor : Editor
    {
        private IntegerField _valueField;

        public override VisualElement CreateInspectorGUI()
        {
            VisualElement root = new();
            InspectorElement.FillDefaultInspector(root, serializedObject, this);

            VisualElement playModeControls = new();
            _valueField = new IntegerField("Value to raise");
            Button raiseButton = new(RaiseChannel) { text = "Raise" };
            playModeControls.Add(_valueField);
            playModeControls.Add(raiseButton);

            HelpBox hint = new("Enter Play mode to raise this channel.", HelpBoxMessageType.Info);
            root.Add(playModeControls);
            root.Add(hint);
            PlayModeVisibility.Bind(playModeControls, hint);
            return root;
        }

        private void RaiseChannel()
        {
            ((Int32EventChannel)target).Raise(_valueField.value);
        }
    }
}
