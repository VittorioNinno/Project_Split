using UnityEditor;
using UnityEngine.UIElements;

namespace ProjectSplit.Character.Editor
{
    // Inspector for PersonalityRoster with a warning when the list is empty or has a gap.
    [CustomEditor(typeof(PersonalityRoster))]
    public class PersonalityRosterEditor : ReferenceCheckEditor
    {
        protected override (string fieldName, string message)[] RequiredReferences => new (string, string)[0];

        protected override void AddExtraWarnings(VisualElement warnings)
        {
            SerializedProperty list = serializedObject.FindProperty("unlockedAtStart");

            if (list.arraySize == 0)
            {
                warnings.Add(new HelpBox("No personality is unlocked at the start: the player has nobody to play.", HelpBoxMessageType.Warning));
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
