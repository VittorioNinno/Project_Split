using UnityEditor;
using UnityEngine;

namespace ProjectSplit.CameraRig.Editor
{
    // Draws the area of every camera zone in the Scene view, with its name and distance.
    public static class CameraZoneGizmos
    {
        private static Color FillColor => new Color(0.2f, 0.7f, 1f, 0.08f);
        private static Color SelectedFillColor => new Color(0.2f, 0.7f, 1f, 0.2f);
        private static Color OutlineColor => new Color(0.2f, 0.7f, 1f, 0.9f);

        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected | GizmoType.Pickable)]
        private static void Draw(CameraZone zone, GizmoType gizmoType)
        {
            bool selected = (gizmoType & GizmoType.Selected) != 0;
            Rect area = zone.Area;
            float depth = zone.transform.position.z;
            var middle = new Vector3(area.center.x, area.center.y, depth);
            var size = new Vector3(area.width, area.height, 0.1f);

            Gizmos.color = selected ? SelectedFillColor : FillColor;
            Gizmos.DrawCube(middle, size);
            Gizmos.color = OutlineColor;
            Gizmos.DrawWireCube(middle, size);

            ZoneSettings settings = zone.Settings;
            string label = zone.name + "\ndistance " + settings.Distance.ToString("0.#");
            Handles.Label(new Vector3(area.xMin, area.yMax, depth), label);
        }
    }
}
