using ProjectSplit.Character.Editor;
using UnityEditor;
using UnityEngine.UIElements;

namespace ProjectSplit.CameraRig.Editor
{
    // Inspector for SideCameraBody: the default fields plus warnings for missing references.
    [CustomEditor(typeof(SideCameraBody))]
    public class SideCameraBodyEditor : ReferenceCheckEditor
    {
        protected override (string fieldName, string message)[] RequiredReferences => new[]
        {
            ("subject", "Assign the Side Camera Subject of the character. The camera does not move without it."),
            ("profile", "Assign a Side Camera Profile asset. The camera does not move without it.")
        };

        protected override void AddExtraWarnings(VisualElement warnings)
        {
            SerializedProperty list = serializedObject.FindProperty("zones");

            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == null)
                {
                    warnings.Add(new HelpBox("A zone in the list is empty.", HelpBoxMessageType.Warning));
                    return;
                }
            }
        }
    }
}
