using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectSplit.Character.Editor
{
    // Inspector for CharacterInput: the default fields plus a warning for a missing actions asset.
    [CustomEditor(typeof(CharacterInput))]
    public class CharacterInputEditor : UnityEditor.Editor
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

            if (serializedObject.FindProperty("actionsAsset").objectReferenceValue == null)
            {
                warnings.Add(new HelpBox("Assign an input actions asset. The component is disabled without it.", HelpBoxMessageType.Error));
            }
        }
    }
}
