using UnityEditor;
using UnityEngine.UIElements;

namespace ProjectSplit.Character.Editor
{
    // Inspector for PersonalitySwitcher with warnings for missing references and an empty list.
    [CustomEditor(typeof(PersonalitySwitcher))]
    public class PersonalitySwitcherEditor : ReferenceCheckEditor
    {
        protected override (string fieldName, string message)[] RequiredReferences => new[]
        {
            ("input", "Assign the Character Input component. The switcher is disabled without it."),
            ("body", "Assign the Personality Body component. The switcher is disabled without it.")
        };

        protected override void AddExtraWarnings(VisualElement warnings)
        {
            SerializedProperty list = serializedObject.FindProperty("personalities");

            if (list.arraySize == 0)
            {
                warnings.Add(new HelpBox("Add at least one personality. Switching does nothing while the list is empty.", HelpBoxMessageType.Warning));
                return;
            }

            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == null)
                {
                    warnings.Add(new HelpBox("A personality in the list is empty.", HelpBoxMessageType.Warning));
                    return;
                }
            }
        }
    }
}
