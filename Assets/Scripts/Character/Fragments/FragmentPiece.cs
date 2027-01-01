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

        // How far the pose is along the two parts of the movement, each from 0 (in place) to 1 (scattered).
        // The instability goes from 1 to 0 when the structure is put together. The pieces first align in X/Y and rotation while
        // they stay out of the play plane, then slide along Z into place. The instability going up does the same backwards.
        public static void GetProgress(float instability, float slideShare, out float planeProgress, out float depthProgress)
        {
            float slide = Mathf.Clamp(slideShare, 0.01f, 0.99f);

            if (instability >= slide)
            {
                planeProgress = Mathf.SmoothStep(0f, 1f, (instability - slide) / (1f - slide));
                depthProgress = 1f;
            }
            else
            {
                planeProgress = 0f;
                depthProgress = Mathf.SmoothStep(0f, 1f, instability / slide);
            }
        }

        // The pose between the ordered one (0) and the scattered one (1).
        public void Evaluate(float instability, float slideShare, out Vector3 position, out Quaternion rotation)
        {
            GetProgress(instability, slideShare, out float planeProgress, out float depthProgress);

            position = new Vector3(
                Mathf.Lerp(orderedPosition.x, scatteredPosition.x, planeProgress),
                Mathf.Lerp(orderedPosition.y, scatteredPosition.y, planeProgress),
                Mathf.Lerp(orderedPosition.z, scatteredPosition.z, depthProgress));
            rotation = Quaternion.Slerp(orderedRotation, scatteredRotation, planeProgress);
        }

        // Puts the piece at a pose between the ordered one and the scattered one.
        public void Place(float instability, float slideShare)
        {
            Evaluate(instability, slideShare, out Vector3 position, out Quaternion rotation);
            piece.localPosition = position;
            piece.localRotation = rotation;
        }

        // The box that surrounds the mesh of the piece, relative to the pivot of the piece and to its axes. Returns false when the piece has no mesh.
        public bool TryGetLocalBox(out Vector3 localCenter, out Vector3 size)
        {
            localCenter = Vector3.zero;
            size = Vector3.zero;

            if (piece == null || !piece.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null)
            {
                return false;
            }

            Bounds bounds = filter.sharedMesh.bounds;
            Vector3 scale = piece.localScale;
            size = Vector3.Scale(bounds.size, scale);
            localCenter = Vector3.Scale(bounds.center, scale);
            return true;
        }

        // The box that surrounds the mesh of the piece when it is in place, relative to the structure.
        // Returns false when the piece has no mesh.
        public bool TryGetOrderedBox(out Vector3 center, out Quaternion rotation, out Vector3 size)
        {
            center = orderedPosition;
            rotation = orderedRotation;

            if (!TryGetLocalBox(out Vector3 localCenter, out size))
            {
                return false;
            }

            center = orderedPosition + orderedRotation * localCenter;
            return true;
        }
    }
}
