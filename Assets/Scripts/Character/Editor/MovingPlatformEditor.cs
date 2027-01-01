using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectSplit.Character.Editor
{
    // Inspector for MovingPlatform with warnings for setups that cannot work,
    // and handles in the Scene view to move the points of the path.
    [CustomEditor(typeof(MovingPlatform))]
    public class MovingPlatformEditor : UnityEditor.Editor
    {
        private const float HandleSize = 0.12f;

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
            var platform = (MovingPlatform)target;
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
                    Add(warnings, "A mesh collider must be convex, otherwise the platform cannot push characters out of its way. Use a box collider.");
                }
            }

            if (serializedObject.FindProperty("points").arraySize == 0)
            {
                Add(warnings, "The path has no points, so the platform does not move.");
            }

            WarnAboutSpeed(warnings, platform);
        }

        private static void WarnAboutSpeed(VisualElement warnings, MovingPlatform platform)
        {
            bool fast = platform.Speed > platform.GripSpeed;

            if (fast && !platform.IsStoppable)
            {
                Add(warnings, "The platform is faster than the grip speed and cannot be stopped, so nobody can ever stand on it. Turn on Stoppable or lower the speed.");
            }

            if (fast && platform.PauseAtPoints > 0f)
            {
                Add(warnings, "The platform pauses at the points of the path, and a pause below the grip speed lets characters board without stopping it. Set the pause to 0.");
            }

            if (fast && platform.GetComponentInChildren<FastPlatformTrail>() == null)
            {
                Add(warnings, "The platform is faster than the grip speed and has no Fast Platform Trail, so nothing tells the player that it is too fast to board.");
            }

            if (platform.IsStoppable && platform.Visual == null)
            {
                Add(warnings, "The look is missing, so the platform shows no colors and no warning. Use a child object with a renderer and no collider.");
            }

            if (platform.IsStoppable && !fast)
            {
                Add(warnings, "The platform is not faster than the grip speed, so it can always be boarded and stopping it is optional.");
            }
        }

        private static void Add(VisualElement warnings, string message)
        {
            warnings.Add(new HelpBox(message, HelpBoxMessageType.Warning));
        }

        // A handle for each point of the path. Moving it changes the serialized value, so Undo and prefabs work.
        private void OnSceneGUI()
        {
            var platform = (MovingPlatform)target;
            serializedObject.Update();
            SerializedProperty points = serializedObject.FindProperty("points");
            Vector3 origin = platform.PathOrigin;

            for (int i = 0; i < points.arraySize; i++)
            {
                SerializedProperty point = points.GetArrayElementAtIndex(i);
                Vector3 world = origin + (Vector3)point.vector2Value;

                EditorGUI.BeginChangeCheck();
                Vector3 moved = Handles.FreeMoveHandle(world, HandleUtility.GetHandleSize(world) * HandleSize, Vector3.zero, Handles.SphereHandleCap);
                Handles.Label(world + Vector3.up * HandleUtility.GetHandleSize(world) * 0.3f, (i + 1).ToString());

                if (EditorGUI.EndChangeCheck())
                {
                    point.vector2Value = (Vector2)(moved - origin);
                    serializedObject.ApplyModifiedProperties();
                }
            }
        }
    }
}
