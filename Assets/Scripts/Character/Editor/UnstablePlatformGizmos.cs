using UnityEditor;
using UnityEngine;

namespace ProjectSplit.Character.Editor
{
    // Draws the ordered position of an unstable platform and the area in which it sways.
    public static class UnstablePlatformGizmos
    {
        private static Color OrderedColor => new Color(0.3f, 0.9f, 0.4f);
        private static Color SwayColor => new Color(1f, 0.55f, 0.15f, 0.5f);

        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
        private static void Draw(UnstablePlatform platform, GizmoType gizmoType)
        {
            Collider collider = platform.GetComponentInChildren<Collider>();
            if (collider == null)
            {
                return;
            }

            Bounds bounds = collider.bounds;
            Vector3 shift = bounds.center - platform.transform.position;
            Vector3 ordered = platform.OrderedPosition + shift;

            Gizmos.color = OrderedColor;
            Gizmos.DrawWireCube(ordered, bounds.size);

            if ((gizmoType & GizmoType.Selected) != 0)
            {
                Gizmos.color = SwayColor;
                Gizmos.DrawWireCube(ordered, bounds.size + new Vector3(platform.Amplitude * 2f, platform.Amplitude * 2f, 0f));
            }
        }
    }
}
