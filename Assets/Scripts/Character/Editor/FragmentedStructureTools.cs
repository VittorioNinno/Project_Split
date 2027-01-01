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

        // Stores the current arrangement of the children as the whole structure and generates the scatter from the seed.
        public static void GenerateScatter(FragmentedStructure structure)
        {
            List<FragmentPiece> found = CollectChildPieces(structure);
            foreach (FragmentPiece fragment in found)
            {
                fragment.orderedPosition = fragment.piece.localPosition;
                fragment.orderedRotation = fragment.piece.localRotation;
            }

            FragmentScatter.Generate(found, structure.ScatterSeed, structure.ScatterSpread, structure.ScatterRotation);
            Write(structure, found);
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
                    fragment.Place(scattered ? 1f : 0f);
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
