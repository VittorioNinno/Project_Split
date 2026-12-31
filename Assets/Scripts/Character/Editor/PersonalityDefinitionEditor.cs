using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectSplit.Character.Editor
{
    // Inspector for PersonalityDefinition: groups of fields and a warning when the movement is missing.
    [CustomEditor(typeof(PersonalityDefinition))]
    public class PersonalityDefinitionEditor : ReferenceCheckEditor
    {
        protected override (string fieldName, string message)[] RequiredReferences => new[]
        {
            ("movementParams", "Assign a Movement Params asset. A body cannot use this personality without it.")
        };

        protected override void AddExtraWarnings(VisualElement warnings)
        {
            SerializedProperty list = serializedObject.FindProperty(nameof(PersonalityDefinition.abilities));
            var kinds = new HashSet<System.Type>();

            for (int i = 0; i < list.arraySize; i++)
            {
                Object ability = list.GetArrayElementAtIndex(i).objectReferenceValue;

                if (ability == null)
                {
                    warnings.Add(new HelpBox("An ability in the list is empty.", HelpBoxMessageType.Warning));
                }
                else if (!kinds.Add(ability.GetType()))
                {
                    warnings.Add(new HelpBox("Two abilities of the same kind are listed. Only the first one is used.", HelpBoxMessageType.Warning));
                }
            }
        }
    }
}
