using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ProjectSplit.Character.Editor
{
    // The actions of the inspector of a fragmented structure, with Undo. They work through serialized properties,
    // so they also work on prefab instances.
    public static class FragmentedStructureTools
    {
        private const float PoseTolerance = 1e-3f;

        // How far along Z the scenery is looked for around a structure, in units.
        private const float ObstacleDepth = 150f;

        // Stores the current arrangement of the children as the whole structure and generates the scatter from the seed.
        // Returns false when some piece does not fit within the depth limits.
        public static bool GenerateScatter(FragmentedStructure structure)
        {
            List<FragmentPiece> found = CollectChildPieces(structure);
            foreach (FragmentPiece fragment in found)
            {
                fragment.orderedPosition = fragment.piece.localPosition;
                fragment.orderedRotation = fragment.piece.localRotation;
            }

            bool fits = FragmentScatter.Generate(found, structure.Scatter, structure.Floating, BuildSurroundings(structure, found));
            Write(structure, found);
            return fits;
        }

        // The scenery and the camera around the structure, as the scatter needs them.
        public static ScatterSurroundings BuildSurroundings(FragmentedStructure structure, IEnumerable<FragmentPiece> pieces)
        {
            var list = new List<FragmentPiece>(pieces);
            Bounds shape = default;
            bool any = false;

            foreach (FragmentPiece fragment in list)
            {
                if (fragment.TryGetOrderedBox(out Vector3 center, out Quaternion rotation, out Vector3 size))
                {
                    Bounds box = FragmentScatter.BoundsAt(center, rotation, Vector3.zero, size);
                    if (any)
                    {
                        shape.Encapsulate(box);
                    }
                    else
                    {
                        shape = box;
                        any = true;
                    }
                }
            }

            var surroundings = new ScatterSurroundings
            {
                obstacles = CollectObstacles(structure, list),
                cameraDistance = FindCameraDistance(structure, list),
            };

            if (any)
            {
                surroundings.frame = FragmentedStructureCamera.FindFrame(structure.transform.TransformPoint(shape.center), shape.center);
            }

            return surroundings;
        }

        // The boxes of the colliders around the structure that the scattered pieces must stay clear of, relative to the structure.
        public static List<Bounds> CollectObstacles(FragmentedStructure structure, IEnumerable<FragmentPiece> pieces)
        {
            var obstacles = new List<Bounds>();
            Transform origin = structure.transform;
            Bounds region = default;
            bool any = false;

            foreach (FragmentPiece fragment in pieces)
            {
                if (fragment.TryGetOrderedBox(out Vector3 center, out Quaternion rotation, out Vector3 size))
                {
                    Bounds box = FragmentScatter.BoundsAt(center, rotation, Vector3.zero, size);
                    if (any)
                    {
                        region.Encapsulate(box);
                    }
                    else
                    {
                        region = box;
                        any = true;
                    }
                }
            }

            if (!any)
            {
                return obstacles;
            }

            float reach = Mathf.Max(structure.Scatter.spread.x, structure.Scatter.spread.y) + region.size.magnitude;
            region.Expand(new Vector3(reach * 2f, reach * 2f, ObstacleDepth * 2f));
            Vector3 worldCenter = origin.TransformPoint(region.center);

            Physics.SyncTransforms();
            foreach (Collider collider in Physics.OverlapBox(worldCenter, region.extents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!collider.transform.IsChildOf(origin))
                {
                    obstacles.Add(ToLocal(origin, collider.bounds));
                }
            }

            return obstacles;
        }

        // The nearest distance of the camera from the play plane around the structure, with the zones of the scene.
        public static float FindCameraDistance(FragmentedStructure structure, IEnumerable<FragmentPiece> pieces)
        {
            Rect area = default;
            bool any = false;

            foreach (FragmentPiece fragment in pieces)
            {
                if (!fragment.TryGetOrderedBox(out Vector3 center, out Quaternion rotation, out Vector3 size))
                {
                    continue;
                }

                Bounds box = FragmentScatter.BoundsAt(structure.transform.TransformPoint(center), rotation, Vector3.zero, size);
                var rect = Rect.MinMaxRect(box.min.x, box.min.y, box.max.x, box.max.y);
                area = any ? Rect.MinMaxRect(Mathf.Min(area.xMin, rect.xMin), Mathf.Min(area.yMin, rect.yMin), Mathf.Max(area.xMax, rect.xMax), Mathf.Max(area.yMax, rect.yMax)) : rect;
                any = true;
            }

            if (!any)
            {
                return float.PositiveInfinity;
            }

            Vector2 reach = structure.Scatter.spread * structure.Scatter.maxSpreadGrowth;
            area = Rect.MinMaxRect(area.xMin - reach.x, area.yMin - reach.y, area.xMax + reach.x, area.yMax + reach.y);
            return FragmentedStructureCamera.NearestDistance(area);
        }

        private static Bounds ToLocal(Transform origin, Bounds world)
        {
            var local = new Bounds(origin.InverseTransformPoint(world.center), Vector3.zero);
            for (int x = -1; x <= 1; x += 2)
            {
                for (int y = -1; y <= 1; y += 2)
                {
                    for (int z = -1; z <= 1; z += 2)
                    {
                        local.Encapsulate(origin.InverseTransformPoint(world.center + Vector3.Scale(world.extents, new Vector3(x, y, z))));
                    }
                }
            }

            return local;
        }

        // Shows the pieces whole or scattered in the Scene view. The stored poses are not changed.
        public static void Preview(FragmentedStructure structure, bool scattered)
        {
            var transforms = new List<Object>();
            foreach (FragmentPiece fragment in structure.Pieces)
            {
                if (fragment.piece != null)
                {
                    transforms.Add(fragment.piece);
                }
            }

            Undo.RecordObjects(transforms.ToArray(), scattered ? "Show Scattered" : "Show Whole");

            foreach (FragmentPiece fragment in structure.Pieces)
            {
                if (fragment.piece != null)
                {
                    fragment.Place(scattered ? 1f : 0f, structure.Scatter.slideShare);
                }
            }

            var serialized = new SerializedObject(structure);
            serialized.FindProperty("previewScattered").boolValue = scattered;
            serialized.ApplyModifiedProperties();
        }

        // The children that have a mesh, in the order of the hierarchy. They are the pieces.
        public static List<FragmentPiece> CollectChildPieces(FragmentedStructure structure)
        {
            var found = new List<FragmentPiece>();

            foreach (Transform child in structure.transform)
            {
                if (child.GetComponent<MeshFilter>() != null)
                {
                    found.Add(new FragmentPiece { piece = child });
                }
            }

            return found;
        }

        // The problems of a setup, as messages.
        public static List<string> GetWarnings(FragmentedStructure structure)
        {
            var warnings = new List<string>();

            if (structure.Pieces.Count == 0)
            {
                warnings.Add("No pieces are stored. Arrange the pieces as children with a mesh, then press Generate scatter.");
                return warnings;
            }

            AddPieceWarnings(structure, warnings);
            AddArrangementWarnings(structure, warnings);

            if (structure.SilhouetteMaterial == null)
            {
                warnings.Add("The silhouette material is missing, so the final shape is not shown in the chaos.");
            }

            return warnings;
        }

        private static void AddPieceWarnings(FragmentedStructure structure, List<string> warnings)
        {
            foreach (FragmentPiece fragment in structure.Pieces)
            {
                if (fragment.piece == null)
                {
                    warnings.Add("A stored piece is missing. Press Generate scatter to store the pieces again.");
                    continue;
                }

                if (fragment.piece.parent != structure.transform)
                {
                    warnings.Add("The piece " + fragment.piece.name + " is not a direct child of the structure.");
                }

                if (fragment.piece.GetComponent<MeshFilter>() == null)
                {
                    warnings.Add("The piece " + fragment.piece.name + " has no mesh, so it has no shape and no collision.");
                }

                if (fragment.piece.GetComponent<Collider>() != null)
                {
                    warnings.Add("The piece " + fragment.piece.name + " has its own collider. Remove it: the collision is built from the mesh of the piece.");
                }
            }
        }

        private static void AddArrangementWarnings(FragmentedStructure structure, List<string> warnings)
        {
            int unstored = CollectChildPieces(structure).Count - structure.Pieces.Count;
            if (unstored != 0)
            {
                warnings.Add("The number of children with a mesh changed by " + Mathf.Abs(unstored) + ". Press Generate scatter to store the pieces again.");
            }

            bool scatterGenerated = false;
            bool moved = false;

            foreach (FragmentPiece fragment in structure.Pieces)
            {
                scatterGenerated |= (fragment.scatteredPosition - fragment.orderedPosition).sqrMagnitude > PoseTolerance;

                if (fragment.piece != null && !structure.PreviewScattered)
                {
                    moved |= (fragment.piece.localPosition - fragment.orderedPosition).sqrMagnitude > PoseTolerance;
                }
            }

            foreach (FragmentPiece fragment in structure.Pieces)
            {
                if (scatterGenerated && fragment.piece != null && FragmentScatter.TouchesPlayPlane(fragment, structure.Scatter, structure.Floating))
                {
                    warnings.Add("The piece " + fragment.piece.name + " touches the play plane in the chaos, so it can cover a character. Press Generate scatter.");
                }
            }

            if (scatterGenerated)
            {
                List<int> misfits = FragmentScatter.FindMisfits(new List<FragmentPiece>(structure.Pieces), structure.Scatter, structure.Floating,
                    BuildSurroundings(structure, structure.Pieces));

                foreach (int index in misfits)
                {
                    FragmentPiece fragment = structure.Pieces[index];
                    if (fragment.piece != null && !FragmentScatter.TouchesPlayPlane(fragment, structure.Scatter, structure.Floating))
                    {
                        warnings.Add("The piece " + fragment.piece.name + " does not fit in the chaos within the depth limits, the camera clearance and the scenery. "
                            + "Raise the spread, the depth limits or the growth of the spread, turn the pieces less, or make them thinner.");
                    }
                }
            }

            if (!scatterGenerated)
            {
                warnings.Add("The scatter is not generated: the pieces stay in place in the chaos. Press Generate scatter.");
            }

            if (moved)
            {
                warnings.Add("A piece was moved after the scatter was generated. Press Generate scatter to store the new arrangement.");
            }
        }

        private static void Write(FragmentedStructure structure, List<FragmentPiece> found)
        {
            var serialized = new SerializedObject(structure);
            SerializedProperty list = serialized.FindProperty("pieces");
            list.arraySize = found.Count;

            for (int i = 0; i < found.Count; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("piece").objectReferenceValue = found[i].piece;
                element.FindPropertyRelative("orderedPosition").vector3Value = found[i].orderedPosition;
                element.FindPropertyRelative("orderedRotation").quaternionValue = found[i].orderedRotation;
                element.FindPropertyRelative("scatteredPosition").vector3Value = found[i].scatteredPosition;
                element.FindPropertyRelative("scatteredRotation").quaternionValue = found[i].scatteredRotation;
            }

            serialized.FindProperty("previewScattered").boolValue = false;
            serialized.ApplyModifiedProperties();
        }
    }
}
