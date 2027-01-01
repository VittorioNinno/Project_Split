using System.Collections.Generic;
using UnityEngine;

namespace ProjectSplit.Character
{
    // What is around a fragmented structure when its pieces are scattered: the scenery they must stay clear of and the camera that looks at them.
    // Everything is relative to the structure.
    public class ScatterSurroundings
    {
        // The boxes of the scenery around the structure.
        public IReadOnlyList<Bounds> obstacles;

        // The smallest distance of the camera from the play plane among the zones around the structure.
        public float cameraDistance = float.PositiveInfinity;

        // The view of the camera of the zone of the structure. It is not checked when it is not valid.
        public CameraFrame frame;

        public static ScatterSurroundings Empty => new ScatterSurroundings();
    }

    // A perspective camera that looks along Z at a point of the play plane.
    public struct CameraFrame
    {
        // The point of the play plane in the middle of the view.
        public Vector2 center;

        // Distance of the camera from the play plane.
        public float distance;

        // Tangent of half the angle of view, horizontally and vertically.
        public Vector2 halfTangent;

        public bool IsValid => distance > 0f && halfTangent.x > 0f && halfTangent.y > 0f;

        // Builds the frame from the vertical field of view in degrees and the width divided by the height of the screen.
        public static CameraFrame Create(Vector2 center, float distance, float verticalFieldOfView, float aspect)
        {
            float tangent = Mathf.Tan(verticalFieldOfView * 0.5f * Mathf.Deg2Rad);
            return new CameraFrame { center = center, distance = distance, halfTangent = new Vector2(tangent * aspect, tangent) };
        }

        // True when the point is in view. The margin shrinks the view on every side, as a share of its half size.
        public bool Contains(Vector3 point, float margin)
        {
            float depth = distance + point.z;
            if (depth <= 0f)
            {
                return false;
            }

            float limit = 1f - margin;
            return Mathf.Abs(point.x - center.x) <= depth * halfTangent.x * limit && Mathf.Abs(point.y - center.y) <= depth * halfTangent.y * limit;
        }

        // True when the whole box is in view.
        public bool Contains(Bounds box, float margin)
        {
            for (int x = -1; x <= 1; x += 2)
            {
                for (int y = -1; y <= 1; y += 2)
                {
                    for (int z = -1; z <= 1; z += 2)
                    {
                        if (!Contains(box.center + Vector3.Scale(box.extents, new Vector3(x, y, z)), margin))
                        {
                            return false;
                        }
                    }
                }
            }

            return true;
        }
    }
}
