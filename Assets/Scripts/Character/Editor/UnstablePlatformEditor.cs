using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectSplit.Character.Editor
{
    // Inspector for UnstablePlatform with warnings for setups that cannot work.
    [CustomEditor(typeof(UnstablePlatform))]
    public class UnstablePlatformEditor : UnityEditor.Editor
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
            var platform = (UnstablePlatform)target;
            Collider collider = platform.GetComponentInChildren<Collider>();

            if (collider == null)
            {
                Add(warnings, "The platform has no collider, so nothing can stand on it.");
            }
            else
            {
                if (collider.isTrigger)
                {
                    Add(warnings, "The collider is a trigger, so characters go through the platform.");
                }

                if (collider is MeshCollider meshCollider && !meshCollider.convex)
                {
                    Add(warnings, "A mesh collider must be convex, otherwise the platform cannot push characters out of its way and Stabilize cannot measure the distance to it. Use a box collider.");
                }
            }

            if (serializedObject.FindProperty("visual").objectReferenceValue == null)
            {
                Add(warnings, "The look is missing, so the platform shows no colors and no warning. Use a child object with a renderer and no collider.");
            }

            WarnAboutTilt(warnings, platform);
        }

        private static void WarnAboutTilt(VisualElement warnings, UnstablePlatform platform)
        {
            if (platform.SlopeReference == null)
            {
                Add(warnings, "The slope reference is missing, so the platform does not tilt. Assign the movement parameters of a personality.");
            }
            else if (platform.Tilt > platform.WalkableSlope)
            {
                Add(warnings, "The tilt is steeper than the steepest slope a character can walk (" + platform.WalkableSlope.ToString("F0") + " degrees). The platform will tilt only up to that slope.");
            }
        }

        private static void Add(VisualElement warnings, string message)
        {
            warnings.Add(new HelpBox(message, HelpBoxMessageType.Warning));
        }
    }
}
