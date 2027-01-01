using UnityEditor;
using UnityEngine;

namespace ProjectSplit.Character.Editor
{
    // Draws the path of a moving platform in the Scene view, with the platform outline at each point.
    public static class MovingPlatformGizmos
    {
        private static Color PathColor => new Color(0.3f, 0.9f, 1f);
        private static Color OutlineColor => new Color(0.3f, 0.9f, 1f, 0.35f);

        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
        private static void DrawPath(MovingPlatform platform, GizmoType gizmoType)
        {
            bool selected = (gizmoType & GizmoType.Selected) != 0;
            Vector3 origin = platform.PathOrigin;
            Vector3 previous = origin;

            Gizmos.color = PathColor;
            foreach (Vector2 point in platform.Points)
            {
                Vector3 world = origin + (Vector3)point;
                Gizmos.DrawLine(previous, world);
                previous = world;
            }

            if (platform.Mode == MovingPlatform.PathMode.Loop && platform.Points.Count > 0)
            {
                Gizmos.DrawLine(previous, origin);
            }

            if (selected)
            {
                DrawOutlines(platform, origin);
            }
        }

        private static void DrawOutlines(MovingPlatform platform, Vector3 origin)
        {
            Collider collider = platform.GetComponentInChildren<Collider>();
            if (collider == null)
            {
                return;
            }

            Bounds bounds = collider.bounds;
            Vector3 shift = bounds.center - platform.transform.position;

            Gizmos.color = OutlineColor;
            Gizmos.DrawWireCube(origin + shift, bounds.size);

            foreach (Vector2 point in platform.Points)
            {
                Gizmos.DrawWireCube(origin + (Vector3)point + shift, bounds.size);
            }
        }
    }
}
