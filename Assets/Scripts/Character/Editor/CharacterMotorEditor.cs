using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectSplit.Character.Editor
{
    // Inspector for CharacterMotor: the default fields plus warnings for missing references.
    [CustomEditor(typeof(CharacterMotor))]
    public class CharacterMotorEditor : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            var warnings = new VisualElement();
            root.Add(warnings);
            InspectorElement.FillDefaultInspector(root, serializedObject, this);

            Refresh(warnings);
            root.TrackSerializedObjectValue(serializedObject, _ => Refresh(warnings));
            return root;
        }

        private void Refresh(VisualElement warnings)
        {
            warnings.Clear();

            if (serializedObject.FindProperty("input").objectReferenceValue == null)
            {
                warnings.Add(new HelpBox("Assign the Character Input component. The motor is disabled without it.", HelpBoxMessageType.Error));
            }

            if (serializedObject.FindProperty("parameters").objectReferenceValue == null)
            {
                warnings.Add(new HelpBox("Assign a Movement Params asset. The motor is disabled without it.", HelpBoxMessageType.Error));
            }
        }
    }
}
