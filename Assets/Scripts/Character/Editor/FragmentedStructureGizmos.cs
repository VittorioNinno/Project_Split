using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ProjectSplit.Character.Editor
{
    // Draws the whole shape of a fragmented structure in the Scene view, and where each piece goes in the chaos.
    public static class FragmentedStructureGizmos
    {
        private static Color ShapeColor => new Color(0.4f, 0.85f, 1f, 0.9f);
        private static Color ScatterColor => new Color(0.4f, 0.85f, 1f, 0.3f);

        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
        private static void Draw(FragmentedStructure structure, GizmoType gizmoType)
        {
            var boxes = new List<(Vector3 center, Quaternion rotation, Vector3 size)>();
            structure.GetOrderedBoxes(boxes);
            Matrix4x4 previous = Gizmos.matrix;

            Gizmos.color = ShapeColor;
            foreach ((Vector3 center, Quaternion rotation, Vector3 size) box in boxes)
            {
                Gizmos.matrix = structure.transform.localToWorldMatrix * Matrix4x4.TRS(box.center, box.rotation, Vector3.one);
                Gizmos.DrawWireCube(Vector3.zero, box.size);
            }

            Gizmos.matrix = structure.transform.localToWorldMatrix;

            if ((gizmoType & GizmoType.Selected) != 0)
            {
                Gizmos.color = ScatterColor;
                foreach (FragmentPiece fragment in structure.Pieces)
                {
                    Gizmos.DrawLine(fragment.orderedPosition, fragment.scatteredPosition);
                    Gizmos.DrawWireSphere(fragment.scatteredPosition, 0.15f);
                }
            }

            Gizmos.matrix = previous;
        }
    }
}
