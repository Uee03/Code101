using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Code101.Serialization.Editor
{
    /// <summary>
    /// Inspector for <see cref="AbilityLoadout"/>: the default fields plus an "Add Ability" menu that lists every
    /// concrete <see cref="IAbility"/> found by <see cref="TypeCache"/>.
    /// </summary>
    [CustomEditor(typeof(AbilityLoadout))]
    public sealed class AbilityLoadoutEditor : UnityEditor.Editor
    {
        // Must match the private field name in AbilityLoadout; renaming the field means renaming this string.
        private const string AbilitiesProperty = "_abilities";

        private Button _addButton;

        public override VisualElement CreateInspectorGUI()
        {
            VisualElement root = new();
            InspectorElement.FillDefaultInspector(root, serializedObject, this);

            _addButton = new Button { text = "Add Ability..." };
            _addButton.clicked += ShowAbilityMenu;
            root.Add(_addButton);
            return root;
        }

        private void ShowAbilityMenu()
        {
            GenericMenu menu = new();
            foreach (Type type in FindAbilityTypes())
            {
                menu.AddItem(new GUIContent(ObjectNames.NicifyVariableName(type.Name)), false, () => AddAbility(type));
            }

            menu.DropDown(_addButton.worldBound);
        }

        private void AddAbility(Type type)
        {
            serializedObject.Update();
            SerializedProperty list = serializedObject.FindProperty(AbilitiesProperty);
            int index = list.arraySize;
            list.InsertArrayElementAtIndex(index);

            // Assign a fresh instance: the inserted element can otherwise point at the previous element's object.
            SerializedProperty element = list.GetArrayElementAtIndex(index);
            element.managedReferenceValue = Activator.CreateInstance(type);
            serializedObject.ApplyModifiedProperties();
        }

        private static List<Type> FindAbilityTypes()
        {
            List<Type> result = new();
            foreach (Type type in TypeCache.GetTypesDerivedFrom<IAbility>())
            {
                bool isUsable = !type.IsAbstract
                    && !type.IsInterface
                    && !type.IsValueType
                    && !type.IsGenericTypeDefinition
                    && type.IsSerializable
                    && !typeof(UnityEngine.Object).IsAssignableFrom(type)
                    && type.GetConstructor(Type.EmptyTypes) != null;
                if (isUsable)
                {
                    result.Add(type);
                }
            }

            result.Sort((Type a, Type b) => string.Compare(a.Name, b.Name, StringComparison.Ordinal));
            return result;
        }
    }
}
