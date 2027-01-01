using System;
using UnityEngine;

namespace ProjectSplit.Character
{
    // One piece of a fragmented structure: the look of the piece, the pose it has when the structure is whole
    // and the pose it has in the chaos. Poses are relative to the structure.
    [Serializable]
    public class FragmentPiece
    {
        [Tooltip("The object with the mesh of the piece. It must be a child of the structure and have no collider.")]
        public Transform piece;

        public Vector3 orderedPosition;
        public Quaternion orderedRotation = Quaternion.identity;
        public Vector3 scatteredPosition;
        public Quaternion scatteredRotation = Quaternion.identity;

        // The pose between the ordered one (0) and the scattered one (1).
        public void Evaluate(float instability, out Vector3 position, out Quaternion rotation)
        {
            position = Vector3.Lerp(orderedPosition, scatteredPosition, instability);
            rotation = Quaternion.Slerp(orderedRotation, scatteredRotation, instability);
        }

        // Puts the piece at a pose between the ordered one and the scattered one.
        public void Place(float instability)
        {
            Evaluate(instability, out Vector3 position, out Quaternion rotation);
            piece.localPosition = position;
            piece.localRotation = rotation;
        }

        // The box that surrounds the mesh of the piece when it is in place, relative to the structure.
        // Returns false when the piece has no mesh.
        public bool TryGetOrderedBox(out Vector3 center, out Quaternion rotation, out Vector3 size)
        {
            center = orderedPosition;
            rotation = orderedRotation;
            size = Vector3.zero;

            if (piece == null || !piece.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null)
            {
                return false;
            }

            Bounds bounds = filter.sharedMesh.bounds;
            Vector3 scale = piece.localScale;
            size = Vector3.Scale(bounds.size, scale);
            center = orderedPosition + orderedRotation * Vector3.Scale(bounds.center, scale);
            return true;
        }
    }
}
