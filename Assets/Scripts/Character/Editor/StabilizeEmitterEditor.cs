using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectSplit.Character.Editor
{
    // Inspector for StabilizeEmitter with warnings for missing references.
    [CustomEditor(typeof(StabilizeEmitter))]
    public class StabilizeEmitterEditor : UnityEditor.Editor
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

            if (serializedObject.FindProperty("abilities").objectReferenceValue == null)
            {
                Add(warnings, "The abilities of the character are missing, so the component is disabled when the game starts.");
            }

            var wave = serializedObject.FindProperty("wave").objectReferenceValue as StabilizeWave;
            if (wave == null)
            {
                Add(warnings, "The wave is missing, so using the ability shows no ring.");
            }
            else if (wave.GetComponent<LineRenderer>().sharedMaterial == null)
            {
                Add(warnings, "The line renderer of the wave has no material, so the ring is not drawn correctly.");
            }
        }

        private static void Add(VisualElement warnings, string message)
        {
            warnings.Add(new HelpBox(message, HelpBoxMessageType.Warning));
        }
    }
}
