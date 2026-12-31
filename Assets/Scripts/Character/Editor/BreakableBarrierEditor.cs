using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace ProjectSplit.Character.Editor
{
    // Inspector for BreakableBarrier with warnings about the respawn list.
    [CustomEditor(typeof(BreakableBarrier))]
    public class BreakableBarrierEditor : UnityEditor.Editor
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
            SerializedProperty list = serializedObject.FindProperty("respawns");

            if (list.arraySize == 0)
            {
                warnings.Add(new HelpBox("No respawn is assigned: once broken, the barrier never comes back.", HelpBoxMessageType.Warning));
                return;
            }

            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == null)
                {
                    warnings.Add(new HelpBox("A respawn in the list is empty.", HelpBoxMessageType.Warning));
                    return;
                }
            }
        }
    }
}
