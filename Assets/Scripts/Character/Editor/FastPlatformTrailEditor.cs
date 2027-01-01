using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace ProjectSplit.Character.Editor
{
    // Inspector for FastPlatformTrail with a warning for each missing reference.
    [CustomEditor(typeof(FastPlatformTrail))]
    public class FastPlatformTrailEditor : UnityEditor.Editor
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

            if (serializedObject.FindProperty("platform").objectReferenceValue == null)
            {
                warnings.Add(new HelpBox("The platform is missing, so the trail never shows. Assign the Moving Platform to watch.", HelpBoxMessageType.Warning));
            }

            var trail = serializedObject.FindProperty("trail").objectReferenceValue as UnityEngine.TrailRenderer;
            if (trail == null)
            {
                warnings.Add(new HelpBox("The trail renderer is missing, so the trail never shows. Assign a Trail Renderer on a child of the platform.", HelpBoxMessageType.Warning));
            }
            else if (trail.sharedMaterial == null)
            {
                warnings.Add(new HelpBox("The trail renderer has no material, so the trail is drawn in a default color. Assign a material with a cold color.", HelpBoxMessageType.Warning));
            }
        }
    }
}
