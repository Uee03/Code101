using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Code101.Interfaces.Editor
{
    /// <summary>
    /// Draws an <see cref="InterfaceReference{T}"/> as an object field. The object picker still lists every object;
    /// the interface check happens on assignment: a GameObject is replaced by its first component that implements
    /// the interface, anything else that does not implement it is rejected with a warning.
    /// </summary>
    [CustomPropertyDrawer(typeof(InterfaceReferenceBase), true)]
    public sealed class InterfaceReferenceDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            SerializedObject serializedObject = property.serializedObject;
            string targetPath = property.propertyPath + "." + InterfaceReferenceBase.TargetFieldName;
            Type interfaceType = FindInterfaceType();
            string interfaceName = interfaceType != null ? interfaceType.Name : "the required interface";

            ObjectField field = new(property.displayName);
            field.objectType = typeof(UnityEngine.Object);
            field.allowSceneObjects = true;
            field.AddToClassList(BaseField<UnityEngine.Object>.alignedFieldUssClassName);

            HelpBox warning = new(string.Empty, HelpBoxMessageType.Warning);

            VisualElement root = new();
            root.Add(field);
            root.Add(warning);

            SerializedProperty target = serializedObject.FindProperty(targetPath);
            Refresh(target.objectReferenceValue);

            field.RegisterValueChangedCallback(OnFieldChanged);
            root.TrackPropertyValue(target, changed => Refresh(changed.objectReferenceValue));
            return root;

            void OnFieldChanged(ChangeEvent<UnityEngine.Object> evt)
            {
                UnityEngine.Object candidate = evt.newValue;
                UnityEngine.Object resolved = InterfaceReferenceBase.Resolve(candidate, interfaceType);

                serializedObject.Update();
                SerializedProperty current = serializedObject.FindProperty(targetPath);
                if (candidate != null && resolved == null)
                {
                    field.SetValueWithoutNotify(current.objectReferenceValue);
                    ShowWarning($"{candidate.name} does not implement {interfaceName}. The value was not changed.");
                    return;
                }

                current.objectReferenceValue = resolved;
                serializedObject.ApplyModifiedProperties();
                Refresh(resolved);
            }

            void Refresh(UnityEngine.Object value)
            {
                field.SetValueWithoutNotify(value);
                bool isInvalid = value != null && InterfaceReferenceBase.Resolve(value, interfaceType) == null;
                if (isInvalid)
                {
                    ShowWarning($"{value.name} does not implement {interfaceName}.");
                }
                else
                {
                    warning.style.display = DisplayStyle.None;
                }
            }

            void ShowWarning(string message)
            {
                warning.text = message;
                warning.style.display = DisplayStyle.Flex;
            }
        }

        private Type FindInterfaceType()
        {
            Type fieldType = fieldInfo != null ? fieldInfo.FieldType : null;
            if (fieldType == null)
            {
                return null;
            }

            if (fieldType.IsArray)
            {
                fieldType = fieldType.GetElementType();
            }
            else if (fieldType.IsGenericType && fieldType.GetGenericTypeDefinition() == typeof(List<>))
            {
                fieldType = fieldType.GetGenericArguments()[0];
            }

            if (!typeof(InterfaceReferenceBase).IsAssignableFrom(fieldType) || fieldType.IsAbstract)
            {
                return null;
            }

            InterfaceReferenceBase sample = Activator.CreateInstance(fieldType) as InterfaceReferenceBase;
            return sample != null ? sample.InterfaceType : null;
        }
    }
}
